#!/usr/bin/env python3
"""Pair one source's Verification and GPU qualification runs for automatic promotion.

A patch needs only Verification. A major/minor can wait for its already-started GPU run because
a bot-dispatched qualification may not create a second workflow_run event. The protected promotion
still validates both completed runs, the release policy and the current main tip."""
import json
import os
import sys
import time
from pathlib import Path

import desktop_packages
import gpu_release_gates
import release_gpu_policy
from gpu_select import RUNNING, title_run
from promote_release import current_main, gh
from release_identity import check_exports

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


def await_qualification(repository, verification, version, *, clock=time.monotonic, sleep=time.sleep):
    """Read only the already-started campaign bound to this Verification's artifacts."""
    revision = verification['head_sha']
    run_id = str(verification['id'])
    base = f'repos/{repository}/actions'
    path = f'{base}/workflows/gpu-qualification.yml/runs?head_sha={revision}&branch=main&per_page=50'

    def matches(run):
        return (run.get('path') == QUALIFICATION and run.get('head_sha') == revision and
                run.get('head_branch') == 'main' and run.get('event') == 'workflow_dispatch' and
                (run.get('head_repository') or {}).get('full_name') == repository and
                title_run(run.get('display_title')) == run_id)

    runs = json.loads(gh('api', path))['workflow_runs']
    run = next((candidate for candidate in runs if matches(candidate) and
                (candidate['status'] in RUNNING or candidate.get('conclusion') == 'success')), None)
    if run is None:
        return ''
    previous = release_gpu_policy.latest_stable(repository, gh)
    if previous and release_gpu_policy.version(version) <= release_gpu_policy.version(previous):
        return ''
    policy = release_gpu_policy.decide(previous, version, override=release_gpu_policy.configured_override())
    if not policy['requiresGpu']:
        return ''

    gpu_id = str(run['id'])
    print(f'Awaiting GPU qualification {gpu_id} for Verification {run_id}', flush=True)
    deadline = clock() + 60 * 60
    waiting_for_artifacts = False
    while True:
        if current_main(repository) != revision:
            return ''
        if str(run.get('id')) != gpu_id or not matches(run):
            raise RuntimeError('GPU qualification no longer identifies the expected campaign')
        if run['status'] == 'completed':
            if run.get('conclusion') != 'success':
                raise RuntimeError(f"GPU qualification {gpu_id} ended with {run.get('conclusion')}")
            if qualified(repository, gpu_id):
                return gpu_id
            # The artifact list can lag successful completion; bound that wait separately.
            deadline = min(deadline, clock() + 60) if not waiting_for_artifacts else deadline
            waiting_for_artifacts = True
        if clock() >= deadline:
            raise RuntimeError(f'GPU qualification {gpu_id} did not provide both receipts in time')
        sleep(30)
        run = json.loads(gh('api', f'{base}/runs/{gpu_id}'))


def main():
    repository, trigger_id = os.environ['GITHUB_REPOSITORY'], os.environ['TRIGGER_RUN']
    trigger = json.loads(gh('api', f'repos/{repository}/actions/runs/{trigger_id}'))
    verification, gpu, reason = pair(repository, trigger)
    if verification and not gpu and trigger.get('path') == VERIFICATION:
        gpu = await_qualification(repository, trigger, check_exports()['version'])
        if gpu:
            reason = f'Verification and GPU qualification {gpu} both passed'
    print(reason)
    with open(os.environ['GITHUB_OUTPUT'], 'a') as output:
        output.write(f'run_id={verification}\ngpu_run_id={gpu}\n')
    with open(os.environ['GITHUB_STEP_SUMMARY'], 'a') as summary:
        summary.write(reason + '.\n')


if __name__ == '__main__':
    sys.exit(main())
