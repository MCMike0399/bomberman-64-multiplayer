import json
import unittest
from unittest.mock import patch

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


if __name__ == '__main__':
    unittest.main()
