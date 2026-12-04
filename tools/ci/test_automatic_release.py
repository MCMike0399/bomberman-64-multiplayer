import json
import unittest
from unittest.mock import Mock, patch

import automatic_release
import gpu_release_gates

REPOSITORY = 'example/game'
SHA = 'a' * 40


def run(identity, workflow, tested=1, **changes):
    title = f'GPU qualification of Verification {tested}' if workflow.endswith('gpu-qualification.yml') else 'Verification'
    return {'id': identity, 'head_sha': SHA, 'path': workflow, 'event': 'push', 'created_at': f'2026-11-29T0{identity}:00:00Z',
            'head_repository': {'full_name': REPOSITORY}, 'display_title': title, **changes}


class Pairing(unittest.TestCase):
    """Whichever of the two runs finishes second promotes; neither promotes alone for a minor."""

    def github(self, verification=(), qualification=(), artifacts=None):
        artifacts = artifacts or {}
        def fake(*arguments):
            path = arguments[1]
            if '/workflows/ci.yml/' in path:
                return json.dumps({'workflow_runs': list(verification)})
            if '/workflows/gpu-qualification.yml/' in path:
                return json.dumps({'workflow_runs': list(qualification)})
            identity = int(path.split('/runs/')[1].split('/')[0])
            return json.dumps([{'artifacts': [{'name': name} for name in artifacts.get(identity, [])]}])
        return patch.object(automatic_release, 'gh', side_effect=fake)

    gates = [gpu_release_gates.artifact_name('windows-x64'), gpu_release_gates.artifact_name('linux-x64')]

    def test_gpu_finishing_second_pairs_with_the_successful_verification(self):
        with self.github(verification=[run(1, automatic_release.VERIFICATION)], artifacts={7: self.gates}):
            self.assertEqual(automatic_release.pair(REPOSITORY, run(7, automatic_release.QUALIFICATION, event='workflow_dispatch'))[:2], ('1', '7'))

    def test_gpu_finishing_first_waits_for_verification(self):
        with self.github(artifacts={7: self.gates}):
            self.assertEqual(automatic_release.pair(REPOSITORY, run(7, automatic_release.QUALIFICATION))[0], '')

    def test_verification_finishing_second_finds_only_a_qualification_with_both_receipts(self):
        qualification = [run(8, automatic_release.QUALIFICATION), run(7, automatic_release.QUALIFICATION)]
        with self.github(qualification=qualification, artifacts={8: self.gates[:1], 7: self.gates}):
            self.assertEqual(automatic_release.pair(REPOSITORY, run(1, automatic_release.VERIFICATION))[:2], ('1', '7'))
        with self.github(qualification=[run(8, automatic_release.QUALIFICATION)], artifacts={8: []}):
            self.assertEqual(automatic_release.pair(REPOSITORY, run(1, automatic_release.VERIFICATION))[:2], ('1', ''))

    def test_a_qualification_that_selected_no_lanes_promotes_nothing(self):
        with self.github(verification=[run(1, automatic_release.VERIFICATION)]):
            self.assertEqual(automatic_release.pair(REPOSITORY, run(7, automatic_release.QUALIFICATION))[0], '')

    def test_only_the_verification_a_qualification_tested_pairs_with_it(self):
        verification = [run(2, automatic_release.VERIFICATION), run(1, automatic_release.VERIFICATION)]
        with self.github(verification=verification, artifacts={7: self.gates}):
            self.assertEqual(automatic_release.pair(REPOSITORY, run(7, automatic_release.QUALIFICATION, tested=1))[:2], ('1', '7'))
        with self.github(verification=[run(2, automatic_release.VERIFICATION)], artifacts={7: self.gates}):
            self.assertEqual(automatic_release.pair(REPOSITORY, run(7, automatic_release.QUALIFICATION, tested=1))[0], '')
        with self.github(qualification=[run(7, automatic_release.QUALIFICATION, tested=1)], artifacts={7: self.gates}):
            self.assertEqual(automatic_release.pair(REPOSITORY, run(2, automatic_release.VERIFICATION))[:2], ('2', ''))

    def test_runs_of_another_source_or_fork_never_pair(self):
        foreign = [run(1, automatic_release.VERIFICATION, head_sha='b' * 40),
                   run(2, automatic_release.VERIFICATION, head_repository={'full_name': 'fork/game'})]
        with self.github(verification=foreign, artifacts={7: self.gates}):
            self.assertEqual(automatic_release.pair(REPOSITORY, run(7, automatic_release.QUALIFICATION))[0], '')


class QualificationWait(unittest.TestCase):
    def setUp(self):
        self.verification = run(1, automatic_release.VERIFICATION)
        self.qualified_run = run(7, automatic_release.QUALIFICATION, head_branch='main',
                                 event='workflow_dispatch', status='in_progress', conclusion=None)
        self.poll = Mock()
        self.now = Mock(return_value=0)
        self.api = Mock(side_effect=self.get)
        self.listing = [self.qualified_run]
        self.rows = iter([])
        self.receipts = Mock(return_value=True)
        self.enterContext(patch.object(automatic_release, 'gh', self.api))
        self.main = self.enterContext(patch.object(automatic_release, 'current_main', return_value=SHA))
        self.enterContext(patch.object(automatic_release.release_gpu_policy, 'latest_stable', return_value='v0.51.0'))
        self.enterContext(patch.object(automatic_release.release_gpu_policy, 'configured_override', return_value=None))
        self.enterContext(patch.object(automatic_release, 'qualified', self.receipts))

    def get(self, command, path):
        if '/workflows/gpu-qualification.yml/runs?' in path:
            return json.dumps({'workflow_runs': self.listing})
        self.assertEqual((command, path), ('api', f'repos/{REPOSITORY}/actions/runs/7'))
        return json.dumps(next(self.rows))

    def wait(self, version='0.52.0'):
        return automatic_release.await_qualification(
            REPOSITORY, self.verification, version, clock=self.now, sleep=self.poll)

    def test_verification_promotes_after_the_paired_run_finishes_without_a_second_event(self):
        complete = dict(self.qualified_run, status='completed', conclusion='success')
        self.rows = iter([complete, complete])
        self.receipts.side_effect = [False, True]
        self.assertEqual(self.wait(), '7')
        self.assertEqual(self.poll.call_count, 2)
        self.assertEqual(self.receipts.call_count, 2)

    def test_patch_and_unrelated_campaigns_do_not_wait(self):
        self.assertEqual(self.wait('0.51.1'), '')
        for change in ({'head_sha': 'b' * 40}, {'head_repository': {'full_name':'fork/game'}},
                       {'head_branch':'topic'}, {'event':'pull_request'},
                       {'display_title':'GPU qualification of Verification 2'}):
            with self.subTest(change=change):
                self.listing = [dict(self.qualified_run, **change)]
                self.assertEqual(self.wait(), '')
        self.poll.assert_not_called()
        self.receipts.assert_not_called()

    def test_stale_main_stops_pending_promotion(self):
        self.main.side_effect = [SHA, 'b' * 40]
        self.rows = iter([self.qualified_run])
        self.assertEqual(self.wait(), '')
        self.poll.assert_called_once_with(30)
        self.receipts.assert_not_called()

    def test_failed_campaign_cannot_supply_release_receipts(self):
        self.rows = iter([dict(self.qualified_run, status='completed', conclusion='failure')])
        with self.assertRaisesRegex(RuntimeError, 'ended with failure'):
            self.wait()
        self.receipts.assert_not_called()

    def test_poll_only_accepts_the_same_campaign(self):
        self.rows = iter([dict(self.qualified_run, id=8, status='completed', conclusion='success')])
        with self.assertRaisesRegex(RuntimeError, 'expected campaign'):
            self.wait()
        self.receipts.assert_not_called()

    def test_pending_campaign_wait_is_bounded(self):
        self.now.side_effect = [0, 3600]
        with self.assertRaisesRegex(RuntimeError, 'did not provide both receipts in time'):
            self.wait()
        self.poll.assert_not_called()
        self.receipts.assert_not_called()

    def test_completed_campaign_with_missing_artifacts_has_a_short_separate_bound(self):
        complete = dict(self.qualified_run, status='completed', conclusion='success')
        self.rows = iter([complete, complete, complete])
        self.receipts.return_value = False
        self.now.side_effect = [0, 0, 30, 30, 60, 90]
        with self.assertRaisesRegex(RuntimeError, 'did not provide both receipts in time'):
            self.wait()
        self.assertEqual(self.poll.call_count, 3)


if __name__ == '__main__':
    unittest.main()
