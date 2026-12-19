"""Exercise documentation filtering against real Git push ranges, including renames."""
from pathlib import Path
import os
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
import json
import contextlib
import io

from verification_scope import main, divemac_ready, tour_slot_available, verification_plan


class DiveMacRoutingTests(unittest.TestCase):
    def test_full_pr_adds_two_parts_only_when_divemac_takes_the_first(self):
        with tempfile.TemporaryDirectory() as directory:
            output = Path(directory) / 'scope'
            for ready, layout, count in ((True, 'wide', 5), (False, 'full', 3)):
                output.write_text('')
                with (patch.dict(os.environ, GITHUB_OUTPUT=str(output), GITHUB_EVENT_NAME='pull_request',
                                 DRAFT_PR='false'), patch.object(sys, 'argv', ['verification_scope.py']),
                      patch('verification_scope.tour_slot_available', return_value=ready)):
                    main()
                values = dict(line.split('=', 1) for line in output.read_text().splitlines())
                self.assertEqual(layout, values['mac-layout'])
                self.assertEqual(count, len(json.loads(values['mac-parts'])))
                self.assertEqual(str(ready).lower(), values['divemac-tour'])

    def test_main_reserves_crossplay_and_divemac_until_their_gates_finish(self):
        with tempfile.TemporaryDirectory() as directory:
            output = Path(directory) / 'scope'
            for age in (0, 121):
                output.write_text('')
                env = dict(GITHUB_EVENT_NAME='push', GITHUB_REF='refs/heads/main', GITHUB_RUN_ATTEMPT='1',
                           GITHUB_OUTPUT=str(output), DIVEMAC_READY_AT=str(1796080000-age))
                with (patch.dict(os.environ, env, clear=True), patch.object(sys, 'argv', ['verification_scope.py']),
                      patch('time.time', return_value=1796080000)):
                    main()
                values = dict(line.split('=', 1) for line in output.read_text().splitlines())
                all_parts = json.loads(values['mac-parts'])
                now = json.loads(values['mac-immediate'])
                self.assertEqual(len(now), 4 if age == 0 else 3)
                self.assertEqual(values['mac-delayed'], 'true')
                self.assertCountEqual(all_parts, now + ['tours-3', 'tours-4'])

    def test_superseded_run_cannot_reserve_its_replacements_guest(self):
        env = dict(GITHUB_EVENT_NAME='pull_request', GITHUB_REF='refs/pull/239/merge', DRAFT_PR='false',
                   PR_BASE='main', PR_HEAD='a' * 40, PR_REPOSITORY='owner/game', GITHUB_REPOSITORY='owner/game',
                   GITHUB_RUN_ID='49043068892', GITHUB_RUN_ATTEMPT='1', DIVEMAC_PR_TOUR='auto',
                   DIVEMAC_TOUR_READY_AT='1797119945')
        prior = dict(id=49041166790, run_attempt=1, event='pull_request', head_sha='b' * 40)
        for number, eligible in ((239, True), (238, False)):
            row = dict(prior, pull_requests=[{'number': number}])
            with (self.subTest(number=number), patch('subprocess.check_output', return_value=json.dumps(
                    {'total_count': 1, 'workflow_runs': [row]}))):
                self.assertEqual(tour_slot_available(env, 1797119952), eligible)

    def test_routing_failure_identifies_the_api_stage_without_exposing_payloads(self):
        env = dict(GITHUB_EVENT_NAME='pull_request', DRAFT_PR='false', PR_BASE='main', PR_HEAD='a' * 40,
                   PR_REPOSITORY='owner/game', GITHUB_REPOSITORY='owner/game', GITHUB_RUN_ID='123',
                   GITHUB_RUN_ATTEMPT='1', DIVEMAC_PR_TOUR='auto', DIVEMAC_TOUR_READY_AT='1797119945')
        with (patch('subprocess.check_output', side_effect=subprocess.TimeoutExpired('private-data', 5)),
              contextlib.redirect_stdout(io.StringIO()) as log):
            self.assertFalse(tour_slot_available(env, 1797119952))
        self.assertIn('queued', log.getvalue())
        self.assertIn('TimeoutExpired', log.getvalue())
        self.assertNotIn('private-data', log.getvalue())

    def test_only_an_available_slot_can_route_the_exact_pilot_or_oldest_ready_run(self):
        now = 1796080000
        head = 'a' * 40
        env = dict(GITHUB_EVENT_NAME='pull_request', DRAFT_PR='false', PR_BASE='main', PR_HEAD=head,
                   GITHUB_RUN_ID='123', DIVEMAC_READY_AT=str(now - 149), DIVEMAC_TOUR_READY_AT=str(now), GITHUB_RUN_ATTEMPT='1',
                   PR_REPOSITORY='owner/game', GITHUB_REPOSITORY='owner/game', DIVEMAC_PR_TOUR=head)
        for changes, active, expected in [
                ({}, [], True), ({'DIVEMAC_PR_TOUR': 'auto'}, [], True),
                ({'DIVEMAC_PR_TOUR': 'b' * 40}, [], False), ({'GITHUB_RUN_ATTEMPT': '2'}, [], False),
                ({'PR_REPOSITORY': 'fork/game'}, [], False), ({'DRAFT_PR': 'true'}, [], False),
                ({'DIVEMAC_TOUR_READY_AT': str(now-121), 'DIVEMAC_READY_AT': str(now)}, [], False),
                ({}, [{'id': 124, 'event': 'push', 'head_branch': 'main'}], False),
                ({'DIVEMAC_PR_TOUR': 'auto'}, [{'id': 122, 'event': 'pull_request', 'run_attempt': 1, 'head_sha': 'b'*40}], False),
                ({'DIVEMAC_PR_TOUR': 'auto'}, [{'id': 122, 'event': 'pull_request', 'run_attempt': 2, 'head_sha': 'b'*40}], True),
                ({}, [{'id': 122, 'event': 'pull_request', 'run_attempt': 2, 'head_sha': head}], True),
                ({}, [{'id': 122, 'event': 'pull_request', 'run_attempt': 1, 'head_sha': head}], False)]:
            with self.subTest(changes=changes, active=active), patch('subprocess.check_output', return_value=json.dumps(
                    {'total_count': len(active), 'workflow_runs': active})):
                self.assertEqual(tour_slot_available({**env, **changes}, now), expected)
        with patch('subprocess.check_output', side_effect=OSError):
            self.assertFalse(tour_slot_available(env, now))

    def test_update_uses_only_a_fresh_capable_main_guest_on_the_first_attempt(self):
        env = dict(GITHUB_EVENT_NAME='push', GITHUB_REF='refs/heads/main', GITHUB_RUN_ATTEMPT='1',
                   DIVEMAC_READY_AT='1796080000', DIVEMAC_UPDATE_READY_AT='1796080000', ALREADY_PUBLISHED='')
        with tempfile.TemporaryDirectory() as directory:
            output = Path(directory) / 'scope'
            for changes, expected in (({}, True), ({'DIVEMAC_UPDATE_READY_AT': ''}, False),
                                      ({'DIVEMAC_UPDATE_READY_AT': '1796079879'}, False),
                                      ({'DIVEMAC_READY_AT': '0'}, False), ({'ALREADY_PUBLISHED': 'true'}, False),
                                      ({'GITHUB_RUN_ATTEMPT': '2'}, False), ({'GITHUB_EVENT_NAME': 'pull_request'}, False)):
                output.write_text('')
                with (self.subTest(changes=changes), patch.dict(os.environ, {**env, **changes}, GITHUB_OUTPUT=str(output)),
                      patch.object(sys, 'argv', ['verification_scope.py']), patch('time.time', return_value=1796080000)):
                    main()
                    self.assertIn('divemac-update=' + str(expected).lower(), output.read_text().splitlines())

    def test_only_first_party_main_events_can_route_with_a_recent_heartbeat(self):
        now = 1796080000
        main = {'GITHUB_REF': 'refs/heads/main', 'GITHUB_EVENT_NAME': 'push'}
        for age, expected in ((0, True), (120, True), (121, False), (-1, False)):
            env = {**main, 'DIVEMAC_READY_AT': str(now - age)}
            self.assertEqual(divemac_ready(env, now), expected)
        self.assertFalse(divemac_ready(main, now))
        fresh = {**main, 'DIVEMAC_READY_AT': str(now)}
        self.assertTrue(divemac_ready({**fresh, 'GITHUB_EVENT_NAME': 'workflow_dispatch'}, now))
        self.assertFalse(divemac_ready({**fresh, 'GITHUB_EVENT_NAME': 'pull_request'}, now))
        self.assertFalse(divemac_ready({**fresh, 'GITHUB_REF': 'refs/heads/topic'}, now))


class VerificationScopeTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory()
        self.addCleanup(self.temporary.cleanup)
        self.root = Path(self.temporary.name)
        self.git('init', '-q')
        self.git('config', 'user.name', 'Fixture')
        self.git('config', 'user.email', 'fixture@example.invalid')
        self.commit('docs/start.md', 'initial')
        self.base = self.git('rev-parse', 'HEAD').strip()

    def runtime_required(self, base):
        return verification_plan('push', base, False, self.root)[0] != 'public'

    def test_ready_pr_selects_the_full_candidate_diff_against_its_base(self):
        def plan(base):
            return verification_plan('pull_request', base, False, self.root)

        self.commit('docs/start.md', 'changed')
        self.assertEqual(('public', 'full'), plan(self.base))
        self.commit('src/Rules.cs', 'runtime')
        self.assertEqual(('game', 'pr'), plan(self.base))
        self.assertEqual(('game', 'full'), plan(''))
        self.commit('Release.props', 'new release')
        self.commit('README.md', 'describe changes')
        self.assertEqual(('game', 'pr'), plan(self.base))
        self.commit('scripts/arena/stages/Garden.cs', 'scenery')
        self.assertEqual(('game', 'pr-scenery'), plan(self.base))
        self.commit('tools/packaging/verify-mac-archive.py', 'installation')
        self.assertEqual(('game', 'full'), plan(self.base))

    def test_post_release_desktop_fixtures_keep_native_checks_but_cannot_ship(self):
        def plan(base, event='push', published=True):
            return verification_plan(event, base, False, self.root, published=published, divemac=event != 'pull_request')

        for path in ('tests/Bomber.DesktopUpdate.GameTests/Program.cs',
                     'tests/Bomber.DesktopUpdate.Tests/DesktopFixtureCleanup.cs',
                     'tests/Bomber.Startup.Tests/Bomber.Startup.Tests.csproj', 'docs/verification.md'):
            self.commit(path, 'test')
        self.assertEqual(('desktop', 'full'), plan(self.base))
        self.assertEqual(('desktop', 'full'), plan(self.base, 'pull_request', False))
        for base in ('', '0' * 40, 'f' * 40):
            self.assertEqual(('game', 'wide'), plan(base))
        self.assertEqual(('game', 'wide'), plan(self.base, published=False))
        self.assertEqual(('game', 'wide'), plan(self.base, 'workflow_dispatch'))
        self.commit('src/Bomber.Client/Updates/Installer.cs', 'actual runtime')
        self.assertEqual(('game', 'wide'), plan(self.base))
        previous = self.git('rev-parse', 'HEAD').strip()
        self.git('mv', 'src/Bomber.Client/Updates/Installer.cs', 'tests/Bomber.Startup.Tests/Moved.cs')
        self.git('commit', '-qm', 'rename product code into tests')
        self.assertEqual(('game', 'wide'), plan(previous))

    def git(self, *args):
        return subprocess.check_output(['git', *args], cwd=self.root, stderr=subprocess.DEVNULL, text=True)

    def commit(self, name, text):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text)
        self.git('add', '.')
        self.git('commit', '-qm', 'fixture')

    def test_documentation_push_skips_runtime_but_manual_unknown_and_empty_ranges_do_not(self):
        self.assertTrue(self.runtime_required(self.base))
        self.commit('docs/start.md', 'changed')
        self.commit('README.md', 'documented')
        self.assertFalse(self.runtime_required(self.base))
        for base in ('', '0' * 40, 'a' * 40, 'HEAD~1', '--help'):
            with self.subTest(base=base):
                self.assertTrue(self.runtime_required(base))

    def test_multi_commit_push_with_source_change_requires_builds(self):
        self.commit('src/Program.cs', 'runtime')
        self.commit('docs/start.md', 'only the last commit is documentation')
        self.assertTrue(self.runtime_required(self.base))

    def test_renaming_source_into_docs_still_requires_builds(self):
        self.commit('src/Program.cs', 'code')
        base = self.git('rev-parse', 'HEAD').strip()
        self.git('mv', 'src/Program.cs', 'docs/Program.md')
        self.git('commit', '-qm', 'rename')
        self.assertTrue(self.runtime_required(base))

    def test_workflows_instructions_and_assets_require_builds(self):
        for name in ('.github/workflows/ci.yml', 'AGENTS.md', 'CLAUDE.md', 'docs/fixture.json', 'assets/art.md'):
            self.commit(name, 'changed')
            self.assertTrue(self.runtime_required(self.base), name)

    def test_workflow_scope_only_skips_trusted_jobs_while_pr_is_a_draft(self):
        scope = Path(__file__).with_name('verification_scope.py')
        output = self.root / 'workflow-output'
        for event, draft, expected in (
                ('pull_request', 'true', 'false'),
                ('pull_request', 'false', 'true'),
                ('workflow_dispatch', 'true', 'true'),
                ('push', 'true', 'true')):
            with self.subTest(event=event, draft=draft):
                env = dict(os.environ, GITHUB_EVENT_NAME=event, DRAFT_PR=draft, GITHUB_OUTPUT=str(output))
                output.write_text('')
                subprocess.run([sys.executable, str(scope)], env=env, check=True, capture_output=True)
                self.assertIn(f'runtime={expected}\n', output.read_text())

        workflow = scope.parents[2] / '.github/workflows/ci.yml'
        self.assertIn('ready_for_review', workflow.read_text())


if __name__ == '__main__':
    unittest.main()
