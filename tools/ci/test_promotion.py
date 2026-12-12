"""Promotion failure fixtures; all GitHub operations are mocked."""
import contextlib
import hashlib
import importlib.util
import io
import json
import os
from pathlib import Path
import plistlib
import tempfile
import unittest
from unittest.mock import patch
import zipfile
import desktop_packages
import desktop_validation
import release_gpu_policy
import crossplay
import download_formats
from test_desktop_packages import write_desktop
from test_crossplay import write_crossplay

SPEC = importlib.util.spec_from_file_location('promotion', Path(__file__).with_name('promote_release.py'))
promotion = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(promotion)
INSPECT_GATES = promotion.inspect_gates  # End-to-end tests below replace it; gate tests use the real check.
SHA = 'a' * 40
FINGERPRINT='f'*64
REPO = 'example/game'
RELEASE = {'version': '0.15.0', 'build': '10', 'protocolRevision': 4, 'admissionToken': '4/0.15.0/10'}
UPDATE_CASES = ['successful-install', 'failed-launch-rollback', 'successful-install-high-fullscreen']


def write_package(directory, version=None, revision=SHA):
    version=version or RELEASE['version']
    archive = directory / promotion.ARCHIVE
    with zipfile.ZipFile(archive, 'w') as output:
        output.writestr('Blast Circuit.app/Contents/Info.plist', plistlib.dumps({
            'CFBundleIdentifier': 'io.github.mcmike0399.blastcircuit', 'CFBundleShortVersionString': version, 'CFBundleVersion': RELEASE['build']}))
        for name in ('libSDL3.dylib', 'libusb-1.0.dylib', 'SDL-LICENSE.txt', 'libusb-LICENSE.txt'):
            output.writestr('Blast Circuit.app/Contents/Frameworks/Controllers/' + name, 'fixture')
    digest = hashlib.sha256(archive.read_bytes()).hexdigest()
    (directory / (promotion.ARCHIVE + '.sha256')).write_text(digest + '  ' + promotion.ARCHIVE + '\n')
    (directory / 'build-metadata.json').write_text(json.dumps({'revision': revision, 'version': version, 'release': RELEASE,
        'renderFingerprint':FINGERPRINT,'features': {'switch2UsbBackend': True}}))
    write_desktop(directory, revision, RELEASE)
    (directory / download_formats.FILES["macos-arm64"]).write_bytes(b"fixture-dmg")
    download_formats.record(directory, "macos-arm64", revision, RELEASE, promotion.ARCHIVE)
    write_crossplay(directory, revision, RELEASE)


def write_gate(directory, name, version='0.15.0', build='10', **changes):
    """Receipts in the shape tools/qa/startup_gate.py and update_from_published.py write."""
    directory.mkdir(parents=True, exist_ok=True)
    if name == promotion.release_gates.STARTUP_ARTIFACT:
        receipt = {'schemaVersion': 1, 'gate': 'saved-settings-startup', 'passed': True, 'legacyReport': False,
                   'app': {'version': version, 'build': build}, 'host': {'model': 'VirtualMac2,1'},
                   'cases': [{'id': f'case-{index}', 'passed': True, 'seconds': 20,
                              'report': {'graphics': 'high', 'adapter': 'Apple Paravirtual device'}} for index in range(9)]}
    else:
        receipt = {'schemaVersion': 1, 'gate': 'update-from-published', 'passed': True,
                   'candidate': {'version': version, 'build': build}, 'previous': {'version': '0.14.0', 'sha256': 'b' * 64},
                   'cases': [{'name': case} for case in UPDATE_CASES]}
    receipt.update(changes)
    (directory / 'summary.json').write_text(json.dumps(receipt))


def write_comparison(evidence, directory):
    import mesh_inputs
    stages = [{'stage': stage, 'passed': True} for stage in mesh_inputs.STAGES]
    bindings = {target: {'revision': SHA,
                         'archiveSha256': desktop_packages.digest(directory / desktop_packages.names(target)['archive']),
                         'downloadSha256': desktop_packages.digest(directory / download_formats.FILES[target])}
                for target in ('macos-arm64', 'windows-x64', 'linux-x64')}
    (evidence / 'cohort.json').write_text(json.dumps(dict(schemaVersion=1, passed=True, replayExitCode=0, stages=stages)))
    (evidence / 'scene-inputs').mkdir(exist_ok=True)
    (evidence / 'scene-inputs/stages.json').write_text(json.dumps(dict(passed=True, stages=stages, bindings=bindings)))


def write_server(directory):
    files = {name: b'fixture' for name in ('Bomber.Server.dll', 'Bomber.Server.deps.json', 'Bomber.Server.runtimeconfig.json')}
    archive = directory / promotion.SERVER_ARCHIVE
    with zipfile.ZipFile(archive, 'w') as output:
        for name, contents in files.items():
            output.writestr('Blast-Circuit-server-dotnet10/' + name, contents)
    digest = hashlib.sha256(archive.read_bytes()).hexdigest()
    (directory / (promotion.SERVER_ARCHIVE + '.sha256')).write_text(digest + '  ' + promotion.SERVER_ARCHIVE + '\n')
    (directory / 'server-build-metadata.json').write_text(json.dumps({'revision': SHA, 'version': RELEASE['version'], 'release': RELEASE,
        'kind': 'framework-dependent-server', 'targetFramework': 'net10.0',
        'files': {name: hashlib.sha256(contents).hexdigest() for name, contents in files.items()}}))
    bind_server_receipts(directory)


def bind_server_receipts(directory):
    server_sha=desktop_packages.digest(directory/promotion.SERVER_ARCHIVE)
    for target in desktop_packages.TARGETS:
        for key in ('smoke','graphical'):
            path=directory/desktop_packages.names(target)[key]
            if path.exists():
                report=json.loads(path.read_text());report['serverSha256']=server_sha
                path.write_text(json.dumps(report))
    path=directory/desktop_validation.MAC_RECEIPT
    if path.exists():
        report=json.loads(path.read_text());report['serverSha256']=server_sha
        path.write_text(json.dumps(report))
    path=directory/crossplay.RECEIPT
    if path.exists():
        report=json.loads(path.read_text())
        for client in report['reports']:client['serverArchiveSha256']=server_sha
        path.write_text(json.dumps(report))


class GitHubOperationBudgetTests(unittest.TestCase):
    def test_large_artifact_transfer_can_complete_after_control_plane_limit(self):
        # The exact Windows CI artifact took 179.557s on the deployment host.
        def transfer(command, **options):
            if options['timeout'] < 180:
                raise promotion.subprocess.TimeoutExpired(command, options['timeout'])
            self.assertLessEqual(options['timeout'], 900)
            return promotion.subprocess.CompletedProcess(command, 0, stdout='downloaded', stderr='')

        for operation in [('run', 'download'), ('release', 'download')]:
            with self.subTest(operation=operation), patch.object(promotion.subprocess, 'run', side_effect=transfer) as run:
                self.assertEqual(promotion.gh(*operation, 'fixture'), 'downloaded')
                self.assertEqual(run.call_count, 1)

    def test_control_plane_operations_keep_the_short_limit(self):
        for operation in [('api', 'repos/example/game'), ('release', 'view'), ('release', 'edit'),
                          ('release', 'upload'), ('release', 'create')]:
            with self.subTest(operation=operation), patch.object(promotion.subprocess, 'run') as run:
                run.return_value = promotion.subprocess.CompletedProcess([], 0, stdout='ok', stderr='')
                self.assertEqual(promotion.gh(*operation), 'ok')
                self.assertEqual(run.call_args.kwargs['timeout'], 120)

    def test_stalled_transfer_is_bounded_and_not_retried(self):
        with patch.object(promotion.subprocess, 'run', side_effect=promotion.subprocess.TimeoutExpired('gh', 900)) as run:
            with self.assertRaises(promotion.subprocess.TimeoutExpired):
                promotion.gh('run', 'download', 'fixture')
            self.assertEqual(run.call_count, 1)
            self.assertLessEqual(run.call_args.kwargs['timeout'], 900)


class PlayerChangelogTests(unittest.TestCase):
    def test_reads_notes_for_the_candidate_version_only(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            directory = root / 'docs' / 'release-notes'
            directory.mkdir(parents=True)
            screenshot = '![Team Battle](https://example.com/team-battle.png)'
            (directory / 'v0.15.0.md').write_text(f'## What’s new\\n\\n{screenshot}\\n', encoding='utf-8')
            (directory / 'v0.15.1.md').write_text('Wrong version', encoding='utf-8')
            notes = promotion.player_changelog(REPO, '0.15.0', '0.14.9', root)
            self.assertIn(screenshot, notes)
            self.assertNotIn('Wrong version', notes)
            self.assertIn(f'https://github.com/{REPO}/compare/v0.14.9...v0.15.0', notes)

    def test_older_source_can_fall_back_to_a_comparison(self):
        with tempfile.TemporaryDirectory() as temporary:
            notes = promotion.player_changelog(REPO, '0.15.0', '0.14.9', Path(temporary))
            self.assertTrue(notes.startswith('[Full change list]('))
            self.assertEqual(promotion.player_changelog(REPO, '0.15.0', None, Path(temporary)), '')


class PromotionTests(unittest.TestCase):
    def setUp(self):
        fixture = patch.object(promotion, 'check_exports', return_value=RELEASE)
        fixture.start()
        self.addCleanup(fixture.stop)
        environment = patch.dict(os.environ, {}, clear=True)
        environment.start()
        self.addCleanup(environment.stop)
        fingerprint=FINGERPRINT
        # These tests cover unrelated publication boundaries using an explicit
        # patch override fixture. Major GPU enforcement has its own integration tests.
        graphics=patch.object(release_gpu_policy,'derive',return_value=release_gpu_policy.decide(
            '0.14.9',RELEASE['version'],fingerprint,fingerprint,{'version':RELEASE['version'],'kind':'patch'}))
        graphics.start();self.addCleanup(graphics.stop)
        main = patch.object(promotion, 'require_current_main')
        main.start()
        self.addCleanup(main.stop)
        upload = patch.object(promotion, 'verify_uploaded')
        upload.start()
        self.addCleanup(upload.stop)
        gates = patch.object(promotion, 'inspect_gates')
        gates.start()
        self.addCleanup(gates.stop)
        probe = patch.object(promotion, 'verify_connections')
        self.connection_probe = probe.start()
        self.addCleanup(probe.stop)

    def fixture_download(self, arguments):
        destination = Path(arguments[arguments.index('--dir') + 1])
        name = arguments[arguments.index('--name') + 1]
        if name == promotion.ARTIFACT:
            self.candidate = destination
            write_package(destination)
        elif name == desktop_packages.NATIVE_COMPARISON:
            write_comparison(destination, self.candidate)
        elif name == promotion.SERVER_ARTIFACT:
            write_server(destination)

    def test_native_comparison_rejects_a_different_revision_archive_or_download(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            write_package(root)
            write_comparison(root, root)
            desktop_packages.inspect_comparison(root, SHA, root)
            path = root / 'scene-inputs/stages.json'
            original = path.read_text()
            for target in ('macos-arm64', 'windows-x64', 'linux-x64'):
                for key in ('revision', 'archiveSha256', 'downloadSha256'):
                    data = json.loads(original)
                    data['bindings'][target][key] = '0' * (40 if key == 'revision' else 64)
                    path.write_text(json.dumps(data))
                    with self.subTest(target=target, key=key), self.assertRaisesRegex(RuntimeError, 'comparison source'):
                        desktop_packages.inspect_comparison(root, SHA, root)

    def test_new_release_upload_failure_never_exposes_incomplete_public_release(self):
        calls = []
        def github(*arguments):
            calls.append(arguments)
            if arguments[0] == 'api': return '[]'
            if arguments[:2] == ('run', 'download'):
                self.fixture_download(arguments)
            if arguments[:2] == ('release', 'create'):
                raise RuntimeError('upload interrupted')
            return ''
        with patch.object(promotion, 'inspect_run', return_value=SHA), patch.object(promotion, 'gh', side_effect=github), patch.object(promotion.subprocess, 'run'), patch.object(promotion, 'verify'), patch.dict(os.environ, {'BLAST_RELEASE_SERVER_URLS': '{"public":"https://game.example"}', 'BLAST_RELEASE_PLACEMENTS': '{"public":{"serverId":"primary","region":"primary"}}'}):
            with self.assertRaisesRegex(RuntimeError, 'upload interrupted'):
                promotion.main(['--run-id', '12', '--version', '0.15.0', '--repository', REPO, '--publish', '--signing-key', '/fixture/private-key'])
        created = next(call for call in calls if call[:2] == ('release', 'create'))
        self.assertIn('--draft', created, 'Interrupted upload must remain invisible to players')
        self.assertFalse(any(call[:2] == ('release', 'edit') for call in calls))

    def test_publication_requires_matching_deployed_servers(self):
        def github(*arguments):
            if arguments[0] == 'api': return '[]'
            if arguments[:2] == ('run', 'download'):
                self.fixture_download(arguments)
            return ''
        with patch.object(promotion, 'inspect_run', return_value=SHA), patch.object(promotion, 'gh', side_effect=github), patch.object(promotion.subprocess, 'run'):
            with self.assertRaisesRegex(RuntimeError, 'deployment'):
                promotion.main(['--run-id', '12', '--version', '0.15.0', '--repository', REPO, '--publish', '--signing-key', '/fixture/key'])

    def test_missing_controller_feature_manifest_prevents_promotion(self):
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            write_package(directory)
            (directory / 'build-metadata.json').write_text(json.dumps({'revision': SHA, 'version': '0.15.0', 'release': RELEASE}))
            with self.assertRaisesRegex(RuntimeError, 'feature manifest'):
                promotion.inspect_package(directory, SHA, '0.15.0')

    def test_launch_gate_receipts_must_pass_for_this_exact_client(self):
        startup, update = promotion.release_gates.STARTUP_ARTIFACT, promotion.release_gates.UPDATE_ARTIFACT
        failures = (
            (startup, {'passed': False}, 'startup gate did not pass'),
            (startup, {'legacyReport': True}, 'startup gate did not pass'),
            (startup, {'app': {'version': '0.15.0', 'build': '9'}}, 'exact client'),
            (startup, {'cases': []}, 'missing passing'),
            (update, {'passed': False, 'skipped': 'candidate version is already the latest published release'}, 'did not pass every'),
            (update, {'cases': [{'name': 'successful-install'}]}, 'did not pass every'),
            (update, {'previous': {'version': '0.15.0'}}, 'older published'),
            (update, {'candidate': {'version': '0.15.0', 'build': '11'}}, 'exact client'),
            (update, {'baseline': 'explicit'}, 'latest published'),
            (update, {'failedAttempts': [{'attempt': 1, 'diagnostics': {'crashReports': {'Blast Circuit.ips': []}}}]}, 'crashed'),
        )
        for broken, changes, message in failures:
            def github(*arguments):
                name = arguments[arguments.index('--name') + 1]
                write_gate(Path(arguments[arguments.index('--dir') + 1]), name, **(changes if name == broken else {}))
                return ''
            with self.subTest(broken=broken, changes=changes), patch.object(promotion, 'gh', side_effect=github):
                with self.assertRaisesRegex(RuntimeError, message):
                    INSPECT_GATES(REPO, '12', '0.15.0')

    def test_passing_gates_return_compact_evidence(self):
        def github(*arguments):
            write_gate(Path(arguments[arguments.index('--dir') + 1]), arguments[arguments.index('--name') + 1])
            return ''
        with patch.object(promotion, 'gh', side_effect=github):
            evidence = INSPECT_GATES(REPO, '12', '0.15.0')
        self.assertEqual('0.14.0', evidence['update']['from'])
        self.assertEqual(9, len(evidence['startup']['cases']))

    def test_run_without_both_gate_jobs_is_not_promotable(self):
        valid = {'head_repository': {'full_name': REPO}, 'head_branch': 'main', 'status': 'completed',
                 'conclusion': 'success', 'event': 'push', 'path': '.github/workflows/ci.yml', 'head_sha': SHA}
        jobs = [{'name': name, 'conclusion': 'success'} for name in ('Public contracts and audio', 'Trusted server package', 'Trusted managed and network',
                'Trusted Godot headless', 'Trusted Apple Silicon package', promotion.release_gates.STARTUP_JOB)]
        jobs.append({'name': promotion.release_gates.UPDATE_JOB, 'conclusion': 'skipped'})
        with patch.object(promotion, 'gh', side_effect=[json.dumps(valid), json.dumps({'jobs': jobs})]):
            with self.assertRaisesRegex(RuntimeError, 'jobs did not all pass'):
                promotion.inspect_run(REPO, '12')

    def test_claimed_controller_feature_requires_real_archived_libraries(self):
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            write_package(directory)
            archive = directory / promotion.ARCHIVE
            with zipfile.ZipFile(archive) as source:
                entries = {name: source.read(name) for name in source.namelist() if not name.endswith('libusb-1.0.dylib')}
            with zipfile.ZipFile(archive, 'w') as output:
                for name, contents in entries.items():
                    output.writestr(name, contents)
            digest = hashlib.sha256(archive.read_bytes()).hexdigest()
            (directory / (promotion.ARCHIVE + '.sha256')).write_text(digest + '  ' + promotion.ARCHIVE + '\n')
            with self.assertRaisesRegex(RuntimeError, 'backend is incomplete'):
                promotion.inspect_package(directory, SHA, '0.15.0')

    def test_rejects_fork_nonmain_failed_and_wrong_workflow_runs(self):
        valid = {'head_repository': {'full_name': REPO}, 'head_branch': 'main', 'status': 'completed',
                 'conclusion': 'success', 'event': 'push', 'path': '.github/workflows/ci.yml', 'head_sha': SHA}
        changes = ({'head_repository': {'full_name': 'fork/game'}}, {'head_branch': 'topic'},
                   {'conclusion': 'failure'}, {'path': '.github/workflows/other.yml'}, {'event': 'pull_request'})
        for change in changes:
            with self.subTest(change=change), patch.object(promotion, 'gh', return_value=json.dumps(dict(valid, **change))):
                with self.assertRaisesRegex(RuntimeError, 'successful completed Verification'):
                    promotion.inspect_run(REPO, '12')

    def test_rejects_successful_run_with_skipped_package(self):
        valid = {'head_repository': {'full_name': REPO}, 'head_branch': 'main', 'status': 'completed',
                 'conclusion': 'success', 'event': 'push', 'path': '.github/workflows/ci.yml', 'head_sha': SHA}
        with patch.object(promotion, 'gh', side_effect=[json.dumps(valid), '{"jobs":[]}']):
            with self.assertRaisesRegex(RuntimeError, 'jobs did not all pass'):
                promotion.inspect_run(REPO, '12')

    def test_rejects_checksum_revision_and_version_mismatches(self):
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            write_package(directory)
            with self.assertRaisesRegex(RuntimeError, 'revision or version'):
                promotion.inspect_package(directory, 'b' * 40, '0.15.0')
            with self.assertRaisesRegex(RuntimeError, 'revision or version'):
                promotion.inspect_package(directory, SHA, '0.14.0')
            (directory / promotion.ARCHIVE).write_bytes(b'tampered')
            with self.assertRaisesRegex(RuntimeError, 'SHA-256 mismatch'):
                promotion.inspect_package(directory, SHA, '0.15.0')

    def test_existing_tag_is_never_moved(self):
        with patch.object(promotion, 'inspect_run', return_value=SHA), patch.object(promotion, 'gh', return_value='[{"ref":"refs/tags/v0.15.0"}]') as github:
            with self.assertRaisesRegex(RuntimeError, 'already exists'):
                promotion.main(['--run-id', '12', '--version', '0.15.0', '--repository', REPO])
            self.assertEqual(1, github.call_count)

    def test_only_named_checked_artifact_becomes_exact_sha_draft(self):
        calls = []
        def github(*arguments):
            calls.append(arguments)
            if arguments[0] == 'api':
                return '[]'
            if arguments[:2] == ('run', 'download'):
                name = arguments[arguments.index('--name') + 1]
                self.assertIn(name, (promotion.ARTIFACT, promotion.SERVER_ARTIFACT, *desktop_packages.artifacts()))
                self.fixture_download(arguments)
            return ''
        with patch.object(promotion, 'inspect_run', return_value=SHA), patch.object(promotion, 'gh', side_effect=github), contextlib.redirect_stdout(io.StringIO()):
            promotion.main(['--run-id', '12', '--version', 'v0.15.0', '--repository', REPO, '--expected-sha', SHA])
        created = calls[-1]
        self.assertEqual(('release', 'create', 'v0.15.0'), created[:3])
        self.assertIn('--draft', created)
        self.assertEqual(SHA, created[created.index('--target') + 1])
        self.assertNotIn('--latest', created)


    def test_publication_requires_a_signing_key(self):
        calls = []
        def github(*arguments):
            calls.append(arguments)
            if arguments[0] == 'api': return '[]'
            if arguments[:2] == ('run', 'download'):
                self.fixture_download(arguments)
            return ''
        with patch.object(promotion, 'inspect_run', return_value=SHA), patch.object(promotion, 'gh', side_effect=github), patch.dict(os.environ, {'BLAST_RELEASE_SERVER_URLS': '{"public":"https://game.example"}', 'BLAST_RELEASE_PLACEMENTS': '{"public":{"serverId":"primary","region":"primary"}}'}):
            with self.assertRaisesRegex(RuntimeError, 'signing-key'):
                promotion.main(['--run-id', '12', '--version', '0.15.0', '--repository', REPO, '--publish'])
        self.assertFalse(any(call[:2] == ('release', 'create') for call in calls))

    def test_explicit_signed_publication_attaches_manifest_and_signature(self):
        calls = []
        def github(*arguments):
            calls.append(arguments)
            if arguments[0] == 'api': return '[]'
            if arguments[:2] == ('run', 'download'):
                self.fixture_download(arguments)
            return ''
        with patch.object(promotion, 'inspect_run', return_value=SHA), patch.object(promotion, 'gh', side_effect=github), patch.object(promotion.subprocess, 'run') as signer, patch.dict(os.environ, {'BLAST_RELEASE_SERVER_URLS': '{"public":"https://game.example"}', 'BLAST_RELEASE_PLACEMENTS': '{"public":{"serverId":"primary","region":"primary"}}'}), patch.object(promotion, 'verify') as deployed, patch.object(promotion, 'require_current_main', side_effect=RuntimeError('main advanced')), contextlib.redirect_stdout(io.StringIO()):
            promotion.main(['--run-id', '12', '--version', '0.15.0', '--repository', REPO, '--publish', '--signing-key', '/fixture/private-key'])
        self.connection_probe.assert_called_once()
        self.assertEqual(2, deployed.call_count)
        deployed.assert_called_with({'public': 'https://game.example'}, RELEASE, SHA)
        signer.assert_called_once()
        self.assertEqual(('release', 'edit', 'v0.15.0'), calls[-1][:3])
        self.assertIn('--latest', calls[-1])
        created = next(call for call in calls if call[:2] == ('release', 'create'))
        self.assertIn('--draft', created)
        self.assertTrue(any(value.endswith('/Blast-Circuit-update.json') for value in created))
        self.assertTrue(any(value.endswith('/Blast-Circuit-update.json.sig') for value in created))


if __name__ == '__main__':
    unittest.main()
