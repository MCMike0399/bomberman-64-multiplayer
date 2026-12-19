#!/usr/bin/env python3
"""Select trusted runtime verification for ready PRs and main changes."""
import argparse
import json
import os
from pathlib import Path, PurePosixPath
import re
import subprocess
import time

from desktop_validation import mac_ci_parts

ROOT = Path(__file__).resolve().parents[2]


def fresh_heartbeat(stamp, now):
    return bool(re.fullmatch(r'[0-9]{10}', stamp)) and 0 <= now - int(stamp) <= 120


def divemac_ready(environment, now):
    return (environment.get('GITHUB_REF') == 'refs/heads/main'
            and environment.get('GITHUB_EVENT_NAME') in ('push', 'workflow_dispatch')
            and fresh_heartbeat(environment.get('DIVEMAC_READY_AT', ''), now))


def tour_slot_available(environment, now):
    head = environment.get('PR_HEAD', '')
    if environment.get('GITHUB_EVENT_NAME') != 'pull_request':
        return False

    def hosted(reason):
        print(f'Mac tours: hosted ({reason}).')
        return False

    if (environment.get('DRAFT_PR') != 'false' or environment.get('PR_BASE') != 'main'
            or not re.fullmatch('[0-9a-f]{40}', head)
            or environment.get('PR_REPOSITORY') != environment.get('GITHUB_REPOSITORY')):
        return hosted('requires a ready same-repository PR to main')
    if environment.get('DIVEMAC_PR_TOUR') not in ('auto', head):
        return hosted('controller disabled or pilot head differs')
    if environment.get('GITHUB_RUN_ATTEMPT') != '1':
        return hosted('rerun')
    if not fresh_heartbeat(environment.get('DIVEMAC_TOUR_READY_AT', ''), now):
        return hosted('tour heartbeat missing or stale')

    status = 'run identity'
    try:
        here = int(environment['GITHUB_RUN_ID'])
        for status in ('queued', 'in_progress', 'waiting', 'pending', 'requested'):
            page = json.loads(subprocess.check_output(
                ['gh', 'api', f'repos/{{owner}}/{{repo}}/actions/workflows/ci.yml/runs?status={status}&per_page=100'],
                text=True, timeout=5))
            if page['total_count'] > len(page['workflow_runs']):
                return hosted(f"incomplete {status} listing, {len(page['workflow_runs'])} of {page['total_count']} runs")
            for run in page['workflow_runs']:
                if run['id'] == here:
                    continue
                if run['event'] in ('push', 'workflow_dispatch') and run['head_branch'] == 'main':
                    return hosted(f"main run {run['id']} is {status}")
                if (run['event'] != 'pull_request' or run['id'] > here or run['run_attempt'] != 1
                        or environment['DIVEMAC_PR_TOUR'] not in ('auto', run['head_sha'])):
                    continue
                # Verification cancels the previous run for this merge ref. Its old
                # head can still appear in Actions listings after the replacement starts.
                pulls = run.get('pull_requests') or []
                if (len(pulls) == 1 and run['head_sha'] != head
                        and environment.get('GITHUB_REF') == f"refs/pull/{pulls[0]['number']}/merge"):
                    print(f"Mac tours: ignoring superseded run {run['id']} ({status}).")
                    continue
                return hosted(f"earlier PR run {run['id']} is {status}")
    except (KeyError, ValueError, OSError, subprocess.SubprocessError) as error:
        return hosted(f'{status} lookup failed, {type(error).__name__}')
    print('Mac tours: DiveMac selected for tours-1.')
    return True


def changed_paths(base, root):
    if not re.fullmatch(r'[0-9a-f]{40}', base) or base == '0' * 40:
        return None
    try:
        subprocess.run(['git', 'merge-base', '--is-ancestor', base, 'HEAD'], cwd=root,
                       check=True, capture_output=True, timeout=10)
        changed = subprocess.check_output(['git', 'diff', '--no-renames', '--name-only', '-z', base, 'HEAD'],
                                          cwd=root, timeout=10).decode().split('\0')
    except (subprocess.SubprocessError, OSError, UnicodeError):
        return None
    return [PurePosixPath(name) for name in changed if name] or None


DESKTOP_FIXTURES = {'Bomber.Startup.Tests', 'Bomber.DesktopUpdate.Tests', 'Bomber.DesktopUpdate.GameTests'}


def desktop_fixture(path):
    return (len(path.parts) == 3 and path.parts[0] == 'tests' and path.parts[1] in DESKTOP_FIXTURES
            and path.suffix in ('.cs', '.csproj'))


def verification_plan(event, base, draft, root=ROOT, *, published=False, divemac=False):
    """Return the jobs to start and the installed Mac coverage for this exact range."""
    if event == 'pull_request' and draft:
        return 'public', 'full'
    paths = changed_paths(base, root) if event in ('pull_request', 'push') else None
    if paths:
        code = [p for p in paths if not (str(p) == 'README.md' or p.parts[0] == 'docs' and p.suffix == '.md')]
        if not code:
            return 'public', 'full'
        if (event == 'pull_request' or published) and all(map(desktop_fixture, code)):
            return 'desktop', 'full'
        if event == 'pull_request':
            # Keep exhaustive pre-merge checks on changes to the catalog, installation
            # and test selection itself. A release bump alone needs no second full tour.
            names = {str(path) for path in code}
            if names & {'assets/testing/scenarios.json', 'tools/ci/verification_scope.py',
                        'scripts/testing/journeys/menus/GraphicsSettingsPlaytest.cs'} or any(
                    name.startswith(('tools/packaging/', 'tools/playtest/')) for name in names):
                return 'game', 'full'
            scenery = any(name.startswith(('scripts/arena/stages/', 'scripts/testing/journeys/stages/',
                                           'src/Bomber.Game/Simulation/Stages/')) for name in names)
            return 'game', 'pr-scenery' if scenery else 'pr'
    return 'game', 'wide' if divemac else 'full'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--base', default='')
    args = parser.parse_args()
    # Dispatch is the explicit way to request every lane, regardless of the diff.
    event = os.environ.get('GITHUB_EVENT_NAME')
    draft = event == 'pull_request' and os.environ.get('DRAFT_PR') == 'true'
    now = int(time.time())
    ready = divemac_ready(os.environ, now)
    scope, layout = verification_plan(event, args.base, draft,
                                      published=os.environ.get('ALREADY_PUBLISHED') == 'true', divemac=ready)
    tour_ready = scope == 'game' and tour_slot_available(os.environ, now)
    update_ready = (ready and scope == 'game' and os.environ.get('GITHUB_RUN_ATTEMPT') == '1'
                    and os.environ.get('ALREADY_PUBLISHED') != 'true'
                    and fresh_heartbeat(os.environ.get('DIVEMAC_UPDATE_READY_AT', ''), now))
    if tour_ready and layout == 'full':
        layout = 'wide'
    main_game = scope == 'game' and event in ('push', 'workflow_dispatch') and os.environ.get('GITHUB_REF') == 'refs/heads/main'
    if main_game and not ready:
        layout = 'hosted'
    parts = list(mac_ci_parts(pull_request=event == 'pull_request', layout=layout))
    # Keep the fifth hosted slot available for crossplay and serialize Tart guests.
    later = {'tours-3', 'tours-4'} if main_game else set()
    immediate = [part for part in parts if part not in later]
    if os.environ.get('GITHUB_OUTPUT'):
        with open(os.environ['GITHUB_OUTPUT'], 'a') as stream:
            stream.write('runtime=' + str(scope != 'public').lower() + '\n')
            stream.write('game=' + str(scope == 'game').lower() + '\n')
            stream.write('mac-layout=' + layout + '\n')
            stream.write('mac-delayed=' + str(bool(later)).lower() + '\n')
            stream.write('mac-immediate=' + json.dumps(immediate) + '\n')
            stream.write('mac-parts=' + json.dumps(parts) + '\n')
            stream.write('divemac-tour=' + str(tour_ready).lower() + '\n')
            stream.write('divemac-update=' + str(update_ready).lower() + '\n')
            stream.write('divemac-ready=' + str(ready).lower() + '\n')
    print(f'Verification scope: {scope}. Mac regression: {layout if scope == "game" else "skipped"}.')


if __name__ == '__main__':
    main()
