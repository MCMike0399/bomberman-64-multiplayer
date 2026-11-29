import os
import unittest
from unittest.mock import patch

import native_execution as execution


class ActionsContext(unittest.TestCase):
    def test_actions_job_records_runner_run_and_job_without_secrets(self):
        env = {'GITHUB_ACTIONS': 'true', 'RUNNER_NAME': 'blast-gpu-windows-1-abc', 'GITHUB_RUN_ID': '77', 'GITHUB_JOB': 'native-windows',
               'GITHUB_TOKEN': 'secret-value'}
        with patch.dict(os.environ, env, clear=True):
            result = execution.context('a' * 40, 'windows-x64', '.')
        self.assertEqual(result, {'kind': 'github-actions', 'runnerName': 'blast-gpu-windows-1-abc', 'runId': '77', 'job': 'native-windows'})
        self.assertNotIn('secret-value', repr(result))

    def test_ordinary_local_machine_is_not_a_disposable_host(self):
        for env in ({}, {'GITHUB_ACTIONS': 'false'}):
            with self.subTest(env=env), patch.dict(os.environ, env, clear=True), self.assertRaises(RuntimeError):
                execution.context('a' * 40, 'linux-x64', '.')


if __name__ == '__main__':
    unittest.main()
