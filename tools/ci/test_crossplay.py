"""Mixed OS receipts must describe one real released cohort, renderer, timer and accepted actions."""
import copy
import json
from pathlib import Path
import tempfile
import subprocess
import unittest
from unittest.mock import patch

import crossplay
import crossplay_runtime
import desktop_packages as desktop
import desktop_validation as validation
import download_formats
from test_desktop_packages import write_desktop, add_display_restart, SHA, RELEASE


def write_crossplay(directory, revision=SHA, release=None, *, sharded_mac=False):
    release = release or RELEASE
    roster = ['actor-a', 'actor-b', 'actor-c']; deadline = 100000
    reports = []
    for target in crossplay.TARGETS:
        reports.append({'schemaVersion': 1, 'passed': True, 'target': target, 'release': release, 'revision': revision,
            'assertions': 20, 'runtimeErrors': [], 'captures': {'countdown.png': 'a' * 64, 'reset.png': 'b' * 64, 'gameplay.png': 'c' * 64},
            'downloadSha256': desktop.digest(directory / download_formats.FILES[target]),
            'serverArchiveSha256': desktop.digest(directory / 'Blast-Circuit-server-dotnet10.zip'),
            'crossplay': {'passed': True, 'role': target, 'match': 1, 'epoch': 11, 'round': 1, 'lobbyId': 'shared-public-lobby', 'deadline': deadline, 'roster': roster,
                'resetObserved': True, 'moved': roster, 'bombOwners': roster, 'bombBlasts': roster, 'hosting': 'cluster', 'snapshots': 80,
                'firstGameplayServerTime': deadline, 'firstServerTime': deadline + 3000, 'lastServerTime': deadline + 23000,
                'lateExcluded': target == 'linux-x64', 'driver': {'windows-x64': 'vulkan', 'linux-x64': 'vulkan', 'macos-arm64': 'metal'}[target],
                'method': 'forward_plus', 'adapter': 'Fixture GPU'}})
    (directory / crossplay.RECEIPT).write_text(json.dumps({'schemaVersion': 1, 'passed': True, 'revision': revision, 'release': release,
        'targets': crossplay.TARGETS, 'lobbyId': 'shared-public-lobby', 'deadline': deadline, 'roster': roster, 'reports': reports}))
    cases = []
    graphical_cases = validation.SHARDED_GRAPHICAL if sharded_mac else validation.GRAPHICAL
    for scenario in (*validation.HEADLESS, *graphical_cases):
        graphical = scenario in graphical_cases
        cases.append(add_display_restart({'passed': True, 'platform': 'macOS', 'release': dict(release, revision=revision), 'scenario': scenario,
            'catalogSha256': validation.catalog_digest(), 'completedScenarios': validation.expanded(scenario, validation.catalog()),
            'assertions': 20, 'checks': [{'passed': True}] * 20, 'runtimeErrors': [],
            'screenshotMode': 'graphical' if graphical else 'disabled-headless', 'renderingDriver': 'metal',
            'renderingMethod': 'forward_plus', 'adapter': 'Fixture GPU', 'screenshots': ['capture.png'] if graphical else []}))
    (directory / validation.MAC_RECEIPT).write_text(json.dumps({'schemaVersion': 1, 'passed': True, 'release': release, 'revision': revision,
        'archiveSha256': desktop.digest(directory / 'Blast-Circuit-macos-arm64.zip'),
        'serverSha256': desktop.digest(directory / 'Blast-Circuit-server-dotnet10.zip'),
        'downloadSha256': desktop.digest(directory / download_formats.FILES['macos-arm64']), 'cases': cases,
        'nativePeerRepeatsRequested': 3, 'nativePeerRepeats': [
            {'index': index, 'revision': revision, 'passed': True,
             'report': copy.deepcopy(next(case for case in cases if case['scenario'] == 'peer-rooms'))}
            for index in range(1, 4)]}))


class CrossplayTests(unittest.TestCase):
    def test_finish_can_parse_client_exit_as_soon_as_it_exists(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            origin = root / 'origin.json'
            metadata = {'revision': SHA, 'release': RELEASE}
            origin.write_text(json.dumps(dict(metadata, origin='https://fixture.trycloudflare.com')))
            (root / 'build-metadata.json').write_text(json.dumps(metadata))
            status = root / 'exit.json'
            original_open = Path.open
            observed = []

            def observe_open(path, mode='r', *args, **kwargs):
                stream = original_open(path, mode, *args, **kwargs)
                # Schedule the finish reader between file creation and the first write.
                if 'w' in mode and status.exists():
                    observed.append(status.read_text())
                return stream

            with patch.object(crossplay_runtime.signal, 'signal'), \
                 patch.object(crossplay_runtime, 'install', return_value=root / 'game'), \
                 patch.object(subprocess, 'Popen') as launch, patch.object(Path, 'open', observe_open):
                launch.return_value.wait.return_value = 0
                crossplay_runtime.serve(root, 'macos-arm64', root, origin)
            observed.append(status.read_text())
            for contents in observed:
                self.assertEqual(json.loads(contents), {'exitCode': 0, 'error': None})

    def test_client_rejects_non_staging_relay_urls_before_install(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            metadata = {'revision': SHA, 'release': RELEASE}
            (root / 'build-metadata.json').write_text(json.dumps(metadata))
            path = root / 'origin.json'
            for url in ('https://admin.localhost.run', 'http://1234567890abcd.app.lhr.life',
                        'https://1234567890abcd.app.lhr.life.example.com', 'https://1234567890abcd.app.lhr.life/path'):
                with self.subTest(url=url), patch.object(crossplay_runtime.signal, 'signal'), \
                     patch.object(crossplay_runtime, 'install') as install:
                    path.write_text(json.dumps(dict(metadata, origin=url)))
                    with self.assertRaisesRegex(RuntimeError, 'disposable staging origin'):
                        crossplay_runtime.serve(root, 'macos-arm64', root, path)
                    install.assert_not_called()

    def test_interrupted_crossplay_write_does_not_signal_readiness(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            origin = root / 'origin.json'
            original_write = Path.write_text

            def interrupted_write(path, text):
                original_write(path, text[:1])
                raise OSError('write interrupted')

            with patch.object(Path, 'write_text', interrupted_write), self.assertRaises(OSError):
                crossplay.publish_json(origin, {'revision': SHA})
            self.assertFalse(origin.exists())
            crossplay.publish_json(origin, {'revision': SHA})
            self.assertEqual(json.loads(origin.read_text()), {'revision': SHA})

    def test_three_separate_os_passes_do_not_replace_a_shared_match_witness(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            write_desktop(root)
            for name in ('Blast-Circuit-macos-arm64.zip', download_formats.FILES['macos-arm64']): (root / name).write_bytes(b'Mac fixture')
            write_crossplay(root)
            original = json.loads((root / crossplay.RECEIPT).read_text())
            crossplay.inspect_summary(original, SHA, RELEASE, root)
            for field, value in [('lobbyId', 'different-lobby'), ('deadline', 123), ('moved', []), ('bombOwners', []), ('bombBlasts', ['actor-a', 'actor-b']),
                                 ('hosting', 'auto'), ('firstGameplayServerTime', 1), ('driver', 'opengl3')]:
                broken = copy.deepcopy(original); broken['reports'][1]['crossplay'][field] = value
                with self.subTest(field=field), self.assertRaises(RuntimeError): crossplay.inspect_summary(broken, SHA, RELEASE, root)
            broken = copy.deepcopy(original); broken['reports'][0]['downloadSha256'] = '0' * 64
            with self.assertRaisesRegex(RuntimeError, 'exact player download'): crossplay.inspect_summary(broken, SHA, RELEASE, root)
            broken = copy.deepcopy(original); broken['reports'][0]['serverArchiveSha256'] = '0' * 64
            with self.assertRaisesRegex(RuntimeError, 'exact staged server'): crossplay.inspect_summary(broken, SHA, RELEASE, root)

    def test_same_lobby_actions_from_different_authority_generations_cannot_qualify(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            write_desktop(root)
            (root / 'Blast-Circuit-macos-arm64.zip').write_bytes(b'Mac archive')
            (root / download_formats.FILES['macos-arm64']).write_bytes(b'Mac download')
            release = dict(RELEASE, version='0.54.0')
            write_crossplay(root, release=release)
            receipt = json.loads((root / crossplay.RECEIPT).read_text())
            crossplay.inspect_summary(receipt, SHA, release)
            for key, value in [('role', 'windows-x64'), ('match', 2), ('round', None), ('epoch', True)]:
                broken = copy.deepcopy(receipt)
                broken['reports'][1]['crossplay'][key] = value
                with self.subTest(key=key), self.assertRaisesRegex(RuntimeError, 'same match'):
                    crossplay.inspect_summary(broken, SHA, release)

    def test_mac_full_regression_is_bound_to_server_bytes(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            write_desktop(root)
            for name in ('Blast-Circuit-macos-arm64.zip', download_formats.FILES['macos-arm64']):
                (root / name).write_bytes(b'Mac fixture')
            write_crossplay(root)
            receipt = json.loads((root / validation.MAC_RECEIPT).read_text())
            receipt['serverSha256'] = '0' * 64
            with self.assertRaisesRegex(RuntimeError, 'server'):
                validation.inspect_mac(receipt, SHA, RELEASE, desktop.digest(root / 'Blast-Circuit-macos-arm64.zip'),
                    desktop.digest(root / download_formats.FILES['macos-arm64']), desktop.digest(root / 'Blast-Circuit-server-dotnet10.zip'))

    def test_mac_functional_pr_receipt_cannot_replace_release_graphics(self):
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);write_desktop(root)
            for name in ('Blast-Circuit-macos-arm64.zip',download_formats.FILES['macos-arm64']):(root/name).write_bytes(b'Mac fixture')
            write_crossplay(root)
            receipt=json.loads((root/validation.MAC_RECEIPT).read_text())
            receipt.update(scope='functional-regression',graphicsQualified=False)
            receipt['cases']=receipt['cases'][:len(validation.HEADLESS)]
            args=(receipt,SHA,RELEASE,desktop.digest(root/'Blast-Circuit-macos-arm64.zip'),
                  desktop.digest(root/download_formats.FILES['macos-arm64']),desktop.digest(root/'Blast-Circuit-server-dotnet10.zip'))
            validation.inspect_mac(*args,require_graphics=False)
            with self.assertRaises(RuntimeError):validation.inspect_mac(*args)

    def test_split_mac_receipts_recreate_the_complete_gate_and_reject_mixed_inputs(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            write_desktop(root)
            for name in ('Blast-Circuit-macos-arm64.zip', download_formats.FILES['macos-arm64']):
                (root / name).write_bytes(b'Mac fixture')
            write_crossplay(root, sharded_mac=True)
            full = json.loads((root / validation.MAC_RECEIPT).read_text())
            parts = {name: {**full, 'scope': name,
                            'cases': [next(case for case in full['cases'] if case['scenario'] == scenario)
                                      for scenario in scenarios]}
                     for name, scenarios in validation.mac_ci_parts(pull_request=False).items()}
            merged = {**full, 'scope': 'sharded-regression'}
            self.assertEqual(merged, validation.merge_mac_main(parts, SHA, RELEASE))
            cases = {case['scenario']: case for case in full['cases']}
            for scenario, template in [('team-battle', 'peer-rooms'), ('shore-blast', 'menu-preview')]:
                cases[scenario] = dict(cases[template], scenario=scenario,
                                       completedScenarios=validation.expanded(scenario, validation.catalog()))
            pr_parts = {name: {**full, 'scope': name, 'cases': [cases[scenario] for scenario in scenarios]}
                        for name, scenarios in validation.mac_ci_parts(pull_request=True).items()}
            expected_pr = dict(merged, prExtraCases=[cases['team-battle'], cases['shore-blast']])
            self.assertEqual(expected_pr, validation.merge_mac_main(pr_parts, SHA, RELEASE, pull_request=True))
            for layout, pr in (('pr', True), ('pr-scenery', True), ('wide', False), ('wide', True), ('hosted', False)):
                plan = validation.mac_ci_parts(pull_request=pr, layout=layout)
                split = {name: {**full, 'scope': name, 'cases': [cases[case] for case in scenarios]}
                         for name, scenarios in plan.items()}
                def join(receipts):
                    return validation.merge_mac_main(receipts, SHA, RELEASE, pull_request=pr, layout=layout)
                result = join(split)
                if layout in ('wide', 'hosted'):
                    self.assertEqual(expected_pr if pr else merged, result)
                else:
                    self.assertEqual('pr-regression', result['scope'])
                    with self.assertRaisesRegex(RuntimeError, 'Complete Mac'):
                        validation.inspect_mac(result, SHA, RELEASE, full['archiveSha256'],
                                               full['downloadSha256'], full['serverSha256'])
                broken = copy.deepcopy(split)
                broken['other-cases']['nativePeerRepeats'].pop()
                with self.assertRaisesRegex(RuntimeError, 'peer repeats'):
                    join(broken)
                broken = copy.deepcopy(split)
                broken['tours-1']['cases'][0]['runtimeErrors'] = ['render failure']
                with self.assertRaisesRegex(RuntimeError, 'gameplay evidence'):
                    join(broken)
                broken = copy.deepcopy(split)
                broken['tours-1']['downloadSha256'] = 'b' * 64
                with self.assertRaisesRegex(RuntimeError, 'mismatched'):
                    join(broken)
                with self.assertRaisesRegex(RuntimeError, 'all Mac'):
                    join({k: v for k, v in split.items() if k != 'tours-1'})
            cases['shore-blast']['screenshots'] = []
            with self.assertRaisesRegex(RuntimeError, 'renderer/adapter/captures'):
                validation.merge_mac_main(pr_parts, SHA, RELEASE, pull_request=True)
            with self.assertRaisesRegex(RuntimeError, 'incomplete or mismatched'):
                validation.merge_mac_main(pr_parts, SHA, RELEASE)
            with self.assertRaisesRegex(RuntimeError, 'incomplete or mismatched'):
                validation.merge_mac_main(parts, SHA, RELEASE, pull_request=True)
            with self.assertRaisesRegex(RuntimeError, 'all Mac'):
                validation.merge_mac_main({'other-cases': parts['other-cases']}, SHA, RELEASE)
            for field, bad in (('archiveSha256', 'a' * 64), ('downloadSha256', 'b' * 64), ('serverSha256', 'c' * 64),
                               ('revision', 'd' * 40), ('scope', 'functional-regression'), ('cases', []), ('passed', False)):
                candidate = {**parts, 'tours-1': {**parts['tours-1'], field: bad}}
                with self.subTest(field=field), self.assertRaisesRegex(RuntimeError, 'incomplete or mismatched'):
                    validation.merge_mac_main(candidate, SHA, RELEASE)
            incomplete = copy.deepcopy(parts)
            incomplete['other-cases']['nativePeerRepeats'].pop()
            with self.assertRaisesRegex(RuntimeError, 'native peer repeats are incomplete'):
                validation.merge_mac_main(incomplete, SHA, RELEASE)
            incomplete = copy.deepcopy(parts)
            incomplete['tours-2']['cases'][0]['completedScenarios'].pop()
            with self.assertRaisesRegex(RuntimeError, 'Incomplete or mismatched exported gameplay evidence'):
                validation.merge_mac_main(incomplete, SHA, RELEASE)
            incomplete = copy.deepcopy(parts)
            incomplete['tours-2']['cases'].reverse()
            with self.assertRaisesRegex(RuntimeError, 'incomplete or mismatched'):
                validation.merge_mac_main(incomplete, SHA, RELEASE)

    def test_game_process_environment_excludes_ci_credentials(self):
        from unittest.mock import patch
        with patch.dict(crossplay.os.environ, {'GH_TOKEN': 'fixture', 'ACTIONS_RUNTIME_TOKEN': 'fixture', 'GITHUB_TOKEN': 'fixture'}):
            for name in ('GH_TOKEN', 'GITHUB_TOKEN', 'ACTIONS_RUNTIME_TOKEN'):
                self.assertNotIn(name, crossplay.clean_environment())

    def test_mac_repeated_native_failure_cannot_hide_behind_first_success(self):
        import copy
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary); write_desktop(root)
            for name in ('Blast-Circuit-macos-arm64.zip', download_formats.FILES['macos-arm64']):
                (root / name).write_bytes(b'Mac fixture')
            write_crossplay(root)
            receipt = json.loads((root / validation.MAC_RECEIPT).read_text())
            receipt.update(scope='functional-regression', graphicsQualified=False, nativePeerRepeatsRequested=3)
            receipt['cases'] = receipt['cases'][:len(validation.HEADLESS)]
            report = next(row for row in receipt['cases'] if row['scenario'] == 'peer-rooms')
            receipt['nativePeerRepeats'] = [{'index': index, 'revision': SHA, 'passed': True, 'report': copy.deepcopy(report)} for index in range(1, 4)]
            def verify(candidate):
                return validation.inspect_mac(candidate, SHA, RELEASE, desktop.digest(root / 'Blast-Circuit-macos-arm64.zip'),
                    desktop.digest(root / download_formats.FILES['macos-arm64']), desktop.digest(root / 'Blast-Circuit-server-dotnet10.zip'), require_graphics=False)
            verify(receipt)
            for mutation in ('absent', 'one', 'two', 'missing', 'missing-report', 'error', 'failed', 'stale'):
                candidate = copy.deepcopy(receipt)
                if mutation == 'absent':
                    candidate.pop('nativePeerRepeatsRequested'); candidate.pop('nativePeerRepeats')
                elif mutation in ('one', 'two'):
                    count = 1 if mutation == 'one' else 2
                    candidate['nativePeerRepeatsRequested'] = count
                    candidate['nativePeerRepeats'] = candidate['nativePeerRepeats'][:count]
                elif mutation == 'missing': candidate['nativePeerRepeats'].pop()
                elif mutation == 'missing-report': candidate['nativePeerRepeats'][2].pop('report')
                elif mutation == 'error': candidate['nativePeerRepeats'][2]['report']['runtimeErrors'] = ['ERROR: native ICE failed']
                elif mutation == 'failed': candidate['nativePeerRepeats'][2]['passed'] = False
                else: candidate['nativePeerRepeats'][2]['revision'] = '0' * 40
                with self.subTest(mutation=mutation), self.assertRaises(RuntimeError): verify(candidate)


if __name__ == '__main__': unittest.main()


class CrossplayRendezvousTests(unittest.TestCase):
    def test_transient_api_failures_are_retried_but_persistent_failures_still_fail(self):
        calls = []
        def flaky(args, **kwargs):
            calls.append(args)
            if len(calls) == 1: return subprocess.CompletedProcess(args, 1, '', 'net/http: TLS handshake timeout')
            return subprocess.CompletedProcess(args, 0, '{"ok": true}', '')
        self.assertEqual('{"ok": true}', crossplay.github('api', 'x', pause=lambda _: None, run=flaky))
        self.assertEqual(2, len(calls))
        def hung(args, **kwargs): raise subprocess.TimeoutExpired('gh', 60)
        with self.assertRaises(subprocess.TimeoutExpired):
            crossplay.github('api', 'x', pause=lambda _: None, run=hung)

    def test_each_client_publishes_setup_evidence_before_waiting_and_warming(self):
        text = (crossplay.ROOT / '.github/workflows/crossplay.yml').read_text()
        clients = text.split('  clients:', 1)[1].split('  parity:', 1)[0]
        marker = 'name: crossplay-setup-${{ matrix.target }}-a${{ github.run_attempt }}'
        gate = '--names ' + ' '.join(f'crossplay-setup-{target}-a${{{{ github.run_attempt }}}}' for target in crossplay.TARGETS)
        self.assertLess(clients.index('Wait for the isolated public test origin'), clients.index(marker))
        self.assertLess(clients.index(marker), clients.index(gate))
        self.assertLess(clients.index(gate), clients.index('Install the real download and warm its actual renderer'))
        self.assertNotIn('wait-jobs', clients)

    def test_setup_wait_survives_missing_job_telemetry_and_reports_cancelled_peer(self):
        names = [f'crossplay-setup-{target}-a2' for target in crossplay.TARGETS]
        jobs = [f'Client {target}' for target in crossplay.TARGETS]
        receipts = [{'id': index, 'name': name, 'created_at': '2026-12-02T20:09:40Z'}
                    for index, name in enumerate(names, start=1)]
        partial = json.dumps({'artifacts': receipts[:2]})
        complete = json.dumps({'artifacts': receipts})
        with patch.dict(crossplay.os.environ, {'GITHUB_REPOSITORY': 'o/r', 'GITHUB_RUN_ID': '1'}):
            with patch.object(crossplay, 'github', side_effect=[partial, complete]):
                polls = []
                crossplay.wait_artifacts(names, 1800, jobs, now=lambda: 0, pause=polls.append, jobs=lambda: [])
                self.assertEqual(polls, [5])

            with patch.object(crossplay, 'github', return_value=partial):
                cancelled = [{'name': 'Cross-platform Quick Play / Client macos-arm64',
                              'status': 'completed', 'conclusion': 'cancelled'}]
                with self.assertRaisesRegex(RuntimeError, r'Client macos-arm64 \(cancelled\)'):
                    crossplay.wait_artifacts(names, 1800, jobs, now=lambda: 0, jobs=lambda: cancelled)

    def test_only_current_attempt_job_rows_can_report_a_producer_as_ended(self):
        env = {'GITHUB_REPOSITORY': 'o/r', 'GITHUB_RUN_ID': '1', 'GITHUB_RUN_ATTEMPT': '2'}
        with patch.dict(crossplay.os.environ, env), patch.object(crossplay, 'github', return_value='{"jobs": []}') as api:
            self.assertEqual(crossplay.run_jobs(), [])
        self.assertEqual(api.call_args.args, ('api', 'repos/o/r/actions/runs/1/attempts/2/jobs?per_page=100'))

    def test_staging_tunnel_is_replaced_until_one_serves_the_exact_candidate(self):
        import tempfile
        expected = {'version': '0.46.0', 'build': '58', 'protocolRevision': 7, 'revision': 'a' * 40}
        class Process:
            def __init__(self, exits=False): self.exits = exits; self.stopped = False
            def poll(self): return 1 if self.exits or self.stopped else None
        server = Process()
        def run(behaviours, read):
            started, stopped = [], []
            clock = iter(range(0, 100000, 5))
            with tempfile.TemporaryDirectory() as directory:
                output = Path(directory)
                def popen(command, **kwargs):
                    kind = behaviours[len(started)]
                    if kind == 'limited':
                        kwargs['stdout'].write('quick tunnel provisioning failed with status 429\n')
                    elif kind != 'silent':
                        kwargs['stdout'].write(f'INF https://try-{len(started)}.trycloudflare.com\n')
                        if kind != 'registering':
                            kwargs['stdout'].write('INF Registered tunnel connection\n')
                    kwargs['stdout'].flush()
                    process = Process(exits=kind in ('exits', 'limited')); started.append(process); return process
                def stop(process): process.stopped = True; stopped.append(process)
                try:
                    result = crossplay.open_tunnel('cloudflared', 'http://127.0.0.1:1', output, expected, server, popen=popen,
                                                   read=read, now=lambda: next(clock), pause=lambda _: None, stop=stop)
                except RuntimeError as error: result = error
                logs = sorted(path.name for path in output.glob('tunnel-*.log'))
            return result, started, stopped, logs
        good = lambda url: {'release': expected}
        # An exiting tunnel and a silent one are each replaced; the third serves the candidate.
        (origin, tunnel), started, stopped, logs = run(['exits', 'silent', 'serves'], good)
        self.assertEqual(origin, 'https://try-2.trycloudflare.com'); self.assertIs(tunnel, started[2])
        self.assertEqual(stopped, started[:2]); self.assertEqual(logs, ['tunnel-1.log', 'tunnel-2.log', 'tunnel-3.log'])
        # An origin answering with another build fails at once, without trying more tunnels.
        error, started, stopped, _ = run(['serves', 'serves', 'serves'], lambda url: {'release': dict(expected, build='57')})
        self.assertIn('identity differs', str(error)); self.assertEqual(len(started), 1); self.assertEqual(stopped, started)
        # Every attempt exhausted is an explicit failure with all tunnels stopped.
        error, started, stopped, _ = run(['silent'] * crossplay.TUNNEL_ATTEMPTS, good)
        self.assertIn(f'after {crossplay.TUNNEL_ATTEMPTS} tunnels', str(error)); self.assertEqual(stopped, started)
        def unavailable(url):
            if 'try-1.' in url:
                raise OSError('edge unreachable')
            return {'error': 'edge warming up'}
        error, started, stopped, _ = run(['limited', 'serves', 'serves'], unavailable)
        self.assertIn('1:provider-rate-limited, 2:public-url-unreachable, 3:public-url-returned-no-game-identity', str(error))
        self.assertEqual(stopped, started)
        probes = []
        (origin, _), _, _, _ = run(['registering', 'silent', 'serves'], lambda url: probes.append(url) or good(url))
        self.assertEqual(probes, [origin + '/game'])
        # The coordinator, clients' origin wait and retained logs cover every attempt.
        self.assertGreaterEqual(crossplay.SERVER_START_SECONDS, crossplay.TUNNEL_ATTEMPTS * crossplay.TUNNEL_ATTEMPT_SECONDS + 30)
        text = (crossplay.ROOT / '.github/workflows/crossplay.yml').read_text()
        self.assertIn('wait --names crossplay-origin-a${{ github.run_attempt }} --timeout 600 --jobs "Staged crossplay server"', text)
        self.assertGreater(600, crossplay.SERVER_START_SECONDS)
        self.assertIn('artifacts/crossplay-server/tunnel-*.log', text)

    def test_repeated_dns_failure_restages_the_same_candidate_over_pinned_ssh(self):
        import socket
        import urllib.error
        expected = {'revision': SHA}
        class Process:
            def poll(self): return None
        attempts, stopped = [], []
        def launch(command, **kwargs):
            process = Process()
            attempts.append(process)
            if command[0] == 'ssh':
                self.assertIn('StrictHostKeyChecking=yes', command)
                self.assertIn('PreferredAuthentications=none', command)
                self.assertIn('80:127.0.0.1:5123', command)
                kwargs['stdout'].write('See https://admin.localhost.run/\n' + json.dumps({
                    'type': 'run.localhost.tunnel.registered', 'data': {'address': '1234567890abcd.app.lhr.life'}}) + '\n')
            else:
                kwargs['stdout'].write('https://test.trycloudflare.com\nRegistered tunnel connection\n')
            kwargs['stdout'].flush()
            return process

        def read(url):
            if url == 'https://test.trycloudflare.com/game':
                raise urllib.error.URLError(socket.gaierror('DNS unavailable'))
            self.assertEqual(url, 'https://1234567890abcd.app.lhr.life/game')
            return {'release': expected}

        clock = iter(range(0, 2000, 15))
        with tempfile.TemporaryDirectory() as folder:
            origin, tunnel = crossplay.open_tunnel('cloudflared', 'http://127.0.0.1:5123', Path(folder),
                expected, Process(), popen=launch, read=read, now=lambda: next(clock), pause=lambda _: None,
                stop=stopped.append)
        self.assertEqual(origin, 'https://1234567890abcd.app.lhr.life')
        self.assertIs(tunnel, attempts[2])
        self.assertEqual(stopped, attempts[:2])

    def test_artifact_wait_tracks_only_missing_artifacts_producers(self):
        environment = {'GITHUB_REPOSITORY': 'o/r', 'GITHUB_RUN_ID': '1'}
        names = ['crossplay-windows-x64', 'crossplay-linux-x64', 'crossplay-macos-arm64']
        producers = ['Client windows-x64', 'Client linux-x64', 'Client macos-arm64']
        def artifacts(*present): return json.dumps({'artifacts': [{'name': n, 'expired': False} for n in present]})
        def jobs(**status): return [{'name': 'X / Client ' + t, 'status': s, 'conclusion': 'success' if s == 'completed' else None} for t, s in status.items()]
        finished_ok = jobs(**{'windows-x64': 'completed', 'linux-x64': 'in_progress', 'macos-arm64': 'in_progress'})
        with patch.dict(crossplay.os.environ, environment):
            # A finished producer whose artifact exists never blocks the others.
            replies = iter([artifacts(names[0]), artifacts(*names)])
            with patch.object(crossplay, 'github', side_effect=lambda *a, **k: next(replies)):
                crossplay.wait_artifacts(names, 10, producers, 3900, now=lambda: 0, pause=lambda _: None, jobs=lambda: finished_ok)
            # Status and artifact listings can be served by different replicas.
            with patch.object(crossplay, 'github', side_effect=[artifacts(), artifacts(*names)]):
                polls = []
                crossplay.wait_artifacts(names, 10, producers, now=lambda: 0, pause=polls.append, jobs=lambda: finished_ok)
                self.assertEqual(polls, [5])
            # A completed producer whose result never becomes visible must still fail.
            dead = jobs(**{'windows-x64': 'completed', 'linux-x64': 'completed', 'macos-arm64': 'in_progress'})
            with patch.object(crossplay, 'github', return_value=artifacts(names[0])) as listing:
                with self.assertRaisesRegex(RuntimeError, 'ended without its artifact: Client linux-x64'):
                    crossplay.wait_artifacts(names, 10, producers, 3900, now=lambda: 0, pause=lambda _: None, jobs=lambda: dead)
                self.assertEqual(listing.call_count, crossplay.LISTING_ATTEMPTS)
            # Live producers extend past the base timeout only up to the cap.
            times = iter([0, 500, 500, 4000, 4000])
            with patch.object(crossplay, 'github', return_value=artifacts(names[0])):
                with self.assertRaisesRegex(RuntimeError, 'Timed out'):
                    crossplay.wait_artifacts(names, 10, producers, 3900, now=lambda: next(times), pause=lambda _: None, jobs=lambda: finished_ok)

    def test_permanent_github_errors_are_not_retried_and_retries_respect_the_deadline(self):
        calls = []
        def failing(args, **kwargs):
            calls.append(args); return subprocess.CompletedProcess(args, 1, '', 'HTTP 401: Bad credentials')
        with self.assertRaises(subprocess.CalledProcessError):
            crossplay.github('api', 'x', pause=lambda _: None, run=failing)
        self.assertEqual(1, len(calls))
        with self.assertRaises(TimeoutError):
            crossplay.github('api', 'x', deadline=5, now=lambda: 10, run=failing)
        clock = [0]; delays = []
        def timeout(args, **kwargs):
            clock[0] += kwargs['timeout']
            raise subprocess.TimeoutExpired(args, kwargs['timeout'])
        def pause(seconds):
            delays.append(seconds); clock[0] += seconds
        with self.assertRaises(TimeoutError):
            crossplay.github('api', 'x', deadline=1, now=lambda: clock[0], pause=pause, run=timeout)
        self.assertEqual(1, clock[0])
        self.assertEqual([0], delays)

    def test_server_errors_back_off_for_a_bounded_outage_and_log_stderr(self):
        import io
        calls = []; delays = []; log = io.StringIO()
        def outage(args, **kwargs):
            calls.append(args); return subprocess.CompletedProcess(args, 1, '', 'HTTP 502: Server Error (https://api.github.com/x)')
        with self.assertRaises(subprocess.CalledProcessError) as raised:
            crossplay.github('api', 'x', pause=delays.append, run=outage, log=log)
        # Outlasts the five quick attempts but stops at the outage budget.
        self.assertEqual(crossplay.SERVER_ERROR_RETRY_SECONDS, sum(delays))
        self.assertGreater(len(calls), 5)
        self.assertIn('HTTP 502', raised.exception.stderr)
        self.assertIn('gh api x failed (exit 1): HTTP 502: Server Error', log.getvalue())
        # Recovery within the outage returns the result.
        replies = iter(['HTTP 503: Service Unavailable'] * 7 + [None])
        def recovers(args, **kwargs):
            error = next(replies)
            return subprocess.CompletedProcess(args, 1, '', error) if error else subprocess.CompletedProcess(args, 0, '{"ok": true}', '')
        self.assertEqual('{"ok": true}', crossplay.github('api', 'x', pause=lambda _: None, run=recovers, log=io.StringIO()))
        # The enclosing deadline still bounds an outage.
        clock = [0]; waits = []
        def pause(seconds): waits.append(seconds); clock[0] += seconds
        with self.assertRaises(TimeoutError):
            crossplay.github('api', 'x', deadline=20, now=lambda: clock[0], pause=pause, run=outage, log=io.StringIO())
        self.assertEqual(20, clock[0])

    def test_client_errors_stay_fatal_and_unknown_errors_keep_five_attempts(self):
        import io
        for error in ('HTTP 403: Forbidden', 'HTTP 422: Unprocessable Entity'):
            calls = []
            def failing(args, **kwargs):
                calls.append(args); return subprocess.CompletedProcess(args, 1, '', error)
            with self.assertRaises(subprocess.CalledProcessError):
                crossplay.github('api', 'x', pause=lambda _: None, run=failing, log=io.StringIO())
            self.assertEqual(1, len(calls), error)
        calls = []; delays = []
        def limited(args, **kwargs):
            calls.append(args); return subprocess.CompletedProcess(args, 1, '', 'HTTP 403: API rate limit exceeded')
        with self.assertRaises(subprocess.CalledProcessError):
            crossplay.github('api', 'x', pause=delays.append, run=limited, log=io.StringIO())
        self.assertEqual((5, [60] * 4), (len(calls), delays))
        calls = []
        def unknown(args, **kwargs):
            calls.append(args); return subprocess.CompletedProcess(args, 1, '', 'something odd')
        with self.assertRaises(subprocess.CalledProcessError):
            crossplay.github('api', 'x', pause=lambda _: None, run=unknown, log=io.StringIO())
        self.assertEqual(5, len(calls))


class CrossplayRerunIsolationTests(unittest.TestCase):
    """Run 41095133025 attempt 2: artifacts are run-scoped, so a rerun saw attempt 1's
    client/origin/ready artifacts, stopped its server at once and used a dead tunnel."""
    ENV = {'GITHUB_REPOSITORY': 'o/r', 'GITHUB_RUN_ID': '1', 'GITHUB_RUN_ATTEMPT': '2'}
    SINCE = '2026-10-30T18:32:00Z'

    @staticmethod
    def artifact(identity, name, created): return {'id': identity, 'name': name, 'created_at': created, 'expired': False}

    def test_stale_prior_attempt_artifacts_never_satisfy_a_barrier(self):
        names = ['crossplay-windows-x64', 'crossplay-linux-x64', 'crossplay-macos-arm64']
        stale = [self.artifact(10 + i, name, '2026-10-30T18:02:00Z') for i, name in enumerate(names)]
        replies = iter([stale, stale + [self.artifact(30, names[0], '2026-10-30T18:35:00Z')]])
        times = iter([0, 0, 2000])
        with patch.dict(crossplay.os.environ, self.ENV):
            with patch.object(crossplay, 'github', side_effect=lambda *a, **k: json.dumps({'artifacts': next(replies)})):
                with self.assertRaisesRegex(RuntimeError, 'Timed out waiting.*crossplay-linux-x64'):
                    crossplay.wait_artifacts(names, 10, now=lambda: next(times), pause=lambda _: None, since=self.SINCE)
            fresh = [self.artifact(40 + i, name, '2026-10-30T18:40:00Z') for i, name in enumerate(names)]
            with patch.object(crossplay, 'github', return_value=json.dumps({'artifacts': stale + fresh})):
                crossplay.wait_artifacts(names, 10, now=lambda: 0, pause=lambda _: None, since=self.SINCE)

    def test_download_selects_this_attempts_artifact_by_id_never_a_stale_name(self):
        import io, tempfile, zipfile
        stale = self.artifact(99999, 'crossplay-origin', '2026-10-30T17:50:32Z')
        current = self.artifact(12345, 'crossplay-origin', '2026-10-30T18:33:28Z')
        older_same_attempt = self.artifact(12000, 'crossplay-origin', '2026-10-30T18:33:00Z')
        self.assertEqual(crossplay.fresh_artifacts([stale, current, older_same_attempt], self.SINCE)['crossplay-origin']['id'], 12345)
        self.assertEqual(crossplay.fresh_artifacts([stale], self.SINCE), {})
        payload = io.BytesIO()
        with zipfile.ZipFile(payload, 'w') as bundle: bundle.writestr('origin.json', '{"origin": "https://fresh"}')
        requested = []
        def run(command, **kwargs):
            requested.append(command[-1]); return subprocess.CompletedProcess(command, 0, payload.getvalue(), b'')
        with tempfile.TemporaryDirectory() as directory, patch.dict(crossplay.os.environ, self.ENV):
            with patch.object(crossplay, 'github', return_value=json.dumps({'artifacts': [stale, current]})):
                crossplay.download_artifact('crossplay-origin', Path(directory), self.SINCE, run=run)
                self.assertEqual(json.loads((Path(directory) / 'origin.json').read_text()), {'origin': 'https://fresh'})
            self.assertEqual(requested, ['repos/o/r/actions/artifacts/12345/zip'])
            pauses = []
            with patch.object(crossplay, 'github', return_value=json.dumps({'artifacts': [stale]})) as listed:
                with self.assertRaisesRegex(RuntimeError, 'No crossplay-origin artifact from this run attempt'):
                    crossplay.download_artifact('crossplay-origin', Path(directory), self.SINCE, run=run, pause=pauses.append)
            self.assertEqual((crossplay.LISTING_ATTEMPTS, [5] * (crossplay.LISTING_ATTEMPTS - 1)), (listed.call_count, pauses))
            # A listing that omits the artifact its wait just saw is asked again, not trusted.
            requested.clear(); pauses.clear()
            lagging = [json.dumps({'artifacts': [stale]}), json.dumps({'artifacts': [stale, current]})]
            with patch.object(crossplay, 'github', side_effect=lagging):
                crossplay.download_artifact('crossplay-origin', Path(directory), self.SINCE, run=run, pause=pauses.append)
            self.assertEqual((['repos/o/r/actions/artifacts/12345/zip'], [5]), (requested, pauses))

    def test_attempt_start_comes_from_this_attempt(self):
        with patch.dict(crossplay.os.environ, self.ENV), patch.object(crossplay, 'github', return_value=json.dumps({'run_started_at': self.SINCE})) as api:
            self.assertEqual(crossplay.attempt_started(), self.SINCE)
        self.assertEqual(api.call_args.args, ('api', 'repos/o/r/actions/runs/1/attempts/2'))

    def test_every_crossplay_barrier_artifact_is_attempt_scoped_and_downloaded_by_id(self):
        import re
        text = (crossplay.ROOT / '.github/workflows/crossplay.yml').read_text()
        names = re.findall(r'^\s+name: (crossplay-.+)$', text, re.MULTILINE)
        self.assertGreaterEqual(len(names), 9)
        self.assertEqual([], [name for name in names if not name.endswith('-a${{ github.run_attempt }}')])
        for listed in re.findall(r'--names ([^\n]+?) --(?:timeout|directory)', text):
            parts = [part.strip() for part in listed.split('-a${{ github.run_attempt }}')]
            self.assertEqual('', parts[-1], listed)
            self.assertTrue(all(part.startswith('crossplay-') and ' ' not in part for part in parts[:-1]), listed)
        self.assertNotIn('gh run download', text)
        self.assertIn('crossplay.py download --names crossplay-origin-a${{ github.run_attempt }}', text)


class TunnelBackoffTests(unittest.TestCase):
    def test_replacement_tunnels_wait_out_quick_tunnel_rate_limits(self):
        # Run 46358953103: three immediate attempts were all rejected with HTTP 429 within one second.
        import tempfile
        class Exited:
            def poll(self): return 1
        pauses = []
        class Alive:
            def poll(self): return None
        with tempfile.TemporaryDirectory() as folder:
            def rate_limited(*args, **kwargs):
                kwargs['stdout'].write('quick tunnel provisioning failed with status 429\n')
                return Exited()
            with self.assertRaisesRegex(RuntimeError, 'did not become ready'):
                crossplay.open_tunnel(Path('cloudflared'), 'http://127.0.0.1:1', Path(folder), {}, Alive(),
                                      popen=rate_limited, pause=pauses.append, stop=lambda child: None)
        self.assertEqual(pauses, list(crossplay.TUNNEL_RATE_LIMIT_BACKOFF_SECONDS))


class CrossplayServerRerunTests(unittest.TestCase):
    def test_server_job_fails_with_any_failed_client_so_failed_job_reruns_restage_it(self):
        # v0.48.0 run 46331968950 attempt 2: only the clients re-ran, waited for crossplay-origin-a2 that
        # no re-run server produced, and timed out. The server must fail whenever a client fails.
        text = (crossplay.ROOT / '.github/workflows/crossplay.yml').read_text()
        server = text[text.index('\n  server:'):text.index('\n  clients:')]
        for target in crossplay.TARGETS:
            self.assertIn(f'crossplay.py download --names crossplay-{target}-a${{{{ github.run_attempt }}}}', server)
        self.assertIn('-name crossplay-failure.json', server)
        self.assertIn('exit 1', server.split('-name crossplay-failure.json', 1)[1])


class CrossplayLifetimeContractTests(unittest.TestCase):
    def test_every_nested_crossplay_wait_fits_inside_its_enclosing_lifetime(self):
        import re
        text = (crossplay.ROOT / '.github/workflows/crossplay.yml').read_text()
        def minutes(job):
            section = text[text.index('\n  ' + job + ':'):]
            return int(re.search(r'timeout-minutes: (\d+)', section).group(1)) * 60
        self.assertGreaterEqual(minutes('clients'), crossplay.CLIENT_SETUP_SECONDS + crossplay.PEER_START_SECONDS + crossplay.CLIENT_PROCESS_SECONDS)
        self.assertGreaterEqual(minutes('server'), crossplay.SERVER_LIFETIME_SECONDS + 300)
        self.assertGreaterEqual(crossplay.SERVER_LIFETIME_SECONDS, crossplay.PEER_START_SECONDS + crossplay.CLIENT_MATCH_SECONDS + 300)
        cap = int(re.search(r'--cap (\d+)', text).group(1))
        self.assertLessEqual(cap, crossplay.ARTIFACT_CAP_SECONDS)
        self.assertGreaterEqual(cap, crossplay.CLIENT_SETUP_SECONDS + crossplay.PEER_START_SECONDS + crossplay.CLIENT_PROCESS_SECONDS)
        runtime = (crossplay.ROOT / 'tools/ci/crossplay_runtime.py').read_text()
        self.assertIn('process.wait(timeout=crossplay.CLIENT_PROCESS_SECONDS)', runtime)
        self.assertGreater(crossplay.CLIENT_PROCESS_SECONDS, crossplay.CLIENT_MATCH_SECONDS)
        self.assertIn('--names crossplay-ready-windows-x64-a${{ github.run_attempt }} crossplay-ready-linux-x64-a${{ github.run_attempt }} crossplay-ready-macos-arm64-a${{ github.run_attempt }} --timeout ' + str(crossplay.CLIENT_READY_BARRIER_SECONDS), text)
        self.assertIn('--names crossplay-actions-windows-x64-a${{ github.run_attempt }} crossplay-actions-linux-x64-a${{ github.run_attempt }} crossplay-actions-macos-arm64-a${{ github.run_attempt }} --timeout ' + str(crossplay.CLIENT_FINAL_BARRIER_SECONDS), text)
        self.assertLess(crossplay.ARTIFACT_CAP_SECONDS, crossplay.SERVER_LIFETIME_SECONDS)
        setup = re.search(r'--names crossplay-setup-windows-x64-.+? --timeout (\d+) --jobs ', text)
        self.assertEqual(int(setup.group(1)), crossplay.PEER_START_SECONDS)
