#!/usr/bin/env python3
"""Pair one source's Verification and GPU qualification runs for automatic promotion.

Publish verified update fires when either workflow completes on main. A patch needs only its
Verification run. A major/minor also needs a qualification of the same source that produced both
release-gate artifacts; whichever run finishes second finds the other and promotes. promote_release
--check-only --automatic still validates both runs, the policy and the current main tip."""
import json
import os
import sys
from pathlib import Path

import desktop_packages
import gpu_release_gates
from gpu_select import title_run
from promote_release import gh

VERIFICATION = '.github/workflows/ci.yml'
QUALIFICATION = '.github/workflows/gpu-qualification.yml'


def qualified(repository, run_id):
    pages = json.loads(gh('api', f'repos/{repository}/actions/runs/{run_id}/artifacts?per_page=100', '--paginate', '--slurp'))
    names = {item['name'] for page in pages for item in page['artifacts'] if not item.get('expired')}
    return all(gpu_release_gates.artifact_name(target) in names for target in desktop_packages.TARGETS)


def successful(repository, workflow, revision):
    """Newest-first successful trusted main runs of one workflow for exactly this source."""
    data = json.loads(gh('api', f'repos/{repository}/actions/workflows/{Path(workflow).name}/runs'
                                f'?head_sha={revision}&branch=main&status=success&per_page=50'))
    runs = [run for run in data.get('workflow_runs', []) if run.get('head_sha') == revision and run.get('path') == workflow and
            run.get('head_repository', {}).get('full_name') == repository and run.get('event') in ('push', 'workflow_dispatch')]
    return sorted(runs, key=lambda run: run['created_at'], reverse=True)


def pair(repository, trigger):
    """Return (verification_run_id, gpu_run_id or '', reason). An empty verification ID means wait.
    A qualification's receipts bind the bytes of the Verification run named in its title, so only that
    exact pair promotes."""
    revision = trigger['head_sha']
    if trigger.get('path') == QUALIFICATION:
        if not qualified(repository, trigger['id']):
            return '', '', 'This qualification run selected no lanes; nothing to promote'
        tested = title_run(trigger.get('display_title'))
        runs = [run for run in successful(repository, VERIFICATION, revision) if str(run['id']) == tested]
        if not runs:
            return '', '', f'Verification {tested} of this source has not succeeded yet; its completion promotes'
        return tested, str(trigger['id']), 'Verification and GPU qualification both passed'
    if trigger.get('path') != VERIFICATION:
        raise ValueError('Unexpected triggering workflow: ' + str(trigger.get('path')))
    gpu = next((str(run['id']) for run in successful(repository, QUALIFICATION, revision)
                if title_run(run.get('display_title')) == str(trigger['id']) and qualified(repository, run['id'])), '')
    return str(trigger['id']), gpu, 'Verification passed' + (' with its GPU qualification' if gpu else '')


def main():
    repository, trigger_id = os.environ['GITHUB_REPOSITORY'], os.environ['TRIGGER_RUN']
    trigger = json.loads(gh('api', f'repos/{repository}/actions/runs/{trigger_id}'))
    verification, gpu, reason = pair(repository, trigger)
    print(reason)
    with open(os.environ['GITHUB_OUTPUT'], 'a') as output:
        output.write(f'run_id={verification}\ngpu_run_id={gpu}\n')
    with open(os.environ['GITHUB_STEP_SUMMARY'], 'a') as summary:
        summary.write(reason + '.\n')


if __name__ == '__main__':
    sys.exit(main())
