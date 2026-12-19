"""Keep incomplete multiplayer, stale catalogs and discarded renderer errors out of release receipts."""
import copy
import json
from pathlib import Path
import tempfile
import unittest

import desktop_packages as desktop
import desktop_validation as validation
from test_desktop_packages import write_desktop, add_display_restart, SHA, RELEASE


class DesktopValidationTests(unittest.TestCase):
    def test_roster_growth_preserves_all_cases_within_thirty_jobs(self):
        for count in range(21, 26):
            tours = tuple('tour-%02d' % i for i in range(1, count + 1))
            parts = validation.software_parts(tours)
            self.assertLessEqual(sum(len(groups) for _, groups in parts.values()), 30)
            for target, (_, groups) in parts.items():
                # Grouping shares only a runner: cases remain distinct entries
                # consumed one at a time by the fresh-process desktop executor.
                cases = [case for group in groups for case in group]
                expected = ['controller-popups', *tours, 'menu-preview', 'water-surface']
                with self.subTest(tours=count, target=target):
                    self.assertCountEqual(cases, expected)
                    self.assertEqual(len(cases), len(set(cases)))
                    self.assertEqual([case for case in cases if case in tours], list(tours))
                    self.assertTrue(all(isinstance(case, str) for case in cases))

    def test_main_delayed_parts_fit_the_two_reused_slots(self):
        parts = validation.mac_ci_parts(pull_request=False, layout='wide')
        self.assertEqual(parts['tours-3'], ('tour-16', 'tour-17', 'tour-18'))
        self.assertEqual(parts['tours-4'], ('tour-19', 'tour-20', 'water-surface', 'menu-preview'))
        self.assertEqual(parts['tours-5'], ('tour-21',))

    def test_mac_tour_parts_cover_every_tour_once_in_order(self):
        for pr, layout, slots in [(True, 'full', 3), (True, 'wide', 5), (False, 'full', 3), (False, 'wide', 6), (False, 'hosted', 5)]:
            parts = validation.mac_ci_parts(pull_request=pr, layout=layout)
            with self.subTest(pull_request=pr, layout=layout):
                self.assertEqual(slots, len(parts))
                self.assertFalse(any("tour-21" in shard and "menu-preview" in shard for shard in parts.values()))
                cases = [case for shard in parts.values() for case in shard]
                expected = [*validation.HEADLESS, *validation.SHARDED_GRAPHICAL]
                if pr:
                    expected.extend(('team-battle', 'shore-blast'))
                self.assertCountEqual(cases, expected)
                self.assertEqual(validation.TOURS, tuple(case for case in cases if case in validation.TOURS))

    def test_pr_covers_real_local_and_peer_matches_and_changed_scenery(self):
        for layout in ('pr', 'pr-scenery'):
            parts = validation.mac_ci_parts(pull_request=True, layout=layout)
            cases = [case for group in parts.values() for case in group]
            self.assertEqual(len(cases), len(set(cases)))
            self.assertTrue(set(validation.HEADLESS) <= set(cases))
            leaves = {leaf for case in cases if case not in validation.DESKTOP_HEADLESS
                      for leaf in validation.expanded(case, validation.catalog())}
            self.assertTrue({'model-profile', 'movement', 'bomb-handling', 'charge-aim', 'ui-layout', 'setup',
                             'controllers', 'stage-lighting', 'team-battle', 'shore-blast', 'post-match',
                             'network', 'adaptive-rooms', 'peer-rooms', 'menu-preview'} <= leaves)
            self.assertEqual('stage-scenery' in leaves, layout == 'pr-scenery')
            with self.assertRaises(ValueError):
                validation.mac_ci_parts(pull_request=False, layout=layout)

    def test_graphics_and_saved_startup_cannot_be_omitted_from_promotion(self):
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            write_desktop(directory)
            item = desktop.names('windows-x64')
            for name in (item['graphical'], item['startup']):
                original = (directory / name).read_text()
                (directory / name).write_text('{}')
                with self.subTest(name=name), self.assertRaises(RuntimeError):
                    desktop.inspect(directory, SHA, RELEASE)
                (directory / name).write_text(original)
            startup = json.loads((directory / item['startup']).read_text())
            startup['cases'].pop()
            with self.assertRaisesRegex(RuntimeError, 'startup matrix'):
                validation.inspect_startup(startup, 'windows-x64', SHA, RELEASE, desktop.digest(directory / item['archive']))

    def test_promotion_rejects_partial_stale_or_erroneous_gameplay_evidence(self):
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            write_desktop(directory)
            target = 'windows-x64'
            original = json.loads((directory / desktop.names(target)['smoke']).read_text())
            settings = desktop.TARGETS[target]
            validation.inspect_receipt(original, settings, SHA, RELEASE)
            for field, value in (('runtimeErrors', ['ERROR: failed native extension']),
                                 ('completedScenarios', []), ('catalogSha256', '0' * 64),
                                 ('release', {}), ('assertions', 0), ('platform', 'Linux')):
                broken = copy.deepcopy(original)
                broken['cases'][1][field] = value
                with self.subTest(field=field), self.assertRaises(RuntimeError):
                    validation.inspect_receipt(broken, settings, SHA, RELEASE)
            missing_network = copy.deepcopy(original)
            missing_network['cases'] = missing_network['cases'][:1]
            with self.assertRaisesRegex(RuntimeError, 'multiplayer'):
                validation.inspect_receipt(missing_network, settings, SHA, RELEASE)

    def test_frame_stall_diagnostics_never_qualify_a_receipt(self):
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            write_desktop(directory)
            settings = desktop.TARGETS['windows-x64']
            receipt = json.loads((directory / desktop.names('windows-x64')['smoke']).read_text())
            receipt['cases'][0]['frameStallMs'] = 800
            with self.assertRaises(RuntimeError):
                validation.inspect_receipt(receipt, settings, SHA, RELEASE)

    def test_missing_team_result_and_rematch_only_accepted_for_historical_smoke(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            write_desktop(root)
            for target, settings in desktop.TARGETS.items():
                receipt = json.loads((root / desktop.names(target)['smoke']).read_text())
                receipt['cases'] = [case for case in receipt['cases'] if case['scenario'] != 'team-battle']
                with self.subTest(target=target):
                    with self.assertRaisesRegex(RuntimeError, 'missing required'):
                        validation.inspect_receipt(receipt, settings, SHA, RELEASE)
                    validation.inspect_receipt(receipt, settings, SHA, RELEASE, allow_historical_smoke=True)

    def test_headless_suite_can_only_include_headless_capable_journeys(self):
        scenarios = validation.catalog()
        for scenario in validation.DESKTOP_HEADLESS:
            self.assertTrue(scenarios[scenario]['headless'], scenario)
        self.assertIn('all', validation.GRAPHICAL)
        self.assertEqual(['controller-popups', 'menu-preview', 'water-surface'],
                         [case for case in validation.SHARDED_GRAPHICAL if case not in validation.TOURS])

    def test_graphical_report_requires_positive_renderer_adapter_and_capture_evidence(self):
        settings = desktop.TARGETS['windows-x64']
        report = {'passed': True, 'platform': 'Windows', 'release': dict(RELEASE, revision=SHA),
                  'scenario': 'all', 'catalogSha256': validation.catalog_digest(),
                  'completedScenarios': validation.expanded('all', validation.catalog()),
                  'assertions': 200, 'checks': [{'passed': True}] * 200, 'runtimeErrors': [], 'screenshotMode': 'graphical',
                  'renderingDriver': 'vulkan', 'renderingMethod': 'forward_plus',
                  'adapter': 'Target GPU', 'screenshots': ['capture.png']}
        add_display_restart(report)
        validation.inspect_report(report, 'all', settings, SHA, RELEASE, True)
        for field, value in (('renderingDriver', 'opengl3'), ('adapter', ''), ('screenshots', [])):
            with self.subTest(field=field), self.assertRaises(RuntimeError):
                validation.inspect_report(dict(report, **{field: value}), 'all', settings, SHA, RELEASE, True)


if __name__ == '__main__':
    unittest.main()
