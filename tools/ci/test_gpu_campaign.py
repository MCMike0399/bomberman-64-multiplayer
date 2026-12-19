import subprocess
import tempfile
import time
import unittest
from pathlib import Path
from unittest.mock import patch

import gpu_campaign


class QualificationBudgets(unittest.TestCase):
    def test_linux_full_suite_has_room_beyond_the_previous_whole_command_deadline(self):
        # Run 44199687411 spent ~3240 s on the tours alone before 3600 s expired.
        self.assertEqual(gpu_campaign.LINUX_GRAPHICAL_SUITE_BUDGET_SECONDS, 7200)


    def test_windows_suite_budget_matches_the_same_workstation_gpu(self):
        # 2026-11-29: Windows runs the complete suite on the workstation VM's RTX 2080 SUPER, the GPU
        # model whose Linux runs needed the 7200 s budget; the former 4800 s paid-window bound is gone.
        self.assertEqual(gpu_campaign.WINDOWS_GRAPHICAL_SUITE_BUDGET_SECONDS, 7200)
        self.assertEqual(gpu_campaign.WORKSTATION_ADAPTER, 'RTX 2080 SUPER')

    def test_linux_tour_09_repeats_fit_nine_measured_fresh_runs(self):
        # Run 44305798609: ~112-116 s per fresh tour-09; nine exceeded the former 900 s bound.
        limits={case:(count,limit)for case,count,limit in gpu_campaign.LINUX_REPEATS}
        count,limit=limits['tour-09']
        self.assertEqual(count,9)
        self.assertGreaterEqual(limit,count*116*1.5)

    def test_only_canonical_windows_vulkan_high_is_a_qualifying_driver(self):
        self.assertTrue(gpu_campaign.high_driver_qualifies('windows-x64', 'vulkan'))
        self.assertFalse(gpu_campaign.high_driver_qualifies('windows-x64', 'd3d12'))
        self.assertTrue(gpu_campaign.high_driver_qualifies('linux-x64', 'vulkan'))

    def test_failed_d3d12_repeat_is_retained_but_vulkan_failure_blocks(self):
        run = {'exitCode': 0, 'validationErrors': [], 'runtimeErrors': []}
        technical, diagnostics = [], []
        gpu_campaign.record_high_verdict('windows-x64', 'd3d12',
                                         {'passed': False, 'runs': [run, run], 'errors': ['pixel repeat differs']},
                                         technical, diagnostics)
        self.assertEqual(technical, [])
        self.assertEqual(diagnostics, [{'driver': 'd3d12', 'scope': 'diagnostic-only', 'passed': False,
                                       'errors': ['pixel repeat differs']}])
        gpu_campaign.record_high_verdict('windows-x64', 'vulkan',
                                         {'passed': False, 'runs': [run, run], 'errors': ['strict repeat differs']},
                                         technical, diagnostics)
        self.assertEqual(technical, [False])
        self.assertFalse(all(technical))

    def test_runtime_or_validation_errors_still_fail_even_for_diagnostic_driver(self):
        run = {'exitCode': 0, 'validationErrors': [], 'runtimeErrors': ['ERROR: renderer failed']}
        with self.assertRaisesRegex(RuntimeError, 'capture execution failed'):
            gpu_campaign.record_high_verdict('windows-x64', 'd3d12',
                                             {'passed': False, 'runs': [run, run], 'errors': []}, [], [])

    def test_unknown_target_driver_cannot_be_silently_downgraded_to_diagnostic(self):
        run = {'exitCode': 0, 'validationErrors': [], 'runtimeErrors': []}
        with self.assertRaisesRegex(RuntimeError, 'Unexpected GPU target/driver classification'):
            gpu_campaign.record_high_verdict('windows-x64', 'opengl3',
                                             {'passed': True, 'runs': [run, run], 'errors': []}, [], [])


if __name__ == '__main__':
    unittest.main()


class ParallelLinuxPhase(unittest.TestCase):
    def run_workers(self, fake, workers=3, limit=600, shard=None):
        report = {'source': 'a' * 40, 'steps': [], 'linuxShard': shard}
        with tempfile.TemporaryDirectory() as folder, patch.object(gpu_campaign, 'LINUX_WORKERS', workers), \
                patch.object(gpu_campaign, 'LINUX_WORKER_STAGGER_SECONDS', 0), \
                patch.object(gpu_campaign.subprocess, 'run', side_effect=fake):
            gpu_campaign.run_linux_workers(Path(folder), report, limit, time.time() + 6 * 3600)
        return report['steps']

    def test_every_worker_joins_one_claim_queue_and_only_the_first_runs_the_diagnostics(self):
        seen = []
        def fake(command, **kwargs):
            seen.append((command, kwargs['env']['TMPDIR']))
            return subprocess.CompletedProcess(command, 0)
        steps = self.run_workers(fake)
        graphical = [command for command, _ in seen if '--claim-dir' in command]
        self.assertEqual(len(graphical), 3)
        self.assertEqual(len({command[command.index('--claim-dir') + 1] for command in graphical}), 1)
        self.assertEqual(sorted(command[command.index('--part') + 1] for command in graphical), ['w1', 'w2', 'w3'])
        repeats = [step for step in steps if step['name'].startswith('repeat-')]
        self.assertEqual([(step['name'], step['worker']) for step in repeats],
                         [('repeat-' + case, 1) for case, _, _ in gpu_campaign.LINUX_REPEATS])
        self.assertEqual(sum(step['name'] == 'saved-startups' for step in steps), 1)
        # Separate TMPDIRs keep concurrent AppImage extractions apart and out of artifacts/.
        self.assertEqual(len({folder for _, folder in seen}), 3)
        self.assertTrue(all('artifacts' not in folder for _, folder in seen))
        self.assertTrue(all(step['exitCode'] == 0 for step in steps))

    def test_queues_are_disjoint_and_diagnostics_run_once(self):
        import gpu_linux
        from desktop_validation import SHARDED_GRAPHICAL
        all_cases = []
        for host, count in [('r13', 2), ('burbi-box', 1)]:
            steps = self.run_workers(lambda cmd, **kw: subprocess.CompletedProcess(cmd, 0),
                                     workers=count, shard=host)
            commands = [step['command'] for step in steps if '--claim-dir' in step['command']]
            self.assertEqual(len(commands), count)
            queues = {cmd[cmd.index('--linux-shard') + 1] for cmd in commands}
            self.assertEqual(queues, {host})
            all_cases.extend(gpu_linux.cases(host))
            self.assertEqual({cmd[-1] for cmd in commands}, {f'{host}-w{i+1}' for i in range(count)})
            self.assertEqual({s['name'] for s in steps if '--claim-dir' not in s['command']},
                             {'actual-package-replay', 'saved-startups', 'repeat-tour-09',
                              'repeat-roster-popup-stress'} if host == 'r13' else set())
        self.assertCountEqual(all_cases, SHARDED_GRAPHICAL)

    def test_a_worker_past_its_bound_is_a_failed_step_not_a_pass(self):
        def fake(command, **kwargs):
            if '--claim-dir' in command and command[-1] == 'w2':
                raise subprocess.TimeoutExpired(command, kwargs['timeout'])
            return subprocess.CompletedProcess(command, 0)
        steps = self.run_workers(fake)
        stuck = next(step for step in steps if step['name'] == 'graphical-worker-2')
        self.assertEqual(stuck['exitCode'], 124)
        self.assertFalse(all(step['exitCode'] == 0 for step in steps))
