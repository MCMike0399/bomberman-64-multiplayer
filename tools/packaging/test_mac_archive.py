"""Command contracts for the installed Mac regression."""
import importlib.util
from pathlib import Path
import unittest

SPEC = importlib.util.spec_from_file_location('verify_mac_archive', Path(__file__).with_name('verify-mac-archive.py'))
mac = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(mac)


class MacArchiveCommands(unittest.TestCase):
    def command(self, scenario, *, graphical=True):
        return mac.playtest_command(Path('Blast Circuit.app'), scenario, 'http://127.0.0.1:1',
                                    Path('receipts'), graphical=graphical, ci_part=True)

    def test_cold_metal_boot_keeps_scenario_deadlines(self):
        for scenario in ('tour-01', 'shore-blast', 'controller-popups'):
            with self.subTest(scenario=scenario):
                command = self.command(scenario)
                self.assertIn('--startup-timeout', command)
                self.assertEqual(command[command.index('--startup-timeout') + 1], '240')
                self.assertNotIn('--timeout', command, 'Preserve the catalog scenario deadline')
                self.assertEqual(command[command.index('--rendering-driver') + 1], 'metal')

    def test_only_metal_scenery_tour_gets_the_extended_watchdog(self):
        command = self.command('tour-21')
        self.assertIn('--timeout', command)
        self.assertEqual(command[command.index('--timeout') + 1], '1200')
        self.assertNotIn('--startup-timeout', command)
        self.assertNotIn('--timeout', self.command('tour-21', graphical=False))

    def test_new_metal_desktops_have_a_separate_boot_budget(self):
        for scenario in ('tour-10', 'tour-20', 'tour-21'):
            command = mac.playtest_command(Path('Blast Circuit.app'), scenario, 'http://127.0.0.1:1',
                                           Path('receipts'), graphical=True, ci_part=True, cold=True)
            self.assertEqual(command[command.index('--startup-timeout') + 1], '240')
            if scenario == 'tour-21':
                self.assertEqual(command[command.index('--timeout') + 1], '1200')

    def test_other_mac_cases_keep_their_existing_timing(self):
        for scenario in ('tour-02', 'peer-capacity', 'all'):
            with self.subTest(scenario=scenario):
                command = self.command(scenario, graphical=scenario != 'peer-capacity')
                self.assertNotIn('--startup-timeout', command)
                if scenario == 'peer-capacity':
                    self.assertIn('--fixed-peer-capacity', command)
                if scenario == 'all':
                    self.assertEqual(command[command.index('--timeout') + 1], '3600')
