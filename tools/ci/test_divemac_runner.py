"""The host only issues the exact main package job and checks actual assignment."""

import json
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
    def test_pr_permit_binds_head_merge_job_and_runner_separately(self):
        merge = 'b' * 40
        run = {**RUN, 'event': 'pull_request', 'head_branch': 'feature', 'pull_requests': [{'number': 12}]}
        pr = {'state': 'open', 'draft': False, 'merge_commit_sha': merge,
              'base': {'ref': 'main', 'repo': {'full_name': mac.REPO}},
              'head': {'ref': 'feature', 'sha': SHA, 'repo': {'full_name': mac.REPO}}}
        selected = dict(run, pr_number=12, merge_sha=merge)
        job = dict(JOB, name=mac.TOUR_NAME, labels=[mac.job_label(run, mac.TOUR)])
        for candidate, permit in ((pr, True), (dict(pr, draft=True), False),
                                  (dict(pr, head=dict(pr['head'], sha=merge)), False),
                                  (dict(pr, base=dict(pr['base'], ref='dev')), False),
                                  (dict(pr, head=dict(pr['head'], repo={'full_name': 'fork/repo'})), False),
                                  (dict(pr, merge_commit_sha='c' * 40), False)):
            responses = [job, run, candidate, {'object': {'sha': merge}}]
            with (self.subTest(candidate=candidate), patch.object(mac, 'fetch', side_effect=responses),
                  patch.object(mac, 'guest_command') as guest):
                if permit:
                    mac.await_assignment('tart', 'vm', Mock(**{'poll.return_value': None}),
                                         'owned-guest', selected, mac.TOUR, job)
                    guest.assert_called_once()
                else:
                    with self.assertRaises(RuntimeError):
                        mac.await_assignment('tart', 'vm', Mock(**{'poll.return_value': None}),
                                             'owned-guest', selected, mac.TOUR, job)
                    guest.assert_not_called()

    def test_queued_workflow_can_already_have_a_tour_waiting_for_its_guest(self):
        run = dict(RUN, event='pull_request', status='queued')
        job = dict(JOB, name=mac.TOUR_NAME, status='queued', labels=[mac.job_label(run, mac.TOUR)])
        def api(path):
            if path == '/git/ref/heads/main':
                return {'object': {'sha': SHA}}
            if path.endswith('/jobs?per_page=100'):
                return {'jobs': [job]}
            return {'workflow_runs': [run] if 'status=queued&' in path else []}

        with patch.object(mac, 'fetch', side_effect=api), patch.object(mac, 'pr_identity', return_value=(12, 'b'*40)):
            self.assertEqual(mac.next_job(SHA), (dict(run, pr_number=12, merge_sha='b'*40), mac.TOUR, job))

    def test_queued_main_reserves_the_guest_even_before_package_is_ready(self):
        with patch.object(mac, 'fetch', side_effect=[{'object': {'sha': SHA}},
                          {'workflow_runs': [dict(RUN, status='queued')]}, {'jobs': []}]) as api:
            self.assertIsNone(mac.next_job('auto'))
            self.assertEqual(api.call_count, 3)

    def test_normal_and_warning_admit_one_guest_critical_or_unknown_admit_none(self):
        base = dict(Source='local', Name='base', State='stopped')
        active = dict(Source='local', Name='guest', State='running')
        for level, guests, expected in [('1', [base], True), ('2', [base], True),
                                        ('4', [base], False), ('', [base], False),
                                        ('3', [base], False), ('2', [base, active], False),
                                        ('2', [], False)]:
            with self.subTest(level=level, guests=guests), patch.object(
                    mac.subprocess, 'check_output', side_effect=[level + '\n', json.dumps(guests)]):
                self.assertEqual(mac.ready('tart', 'base'), expected)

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

    def test_only_the_main_update_job_can_claim_the_third_guest(self):
        job = dict(STARTUP, id=458, name='Release gate: update from published',
                   labels=['blast-divemac-update-gate-123'])
        with patch.object(mac, 'fetch', return_value={'jobs': [job]}):
            self.assertEqual(mac.workflow_jobs(RUN), {'update-gate': job})
            self.assertEqual(mac.workflow_jobs(dict(RUN, event='pull_request')), {})
        with patch.object(mac, 'fetch', return_value={'jobs': [dict(job, labels=['macos-15'])]}):
            self.assertEqual(mac.workflow_jobs(RUN), {})

    def test_main_tour_requires_its_run_specific_label_and_job(self):
        job = dict(STARTUP, id=459, name='Exported macos-arm64 regression (tours-4)',
                   labels=['blast-divemac-mac-local-123'])
        with patch.object(mac, 'fetch', return_value={'jobs': [job]}):
            self.assertEqual(mac.workflow_jobs(RUN), {'mac-local': job})
            self.assertEqual(mac.workflow_jobs(dict(RUN, event='pull_request')), {})
        for changes in (dict(labels=['macos-15']), dict(labels=['blast-divemac-mac-local-124']),
                        dict(name='Exported macos-arm64 regression (tours-3)')):
            with patch.object(mac, 'fetch', return_value={'jobs': [dict(job, **changes)]}):
                self.assertEqual(mac.workflow_jobs(RUN), {})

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
