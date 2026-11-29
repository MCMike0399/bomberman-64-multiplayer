import unittest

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
        import inspect
        self.assertIn('else WINDOWS_GRAPHICAL_SUITE_BUDGET_SECONDS', inspect.getsource(gpu_campaign.run))
        self.assertNotIn('else 1800', inspect.getsource(gpu_campaign.run))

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
