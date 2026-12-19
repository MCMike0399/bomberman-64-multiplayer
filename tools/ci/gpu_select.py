#!/usr/bin/env python3
"""Select both workstation GPU lanes for one exact, successful current-main Verification run.

Windows (VM `blast-wingpu` on the passed-through GPU1) and Linux (container on the host GPU) are
qualified together in one gpu-qualification run; promotion requires both receipts from that run.
Early start (2026-11-29): Verification dispatches this workflow with early=true as soon as the GPU
inputs (both desktop packages, both player downloads and the server) exist, instead of waiting for
every hosted lane. Only versions whose release policy requires real GPUs (major/minor) are started
that way. The lanes then run beside the rest of Verification, and finalization binds receipts only
after that same Verification run has succeeded (reruns of failed hosted jobs included). A manual
dispatch may still qualify any complete, successful current-main run.

Dedupe protects the gate: each selected run retains its (version, render fingerprint, source) key.
Promotion needs receipts for the exact source, so only attempts on the same source count. A passing
attempt is not requalified; an attempt still running blocks another; a failed or cancelled attempt is
never retried automatically, and a manual retry must name that run as diagnosed.
"""
import datetime
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import time

import release_gpu_policy
import release_identity
import render_fingerprint

REPOSITORY = 'MCMike0399/bomberman-64-multiplayer'
BASE = f'repos/{REPOSITORY}/actions/'
CAMPAIGN_HOURS = 6
KEY_ARTIFACT = 'gpu-qualification-key'
KEY_FILE = 'gpu-qualification-key.json'
REQUIRED_ARTIFACTS = {'Blast-Circuit-server-dotnet10', 'Blast-Circuit-macos-arm64-ad-hoc', 'Blast-Circuit-macos-arm64-regression',
                      'managed-receipts', 'headless-receipts', 'release-gate-startup', 'release-gate-update', 'release-gate-crossplay',
                      'native-contract-comparison',
                      *(f'Blast-Circuit-{target}' + suffix for target in ('windows-x64', 'linux-x64') for suffix in ('', '-download', '-native', '-smoke'))}
# What the two workstation lanes actually consume; Verification uploads these by about minute 6.
GPU_INPUTS = {'Blast-Circuit-server-dotnet10', *(f'Blast-Circuit-{target}' + suffix for target in ('windows-x64', 'linux-x64') for suffix in ('', '-download'))}
RUNNING = ('queued', 'in_progress', 'waiting', 'requested', 'pending')


def eligible(run, source, early=False):
    """Trusted main Verification for this source; early also accepts it while it is still running."""
    trusted = (run.get('head_repository', {}).get('full_name') == REPOSITORY and run.get('head_sha') == source and
               run.get('head_branch') == 'main' and run.get('path') == '.github/workflows/ci.yml' and
               run.get('event') in ('push', 'workflow_dispatch'))
    passed = run.get('status') == 'completed' and run.get('conclusion') == 'success'
    return trusted and (passed or early and run.get('status') in RUNNING)


def complete_artifacts(artifacts, required=REQUIRED_ARTIFACTS):
    names = {row['name'] for row in artifacts if not row.get('expired')}
    return required <= names


def select(event, run, source, checkout, artifacts, policy=None, early=False):
    """Return (approved, reason). `policy` is only consulted for automatic (early) runs."""
    if checkout != source:
        return False, 'Superseded checkout; only current main can qualify'
    if event != 'workflow_dispatch':
        return False, 'Unsupported trigger'
    if not eligible(run, source, early):
        return False, 'Superseded, failed or untrusted Verification'
    if not complete_artifacts(artifacts, GPU_INPUTS if early else REQUIRED_ARTIFACTS):
        return False, 'Incomplete native artifact set; docs-only or skipped lanes cannot supply GPU inputs'
    if early:
        if policy is None or not policy.get('requiresGpu'):
            return False, 'Patch uses free functional/package gates; dispatch manually to qualify anyway'
        return True, 'Major/minor qualification on the workstation, started beside Verification'
    return True, 'Explicit workstation qualification'


def key(version, fingerprint, source, verification_run=None):
    if not version or len(fingerprint or '') != 64 or not re.fullmatch('[0-9a-f]{40}', source or ''):
        raise ValueError('Qualification key requires a release version, render fingerprint and source SHA')
    row = {'schemaVersion': 1, 'version': version, 'renderFingerprint': fingerprint, 'source': source}
    if verification_run:
        row['verificationRun'] = str(verification_run)
    return row


def title_run(title):
    """The Verification run a qualification is tied to, from its run-name."""
    match = re.fullmatch(r'GPU qualification of Verification ([1-9][0-9]*)', title or '')
    return match.group(1) if match else None


def dedupe(attempts, wanted, automatic, diagnosed=''):
    """attempts: newest-first [{'id','status','conclusion','key'}] of earlier selected runs. None means allowed."""
    fields = ('version', 'renderFingerprint', 'source')
    same = [run for run in attempts if {k: run['key'].get(k) for k in fields} == {k: wanted[k] for k in fields}]
    # A cancelled attempt tied to another Verification run (superseded, or replaced by a rerun) proves
    # nothing about this one and must not block its qualification.
    same = [run for run in same if not (run['status'] == 'completed' and run.get('conclusion') == 'cancelled' and
                                        run['key'].get('verificationRun') != wanted.get('verificationRun'))]
    if any(run['status'] == 'completed' and run.get('conclusion') == 'success' for run in same):
        return 'A passing qualification already exists for this version and render fingerprint'
    if any(run['status'] != 'completed' for run in same):
        return 'A qualification for this version and render fingerprint is still running'
    if same and automatic:
        return 'Automatic qualification already attempted for this version and render fingerprint; a failure needs diagnosis and an operator dispatch'
    if same and str(same[0]['id']) != str(diagnosed):
        return f"Previous attempt {same[0]['id']} ended {same[0].get('conclusion')}; dispatch with diagnosed-failure-run={same[0]['id']} after diagnosis"
    return None


def attempts(current, gh, download):
    """Earlier selected runs (newest first) that retained a qualification key."""
    runs = [run for page in gh(BASE + 'workflows/gpu-qualification.yml/runs?per_page=100') for run in page['workflow_runs']
            if str(run['id']) != str(current)]
    runs.sort(key=lambda run: run['created_at'], reverse=True)
    rows = []
    for run in runs:
        names = {item['name'] for page in gh(BASE + f"runs/{run['id']}/artifacts?per_page=100") for item in page['artifacts']
                 if not item.get('expired')}
        if KEY_ARTIFACT in names:
            rows.append({'id': run['id'], 'status': run['status'], 'conclusion': run.get('conclusion'),
                         'key': download(run['id'], KEY_ARTIFACT, KEY_FILE)})
    return rows


def _download(identity, artifact, filename):
    with tempfile.TemporaryDirectory() as directory:
        subprocess.check_call(['gh', 'run', 'download', str(identity), '--repo', REPOSITORY, '-n', artifact, '-D', directory], timeout=300)
        path = next(Path(directory).rglob(filename), None)
        if path is None:
            raise FileNotFoundError(f'{artifact} of run {identity} lacks {filename}')
        return json.loads(path.read_text())


def verify_inputs(run_id, payload, fetch, early=False):
    """Runner-side recheck (no gh CLI needed): the named Verification is still this exact trusted main run."""
    if not str(run_id).isdigit() or not re.fullmatch('[0-9a-f]{40}', payload or ''):
        raise SystemExit('An exact Verification run and payload SHA are required')
    if not eligible(fetch(f'repos/{REPOSITORY}/actions/runs/{run_id}'), payload, early):
        raise SystemExit('Verification run is not this exact successful (or, early, still running) trusted main payload')
    return True


def active_or_passed(runs, source, verification_run, qualified):
    """A qualification of this Verification run that is still queued/running or passed with both receipts.
    Dispatching again would cancel it (early runs cancel in-progress ones) or repeat a pass. Runs tied to
    another Verification of the same source do not count: their receipts bind that run's bytes."""
    for run in runs:
        if (run.get('head_sha') != source or run.get('path') != '.github/workflows/gpu-qualification.yml' or
                title_run(run.get('display_title')) != str(verification_run)):
            continue
        if run.get('status') in RUNNING or run.get('status') == 'completed' and run.get('conclusion') == 'success' and qualified(run['id']):
            return run['id']
    return None


def await_verification(run_id, payload, fetch, deadline, sleep=time.sleep, clock=time.monotonic, main_sha=None):
    """Finalization: an early qualification binds receipts only after its Verification run succeeds.
    A failed attempt is not final while an operator may rerun its failed jobs, so wait to the deadline."""
    while True:
        run = fetch(f'repos/{REPOSITORY}/actions/runs/{run_id}')
        if not eligible(dict(run, status='completed', conclusion='success'), payload):
            raise SystemExit('Verification run is not this exact trusted main payload')
        if main_sha is not None and main_sha() != payload:
            raise SystemExit('Main moved past this source; its qualification can no longer be promoted')
        if eligible(run, payload):
            return run
        if clock() >= deadline:
            raise SystemExit(f"Verification run {run_id} did not succeed in time (status {run.get('status')}, conclusion {run.get('conclusion')})")
        sleep(30)


def rest(path):
    import urllib.request
    request = urllib.request.Request('https://api.github.com/' + path, headers={
        'Accept': 'application/vnd.github+json', 'Authorization': 'Bearer ' + os.environ['GH_TOKEN'],
        'X-GitHub-Api-Version': '2022-11-28'})
    with urllib.request.urlopen(request, timeout=60) as response:
        return json.load(response)


def main(argv=None):
    import argparse
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--verify-inputs', action='store_true',
                        help='On a GPU runner: recheck VERIFICATION_RUN against PAYLOAD through the REST API (GH_TOKEN)')
    parser.add_argument('--await-verification', type=int, metavar='MINUTES',
                        help='Finalization: wait up to MINUTES for VERIFICATION_RUN (PAYLOAD) to succeed')
    parser.add_argument('--dispatch', action='store_true',
                        help='From Verification: start an early qualification of this run when the release policy requires real GPUs')
    options = parser.parse_args(argv)
    early = os.environ.get('EARLY') == 'true'
    if options.verify_inputs:
        verify_inputs(os.environ.get('VERIFICATION_RUN', ''), os.environ.get('PAYLOAD', ''), rest, early)
        print('Verification inputs match the exact trusted main payload')
        return
    if options.await_verification is not None:
        await_verification(os.environ.get('VERIFICATION_RUN', ''), os.environ.get('PAYLOAD', ''), rest,
                           time.monotonic() + 60 * options.await_verification,
                           main_sha=lambda: rest(f'repos/{REPOSITORY}/git/ref/heads/main')['object']['sha'])
        print('Verification run succeeded for the exact payload')
        return
    def gh(*args):
        # Transient read failures are retried; a dispatch is never repeated (a second run would cancel the first).
        for attempt in range(1 if args[:1] == ('workflow',) else 3):
            try:
                return subprocess.check_output(['gh', *args], text=True, timeout=120)
            except (subprocess.CalledProcessError, subprocess.TimeoutExpired):
                if attempt == 2:
                    raise
                time.sleep(10 * (attempt + 1))
    def pages(path):
        return json.loads(gh('api', path, '--paginate', '--slurp'))
    event = os.environ.get('GITHUB_EVENT_NAME', '')
    run_id = os.environ.get('VERIFICATION_RUN', '')
    if not run_id.isdigit():
        raise SystemExit('An exact Verification run is required')
    source = json.loads(gh('api', f'repos/{REPOSITORY}/git/ref/heads/main'))['object']['sha']
    checkout = subprocess.check_output(['git', 'rev-parse', 'HEAD'], text=True).strip()
    def policy():
        try:
            return release_gpu_policy.derive(REPOSITORY, release_identity.check_exports()['version'], gh)
        except ValueError as error:
            return {'requiresGpu': False, 'error': str(error)}
    if options.dispatch:
        # Runs inside Verification itself, so the run is this checkout's own; only policy and main decide.
        def qualified(identity):
            names = {item['name'] for page in pages(f'repos/{REPOSITORY}/actions/runs/{identity}/artifacts?per_page=100')
                     for item in page['artifacts'] if not item.get('expired')}
            return {'release-gate-gpu-windows-x64', 'release-gate-gpu-linux-x64'} <= names
        existing = None
        if checkout == source:
            runs = json.loads(gh('api', f'repos/{REPOSITORY}/actions/workflows/gpu-qualification.yml/runs?head_sha={source}&per_page=50'))
            existing = active_or_passed(runs.get('workflow_runs', []), source, run_id, qualified)
        if checkout != source:
            reason = 'Superseded checkout; the newer main Verification starts its own qualification'
        elif existing:
            reason = f'Qualification run {existing} already covers this source'
        elif not policy().get('requiresGpu'):
            reason = 'Patch release: no real-GPU qualification required'
        else:
            gh('workflow', 'run', 'gpu-qualification.yml', '--repo', REPOSITORY, '--ref', 'main',
               '-f', 'verification-run-id=' + run_id, '-f', 'early=true')
            reason = 'Started the workstation GPU qualification beside this Verification'
        with Path(os.environ['GITHUB_STEP_SUMMARY']).open('a') as summary:
            summary.write(reason + '.\n')
        print(reason)
        return
    run = json.loads(gh('api', f'repos/{REPOSITORY}/actions/runs/{run_id}'))
    artifacts = [item for page in pages(f'repos/{REPOSITORY}/actions/runs/{run_id}/artifacts?per_page=100') for item in page['artifacts']]
    approved, reason = select(event, run, source, checkout, artifacts, policy() if early else None, early)
    if approved:
        wanted = key(release_identity.check_exports()['version'], render_fingerprint.calculate()['sha256'], source, run_id)
        refusal = dedupe(attempts(os.environ.get('GITHUB_RUN_ID', ''), pages, _download), wanted,
                         early, os.environ.get('DIAGNOSED_FAILURE_RUN', ''))
        if refusal:
            approved, reason = False, refusal
        else:
            path = Path('artifacts') / KEY_FILE
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(json.dumps(wanted, indent=2) + '\n')
    expiry = (datetime.datetime.now(datetime.timezone.utc) + datetime.timedelta(hours=CAMPAIGN_HOURS)).replace(microsecond=0)
    from gpu_linux import ADAPTERS, select_hosts
    hosts = select_hosts(os.environ.get('LINUX_HOST', ''), os.environ.get('DEFAULT_LINUX_HOST', ''))
    outputs = {'linux-hosts': json.dumps(hosts), 'linux-adapters': json.dumps(ADAPTERS),
               'split': str(len(hosts) == 2).lower(),
               'run': str(approved).lower(), 'source': source, 'verification-run-id': run_id,
               'expiry': expiry.isoformat().replace('+00:00', 'Z')}
    with Path(os.environ['GITHUB_OUTPUT']).open('a') as output:
        for name, value in outputs.items():
            output.write(name + '=' + value + '\n')
    with Path(os.environ['GITHUB_STEP_SUMMARY']).open('a') as summary:
        summary.write(f'Workstation GPU selection (Windows VM and Linux): {reason}. Source `{source}`, Verification `{run_id}`, '
                      f'fixed campaign expiry `{outputs["expiry"]}`.\n')
    print(reason)


if __name__ == '__main__':
    main()
