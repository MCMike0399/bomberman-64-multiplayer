"""GPU promotion evidence. Functional/software receipts cannot satisfy this boundary."""
import hashlib
import json
from pathlib import Path
import argparse
import shutil
import tempfile
import re
import os

from gpu_linux import ADAPTERS

SOFTWARE=('warp','basic render','llvmpipe','lavapipe','swiftshader','paravirtual','software')
# Finalization binds receipts from both workstation lanes to their single-use runner jobs.
# The wire format preserves the workstation identity used by previously signed releases.
HOST_RECEIPT='Blast-Circuit-gpu-host.json'
WORKSTATION_HOST='blast-workstation'
WORKSTATION_TARGETS=('windows-x64','linux-x64')
RUNNER_PREFIX={'windows-x64':'blast-gpu-windows-','linux-x64':'blast-gpu-linux-'}
JOB_NAME='Workstation GPU '
# Earlier single-host and split receipts identify the former Tesla T4 by label.
BURBI_RUNNERS = {
    'blast-gpu-burbi': ('blast-burbi-linux-', ADAPTERS['burbi-box'], 'burbiHigh', 'burbiJob'),
    'blast-gpu-t4': ('blast-t4-linux-', 'Tesla T4', 't4High', 't4Job'),
}
# History (2026-11-29): v0.45.0-v0.46.0 were published with Windows (v0.45.x: both targets) bound to
# the retired paid AWS builder's cleanup audit, and v0.46.0's host receipt names only the Linux job.
# Only verify-published accepts those signed historical assets; promotion and signing never do.
LEGACY_CLEANUP_RECEIPT='Sancus-builder-cleanup.json'
LEGACY_BEFORE=(0,47,0)


def legacy_release(version):
    """True only for already-published versions that predate workstation-only qualification."""
    import release_gpu_policy
    return release_gpu_policy.version(version)<LEGACY_BEFORE


def receipt_name(target):return 'Blast-Circuit-'+target+'-gpu.json'


def workstation(data):return data.get('qualificationHost')=='workstation'


def bound_name(data,legacy=False):
    """The host receipt one target's GPU receipt is bound to."""
    if workstation(data):return HOST_RECEIPT
    if legacy:return LEGACY_CLEANUP_RECEIPT
    raise RuntimeError('GPU receipt is not bound to the workstation host receipt')


def bound_receipts(directory,targets=None,*,legacy=False):
    """Bound host receipt names the present targets' GPU receipts reference, sorted.

    Every referenced file must exist. For the whole set (no explicit targets) an unreferenced bound
    receipt is refused rather than published."""
    import desktop_packages
    directory=Path(directory)
    receipts=[directory/receipt_name(target)for target in (desktop_packages.TARGETS if targets is None else targets)]
    receipts=[path for path in receipts if path.is_file()]
    if not receipts:raise RuntimeError('GPU qualification has no target receipt to bind')
    names=sorted({bound_name(json.loads(path.read_text()),legacy)for path in receipts})
    known=(HOST_RECEIPT,LEGACY_CLEANUP_RECEIPT)if legacy else(HOST_RECEIPT,)
    present={name for name in known if (directory/name).is_file()}
    if not set(names)<=present:raise RuntimeError('GPU qualification is missing its bound host receipt')
    if targets is None and present-set(names):raise RuntimeError('GPU qualification carries an unreferenced bound receipt: '+', '.join(sorted(present-set(names))))
    return names


def artifact_name(target):return 'release-gate-gpu-'+target


def physical(device):
    return (bool(device.get('adapter'))and device.get('deviceType')in ('DiscreteGpu','IntegratedGpu')and
            not any(word in device['adapter'].casefold()for word in SOFTWARE))


def inspect_receipt(data,target,revision,archive,download,server,fingerprint,*,require_host=True,legacy=False):
    expected={'schemaVersion':1,'target':target,'source':revision,'archiveSha256':archive,
              'downloadSha256':download,'serverSha256':server,'renderFingerprint':fingerprint}
    if any(data.get(key)!=value for key,value in expected.items()):
        raise RuntimeError('GPU receipt source/archive/download/server/fingerprint mismatch')
    if require_host and workstation(data):
        if data.get('hostVerified')is not True or not re.fullmatch(r'[0-9a-f]{64}',data.get('hostReceiptSha256','')):
            raise RuntimeError('GPU qualification requires its bound workstation host receipt')
    elif require_host and not legacy:
        raise RuntimeError('GPU qualification requires its bound workstation host receipt')
    elif require_host and(data.get('cleanupAudited')is not True or not re.fullmatch(r'[0-9a-f]{64}',data.get('cleanupSha256',''))):
        raise RuntimeError('Historical GPU receipt lacks its bound cleanup audit')
    if data.get('passed')is not True or data.get('primaryDriver')!='vulkan' or data.get('effectiveSamples')!=2:
        raise RuntimeError('GPU original High qualification is incomplete')
    # Receipts made before diagnostic repeats were gated (e.g. run 41304300722) carry no verdict for them.
    if not isinstance(data.get('diagnosticRepeats'),dict)or data['diagnosticRepeats'].get('failures')!=[]:
        raise RuntimeError('GPU receipt lacks a clean diagnostic-repeat verdict')
    devices=data.get('devices',[])
    if not devices or not all(physical(row)for row in devices):
        raise RuntimeError('GPU receipt requires initialized physical hardware, never software/paravirtual')
    high=data.get('primaryHigh',{})
    inspect_high(high, revision, archive, download)
    for _, adapter, field, _ in BURBI_RUNNERS.values():
        if field not in data:
            continue
        other = data[field]
        inspect_high(other, revision, archive, download)
        if (target != 'linux-x64' or
                any(run['device']['adapter'] != expected
                    for expected, result in [(ADAPTERS['r13'], high), (adapter, other)] for run in result['runs']) or
                devices != [row['device'] for result in (high, other) for row in result['runs']]):
            raise RuntimeError('Parallel Linux receipts require both selected physical adapters')
    return data


def inspect_high(high, revision, archive, download):
    if high.get('passed')is not True or high.get('revision')!=revision or high.get('archiveSha256')!=archive or high.get('downloadSha256')!=download:
        raise RuntimeError('GPU High evidence is missing or mismatched')
    runs=high.get('runs',[])
    if len(runs)!=2 or any(row.get('exitCode')!=0 or row.get('runtimeErrors')or row.get('validationErrors')or
                           row.get('meshInputsValidated')is not True or not physical(row.get('device',{}))or
                           row.get('device',{}).get('driver')!='vulkan'for row in runs):
        raise RuntimeError('GPU High fresh-process execution failed')
    comparisons={row['name']:row for row in high.get('comparisons',[])}
    expected_names={f'run-{i}/{name}'for i in (0,1)for name in ('same-draw','fresh-target','control-dof','control-mirror')}|{'fresh-process'}
    if set(comparisons)!=expected_names or any((row.get('passed')is not True if '/control-'in name else row.get('exitCode')!=0)for name,row in comparisons.items()):
        raise RuntimeError('GPU High repeats/effect controls did not pass')


def inspect(directory,target,revision,archive,download,server,fingerprint,*,legacy=False):
    path=directory/receipt_name(target)
    if not path.is_file():raise RuntimeError('Missing mandatory GPU qualification receipt: '+target)
    data=inspect_receipt(json.loads(path.read_text()),target,revision,archive,download,server,fingerprint,legacy=legacy)
    if workstation(data):
        inspect_host(directory,data,target,revision,legacy=legacy)
        return inspect_bound_graphical(directory,target,data)
    # Historical signed release only (see LEGACY_CLEANUP_RECEIPT); never reached for promotion.
    cleanup_path=directory/LEGACY_CLEANUP_RECEIPT
    if not cleanup_path.is_file()or hashlib.sha256(cleanup_path.read_bytes()).hexdigest()!=data['cleanupSha256']:
        raise RuntimeError('Historical GPU cleanup receipt is missing or differs from its bound hash')
    cleanup=json.loads(cleanup_path.read_text())
    if (cleanup.get('schemaVersion')!=1 or cleanup.get('source')!=revision or cleanup.get('passed')is not True or
            not cleanup.get('runId')or cleanup.get('runId')!=data.get('campaignRunId')or
            cleanup.get('leftovers')!=[]or cleanup.get('errors')!=[]):
        raise RuntimeError('Historical GPU cleanup receipt is incomplete or mismatched')
    return inspect_bound_graphical(directory,target,data)


def inspect_bound_graphical(directory,target,data):
    graphical=directory/('Blast-Circuit-'+target+'-graphical.json')
    if not graphical.is_file()or hashlib.sha256(graphical.read_bytes()).hexdigest()!=data.get('graphicalSha256'):
        raise RuntimeError('GPU graphical tour receipt differs from qualified evidence')
    return data


def runner_matches(job, target):
    name = str(job.get('runnerName', ''))
    labels = job.get('labels', [])
    secondary = BURBI_RUNNERS.keys() & set(labels)
    if secondary:
        return (target == 'linux-x64' and len(secondary) == 1 and 'blast-gpu' not in labels
                and name.startswith(BURBI_RUNNERS[next(iter(secondary))][0]))
    return name.startswith(RUNNER_PREFIX[target]) and 'blast-gpu' in labels


def inspect_host(directory,data,target,revision,*,legacy=False):
    """Workstation evidence: the exact trusted run, both single-use runner jobs and the physical adapters used."""
    path=directory/HOST_RECEIPT
    if not path.is_file()or hashlib.sha256(path.read_bytes()).hexdigest()!=data.get('hostReceiptSha256'):
        raise RuntimeError('GPU host receipt is missing or differs from its bound hash')
    host=json.loads(path.read_text())
    jobs={row.get('target'):row for row in host.get('jobs',[])}
    job=jobs.get(target,{})
    if (host.get('schemaVersion')!=1 or host.get('source')!=revision or host.get('passed')is not True or
            host.get('host')!=WORKSTATION_HOST or host.get('runnerMode')!='jit-single-use'or
            not str(host.get('runId','')).isdigit()or str(host.get('runId'))!=str(data.get('qualificationRunId'))or
            host.get('errors')!=[]or not(set(jobs)==set(WORKSTATION_TARGETS)or legacy and set(jobs)=={'linux-x64'})or
            target not in jobs or job.get('conclusion')!='success'or
            not runner_matches(job, target)):
        raise RuntimeError('GPU host receipt does not prove this trusted workstation run')
    if target == 'linux-x64':
        for label, (_, adapter, high_key, job_key) in BURBI_RUNNERS.items():
            if high_key in data or job_key in host:
                peer = host.get(job_key, {})
                if (high_key not in data or 'blast-gpu' not in job['labels'] or
                        peer.get('target') != target or peer.get('conclusion') != 'success' or
                        not runner_matches(peer, target) or label not in peer['labels'] or
                        peer.get('jobId') == job.get('jobId')):
                    raise RuntimeError('Parallel Linux host receipt requires both successful runner jobs')
            if label in job['labels']:
                devices = data['devices'] + [row['device'] for row in data['primaryHigh']['runs']]
                if any(device['adapter'] != adapter for device in devices):
                    raise RuntimeError('Burbi-box runner requires matching graphics evidence')
    return host


def bind_host(directory,output,revision,run_id,jobs):
    """Bind both staged receipts of one trusted workflow run to its workstation job identities in one host receipt."""
    directory=Path(directory);output=Path(output)
    if output.exists():raise FileExistsError('Never overwrite a bound qualification artifact')
    staged={target:json.loads((directory/('gpu-release-'+target)/receipt_name(target)).read_text())for target in WORKSTATION_TARGETS}
    split = 'burbiHigh' in staged['linux-x64']
    rows = []
    for target in WORKSTATION_TARGETS:
        candidates = [row for row in jobs if row.get('target') == target]
        if len(candidates) != (2 if split and target == 'linux-x64' else 1):
            raise RuntimeError('Missing or duplicate workstation runner: ' + target)
        for job in sorted(candidates, key=lambda row: 'blast-gpu' not in row.get('labels', [])):
            if job.get('conclusion') != 'success' or not runner_matches(job, target):
                raise RuntimeError('Target did not finish on its workstation runner: ' + target)
            rows.append({key:job.get(key) for key in ('target','jobId','runnerName','labels','conclusion','startedAt','completedAt')})
    devices=sorted({row['adapter']for data in staged.values()for row in data.get('devices',[])})
    host={'schemaVersion':1,'source':revision,'host':WORKSTATION_HOST,'runId':str(run_id),'runnerMode':'jit-single-use',
          'jobs':rows[:len(WORKSTATION_TARGETS)],'devices':devices,'passed':True,'errors':[],
          'scope':'Workstation GPU runners, one job per single-use runner: Windows in the VM on passed-through GPU1, Linux in a container on the host GPU.'}
    if split:
        host['burbiJob'] = rows[-1]
    output.mkdir(parents=True)
    path=output/HOST_RECEIPT;path.write_text(json.dumps(host,indent=2)+'\n')
    digest=hashlib.sha256(path.read_bytes()).hexdigest()
    for target,data in staged.items():
        if not workstation(data)or data.get('source')!=revision or str(data.get('qualificationRunId'))!=str(run_id):
            raise RuntimeError('Staged receipt is not from this workstation run: '+target)
        data.update(hostVerified=True,hostReceiptSha256=digest,
                    scope='Exact-source physical-GPU graphics evidence on the workstation; visual user approval is separate')
        inspect_receipt(data,target,revision,data['archiveSha256'],data['downloadSha256'],data['serverSha256'],data['renderFingerprint'])
        graphical=directory/('gpu-release-'+target)/('Blast-Circuit-'+target+'-graphical.json')
        shutil.copy2(graphical,output/graphical.name)
        (output/receipt_name(target)).write_text(json.dumps(data,indent=2)+'\n')
        inspect_host(output,data,target,revision)
        inspect_bound_graphical(output,target,data)
    return output


def inspect_run(run,repository,revision):
    if (run.get('head_repository',{}).get('full_name')!=repository or run.get('head_sha')!=revision or
            run.get('path')!='.github/workflows/gpu-qualification.yml'or run.get('head_branch')!='main'or
            run.get('event')not in ('workflow_run','workflow_dispatch')or run.get('status')!='completed'or run.get('conclusion')!='success'):
        raise RuntimeError('GPU qualification must use this exact trusted main SHA and successful owned workflow')
    return revision


def inspect_all(directory,revision,*,fingerprint=None,targets=None,legacy=False):
    import desktop_packages,download_formats,render_fingerprint
    fingerprint=fingerprint or render_fingerprint.calculate()['sha256']
    for target in (desktop_packages.TARGETS if targets is None else targets):
        item=desktop_packages.names(target)
        inspect(directory,target,revision,desktop_packages.digest(directory/item['archive']),
                desktop_packages.digest(directory/download_formats.FILES[target]),
                desktop_packages.digest(directory/'Blast-Circuit-server-dotnet10.zip'),fingerprint,legacy=legacy)


def inspect_graphical(graph,target,revision,release,archive,download,server):
    import desktop_packages,desktop_validation
    desktop_validation.inspect_receipt(graph,desktop_packages.TARGETS[target],revision,release)
    expected={'passed':True,'suite':'graphical-regression','target':target,'revision':revision,'release':release,
              'archiveSha256':archive,'downloadSha256':download,'serverSha256':server}
    if any(graph.get(key)!=value for key,value in expected.items()):
        raise RuntimeError('GPU graphical wrapper differs from the exact source/download/server identity')
    if any(not physical({'adapter':case.get('adapter'),'deviceType':case.get('adapterType')})for case in graph.get('cases',[])):
        raise RuntimeError('Graphical tour did not run on physical hardware')
    return graph


def diagnostic_repeat_failures(report,target):
    """Failed, crashed, missing or incomplete diagnostic repeats in the remaining phase's campaign-result.

    Run 41304300722 finished its phase with tour-09 repeat 4 killed (exit 127, no summary); the repeat step
    failed but the guest and this receipt still said finished/passed. Linux must carry every configured case."""
    import gpu_campaign
    expected={case:count for case,count,_ in gpu_campaign.LINUX_REPEATS}if target=='linux-x64'else{}
    repeats=report.get('diagnosticRepeats')or{}
    failures=[case+': repeat receipt missing'for case in expected if case not in repeats]
    for case,row in repeats.items():
        runs=row.get('runs')or[];need=expected.get(case,row.get('requested'))
        passed=sum(run.get('passed')is True for run in runs);crashed=sum(bool(run.get('crashed'))for run in runs)
        if row.get('error')or row.get('requested')!=need or len(runs)!=need or row.get('allPassed')is not True or passed!=need or crashed:
            failures.append(f"{case}: {passed}/{need} passed, {crashed} crashed, {len(runs)} ran"+(' ('+row['error']+')'if row.get('error')else''))
    return failures


def block_failed_repeats(directory,target,data,graphical,output):
    """Record a failed receipt (passed false, with reasons) and stop qualification if any diagnostic repeat failed."""
    remaining=directory/('gpu-campaign-'+target+'-remaining')/'campaign-result.json'
    report=json.loads(remaining.read_text())if remaining.is_file()else{}
    failures=diagnostic_repeat_failures(report,target)
    data['diagnosticRepeats']={'failures':failures,'cases':{case:{key:row.get(key)for key in('requested','completed','passed','crashed','failed','allPassed')}
                                                            for case,row in(report.get('diagnosticRepeats')or{}).items()}}
    if failures:
        data['passed']=False
        shutil.copy2(graphical,output/graphical.name)
        (output/receipt_name(target)).write_text(json.dumps(data,indent=2)+'\n')
        raise RuntimeError('Diagnostic repeats failed; GPU qualification is not passed: '+'; '.join(failures))


def stage(directory,target,revision,verification_run, *, split=False):
    import desktop_packages,download_formats,render_fingerprint,release_identity,desktop_validation
    if os.environ.get('BLAST_GPU_HOST')!='workstation'or not str(os.environ.get('GITHUB_RUN_ID','')).isdigit():
        raise RuntimeError('GPU receipts are staged only by a workstation GPU qualification job')
    graphical=directory/('Blast-Circuit-'+target+'-graphical.json')
    evidence=directory
    if split:
        import gpu_linux
        if target != 'linux-x64':
            raise RuntimeError('Only Linux can merge physical runner queues')
        graph, highs = gpu_linux.merge(directory, revision, release_identity.check_exports(),
                                       os.environ['GITHUB_RUN_ID'], verification_run)
        graphical.write_text(json.dumps(graph) + '\n')
        evidence = directory / 'r13'
        high = highs['r13']
    else:
        core=directory/('gpu-campaign-'+target+'-core')
        report=json.loads((core/'campaign-result.json').read_text())
        if not report.get('capabilityPassed') or report.get('source')!=revision or report.get('target')!=target:
            raise RuntimeError('Original 2x resource capability evidence is missing')
        high=json.loads((core/'high-vulkan/visual-parity-native.json').read_text())
        graph=json.loads(graphical.read_text())
    fingerprint=render_fingerprint.calculate()
    item=desktop_packages.names(target)
    inspect_graphical(graph,target,revision,release_identity.check_exports(),desktop_packages.digest(directory/item['archive']),
                      desktop_packages.digest(directory/download_formats.FILES[target]),desktop_packages.digest(directory/'Blast-Circuit-server-dotnet10.zip'))
    output=directory/('gpu-release-'+target);output.mkdir(exist_ok=False)
    data={'schemaVersion':1,'target':target,'source':revision,'verificationRunId':str(verification_run),
          'archiveSha256':desktop_packages.digest(directory/item['archive']),
          'downloadSha256':desktop_packages.digest(directory/download_formats.FILES[target]),
          'serverSha256':desktop_packages.digest(directory/'Blast-Circuit-server-dotnet10.zip'),
          'renderFingerprint':fingerprint['sha256'],'fingerprintManifest':fingerprint,'passed':True,
          'primaryDriver':'vulkan','effectiveSamples':2,'devices':[row['device']for row in high['runs']],
          'primaryHigh':high,'graphicalSha256':desktop_packages.digest(graphical),
          'scope':'Exact-source physical-GPU graphics evidence; visual user approval is separate'}
    if split:
        data['burbiHigh'] = highs['burbi-box']
        data['devices'].extend(row['device'] for row in data['burbiHigh']['runs'])
    data.update(qualificationHost='workstation',hostVerified=False,qualificationRunId=os.environ.get('GITHUB_RUN_ID',''))
    data['scope']='Preliminary exact-source game graphics evidence; promotion rejects it until finalization binds the workstation host receipt.'
    block_failed_repeats(evidence,target,data,graphical,output)
    inspect_receipt(data,target,revision,data['archiveSha256'],data['downloadSha256'],data['serverSha256'],fingerprint['sha256'],require_host=False)
    shutil.copy2(graphical,output/graphical.name)
    (output/receipt_name(target)).write_text(json.dumps(data,indent=2)+'\n')
    return output


def download(repository,run_id,revision,directory,gh):
    if not run_id or not str(run_id).isdigit():raise RuntimeError('Promotion requires an explicit GPU qualification run ID')
    run=json.loads(gh('api',f'repos/{repository}/actions/runs/{run_id}'));inspect_run(run,repository,revision)
    for target in ('windows-x64','linux-x64'):
        with tempfile.TemporaryDirectory(prefix='blast-gpu-artifact-') as temporary:
            extracted=Path(temporary)
            gh('run','download',str(run_id),'--repo',repository,'--name',artifact_name(target),'--dir',str(extracted))
            for source in sorted(extracted.rglob('*')):
                if source.is_symlink():raise RuntimeError('GPU artifact contains a symbolic link')
                if source.is_dir():continue
                destination=directory/source.relative_to(extracted)
                if destination.exists():
                    if not destination.is_file() or destination.read_bytes()!=source.read_bytes():
                        raise RuntimeError('conflicting GPU artifact file: '+str(source.relative_to(extracted)))
                else:
                    destination.parent.mkdir(parents=True,exist_ok=True)
                    shutil.copy2(source,destination)


def run_jobs(repository,run_id,gh):
    """Read the trusted run's native job identities (actions:read is enough)."""
    pages=json.loads(gh('api',f'repos/{repository}/actions/runs/{run_id}/jobs?per_page=100','--paginate','--slurp'))
    rows=[]
    for page in pages:
        for job in page['jobs']:
            match=re.search(r'\b(windows-x64|linux-x64)\b',job.get('name',''))
            if match and job.get('name','').startswith(JOB_NAME):
                rows.append({'target':match.group(1),'jobId':job['id'],'runnerName':job.get('runner_name')or'',
                             'labels':job.get('labels',[]),'conclusion':job.get('conclusion'),
                             'startedAt':job.get('started_at'),'completedAt':job.get('completed_at')})
    return rows


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--directory',type=Path,default=Path('artifacts'))
    parser.add_argument('--target',choices=('windows-x64','linux-x64'))
    parser.add_argument('--revision',required=True);parser.add_argument('--verification-run')
    parser.add_argument('--merge-linux', action='store_true')
    parser.add_argument('--bind-host',type=Path,metavar='OUTPUT',help='Finalize: bind both staged receipts to this run\'s workstation jobs')
    args=parser.parse_args()
    if args.bind_host:
        import subprocess
        def gh(*command):return subprocess.check_output(['gh',*command],text=True,timeout=120)
        repository,run=os.environ['GITHUB_REPOSITORY'],os.environ['GITHUB_RUN_ID']
        print(bind_host(args.directory.resolve(),args.bind_host.resolve(),args.revision,run,run_jobs(repository,run,gh)))
    else:
        if not args.target or not args.verification_run:parser.error('--target and --verification-run are required to stage')
        print(stage(args.directory.resolve(),args.target,args.revision,args.verification_run,split=args.merge_linux))
