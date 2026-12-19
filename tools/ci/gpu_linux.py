"""Partition physical Linux coverage before either host opens its local claim queue."""
import json

HOSTS = ('r13', 'burbi-box')
ADAPTERS = {'r13': 'NVIDIA GeForce RTX 3090', 'burbi-box': 'NVIDIA L4-6Q'}


def select_hosts(requested, configured):
    selection = (configured or 'both') if requested in ('', 'automatic') else requested
    if selection == 'both':
        return HOSTS
    if selection not in HOSTS:
        raise ValueError('Unknown Linux qualification host')
    return (selection,)


def cases(host):
    import desktop_validation
    # Run 50528812378 hit the 20 s High preparation limit on the shared
    # L4 in the terrain and water cases. Keep those on the 3090 along with
    # the replay, saved startups and crash repeats. Both GPUs still run High.
    secondary = {'tour-02', 'tour-04', 'tour-05', 'tour-06', 'tour-08', 'tour-10',
                 'tour-11', 'tour-12', 'tour-13', 'tour-14', 'tour-15', 'tour-17'}
    if host not in HOSTS:
        raise ValueError('Unknown Linux shard')
    return [case for case in desktop_validation.SHARDED_GRAPHICAL if (case in secondary) == (host == 'burbi-box')]


def merge(directory, revision, release, run_id, verification):
    """Validate the two exact-run inputs before passing the union to the normal release gate."""
    import desktop_packages
    import desktop_validation
    from gpu_campaign import LINUX_REPEATS
    parts, highs = [], {}
    for host in HOSTS:
        root = directory / host
        for phase in ('core', 'remaining'):
            report = json.loads((root / f'gpu-campaign-linux-x64-{phase}' / 'campaign-result.json').read_text())
            expected = dict(source=revision, runnerSource=revision, target='linux-x64', phase=phase,
                            linuxShard=host, qualificationRunId=run_id, verificationRunId=verification,
                            collectionComplete=True)
            if any(report.get(k) != v for k, v in expected.items()) or report.get('errors') != []:
                raise RuntimeError(f'Incomplete or mismatched {host} {phase} campaign')
            if phase == 'core':
                stages = report.get('allStages', {})
                if report.get('capabilityPassed') is not True or stages.get('collectionComplete') is not True:
                    raise RuntimeError(f'Missing {host} hardware or stage evidence')
                if report.get('passed') is not True and stages.get('repeatsExact') is not False:
                    raise RuntimeError(f'Unexplained {host} core failure')
            elif report.get('passed') is not True:
                raise RuntimeError(f'Failed {host} remaining campaign')
        highs[host] = json.loads((root / 'gpu-campaign-linux-x64-core/high-vulkan/visual-parity-native.json').read_text())
        workers = report['linuxWorkers']
        if type(workers) is not int or not 1 <= workers <= (1 if host == 'burbi-box' else 6):
            raise RuntimeError('Invalid Linux worker count')
        required = [f'graphical-worker-{i+1}' for i in range(workers)]
        if host == 'r13':
            required.extend(['actual-package-replay', 'saved-startups'])
            required.extend('repeat-' + name for name, _, _ in LINUX_REPEATS)
        steps = report.get('steps', [])
        if (sorted(step['name'] for step in steps) != sorted(required) or
                any(step.get('completed') is not True or step.get('exitCode') != 0 for step in steps)):
            raise RuntimeError(f'Incomplete {host} worker steps')
        owned = [json.loads(path.read_text()) for path in sorted(root.glob('Blast-Circuit-linux-x64-graphical-part-*.json'))]
        if sorted(p['part'] for p in owned) != [f'{host}-w{i+1}' for i in range(workers)]:
            raise RuntimeError(f'Missing or repeated worker receipt on {host}')
        rows = [row for part in owned for row in part['cases']]
        if (sorted(row['scenario'] for row in rows) != sorted(cases(host)) or
                any(row.get('adapter') != ADAPTERS[host] for row in rows)):
            raise RuntimeError(f'Incorrect graphical coverage or device on {host}')
        parts.extend(owned)
    graph = desktop_validation.merge_parts(parts, desktop_packages.TARGETS['linux-x64'], revision, release)
    return graph, highs
