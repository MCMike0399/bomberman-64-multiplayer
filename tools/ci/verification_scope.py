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
    if (environment.get('GITHUB_EVENT_NAME') != 'pull_request' or environment.get('DRAFT_PR') != 'false'
            or environment.get('PR_BASE') != 'main' or not re.fullmatch('[0-9a-f]{40}', head)
            or environment.get('PR_REPOSITORY') != environment.get('GITHUB_REPOSITORY')
            or environment.get('DIVEMAC_PR_TOUR') not in ('auto', head)
            or environment.get('GITHUB_RUN_ATTEMPT') != '1' or not fresh_heartbeat(environment.get('DIVEMAC_TOUR_READY_AT', ''), now)):
        return False
    # An older active PR has first claim. Main takes priority regardless of run number.
    try:
        here = int(environment['GITHUB_RUN_ID'])
        for status in ('queued', 'in_progress', 'waiting', 'pending', 'requested'):
            page = json.loads(subprocess.check_output(
                ['gh', 'api', f'repos/{{owner}}/{{repo}}/actions/workflows/ci.yml/runs?status={status}&per_page=100'],
                text=True, timeout=5))
            if page['total_count'] > len(page['workflow_runs']):
                return False
            for run in page['workflow_runs']:
                if run['id'] == here:
                    continue
                if ((run['event'] in ('push', 'workflow_dispatch') and run['head_branch'] == 'main')
                        or (run['event'] == 'pull_request' and run['id'] < here
                            and (environment['DIVEMAC_PR_TOUR'] == 'auto' or run['head_sha'] == head))):
                    return False
    except (KeyError, ValueError, OSError, subprocess.SubprocessError):
        return False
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


def verification_plan(event, base, draft, root=ROOT):
    paths = changed_paths(base, root) if event in ('pull_request', 'push') else None
    docs_only = paths and all(str(path) == 'README.md' or
                              path.parts[0] == 'docs' and path.suffix == '.md' for path in paths)
    runtime = not (event == 'pull_request' and draft or docs_only)
    return runtime, list(mac_ci_parts(pull_request=event == 'pull_request'))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--base', default='')
    args = parser.parse_args()
    # Dispatch is the explicit way to request every lane, regardless of the diff.
    event = os.environ.get('GITHUB_EVENT_NAME')
    draft = event == 'pull_request' and os.environ.get('DRAFT_PR') == 'true'
    required, parts = verification_plan(event, args.base, draft)
    if os.environ.get('GITHUB_OUTPUT'):
        with open(os.environ['GITHUB_OUTPUT'], 'a') as stream:
            stream.write('runtime=' + str(required).lower() + '\n')
            stream.write('mac-parts=' + json.dumps(parts) + '\n')
            tour_ready = required and tour_slot_available(os.environ, int(time.time()))
            stream.write('divemac-tour=' + str(tour_ready).lower() + '\n')
            stream.write('divemac-ready=' + str(divemac_ready(os.environ, int(time.time()))).lower() + '\n')
    reason = 'required' if required else 'skipped (draft PR)' if draft else 'skipped (documentation only)'
    print('Trusted runtime verification: ' + reason)


if __name__ == '__main__':
    main()
