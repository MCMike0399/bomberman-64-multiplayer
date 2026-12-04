"""The host only issues the exact main package job and checks actual assignment."""

import os
from pathlib import Path
import socket
import subprocess
import tempfile
import unittest
from unittest.mock import Mock, patch

import divemac_runner as mac
from divemac_egress import destination, public_connection


SHA = 'a' * 40
RUN = {'id': 123, 'path': mac.WORKFLOW, 'head_branch': 'main', 'head_sha': SHA,
       'head_repository': {'full_name': mac.REPO}, 'event': 'push', 'run_attempt': 1}
JOB = {'id': 456, 'run_id': RUN['id'], 'run_attempt': 1, 'name': mac.JOBS['package'], 'head_sha': SHA, 'status': 'in_progress',
       'runner_name': 'owned-guest', 'labels': [mac.job_label(RUN, 'package')]}
STARTUP = {'id': 457, 'name': mac.JOBS['startup-gate'], 'head_sha': SHA, 'status': 'queued',
           'runner_name': None, 'labels': [mac.job_label(RUN, 'startup-gate')]}


class DiveMacRunnerTests(unittest.TestCase):
    def test_controller_revokes_readiness_before_the_next_sleep_when_host_becomes_busy(self):
        polls = []

        def check_next_poll(delay):
            polls.append(delay)
            if len(polls) == 1:
                return
            self.assertEqual([call.args[0] for call in heartbeat.call_args_list], [1700000000, 0])
            raise SystemExit

        with tempfile.TemporaryDirectory() as directory:
            archive = Path(directory) / 'runner.tar.gz'
            archive.touch()
            with (patch.object(mac.tempfile, 'gettempdir', return_value=directory),
                  patch.object(mac.shutil, 'which', return_value='/tools/softnet'),
                  patch.object(mac, 'ready', side_effect=[True, False]),
                  patch.object(mac, 'next_job', return_value=None),
                  patch.object(mac, 'heartbeat') as heartbeat,
                  patch.object(mac.time, 'monotonic', return_value=150),
                  patch.object(mac.time, 'time', return_value=1700000000),
                  patch.object(mac.time, 'sleep', side_effect=check_next_poll)):
                with self.assertRaises(SystemExit):
                    mac.main(['--tart', 'tart', '--base-vm', 'mac', '--runner-archive', str(archive)])
            self.assertEqual([call.args[0] for call in heartbeat.call_args_list], [1700000000, 0])

    def test_egress_accepts_public_build_domains_and_github_ssh(self):
        self.assertEqual(destination('API.GITHUB.COM:443'), ('api.github.com', 443))
        self.assertEqual(destination('github.com:22'), ('github.com', 22))
        for authority in ('github.com.example.invalid:443', 'example.invalid:443',
                          '127.0.0.1:443', 'api.github.com:22', 'github.com:8448'):
            with self.subTest(authority=authority), self.assertRaises(ValueError):
                destination(authority)

    def test_egress_rejects_a_build_domain_resolved_to_a_private_address(self):
        addresses = [(socket.AF_INET, socket.SOCK_STREAM, 6, '', ('100.97.0.1', 443)),
                     (socket.AF_INET, socket.SOCK_STREAM, 6, '', ('192.168.1.2', 443))]
        with patch('divemac_egress.socket.getaddrinfo', return_value=addresses):
            with self.assertRaises(OSError):
                public_connection('api.github.com', 443)

    def test_rejects_forks_later_attempts_other_workflows_and_older_main(self):
        self.assertTrue(mac.eligible(RUN, SHA))
        for changed in ({'head_repository': None}, {'head_repository': {'full_name': 'fork/blast'}},
                        {'head_branch': 'topic'}, {'event': 'pull_request'}, {'run_attempt': 2},
                        {'path': '.github/workflows/other.yml'}, {'head_sha': 'b' * 40}):
            with self.subTest(changed=changed):
                self.assertFalse(mac.eligible({**RUN, **changed}, SHA))

    def test_lookup_requires_unique_exact_jobs(self):
        with patch.object(mac, 'fetch', return_value={'jobs': [JOB, STARTUP]}) as fetch:
            self.assertEqual(mac.workflow_jobs(RUN), {'package': JOB, 'startup-gate': STARTUP})
            fetch.assert_called_once_with('/actions/runs/123/attempts/1/jobs?per_page=100')
        for jobs in ([JOB, JOB], [{**JOB, 'name': 'Another job'}],
                     [{**JOB, 'head_sha': 'b' * 40}], [{**JOB, 'labels': ['macos-15']}]):
            with patch.object(mac, 'fetch', return_value={'jobs': jobs}):
                self.assertEqual(mac.workflow_jobs(RUN), {})

    def test_permit_requires_exact_assignment_and_current_main(self):
        class Running:
            def poll(self):
                return None

        transient = subprocess.CalledProcessError(1, ['gh', 'api'])
        for row, branch_sha, permit in (
                (JOB, SHA, True), (JOB, 'b' * 40, False),
                ({**JOB, 'run_id': 122}, SHA, False),
                ({**JOB, 'run_attempt': 2}, SHA, False),
                ({**JOB, 'runner_name': 'different-guest'}, SHA, False),
                ({**JOB, 'labels': ['macos-15']}, SHA, False)):
            replies = [transient, row, RUN, {'object': {'sha': branch_sha}}]
            with (self.subTest(row=row, sha=branch_sha),
                  patch.object(mac, 'fetch', side_effect=replies) as fetch,
                  patch.object(mac.time, 'sleep'),
                  patch.object(mac, 'guest_command') as guest):
                if permit:
                    mac.await_assignment('tart', 'guest', Running(), 'owned-guest', RUN, 'package', JOB)
                    guest.assert_called_once_with('tart', 'guest', '/usr/bin/touch', mac.RUNNER_HOME + '/permit')
                    self.assertEqual(fetch.call_args_list[1].args, ('/actions/jobs/456',))
                else:
                    with self.assertRaises(RuntimeError):
                        mac.await_assignment('tart', 'guest', Running(), 'owned-guest', RUN, 'package', JOB)
                    guest.assert_not_called()

    def test_unavailable_job_identity_never_permits_guest(self):
        with (patch.object(mac, 'fetch', side_effect=subprocess.TimeoutExpired('gh', 20)),
              patch.object(mac.time, 'monotonic', side_effect=[0, 1, mac.PICKUP_SECONDS]),
              patch.object(mac.time, 'sleep'), patch.object(mac, 'guest_command') as guest,
              self.assertRaisesRegex(RuntimeError, 'did not assign')):
            mac.await_assignment('tart', 'guest', Mock(**{'poll.return_value': None}), 'owned-guest', RUN, 'package', JOB)
        guest.assert_not_called()

    @unittest.skipUnless(Path('/bin/bash').is_file(), 'Requires Bash to exercise the guest hook')
    def test_guest_hook_rejects_an_unexpected_job_before_waiting_for_host_permit(self):
        environment = {**os.environ, 'GITHUB_REPOSITORY': mac.REPO, 'GITHUB_REF': 'refs/heads/main',
                       'GITHUB_SHA': SHA, 'GITHUB_RUN_ID': '123', 'GITHUB_RUN_ATTEMPT': '1',
                       'GITHUB_WORKFLOW_REF': mac.REPO + '/' + mac.WORKFLOW + '@refs/heads/main',
                       'GITHUB_JOB': 'other', 'GITHUB_EVENT_NAME': 'push'}
        hook = mac.guest_hook(RUN, 'startup-gate').replace('/usr/bin/pkill -KILL -x Runner.Worker', 'echo denied')
        result = subprocess.run(['/bin/bash', '-c', hook], env=environment, timeout=2, capture_output=True)
        self.assertEqual(result.returncode, 1)
        self.assertEqual(result.stdout, b'denied\n')


if __name__ == '__main__':
    unittest.main()
