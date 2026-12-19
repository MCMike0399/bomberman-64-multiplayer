"""Workstation GPU qualification workflow and selection contracts."""
from pathlib import Path
import unittest

import gpu_select

ROOT = Path(__file__).resolve().parents[2]
SHA = 'a' * 40


def verification(**changes):
    run = {'head_repository': {'full_name': gpu_select.REPOSITORY}, 'head_sha': SHA, 'head_branch': 'main',
           'path': '.github/workflows/ci.yml', 'event': 'push', 'status': 'completed', 'conclusion': 'success'}
    run.update(changes)
    return run


def artifacts():
    return [{'name': name, 'expired': False} for name in gpu_select.REQUIRED_ARTIFACTS]


class WorkstationWorkflow(unittest.TestCase):
    """One run qualifies Windows on R11 and Linux on a selected host and binds both promotion artifacts."""

    def setUp(self):
        self.source = (ROOT / '.github/workflows/gpu-qualification.yml').read_text()

    def job(self, name, following):
        return self.source.split('  ' + name + ':\n', 1)[1].split('  ' + following + ':\n', 1)[0]

    def test_no_aws_or_paid_builder_remains(self):
        workflows = ROOT / '.github/workflows'
        for name in ('builder-controller.yml', 'builder-bootstrap-preflight.yml', 'gpu-once.yml'):
            self.assertFalse((workflows / name).exists(), name)
        # Retired names are assembled so a repository-wide search for them stays empty.
        retired = ('SAN' + 'CUS', 'builder' + '_')
        self.assertEqual(sorted((ROOT / 'tools/ci').glob(retired[1] + '*.py')), [])
        for workflow in workflows.glob('*.yml'):
            text = workflow.read_text()
            for word in ('id-token: write', 'aws-actions', 'role-to-assume', *retired):
                self.assertNotIn(word, text, workflow.name)
        for word in ('approval-plan', 'PAID', 'spend', 'controlled:', 'uses: ./'):
            self.assertNotIn(word, self.source)

    def test_linux_job_runs_in_the_workstation_container_on_the_real_adapter(self):
        native = self.job('native', 'native-windows')
        self.assertIn('fromJSON(needs.select.outputs.linux-hosts)', native)
        self.assertIn("needs.select.outputs.split == 'true' && matrix.host", native)
        self.assertIn("gpu-parts-${{ matrix.host }}", native)
        self.assertIn("--merge-linux", self.job('finalize', 'end'))
        self.assertIn('fromJSON(needs.select.outputs.linux-adapters)[matrix.host]', native)
        for secondary, r13 in (("'blast-gpu-burbi'", "'blast-gpu'"),
                               ("'1'", "vars.BLAST_GPU_LINUX_WORKERS")):
            self.assertIn(f"matrix.host == 'burbi-box' && {secondary} || {r13}", native)
        self.assertIn('BLAST_GPU_HOST: workstation', native)
        self.assertIn('name: Workstation GPU linux-x64', native)
        self.assertIn('TARGET: linux-x64', native)
        self.assertIn("if: needs.select.outputs.run == 'true'", native)
        for word in ('Windows', 'windows', 'WDDM'):
            self.assertNotIn(word, native)

    def test_windows_job_runs_in_the_workstation_vm_with_every_guest_check(self):
        windows = self.job('native-windows', 'finalize')
        self.assertIn('runs-on: [self-hosted, blast-gpu, Windows, X64]', windows)
        self.assertIn('name: Workstation GPU windows-x64', windows)
        self.assertIn('TARGET: windows-x64', windows)
        self.assertIn('EXPECTED_ADAPTER: RTX 2080 SUPER', windows)
        self.assertIn('BLAST_GPU_HOST: workstation', windows)
        self.assertIn("if: needs.select.outputs.run == 'true'", windows)
        self.assertIn('github.run_attempt == 1', windows)
        ordered = ['Start from a clean player profile', 'tools/ci/gpu_select.py --verify-inputs', 'name: Blast-Circuit-windows-x64\n', 'name: Blast-Circuit-windows-x64-download\n',
                   'name: Blast-Circuit-server-dotnet10\n', 'tools/ci/gpu_windows_desktop.py',
                   './tools/packaging/windows-test-desktop.ps1 -VerifyOnly', 'tools/ci/install_godot.py --destination artifacts/gpu-engine',
                   '--phase core --skip-bisection', 'tools/ci/startup_guard.py --expected-revision',
                   '--phase remaining --skip-bisection', 'tools/ci/gpu_release_gates.py --target $env:TARGET',
                   'name: gpu-staged-windows-x64']
        positions = [windows.index(text) for text in ordered]
        self.assertEqual(positions, sorted(positions))
        self.assertEqual(windows.count('run-id: ${{ needs.select.outputs.verification-run-id }}'), 3)
        for word in ('linux-desktop.py', 'OwnedSsm', 'ssm', 's3', 'gh run download'):
            self.assertNotIn(word, windows)

    def test_only_the_two_workstation_jobs_use_self_hosted_runners(self):
        rest = self.source.replace(self.job('native', 'native-windows'), '').replace(self.job('native-windows', 'finalize'), '')
        self.assertNotIn('self-hosted', rest)

    def test_select_decides_both_lanes_with_the_workstation_selector(self):
        select = self.job('select', 'native')
        self.assertIn('run: python3 tools/ci/gpu_select.py', select)
        self.assertIn('run: ${{ steps.workstation.outputs.run }}', select)
        self.assertIn('DIAGNOSED_FAILURE_RUN: ${{ inputs.diagnosed-failure-run }}', select)
        self.assertIn('name: gpu-qualification-key', select)
        self.assertIn('path: artifacts/' + gpu_select.KEY_FILE, select)
        self.assertEqual(gpu_select.KEY_ARTIFACT, 'gpu-qualification-key')
        inputs = self.source.split('jobs:', 1)[0]
        for name in ('diagnosed-failure-run', 'verification-run-id'):
            self.assertIn('      ' + name + ':\n', inputs)
        for name in ('mode', 'fixed-expiry', 'rehearsal-fault'):
            self.assertNotIn('      ' + name + ':\n', inputs)

    def test_trusted_main_only_and_read_only_token(self):
        self.assertIn("github.ref == 'refs/heads/main'", self.source)
        self.assertNotIn('pull_request', self.source)
        self.assertNotIn('contents: write', self.source)
        self.assertNotIn('id-token', self.source)

    def test_one_run_binds_both_receipts_into_both_promotion_artifacts(self):
        import gpu_release_gates
        finalize = self.source.split('  finalize:\n', 1)[1]
        self.assertIn("needs: [select, native, native-windows]", finalize)
        self.assertIn("needs.native.result == 'success' && needs.native-windows.result == 'success'", finalize)
        self.assertIn('--bind-host artifacts/gpu-qualified', finalize)
        for target in ('windows-x64', 'linux-x64'):
            self.assertIn('name: gpu-staged-' + target + '\n', finalize)
            self.assertIn('path: artifacts/gpu-release-' + target + '\n', finalize)

        def files(text, artifact):
            block = text.split('name: ' + artifact + '\n', 1)[1].split('if-no-files-found', 1)[0]
            return {line.strip().rsplit('/', 1)[-1] for line in block.splitlines() if line.strip().startswith('artifacts/')}
        windows = files(finalize, gpu_release_gates.artifact_name('windows-x64'))
        linux = files(finalize, gpu_release_gates.artifact_name('linux-x64'))
        self.assertEqual(windows, {'Blast-Circuit-windows-x64-gpu.json', 'Blast-Circuit-windows-x64-graphical.json',
                                   gpu_release_gates.HOST_RECEIPT})
        self.assertEqual(linux, {'Blast-Circuit-linux-x64-gpu.json', 'Blast-Circuit-linux-x64-graphical.json',
                                 gpu_release_gates.HOST_RECEIPT})
        # The only shared name is the one host receipt; promotion requires identical bytes for it.
        self.assertEqual(windows & linux, {gpu_release_gates.HOST_RECEIPT})

    def test_actionlint_declares_the_workstation_label(self):
        self.assertIn('blast-gpu', (ROOT / '.github/actionlint.yaml').read_text())

    def test_native_contract_upload_never_races_owned_uninstaller_files(self):
        source = (ROOT / '.github/actions/native-contracts/action.yml').read_text()
        root = 'artifacts/native-contracts/${{ inputs.target }}'
        for phase in ('replay', 'inputs'):
            self.assertIn('!' + root + '/' + phase + '/installed/**', source)
        self.assertIn(root + '/', source)


class WorkstationSelection(unittest.TestCase):
    def test_manual_dispatch_qualifies_any_complete_current_main_run(self):
        self.assertEqual(gpu_select.select('workflow_dispatch', verification(), SHA, SHA, artifacts())[0], True)

    def test_early_runs_follow_the_major_minor_policy(self):
        running = verification(status='in_progress', conclusion=None)
        inputs = [{'name': name, 'expired': False} for name in gpu_select.GPU_INPUTS]
        self.assertTrue(gpu_select.select('workflow_dispatch', running, SHA, SHA, inputs, {'requiresGpu': True}, early=True)[0])
        approved, reason = gpu_select.select('workflow_dispatch', running, SHA, SHA, inputs, {'requiresGpu': False}, early=True)
        self.assertFalse(approved)
        self.assertIn('Patch', reason)
        self.assertFalse(gpu_select.select('workflow_dispatch', running, SHA, SHA, inputs, None, early=True)[0])

    def test_early_start_needs_only_the_gpu_inputs_but_never_a_failed_run(self):
        running = verification(status='in_progress', conclusion=None)
        inputs = [{'name': name, 'expired': False} for name in gpu_select.GPU_INPUTS]
        policy = {'requiresGpu': True}
        self.assertFalse(gpu_select.select('workflow_dispatch', running, SHA, SHA, inputs[1:], policy, early=True)[0])
        self.assertFalse(gpu_select.select('workflow_dispatch', verification(conclusion='failure'), SHA, SHA, inputs, policy, early=True)[0])
        # Without early, an unfinished Verification cannot be qualified by hand.
        self.assertFalse(gpu_select.select('workflow_dispatch', running, SHA, SHA, artifacts())[0])
        self.assertFalse(gpu_select.select('workflow_run', verification(), SHA, SHA, artifacts(), policy)[0])

    def test_superseded_untrusted_or_incomplete_runs_never_qualify(self):
        cases = [
            (verification(), SHA, 'b' * 40, artifacts()),
            (verification(head_sha='b' * 40), SHA, SHA, artifacts()),
            (verification(head_branch='feature'), SHA, SHA, artifacts()),
            (verification(head_repository={'full_name': 'fork/repo'}), SHA, SHA, artifacts()),
            (verification(conclusion='failure'), SHA, SHA, artifacts()),
            (verification(), SHA, SHA, artifacts()[1:]),
        ]
        for run, source, checkout, rows in cases:
            with self.subTest(run=run, checkout=checkout, rows=len(rows)):
                self.assertFalse(gpu_select.select('workflow_dispatch', run, source, checkout, rows)[0])

    def test_unknown_trigger_is_refused(self):
        self.assertFalse(gpu_select.select('push', verification(), SHA, SHA, artifacts())[0])


class QualificationDedupe(unittest.TestCase):
    """The 'never auto-retry a failure' protection, kept without any spend logic."""

    def key(self, source=SHA, fingerprint='f' * 64, version='0.47.0'):
        return gpu_select.key(version, fingerprint, source)

    def attempt(self, identity, conclusion='failure', status='completed', **key):
        return {'id': identity, 'status': status, 'conclusion': conclusion, 'key': self.key(**key)}

    def test_first_attempt_is_allowed(self):
        self.assertIsNone(gpu_select.dedupe([], self.key(), True))
        self.assertIsNone(gpu_select.dedupe([self.attempt(1, version='0.46.0')], self.key(), True))

    def test_automatic_failure_is_never_retried_and_manual_retry_names_the_diagnosed_run(self):
        attempts = [self.attempt(9)]
        self.assertIn('diagnosis', gpu_select.dedupe(attempts, self.key(), True))
        self.assertIn('diagnosed-failure-run=9', gpu_select.dedupe(attempts, self.key(), False))
        self.assertIn('diagnosed-failure-run=9', gpu_select.dedupe(attempts, self.key(), False, '8'))
        self.assertIsNone(gpu_select.dedupe(attempts, self.key(), False, '9'))
        self.assertIn('diagnosis', gpu_select.dedupe(attempts, self.key(), True, '9'))

    def test_running_or_passing_attempt_blocks_and_manual_may_requalify_another_source(self):
        self.assertIn('still running', gpu_select.dedupe([self.attempt(3, None, 'in_progress')], self.key(), False))
        # Promotion needs receipts for the exact source, so another source never blocks requalification.
        passed = [self.attempt(4, 'success', source='b' * 40)]
        self.assertIsNone(gpu_select.dedupe(passed, self.key(), True))
        self.assertIsNone(gpu_select.dedupe(passed, self.key(), False))
        self.assertIsNone(gpu_select.dedupe([self.attempt(6, 'cancelled', source='b' * 40)], self.key(), True))
        self.assertIn('passing', gpu_select.dedupe([self.attempt(5, 'success')], self.key(), False))

    def test_a_cancelled_attempt_of_another_verification_does_not_block(self):
        wanted = gpu_select.key('0.47.0', 'f' * 64, SHA, '11')
        superseded = {'id': 3, 'status': 'completed', 'conclusion': 'cancelled', 'key': gpu_select.key('0.47.0', 'f' * 64, SHA, '10')}
        self.assertIsNone(gpu_select.dedupe([superseded], wanted, True))
        own = dict(superseded, key=gpu_select.key('0.47.0', 'f' * 64, SHA, '11'))
        self.assertIn('diagnosis', gpu_select.dedupe([own], wanted, True))
        failed = dict(superseded, conclusion='failure')
        self.assertIn('diagnosis', gpu_select.dedupe([failed], wanted, True))

    def test_key_requires_version_fingerprint_and_sha(self):
        for arguments in (('', 'f' * 64, SHA), ('0.47.0', 'short', SHA), ('0.47.0', 'f' * 64, 'main')):
            with self.subTest(arguments=arguments), self.assertRaises(ValueError):
                gpu_select.key(*arguments)

    def test_runner_recheck_refuses_another_payload_or_untrusted_run(self):
        self.assertTrue(gpu_select.verify_inputs('5', SHA, lambda path: verification()))
        for run, payload in ((verification(head_sha='b' * 40), SHA), (verification(conclusion='failure'), SHA),
                             (verification(), 'not-a-sha')):
            with self.subTest(payload=payload), self.assertRaises(SystemExit):
                gpu_select.verify_inputs('5', payload, lambda path, run=run: run)


if __name__ == '__main__':
    unittest.main()


class VerificationWait(unittest.TestCase):
    """Finalization binds receipts only once the same Verification run has passed."""

    def wait(self, states, minutes=60):
        runs = iter(states)
        clock = iter(range(0, 10 ** 6, 30))
        return gpu_select.await_verification('5', SHA, lambda path: next(runs), deadline=minutes * 60,
                                             sleep=lambda seconds: None, clock=lambda: next(clock))

    def test_waits_through_a_failed_attempt_that_is_rerun_to_success(self):
        states = [verification(status='in_progress', conclusion=None), verification(conclusion='failure'),
                  verification(status='in_progress', conclusion=None), verification()]
        self.assertEqual(self.wait(states)['conclusion'], 'success')

    def test_stops_waiting_once_main_moves_past_the_source(self):
        runs = iter([verification(status='in_progress', conclusion=None)] * 3)
        with self.assertRaises(SystemExit):
            gpu_select.await_verification('5', SHA, lambda path: next(runs), deadline=3600, sleep=lambda s: None,
                                          clock=lambda: 0, main_sha=lambda: 'b' * 40)

    def test_never_passes_without_success_and_refuses_another_payload(self):
        with self.assertRaises(SystemExit):
            self.wait([verification(conclusion='failure')] * 10, minutes=2)
        with self.assertRaises(SystemExit):
            self.wait([verification(head_sha='b' * 40)])


class EarlyDispatch(unittest.TestCase):
    """Verification never starts a second qualification of a source: with one cancelling
    concurrency group that would cancel the running one, which dedupe then refuses to redo."""

    def run_(self, identity, status='completed', conclusion='success', sha=SHA, tested=11):
        return {'id': identity, 'head_sha': sha, 'path': '.github/workflows/gpu-qualification.yml', 'status': status,
                'conclusion': conclusion, 'display_title': f'GPU qualification of Verification {tested}'}

    def test_running_or_qualified_runs_of_this_verification_block_a_new_dispatch(self):
        self.assertEqual(gpu_select.active_or_passed([self.run_(3, 'in_progress', None)], SHA, 11, lambda i: False), 3)
        self.assertEqual(gpu_select.active_or_passed([self.run_(4)], SHA, 11, lambda i: True), 4)

    def test_failed_lane_less_other_source_or_other_verification_runs_do_not_block(self):
        runs = [self.run_(5, conclusion='failure'), self.run_(6), self.run_(7, 'in_progress', None, sha='b' * 40),
                self.run_(8, 'in_progress', None, tested=10)]
        self.assertIsNone(gpu_select.active_or_passed(runs, SHA, 11, lambda i: False))

    def test_title_names_the_tested_verification(self):
        self.assertEqual(gpu_select.title_run('GPU qualification of Verification 46282710052'), '46282710052')
        self.assertIsNone(gpu_select.title_run('Release GPU qualification'))
