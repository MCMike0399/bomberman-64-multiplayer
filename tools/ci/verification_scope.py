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


def divemac_ready(environment, now):
    if environment.get('GITHUB_REF') != 'refs/heads/main' or environment.get('GITHUB_EVENT_NAME') not in (
            'push', 'workflow_dispatch'):
        return False
    stamp = environment.get('DIVEMAC_READY_AT', '')
    return bool(re.fullmatch(r'[0-9]{10}', stamp)) and 0 <= now - int(stamp) <= 120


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


def verification_plan(event, base, draft, tours, root=ROOT):
    paths = changed_paths(base, root) if event in ('pull_request', 'push') else None
    docs_only = paths and all(str(path) == 'README.md' or
                              path.parts[0] == 'docs' and path.suffix == '.md' for path in paths)
    runtime = not (event == 'pull_request' and draft or docs_only)
    release_change = paths is not None and PurePosixPath('Release.props') in paths
    full = event != 'pull_request' or tours or paths is None or release_change
    parts = list(mac_ci_parts(pull_request=event == 'pull_request')) if full else ['pr-smoke']
    slots = 3
    if event == 'pull_request':
        slots = 2 if release_change else 1
    return runtime, parts, slots


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--base', default='')
    args = parser.parse_args()
    # Dispatch is the explicit way to request every lane, regardless of the diff.
    event = os.environ.get('GITHUB_EVENT_NAME')
    draft = event == 'pull_request' and os.environ.get('DRAFT_PR') == 'true'
    required, parts, slots = verification_plan(event, args.base, draft, os.environ.get('CI_TOURS') == 'true')
    if os.environ.get('GITHUB_OUTPUT'):
        with open(os.environ['GITHUB_OUTPUT'], 'a') as stream:
            stream.write('runtime=' + str(required).lower() + '\n')
            stream.write(f'mac-slots={slots}\n')
            stream.write('mac-parts=' + json.dumps(parts) + '\n')
            stream.write('full-mac=' + str('tours-1' in parts).lower() + '\n')
            stream.write('divemac-ready=' + str(divemac_ready(os.environ, int(time.time()))).lower() + '\n')
    reason = 'required' if required else 'skipped (draft PR)' if draft else 'skipped (documentation only)'
    print('Trusted runtime verification: ' + reason)


if __name__ == '__main__':
    main()
