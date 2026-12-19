"""Exact packaged gameplay coverage; never equate headless execution with GPU parity."""
import hashlib
import json
import math
from pathlib import Path
import re
import sys
from desktop_rendering import report_matches, target_for_os

ROOT = Path(__file__).resolve().parents[2]
# Preserve the caller's module priority (CI and playtest both have test_contracts).
sys.path.append(str(ROOT / 'tools/playtest'))
from contracts import catalog, expanded

HEADLESS = ('core-headless', 'peer-ice-order', 'peer-ice-terminal', 'peer-rooms', 'peer-capacity', 'adaptive-rooms', 'greedy-trap-network', 'field-of-grass-network', 'in-the-gutter-network', 'sea-sick-network', 'lost-at-sea-network', 'adaptive-slow-poll')
DESKTOP_HEADLESS = (*HEADLESS, 'team-battle')
GRAPHICAL = ('controller-popups', 'all', 'menu-preview', 'water-surface')
# Windows/Linux CI renders in software (WARP/llvmpipe), where one serial `all`
# process needs about 5 h (llvmpipe) to 20 h (WARP). The catalog composes `all`
# from contiguous tours; each tour runs in its own fresh process on its own
# runner. Together they must cover exactly the same leaves in the same order.
# The installed Mac CI gate also uses these tours. The standalone `all`
# remains available for a single-process soak across tour boundaries.
TOURS = tuple(catalog()['all']['steps'])
SHARDED_GRAPHICAL = ('controller-popups', *TOURS, 'menu-preview', 'water-surface')
# One fresh runner per part; every case still starts a separate game process.
# Pair the final two tours on Windows so roster growth to 25 tours stays within
# the 30-job combined cap without dropping coverage or changing case order.
def software_parts(tours):
    return {
        'windows-x64': ('windows-2025', (('controller-popups', tours[0]), *((tour,) for tour in tours[1:3]),
                                         (tours[3], 'water-surface'), *((tour,) for tour in tours[4:-2]), tours[-2:], ('menu-preview',))),
        'linux-x64': ('ubuntu-24.04', (('controller-popups', *tours[:4]), tours[4:9], tours[9:14],
                                       (*tours[14:18], 'water-surface'), (*tours[18:], 'menu-preview'))),
    }


SOFTWARE_PARTS = software_parts(TOURS)
# Peer host lease for the owned server during software-rendered graphical parts.
SOFTWARE_PEER_HOST_LEASE = 120
STARTUP = tuple('-'.join((p, d, 'menu')) for p in ('low', 'medium', 'high') for d in ('fullscreen', 'windowed')) + tuple(p + '-fullscreen-gameplay' for p in ('low', 'medium', 'high'))
MAC_ARTIFACT = 'Blast-Circuit-macos-arm64-regression'
MAC_RECEIPT = MAC_ARTIFACT + '.json'


MAC_FUNCTIONAL_CASES = (*HEADLESS, *(case for case in GRAPHICAL if case != 'all'))


MAC_PR_EXTRA_CASES = ('team-battle', 'shore-blast')


def mac_ci_parts(*, pull_request, layout='full'):
    extra = MAC_PR_EXTRA_CASES if pull_request else ()
    if layout in ('pr', 'pr-scenery'):
        if not pull_request:
            raise ValueError('Focused Mac checks require a pull request')
        # First-use rendering, setup, input, movement, combat, results and online play.
        parts = {'tours-1': ('tour-01', 'tour-04', 'tour-07', 'tour-08', 'tour-09',
                             'tour-11', 'tour-12', 'tour-13', 'tour-14', 'tour-15', 'tour-17'),
                 'other-cases': (*MAC_FUNCTIONAL_CASES, *extra, 'tour-18')}
        if layout == 'pr-scenery':
            parts['tours-2'] = ('tour-21',)
        return parts
    if layout == 'hosted' and not pull_request:
        # Three long groups start beside hosted startup and crossplay. The
        # shorter middle groups reuse their slots as those jobs finish.
        return {'tours-1': TOURS[:9], 'tours-3': TOURS[9:17], 'tours-4': TOURS[17:20],
                'tours-2': TOURS[20:21], 'other-cases': (*MAC_FUNCTIONAL_CASES, *TOURS[21:])}
    if layout == 'wide' and not pull_request:
        # v0.63.0 Metal timings: tour 21 alone took 1,148 s. The shorter
        # groups start after Quick Play (17–19) and the DiveMac gates (20).
        cuts = ('tour-05', 'tour-16', 'tour-19', 'tour-20', 'tour-21')
    elif layout == 'wide':
        cuts = ('tour-05', 'tour-16', 'tour-20', 'tour-21')
    elif layout == 'full':
        cuts = ('tour-16', 'tour-21')
    else:
        raise ValueError('Unknown Mac regression layout')
    parts = {}
    start = 0
    for index, last in enumerate(cuts, 1):
        end = TOURS.index(last) + 1
        parts[f'tours-{index}'] = TOURS[start:end]
        start = end
    functional = MAC_FUNCTIONAL_CASES
    if layout == 'wide' and not pull_request:
        # Keep native peer repeats together. Move 255 s of measured graphical
        # work off their critical path to the two shorter hosted groups.
        parts['tours-1'] += ('water-surface',)
        parts['tours-2'] += ('menu-preview',)
        functional = tuple(case for case in functional if case not in ('water-surface', 'menu-preview'))
    parts['other-cases'] = (*functional, *extra, *TOURS[start:])
    return parts


def catalog_digest():
    return hashlib.sha256((ROOT / 'assets/testing/scenarios.json').read_bytes()).hexdigest()


def software_renderer(report):
    # Godot D3D12 reports WARP as IntegratedGpu on the hosted Windows image.
    # Match the observed renderer exactly; an arbitrary integrated GPU does
    # not qualify for the software-only time allowance.
    return (report.get('adapterType') == 'Cpu' or
            report.get('platform') == 'Windows' and report.get('renderingDriver') == 'd3d12' and
            report.get('adapter') == 'Microsoft Basic Render Driver')


def inspect_report(report, scenario, settings, revision, release, graphical):
    if (report.get('passed') is not True or report.get('platform') != settings['os'] or
            report.get('release') != dict(release, revision=revision) or
            report.get('scenario') != scenario or report.get('catalogSha256') != catalog_digest() or
            report.get('completedScenarios') != expanded(scenario, catalog()) or
            type(report.get('assertions')) is not int or report['assertions'] <= 0 or
            not isinstance(report.get('checks'), list) or len(report['checks']) != report['assertions'] or
            any(check.get('passed') is not True for check in report['checks']) or
            report.get('runtimeErrors') != [] or report.get('frameStallMs', 0) != 0 or
            report.get('screenshotMode') != ('graphical' if graphical else 'disabled-headless')):
        raise RuntimeError('Incomplete or mismatched exported gameplay evidence: ' + scenario)
    if graphical and (not report_matches(target_for_os(settings['os']),report) or
                       report.get('renderingMethod') != 'forward_plus' or
                       not report.get('adapter') or not report.get('screenshots')):
        raise RuntimeError('Missing intended renderer/adapter/captures: ' + scenario)
    if graphical and 'display-settings' in expanded(scenario, catalog()):
        from display_restart import inspect as inspect_display_restart
        inspect_display_restart(report.get('displayRestart', {}), report)


def inspect_receipt(receipt, settings, revision, release, *, allow_historical_smoke=False):
    if receipt.get('schemaVersion') != 2 or receipt.get('suite') not in ('headless-regression', 'graphical-regression'):
        raise RuntimeError('Full desktop regression receipt is required')
    graphical = receipt['suite'] == 'graphical-regression'
    cases = receipt.get('cases', [])
    names = tuple(case.get('scenario') for case in cases)
    expected = SHARDED_GRAPHICAL if graphical else DESKTOP_HEADLESS
    if allow_historical_smoke and not graphical and names == HEADLESS:
        expected = HEADLESS
    if names != expected:
        raise RuntimeError('Desktop regression is missing required gameplay/multiplayer cases')
    if graphical and [leaf for case in cases[1:-2] for leaf in case.get('completedScenarios', [])] != expanded('all', catalog()):
        raise RuntimeError('Desktop regression tours do not cover the complete all-suite in order')
    for case in cases:
        inspect_report(case, case['scenario'], settings, revision, release, graphical)
    if receipt.get('softwareRendererBudget') and (not graphical or any(not software_renderer(case) for case in cases)):
        raise RuntimeError('Software-renderer time allowance requires actual CPU-device or Windows WARP receipts')
    if (receipt.get('peerHostLeaseSeconds') or 6) not in (6, SOFTWARE_PEER_HOST_LEASE if receipt.get('softwareRendererBudget') else 6):
        raise RuntimeError('A lengthened peer host lease is allowed only for verified software-renderer receipts')
    return receipt


def software_plan(targets=None):
    """Actions matrix for the software-rendered graphical parts."""
    return [{'target': target, 'runner': runner, 'part': 'p%02d' % index, 'cases': ','.join(cases)}
            for target, (runner, parts) in SOFTWARE_PARTS.items() if targets is None or target in targets
            for index, cases in enumerate(parts, 1)]


def merge_parts(parts, settings, revision, release):
    """Join per-runner graphical parts only when every part tested identical bytes."""
    identity = ('target', 'revision', 'release', 'archiveSha256', 'serverSha256', 'downloadSha256', 'os', 'softwareRendererBudget', 'peerHostLeaseSeconds')
    if not parts:
        raise RuntimeError('No graphical regression parts to merge')
    cases = {}
    for part in parts:
        if (part.get('schemaVersion') != 2 or part.get('suite') != 'graphical-part' or part.get('passed') is not True or
                not isinstance(part.get('part'), str) or not part['part'] or
                any(part.get(key) != parts[0].get(key) for key in identity)):
            raise RuntimeError('Graphical regression parts are incomplete or tested different bytes')
        for case in part.get('cases', []):
            if case.get('scenario') in cases:
                raise RuntimeError('Graphical regression parts repeat a case: ' + str(case.get('scenario')))
            cases[case.get('scenario')] = case
    if set(cases) != set(SHARDED_GRAPHICAL):
        raise RuntimeError('Graphical regression parts are missing required cases')
    receipt = {key: parts[0].get(key) for key in identity}
    receipt.update(schemaVersion=2, passed=True, suite='graphical-regression',
                   cases=[cases[name] for name in SHARDED_GRAPHICAL], parts=sorted(part.get('part') for part in parts),
                   limits=parts[0].get('limits'))
    return inspect_receipt(receipt, settings, revision, release)


def inspect_startup(receipt, target, revision, release, archive_sha):
    cases = receipt.get('cases', [])
    if (receipt.get('schemaVersion') != 1 or receipt.get('passed') is not True or receipt.get('target') != target or
            receipt.get('revision') != revision or receipt.get('release') != release or receipt.get('archiveSha256') != archive_sha or
            [case.get('id') for case in cases] != list(STARTUP)):
        raise RuntimeError('Desktop startup matrix is missing or mismatched')
    for case in cases:
        seconds = case.get('seconds')
        if (case.get('passed') is not True or not case.get('adapter') or not report_matches(target,case,'driver') or case.get('method')!='forward_plus' or not isinstance(seconds, (int, float)) or
                not math.isfinite(seconds) or seconds <= 0 or case.get('kind') == 'gameplay' and case.get('snapshots', 0) <= 0):
            raise RuntimeError('Desktop startup case is incomplete')


def inspect_mac(receipt, revision, release, archive_sha, download_sha, server_sha,*,require_graphics=True,allow_legacy_native_repeats=False):
    cases = receipt.get('cases', [])
    sharded = receipt.get('scope') == 'sharded-regression'
    graphical_cases = SHARDED_GRAPHICAL if sharded else GRAPHICAL
    expected = [*HEADLESS, *graphical_cases]
    if not require_graphics and receipt.get('scope')=='functional-regression'and receipt.get('graphicsQualified')is False:
        expected=list(HEADLESS)
    if (receipt.get('schemaVersion') != 1 or receipt.get('passed') is not True or receipt.get('revision') != revision or
            receipt.get('release') != release or receipt.get('archiveSha256') != archive_sha or receipt.get('downloadSha256') != download_sha or
            [case.get('scenario') for case in cases] != expected):
        raise RuntimeError('Complete Mac archive regression is missing or mismatched')
    if receipt.get('serverSha256') != server_sha:
        raise RuntimeError('Complete Mac archive regression used different server bytes')
    for case in cases:
        inspect_report(case, case['scenario'], {'os': 'macOS', 'driver': 'metal'}, revision, release, case['scenario'] in graphical_cases)
    if sharded and [leaf for case in cases if case['scenario'] in TOURS
                    for leaf in case['completedScenarios']] != expanded('all', catalog()):
        raise RuntimeError('Mac regression tours do not cover the complete all-suite in order')
    inspect_peer_repeats(receipt, revision, release, allow_legacy_native_repeats)
    return receipt


def inspect_peer_repeats(receipt, revision, release, allow_legacy_native_repeats=False):
    requested = receipt.get('nativePeerRepeatsRequested')
    repeats = receipt.get('nativePeerRepeats')
    if not allow_legacy_native_repeats and (type(requested) is not int or requested != 3):
        raise RuntimeError('Mac archive qualification requires exactly three native peer repeats')
    if requested is not None or repeats is not None:
        if type(requested) is not int or not 1 <= requested <= 3 or not isinstance(repeats, list) or len(repeats) != requested:
            raise RuntimeError('Mac native peer repeats are incomplete')
        for index, row in enumerate(repeats, 1):
            if row.get('index') != index or row.get('revision') != revision or row.get('passed') is not True:
                raise RuntimeError('Mac native peer repeat failed or changed source')
            inspect_report(row.get('report', {}), 'peer-rooms', {'os': 'macOS', 'driver': 'metal'}, revision, release, False)


def merge_mac_main(parts, revision, release, *, pull_request=False, layout='full'):
    plan = mac_ci_parts(pull_request=pull_request, layout=layout)
    if parts.keys() != plan.keys():
        raise RuntimeError('Expected all Mac regression parts')
    other = parts['other-cases']
    payload = ('archiveSha256', 'downloadSha256', 'serverSha256')
    hashes = [other.get(key) for key in payload]
    if any(not isinstance(value, str) or not re.fullmatch(r'[0-9a-f]{64}', value) for value in hashes):
        raise RuntimeError('Mac regression parts require archive, player download and server hashes')
    cases = {}
    for name, expected in plan.items():
        part = parts[name]
        if (part.get('scope') != name or part.get('schemaVersion') != 1 or part.get('passed') is not True or
                part.get('revision') != revision or part.get('release') != release or
                [part.get(key) for key in payload] != hashes or
                [case.get('scenario') for case in part.get('cases', [])] != list(expected)):
            raise RuntimeError('Mac regression part is incomplete or mismatched: ' + name)
        cases.update((case['scenario'], case) for case in part['cases'])
    if layout in ('pr', 'pr-scenery'):
        for name, case in cases.items():
            inspect_report(case, name, {'os': 'macOS'}, revision, release,
                           graphical=name not in HEADLESS and name != 'team-battle')
        inspect_peer_repeats(other, revision, release)
        return {**other, 'scope': 'pr-regression', 'graphicsQualified': False, 'cases': list(cases.values())}
    merged = {**other, 'scope': 'sharded-regression',
              'cases': [cases[scenario] for scenario in (*HEADLESS, *SHARDED_GRAPHICAL)]}
    if pull_request:
        merged['prExtraCases'] = [cases[name] for name in MAC_PR_EXTRA_CASES]
        for case in merged['prExtraCases']:
            inspect_report(case, case['scenario'], {'os': 'macOS'}, revision, release,
                           graphical=case['scenario'] == 'shore-blast')
    return inspect_mac(merged, revision, release, *hashes)


if __name__ == '__main__':
    print(json.dumps({'include': software_plan(sys.argv[1:] or None)}))


def inspect_startup_guard(receipt,revision,archive_sha):
    runs=receipt.get('runs',[])
    if receipt.get('schemaVersion')!=1 or receipt.get('passed')is not True or receipt.get('graphicsQualified')is not False or receipt.get('source')!=revision or receipt.get('archiveSha256')!=archive_sha or receipt.get('errors')!=[] or len(runs)!=3:
        raise RuntimeError('Packaged startup crash/recovery evidence is missing or mismatched')
    if runs[0].get('index')!=0 or not isinstance(runs[0].get('exitCode'),int) or runs[0]['exitCode']==0 or runs[0].get('expectedCrashObserved')is not True or not runs[0].get('pendingMarkers'):
        raise RuntimeError('Actual first-frame crash and pending marker were not demonstrated')
    for index,run in enumerate(runs[1:],1):
        renderer=run.get('renderer',{});shutdown=run.get('shutdown',{})
        if run.get('index')!=index or run.get('exitCode')!=0 or run.get('runtimeErrors')!=[] or not report_matches('windows-x64',renderer,'driver') or renderer.get('driver')!='d3d12' or renderer.get('fallbackReason')!='previous-vulkan-startup-incomplete' or renderer.get('sourceRevision')!=revision or renderer.get('method')!='forward_plus' or shutdown.get('savedStateFlushed')is not True or shutdown.get('drain',{}).get('completed')is not True:
            raise RuntimeError('Actual recovered/remembered DirectX startup is incomplete')
    return receipt
