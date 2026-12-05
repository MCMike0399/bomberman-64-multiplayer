"""Exercise documentation filtering against real Git push ranges, including renames."""
from pathlib import Path
import os
import subprocess
import sys
import tempfile
import unittest

from verification_scope import divemac_ready, verification_plan


class DiveMacRoutingTests(unittest.TestCase):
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
        return verification_plan('push', base, False, False, self.root)[0]

    def test_ready_pr_selects_the_full_candidate_diff_against_its_base(self):
        def plan(base, tours=False):
            return verification_plan('pull_request', base, False, tours, self.root)

        self.commit('docs/start.md', 'changed')
        self.assertFalse(plan(self.base)[0])
        self.commit('src/Rules.cs', 'runtime')
        self.assertEqual((True, ['pr-smoke'], 1), plan(self.base))
        all_parts = ['other-cases', 'tours-1', 'tours-2']
        self.assertEqual((True, all_parts, 1), plan(self.base, tours=True))
        self.assertEqual((True, all_parts, 1), plan(''))
        self.commit('Release.props', 'new release')
        self.commit('README.md', 'describe changes')
        self.assertEqual((True, all_parts, 2), plan(self.base))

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
