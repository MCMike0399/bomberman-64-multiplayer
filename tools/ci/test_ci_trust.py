"""Keep the same-repository functional lane distinct from fork and host access."""
from pathlib import Path
import re
import unittest

WORKFLOW=Path(__file__).resolve().parents[2]/'.github/workflows/ci.yml'


def condition(text,job):
    match=re.search(r'^  '+re.escape(job)+r':\n(.*?)(?=^  [a-zA-Z0-9_-]+:|\Z)',text,re.M|re.S)
    if not match:raise AssertionError('Missing workflow job '+job)
    expression=re.search(r'^    if: (.*?)(?=^    [a-zA-Z0-9_-]+:|\Z)',match[1],re.M|re.S)
    if not expression:raise AssertionError('Missing explicit trust guard for '+job)
    return ''.join(expression[1].removeprefix('>-').split())


class FunctionalWorkflowTrust(unittest.TestCase):
    def test_diagnostic_artifacts_retain_only_scoped_startup_and_peer_evidence(self):
        text=WORKFLOW.read_text()
        startup=re.search(r'^  startup-gate:\n(.*?)(?=^  [a-zA-Z0-9_-]+:)',text,re.M|re.S)[1]
        self.assertIn('artifacts/release-gate-startup/*/app.log',startup)
        self.assertNotIn('Library/Application Support',startup)
        self.assertEqual(3,text.count('artifacts/*-regression-details/**/peer-ice-order-*.json'))
        self.assertNotIn('artifacts/release-gate-startup/**',startup)

    def test_download_containers_do_not_race_the_server_publisher(self):
        text=WORKFLOW.read_text()
        download=re.search(r'^  desktop-download:\n(.*?)(?=^  [a-zA-Z0-9_-]+:)',text,re.M|re.S)[1]
        self.assertNotIn('name: Blast-Circuit-server-dotnet10',download)
        native=re.search(r'^  desktop-native:\n(.*?)(?=^  [a-zA-Z0-9_-]+:)',text,re.M|re.S)[1]
        self.assertIn('needs: [desktop-download, server]',native)
        self.assertIn('name: Blast-Circuit-server-dotnet10',native)

    def job(self,name):
        match=re.search(r'^  '+re.escape(name)+r':\n(.*?)(?=^  [a-zA-Z0-9_-]+:|\Z)',WORKFLOW.read_text(),re.M|re.S)
        if not match:raise AssertionError('Missing workflow job '+name)
        return match[1]

    def needs(self,name):
        found=re.search(r'^    needs: (.+)$',self.job(name),re.M)
        return set(re.findall(r'[A-Za-z0-9_-]+',found[1])) if found else set()

    def test_no_lane_waits_for_the_managed_suites_or_the_public_contracts(self):
        # One run must report every failing lane; a red contract or a slow suite hides nothing.
        jobs=re.findall(r'^  ([a-zA-Z0-9_-]+):\n',WORKFLOW.read_text().split('\njobs:\n',1)[1],re.M)
        for name in jobs:
            with self.subTest(job=name):self.assertFalse(self.needs(name)&{'managed','public'})
        self.assertEqual({'scope'},self.needs('server'))
        for name in ('desktop-native','mac-regression-parts','crossplay','gpu-start'):
            with self.subTest(job=name):self.assertIn('server',self.needs(name))

    def test_one_job_publishes_the_server_and_the_managed_lane_tests_that_archive(self):
        text=WORKFLOW.read_text()
        self.assertEqual(1,len(re.findall(r'upload-artifact@[^\n]+\n(?:.*\n)??\s+name: Blast-Circuit-server-dotnet10\n',text)))
        server=self.job('server')
        self.assertIn('tools/qa/run.py --profile server',server)
        self.assertRegex(server,r'upload-artifact@[^\n]+\n +with:\n +name: Blast-Circuit-server-dotnet10\n')
        managed=self.job('managed')
        self.assertEqual({'scope','server'},self.needs('managed'))
        self.assertRegex(managed,r'download-artifact@[^\n]+\n +with:\n +name: Blast-Circuit-server-dotnet10\n +path: artifacts\n')
        self.assertIn('--profile managed --server-archive artifacts/Blast-Circuit-server-dotnet10.zip',managed)
        self.assertNotIn('upload-artifact@ea165f8d65b6e75b540449e92b4886f43607fa02 # v4\n        with:\n          name: Blast-Circuit-server',managed)

    def test_saved_startups_run_beside_the_native_checks_and_smoke_requires_both(self):
        native,startup=self.job('desktop-native'),self.job('desktop-startup')
        self.assertNotIn('startup-desktop.py',native)
        self.assertIn('startup_guard.py',native)
        self.assertEqual(2,startup.count('startup-desktop.py --target "$TARGET"'))
        self.assertIn('linux-desktop.py -- python tools/packaging/startup-desktop.py',startup)
        self.assertIn("BLAST_QA_WINDOWS_DRIVER: ${{ matrix.target == 'windows-x64' && 'd3d12' || '' }}",startup)
        self.assertEqual({'scope','desktop-download'},self.needs('desktop-startup'))
        self.assertEqual({'desktop-download','desktop-native','desktop-startup'},self.needs('desktop-smoke'))
        smoke=self.job('desktop-smoke')
        for artifact in ('native','startup'):
            self.assertIn('name: Blast-Circuit-${{ matrix.target }}-'+artifact+'\n          path: artifacts',smoke)

    def test_mac_update_waits_for_startup_but_regression_does_not(self):
        self.assertEqual({'scope','package','startup-gate'},self.needs('update-gate'))
        update = self.job('update-gate')
        self.assertIn("already-published == 'true' && 'ubuntu-24.04'", update)
        self.assertIn("github.run_attempt == 1 && needs.scope.outputs.divemac-update == 'true'", update)
        self.assertIn("format('blast-divemac-update-gate-{0}', github.run_id) || 'macos-15'", update)
        self.assertIn('tools/ci/update_from_published.py', update)
        self.assertEqual({'scope','package','server'},self.needs('mac-regression-parts'))

    def test_mac_regression_uses_same_plan_for_runners_and_join(self):
        regression=self.job('mac-regression-parts')
        self.assertIn('fromJSON(needs.scope.outputs.mac-immediate)', regression)
        scope = self.job('scope')
        self.assertIn('github.event.pull_request.base.sha || github.event.before', scope)
        self.assertNotIn("labels", scope)
        for job in ('mac-regression-parts', 'mac-regression'):
            self.assertIn('BLAST_MAC_LAYOUT: ${{ needs.scope.outputs.mac-layout }}', self.job(job))
        self.assertIn('Blast-Circuit-macos-arm64-pr-regression', self.job('mac-regression'))

    def test_late_mac_groups_reuse_slots_and_join_the_same_gate(self):
        for job, prerequisite in (('mac-after-crossplay', 'crossplay'), ('mac-local', 'update-gate')):
            self.assertIn(prerequisite, self.needs(job))
            self.assertIn(job, self.needs('mac-regression'))
            self.assertIn('steps: *mac-regression-steps', self.job(job))
            self.assertIn("needs.scope.outputs.mac-delayed == 'true'", self.job(job))
        self.assertIn("github.run_attempt == 1 && needs.scope.outputs.divemac-ready == 'true'", self.job('mac-local'))
        self.assertIn("format('blast-divemac-mac-local-{0}', github.run_id) || 'macos-15'", self.job('mac-local'))

    def test_network_fault_campaign_exercises_the_same_pr_merge_as_verification(self):
        network = WORKFLOW.with_name('network-interruption.yml').read_text()
        self.assertNotIn('github.event.pull_request.head.sha', network)
        self.assertNotIn('pull_request_target', network)

    def test_all_private_functional_builds_allow_only_main_or_same_repo_prs(self):
        text=WORKFLOW.read_text()
        expected="""needs.scope.outputs.runtime == 'true' && vars.KERNEL_CI_ENABLED == 'true' &&
          ((github.event_name == 'pull_request' && github.event.pull_request.head.repo.full_name == github.repository) ||
           (github.event_name != 'pull_request' && github.ref == 'refs/heads/main'))"""
        for job in ('server','managed','headless','package','windows-package','linux-package'):
            gate = 'game' if job in ('managed','headless','package') else 'runtime'
            with self.subTest(job=job):
                self.assertEqual(condition(text,job), ''.join(expected.replace('outputs.runtime', 'outputs.' + gate).split()))
        self.assertNotRegex(text,re.compile(r'^  pull_request_target:',re.M))

    def test_self_hosted_graphics_and_mac_update_gates_stay_main_only(self):
        text=WORKFLOW.read_text()
        for job in ('graphical','startup-gate','update-gate'):
            expression=condition(text,job)
            with self.subTest(job=job):
                self.assertIn("github.event_name!='pull_request'",expression)
                self.assertIn("github.ref=='refs/heads/main'",expression)
                self.assertNotIn('||',expression)

    def test_three_os_crossplay_waits_for_the_actual_native_artifacts(self):
        text=WORKFLOW.read_text()
        self.assertRegex(text,r'(?s)\n  crossplay:\n.*?needs: \[package, desktop-download, server\].*?uses: \./\.github/workflows/crossplay.yml\n +with:\n +mode: verification')
        crossplay = WORKFLOW.with_name('crossplay.yml').read_text()
        self.assertIn("inputs.mode == 'verification' && format('Blast-Circuit-{0}-download', matrix.target)", crossplay)
        self.assertIn("format('Blast-Circuit-{0}-smoke', matrix.target)", crossplay)
        self.assertIn('name: Exported macos-arm64 regression', text)
        self.assertIn('name: Exported ${{ matrix.target }} smoke', text)
        for part in ('tours-1', 'tours-2', 'tours-3', 'tours-4', 'tours-5', 'other-cases'):
            self.assertIn(f'name: Blast-Circuit-macos-arm64-regression-{part}\n          path: artifacts/{part}', text)
        self.assertNotIn('--functional-only', text)
        self.assertIn("- run: python3 tools/packaging/verify-mac-archive.py --merge-ci-parts", text)
        self.assertIn('mac-regression-parts', self.needs('mac-regression'))
        self.assertIn('--merge-ci-parts', text)
        self.assertIn("needs.mac-regression-parts.result != 'skipped'", text)
        self.assertIn("needs.mac-regression-parts.result != 'success'", text)
        self.assertNotIn('\n  desktop-tour:',text)

    def test_promotion_downloads_exclude_mac_diagnostics_and_installer_fixtures(self):
        text = WORKFLOW.read_text()
        self.assertRegex(text, r"name: .*'Blast-Circuit-macos-arm64-regression' \}\}\n +path: artifacts/Blast-Circuit-macos-arm64-regression.json\n")
        self.assertRegex(text, r'name: Blast-Circuit-macos-arm64-regression-diagnostics-.*\n +path: \|')
        for target in ('windows-x64', 'linux-x64'):
            with self.subTest(target=target):
                self.assertRegex(text, rf'name: Blast-Circuit-{target}-update-fixture\n +path: \|\n +artifacts/Blast-Circuit-{target}-update-fixture.zip\n')
        native = text.split('\n  desktop-native:', 1)[1].split('\n  desktop-smoke:', 1)[0]
        self.assertIn('name: Blast-Circuit-${{ matrix.target }}-update-fixture', native)
        self.assertIn('package-update-fixture.py --target "$TARGET" --unpack', native)

    def test_native_windows_runs_the_launcher_handoff_regression(self):
        self.assertRegex(self.job('desktop-native'),
                         r"if: runner.os == 'Windows'\n +run: \|\n +dotnet build tests/Bomber.Startup.Tests[^\n]+\n"
                         r" +dotnet run --no-build --project tests/Bomber.Startup.Tests")

    def test_gpu_candidates_cannot_enter_automatic_promotion(self):
        automatic = WORKFLOW.with_name('release.yml').read_text()
        self.assertIn('--check-only --automatic', automatic)
        self.assertIn("if: needs.candidate.outputs.publish == 'true'", automatic)
        promote = WORKFLOW.with_name('promote.yml').read_text()
        deploy = promote.split('\n  deploy:', 1)[1].split('\n  draft:', 1)[0]
        self.assertIn('DOTNET_INSTALL_DIR: ${{ runner.temp }}/dotnet', deploy)


if __name__=='__main__':unittest.main()
