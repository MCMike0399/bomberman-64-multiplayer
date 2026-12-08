"""Published-release verification and the update gate's decisions, with real fixture signatures."""
import base64
import contextlib
import io
import json
import os
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch

import update_from_published
import verify_published
import desktop_packages
import crossplay
import desktop_validation
import release_gpu_policy as graphics_policy
import gpu_release_gates
from test_promotion import RELEASE, SHA, FINGERPRINT, write_package, write_server
from test_promotion_gpu import write_gpu_files
from test_release_signing import signer


class PublishedReleaseTests(unittest.TestCase):
    def test_signed_new_release_cannot_select_historical_repeat_exception(self):
        with patch.dict(RELEASE, version='0.45.1', admissionToken='4/0.45.1/10'), tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary); assets, trusted = self.signed_release(root)
            with patch.object(verify_published, 'PUBLIC_KEY', trusted):
                verify_published.verify_assets(assets, RELEASE['version'])
            path = assets / desktop_validation.MAC_RECEIPT
            receipt = json.loads(path.read_text())
            receipt.pop('nativePeerRepeatsRequested'); receipt.pop('nativePeerRepeats')
            path.write_text(json.dumps(receipt))
            with patch.object(signer, 'ROOT', root), contextlib.redirect_stdout(io.StringIO()):
                signer.sign(assets / verify_published.ARCHIVE, root / 'fixture.pem', assets, assets / verify_published.SERVER_ARCHIVE)
            with patch.object(verify_published, 'PUBLIC_KEY', trusted), self.assertRaisesRegex(RuntimeError, 'three native'):
                verify_published.verify_assets(assets, RELEASE['version'])

    def test_authenticated_historical_release_can_precede_native_repeat_requirement(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary); assets, trusted = self.signed_release(root)
            path = assets / desktop_validation.MAC_RECEIPT
            receipt = json.loads(path.read_text())
            receipt.pop('nativePeerRepeatsRequested'); receipt.pop('nativePeerRepeats')
            path.write_text(json.dumps(receipt))
            with patch.object(signer, 'ROOT', root), contextlib.redirect_stdout(io.StringIO()):
                signer.sign(assets / verify_published.ARCHIVE, root / 'fixture.pem', assets, assets / verify_published.SERVER_ARCHIVE)
            with patch.object(verify_published, 'PUBLIC_KEY', trusted):
                verify_published.verify_assets(assets, RELEASE['version'])
            with self.assertRaisesRegex(RuntimeError, 'three native'):
                desktop_validation.inspect_mac(receipt, SHA, RELEASE,
                    desktop_packages.digest(assets / verify_published.ARCHIVE),
                    desktop_packages.digest(assets / 'Blast-Circuit-macos-arm64.dmg'),
                    desktop_packages.digest(assets / verify_published.SERVER_ARCHIVE))

    def major_policy(self,assets):
        decision=graphics_policy.decide('0.14.9',RELEASE['version'],FINGERPRINT,FINGERPRINT)
        decision.update(schemaVersion=1,source=SHA,verificationRunId='12',gpuRunId='22')
        (assets/graphics_policy.RECEIPT).write_text(json.dumps(decision))

    def resign(self,root,assets,historical=False):
        # Historical v0.45-v0.46 assets were signed by the release tooling of their time; current
        # signing refuses them, so the fixture signs them through the verify-only legacy acceptance.
        import functools
        with contextlib.ExitStack() as stack:
            if historical:
                for name in ('inspect_all','bound_receipts'):
                    stack.enter_context(patch.object(gpu_release_gates,name,functools.partial(getattr(gpu_release_gates,name),legacy=True)))
            stack.enter_context(patch.object(signer,'ROOT',root));stack.enter_context(contextlib.redirect_stdout(io.StringIO()))
            signer.sign(assets/verify_published.ARCHIVE,root/'fixture.pem',assets,assets/verify_published.SERVER_ARCHIVE)

    def test_new_major_policy_and_workstation_gpu_files_are_bound_by_real_signature(self):
        with patch.dict(RELEASE,version='0.47.0',admissionToken='4/0.47.0/10'),tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);assets,trusted=self.signed_release(root)
            self.major_policy(assets);write_gpu_files(assets);self.resign(root,assets)
            with patch.object(verify_published,'PUBLIC_KEY',trusted):
                delivery=verify_published.verify_assets(assets,RELEASE['version'])
                self.assertIn(graphics_policy.RECEIPT,delivery['assets'])
                self.assertIn(gpu_release_gates.HOST_RECEIPT,delivery['assets'])
                self.assertNotIn(gpu_release_gates.LEGACY_CLEANUP_RECEIPT,delivery['assets'])
                for target in desktop_packages.TARGETS:self.assertIn(gpu_release_gates.receipt_name(target),delivery['assets'])
                path=assets/gpu_release_gates.receipt_name('windows-x64')
                path.write_text(path.read_text().replace('NVIDIA GeForce RTX 2080 SUPER','Microsoft WARP'))
                with self.assertRaisesRegex(RuntimeError,'signed hash/size'):
                    verify_published.verify_assets(assets,RELEASE['version'])
                path=assets/gpu_release_gates.HOST_RECEIPT
                path.write_text(path.read_text().replace('"passed": true','"passed": false'))
                with self.assertRaisesRegex(RuntimeError,'signed hash/size'):
                    verify_published.verify_assets(assets,RELEASE['version'])

    def write_historical_gpu_files(self,assets):
        """The published v0.46.0 shape: Windows bound to the retired AWS cleanup audit, Linux-only host receipt."""
        write_gpu_files(assets,jobs=('linux-x64',))
        cleanup=assets/gpu_release_gates.LEGACY_CLEANUP_RECEIPT
        cleanup.write_text(json.dumps({'schemaVersion':1,'source':SHA,'runId':'historical-1','passed':True,'leftovers':[],'errors':[]}))
        path=assets/gpu_release_gates.receipt_name('windows-x64');data=json.loads(path.read_text())
        for key in ('qualificationHost','hostVerified','hostReceiptSha256','qualificationRunId'):data.pop(key)
        data.update(cleanupAudited=True,cleanupSha256=desktop_packages.digest(cleanup),campaignRunId='historical-1')
        path.write_text(json.dumps(data))

    def test_historical_hybrid_release_still_verifies_but_never_for_a_new_version(self):
        for version,accepted in (('0.46.0',True),('0.47.0',False)):
            with self.subTest(version=version),patch.dict(RELEASE,version=version,admissionToken='4/'+version+'/10'),\
                    tempfile.TemporaryDirectory()as temporary:
                root=Path(temporary);assets,trusted=self.signed_release(root)
                self.major_policy(assets);self.write_historical_gpu_files(assets);self.resign(root,assets,historical=True)
                with patch.object(verify_published,'PUBLIC_KEY',trusted):
                    if not accepted:
                        with self.assertRaisesRegex(RuntimeError,'workstation host receipt'):
                            verify_published.verify_assets(assets,RELEASE['version'])
                        continue
                    delivery=verify_published.verify_assets(assets,RELEASE['version'])
                    for name in (gpu_release_gates.LEGACY_CLEANUP_RECEIPT,gpu_release_gates.HOST_RECEIPT):self.assertIn(name,delivery['assets'])
                    path=assets/gpu_release_gates.LEGACY_CLEANUP_RECEIPT
                    path.write_text(path.read_text().replace('"passed": true','"passed": false'))
                    with self.assertRaisesRegex(RuntimeError,'signed hash/size'):
                        verify_published.verify_assets(assets,RELEASE['version'])

    def test_current_signing_refuses_the_historical_aws_binding(self):
        with patch.dict(RELEASE,version='0.47.0',admissionToken='4/0.47.0/10'),tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);assets,_=self.signed_release(root)
            self.major_policy(assets);self.write_historical_gpu_files(assets)
            with self.assertRaisesRegex(RuntimeError,'workstation host receipt'):self.resign(root,assets)

    def test_trusted_run_comparison_names_the_one_host_receipt(self):
        import shutil
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);assets,_=self.signed_release(root)
            self.major_policy(assets);write_gpu_files(assets)
            gpu_names=[name for target in desktop_packages.TARGETS for name in
                       (gpu_release_gates.receipt_name(target),desktop_packages.names(target)['graphical'])]+[gpu_release_gates.HOST_RECEIPT]
            def gh(*args):
                if args[0]=='api':return json.dumps({'head_sha':SHA,'conclusion':'success'})
                destination=Path(args[args.index('--dir')+1])
                for path in assets.iterdir():
                    if path.is_file()and path.name not in gpu_names and not(destination/path.name).exists():shutil.copy2(path,destination/path.name)
                return ''
            def gpu_download(repository,run_id,revision,directory,gh):
                self.assertEqual(str(run_id),'22')
                for name in gpu_names:shutil.copy2(assets/name,Path(directory)/name)
            with patch.object(verify_published,'gh',side_effect=gh),patch.object(gpu_release_gates,'download',side_effect=gpu_download):
                names=verify_published.compare_run_artifacts('o/r','12',SHA,assets)
                self.assertEqual(names.count(gpu_release_gates.HOST_RECEIPT),1)
                self.assertNotIn(gpu_release_gates.LEGACY_CLEANUP_RECEIPT,names)
                original=(assets/gpu_release_gates.HOST_RECEIPT).read_bytes()
                def changed(repository,run_id,revision,directory,gh):
                    gpu_download(repository,run_id,revision,directory,gh)
                    (Path(directory)/gpu_release_gates.HOST_RECEIPT).write_bytes(original+b' ')
                with patch.object(gpu_release_gates,'download',side_effect=changed),\
                     self.assertRaisesRegex(RuntimeError,'Blast-Circuit-gpu-host.json'):
                    verify_published.compare_run_artifacts('o/r','12',SHA,assets)

    def test_patch_signed_inventory_does_not_need_gpu_or_graphical_files(self):
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);assets,trusted=self.signed_release(root)
            decision=graphics_policy.decide('0.14.9',RELEASE['version'],'old',FINGERPRINT,
                                           {'version':RELEASE['version'],'kind':'patch'})
            decision.update(schemaVersion=1,source=SHA,verificationRunId='12',gpuRunId=None)
            (assets/graphics_policy.RECEIPT).write_text(json.dumps(decision))
            for target in desktop_packages.TARGETS:(assets/desktop_packages.names(target)['graphical']).unlink()
            with patch.object(signer,'ROOT',root),contextlib.redirect_stdout(io.StringIO()):
                signer.sign(assets/verify_published.ARCHIVE,root/'fixture.pem',assets,assets/verify_published.SERVER_ARCHIVE)
            with patch.object(verify_published,'PUBLIC_KEY',trusted):
                delivery=verify_published.verify_assets(assets,RELEASE['version'])
                self.assertIn(graphics_policy.RECEIPT,delivery['assets'])
                self.assertIn('minor bump',graphics_policy.read(assets)['warning'])
                for target in desktop_packages.TARGETS:
                    self.assertNotIn(gpu_release_gates.receipt_name(target),delivery['assets'])

    def test_historical_windows_only_release_remains_verifiable_after_linux_is_added(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            assets, trusted = self.signed_release(root)
            for name in desktop_packages.asset_names('linux-x64'):
                (assets / name).unlink()
            for name in (crossplay.RECEIPT, desktop_validation.MAC_RECEIPT,
                         'Blast-Circuit-linux-x64-update.json', 'Blast-Circuit-linux-x64-update.json.sig'):
                (assets / name).unlink()
            with patch.object(signer, 'ROOT', root), contextlib.redirect_stdout(io.StringIO()):
                signer.sign(assets / verify_published.ARCHIVE, root / 'fixture.pem', assets, assets / verify_published.SERVER_ARCHIVE)
            with patch.object(verify_published, 'PUBLIC_KEY', trusted):
                delivery = verify_published.verify_assets(assets, '0.15.0')
            self.assertIn(desktop_packages.names('windows-x64')['archive'], delivery['assets'])
            self.assertNotIn(desktop_packages.names('linux-x64')['archive'], delivery['assets'])

    def test_desktop_downloads_and_native_smoke_are_bound_by_the_delivery_signature(self):
        with tempfile.TemporaryDirectory() as temporary:
            assets, trusted = self.signed_release(Path(temporary))
            with patch.object(verify_published, 'PUBLIC_KEY', trusted):
                delivery = verify_published.verify_assets(assets, '0.15.0')
                for target in desktop_packages.TARGETS:
                    for name in desktop_packages.asset_names(target):
                        self.assertIn(name, delivery['assets'])
                target = next(iter(desktop_packages.TARGETS))
                smoke = assets / desktop_packages.names(target)['smoke']
                smoke.write_text(smoke.read_text().replace('"assertions": 200', '"assertions": 0'))
                with self.assertRaisesRegex(RuntimeError, 'signed hash/size'):
                    verify_published.verify_assets(assets, '0.15.0')

    def signed_release(self, root):
        key = root / 'fixture.pem'
        subprocess.run(['openssl', 'genpkey', '-algorithm', 'EC', '-pkeyopt', 'ec_paramgen_curve:P-256', '-out', str(key)],
                       check=True, capture_output=True)
        trusted = root / 'src/Bomber.Client/Updates/UpdatePublicKey.txt'
        trusted.parent.mkdir(parents=True)
        trusted.write_text(base64.b64encode(subprocess.check_output(['openssl', 'pkey', '-in', str(key), '-pubout', '-outform', 'DER'])).decode())
        assets = root / 'assets'
        assets.mkdir()
        write_package(assets)
        write_server(assets)
        with patch.object(signer, 'ROOT', root), contextlib.redirect_stdout(io.StringIO()):
            signer.sign(assets / verify_published.ARCHIVE, key, assets, assets / verify_published.SERVER_ARCHIVE)
        return assets, trusted

    def test_signed_release_verifies_and_any_tampering_fails(self):
        with tempfile.TemporaryDirectory() as temporary:
            assets, trusted = self.signed_release(Path(temporary))
            with patch.object(verify_published, 'PUBLIC_KEY', trusted):
                delivery = verify_published.verify_assets(assets, '0.15.0')
                self.assertEqual((SHA, RELEASE), (delivery['revision'], delivery['release']))
                with self.assertRaisesRegex(RuntimeError, 'updater manifest'):
                    verify_published.verify_assets(assets, '0.15.1')
                archive = assets / verify_published.ARCHIVE
                original = archive.read_bytes()
                archive.write_bytes(original + b'tampered')
                with self.assertRaisesRegex(RuntimeError, 'updater manifest'):
                    verify_published.verify_assets(assets, '0.15.0')
                archive.write_bytes(original)
                envelope = assets / 'Blast-Circuit-release.json'
                envelope.write_text(envelope.read_text().replace(SHA, 'b' * 40))
                with self.assertRaisesRegex(RuntimeError, 'Signature verification failed'):
                    verify_published.verify_assets(assets, '0.15.0')

    def test_wrong_trusted_key_rejects_genuine_signatures(self):
        with tempfile.TemporaryDirectory() as temporary:
            assets, _ = self.signed_release(Path(temporary))
            other = Path(temporary) / 'other.pem'
            subprocess.run(['openssl', 'genpkey', '-algorithm', 'EC', '-pkeyopt', 'ec_paramgen_curve:P-256', '-out', str(other)],
                           check=True, capture_output=True)
            wrong = Path(temporary) / 'wrong.txt'
            wrong.write_text(base64.b64encode(subprocess.check_output(['openssl', 'pkey', '-in', str(other), '-pubout', '-outform', 'DER'])).decode())
            with patch.object(verify_published, 'PUBLIC_KEY', wrong), self.assertRaisesRegex(RuntimeError, 'Signature'):
                verify_published.verify_assets(assets, '0.15.0')


class UpdateGateTests(unittest.TestCase):
    def run_gate(self, previous, candidate='0.15.0', cases=None, platform='darwin', model='VirtualMac2,1'):
        with tempfile.TemporaryDirectory() as temporary:
            output = Path(temporary) / 'receipt'
            run = patch.object(update_from_published, 'run_update', return_value=cases or [])
            with patch.object(update_from_published, 'identity', return_value={'version': candidate, 'build': '10'}), \
                    patch.object(update_from_published, 'fetch_previous', return_value={'version': previous, 'sha256': 'c' * 64}), \
                    patch.object(update_from_published.sys, 'platform', platform), \
                    patch.object(update_from_published, 'no_background_updates'), \
                    patch.object(update_from_published.subprocess, 'run', return_value=type('Result', (), {'stdout': model})()), \
                    run as transactions, contextlib.redirect_stdout(io.StringIO()):
                code = update_from_published.main(['--app', '/fixture/Blast Circuit.app', '--output', str(output)])
            return code, json.loads((output / 'summary.json').read_text()), transactions.called

    def test_release_candidate_runs_actual_transactions(self):
        code, receipt, ran = self.run_gate('0.14.0', cases=[{'name': name} for name in update_from_published.CASES])
        self.assertEqual((0, True, True), (code, receipt['passed'], ran))
        self.assertEqual('0.14.0', receipt['previous']['version'])

    def test_only_crash_free_failures_are_retried(self):
        passing = [{'name': name} for name in update_from_published.CASES]
        with tempfile.TemporaryDirectory() as temporary:
            output = Path(temporary)
            calm = {'gameLogs': {}, 'crashReports': {}}
            crashed = {'gameLogs': {}, 'crashReports': {'Blast Circuit-2026.ips': ['"type" : "EXC_BAD_ACCESS"']}}
            with patch.object(update_from_published, 'run_transactions', side_effect=[RuntimeError('rolled back'), passing]), \
                    patch.object(update_from_published, 'diagnostics', return_value=calm), contextlib.redirect_stdout(io.StringIO()):
                receipt = {}
                self.assertEqual(passing, update_from_published.run_update(None, None, output, 1, None, receipt))
                self.assertEqual(1, len(receipt['failedAttempts']))
            with patch.object(update_from_published, 'run_transactions', side_effect=[RuntimeError('rolled back'), passing]) as runs, \
                    patch.object(update_from_published, 'diagnostics', return_value=crashed):
                with self.assertRaisesRegex(RuntimeError, 'crashed'):
                    update_from_published.run_update(None, None, output, 1, None, {})
                self.assertEqual(1, runs.call_count)
            with patch.object(update_from_published, 'run_transactions', side_effect=RuntimeError('slow')), \
                    patch.object(update_from_published, 'diagnostics', return_value=calm), contextlib.redirect_stdout(io.StringIO()):
                with self.assertRaisesRegex(RuntimeError, 'all 3 attempts'):
                    update_from_published.run_update(None, None, output, 1, None, {})
            # A late crash report from a retried attempt still fails a later pass.
            with patch.object(update_from_published, 'run_transactions', side_effect=[RuntimeError('rolled back'), passing]), \
                    patch.object(update_from_published, 'diagnostics', side_effect=[calm, crashed]), contextlib.redirect_stdout(io.StringIO()):
                with self.assertRaisesRegex(RuntimeError, 'earlier update attempt'):
                    update_from_published.run_update(None, None, output, 1, None, {})

    def test_crash_reports_are_awaited_and_scoped_to_this_gate(self):
        with tempfile.TemporaryDirectory() as temporary:
            home = Path(temporary)
            reports = home / 'Library/Logs/DiagnosticReports'
            reports.mkdir(parents=True)
            old = reports / 'Blast Circuit-old.ips'
            old.write_text('{"exception" : {"type":"EXC_BAD_ACCESS"}}')
            os.utime(old, (100, 100))
            with patch.object(update_from_published.Path, 'home', return_value=home):
                self.assertEqual({}, update_from_published.diagnostics(200, 200, wait=0)['crashReports'])
                (reports / 'Blast Circuit-new.ips').write_text('"exception" : {"type":"EXC_BAD_ACCESS","signal":"SIGSEGV"}')
                found = update_from_published.diagnostics(200, 200, wait=0)['crashReports']
            self.assertEqual(['Blast Circuit-new.ips'], list(found))
            self.assertIn('SIGSEGV', found['Blast Circuit-new.ips'][0])

    def test_already_published_version_skips_without_passing(self):
        code, receipt, ran = self.run_gate('0.15.0')
        self.assertEqual((0, False, False), (code, receipt['passed'], ran))
        self.assertIn('already', receipt['skipped'])

    def test_equal_version_can_verify_on_linux_but_only_a_guest_can_install(self):
        code, receipt, ran = self.run_gate('0.15.0', platform='linux')
        self.assertEqual((0, False, False), (code, receipt['passed'], ran))
        self.assertIn('already', receipt['skipped'])
        for platform, model in [('linux', ''), ('darwin', 'Mac16,8')]:
            with self.subTest(platform=platform):
                code, receipt, ran = self.run_gate('0.14.0', platform=platform, model=model)
                self.assertEqual((1, False, False), (code, receipt['passed'], ran))
                self.assertIn('disposable macOS VM', receipt['error'])
                self.assertNotIn('skipped', receipt)

    def test_older_candidate_fails(self):
        code, receipt, ran = self.run_gate('0.16.0')
        self.assertEqual((1, False, False), (code, receipt['passed'], ran))
        self.assertIn('older than published', receipt['error'])


if __name__ == '__main__':
    unittest.main()
