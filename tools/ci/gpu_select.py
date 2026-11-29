#!/usr/bin/env python3
"""Select both workstation GPU lanes for one exact, successful current-main Verification run.

Windows (VM `blast-wingpu` on the passed-through GPU1) and Linux (container on the host GPU) are
qualified together in one gpu-qualification run; promotion requires both receipts from that run.
Automatic runs (after Verification) qualify only versions whose release policy requires real
GPUs (major/minor). A manual dispatch may qualify any complete current-main run. The workstation
is owned hardware, so there is no spend ledger, paid hold or approval plan.

Dedupe (kept from the retired paid builder because it protects the gate, not a budget): each
selected run retains its (version, render fingerprint) key. A passing key is not requalified for
the same source; an attempt still running blocks another; a failed or cancelled attempt is never
retried automatically, and a manual retry must name that run as diagnosed.
"""
import datetime
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile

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


def eligible(run, source):
    return (run.get('head_repository', {}).get('full_name') == REPOSITORY and run.get('head_sha') == source and
            run.get('head_branch') == 'main' and run.get('path') == '.github/workflows/ci.yml' and
            run.get('event') in ('push', 'workflow_dispatch') and run.get('status') == 'completed' and run.get('conclusion') == 'success')


def complete_artifacts(artifacts):
    names = {row['name'] for row in artifacts if not row.get('expired')}
    return REQUIRED_ARTIFACTS <= names


def select(event, run, source, checkout, artifacts, policy=None):
    """Return (approved, reason). `policy` is only consulted for automatic runs."""
    if checkout != source:
        return False, 'Superseded checkout; only current main can qualify'
    if not eligible(run, source):
        return False, 'Superseded or untrusted Verification'
    if not complete_artifacts(artifacts):
        return False, 'Incomplete native artifact set; docs-only or skipped lanes cannot supply GPU inputs'
    if event == 'workflow_run':
        if policy is None or not policy.get('requiresGpu'):
            return False, 'Patch uses free functional/package gates; dispatch manually to qualify anyway'
        return True, 'Major/minor qualification on the workstation'
    if event == 'workflow_dispatch':
        return True, 'Explicit workstation qualification'
    return False, 'Unsupported trigger'


def key(version, fingerprint, source):
    if not version or len(fingerprint or '') != 64 or not re.fullmatch('[0-9a-f]{40}', source or ''):
        raise ValueError('Qualification key requires a release version, render fingerprint and source SHA')
    return {'schemaVersion': 1, 'version': version, 'renderFingerprint': fingerprint, 'source': source}


def dedupe(attempts, wanted, automatic, diagnosed=''):
    """attempts: newest-first [{'id','status','conclusion','key'}] of earlier selected runs. None means allowed."""
    same = [run for run in attempts if {k: run['key'].get(k) for k in ('version', 'renderFingerprint')} ==
            {k: wanted[k] for k in ('version', 'renderFingerprint')}]
    if not automatic:
        # A manual dispatch may qualify a different verified main; promotion needs receipts for the exact source.
        same = [run for run in same if not (run['status'] == 'completed' and run.get('conclusion') == 'success' and
                                            run['key'].get('source') != wanted['source'])]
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


def verify_inputs(run_id, payload, fetch):
    """Runner-side recheck (no gh CLI needed): the named Verification is still this exact trusted main run."""
    if not str(run_id).isdigit() or not re.fullmatch('[0-9a-f]{40}', payload or ''):
        raise SystemExit('An exact Verification run and payload SHA are required')
    if not eligible(fetch(f'repos/{REPOSITORY}/actions/runs/{run_id}'), payload):
        raise SystemExit('Verification run is not this exact successful trusted main payload')
    return True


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
    if parser.parse_args(argv).verify_inputs:
        verify_inputs(os.environ.get('VERIFICATION_RUN', ''), os.environ.get('PAYLOAD', ''), rest)
        print('Verification inputs match the exact trusted main payload')
        return
    def gh(*args):
        return subprocess.check_output(['gh', *args], text=True, timeout=120)
    def pages(path):
        return json.loads(gh('api', path, '--paginate', '--slurp'))
    event = os.environ.get('GITHUB_EVENT_NAME', '')
    run_id = os.environ.get('VERIFICATION_RUN', '')
    if not run_id.isdigit():
        raise SystemExit('An exact successful Verification run is required')
    source = json.loads(gh('api', f'repos/{REPOSITORY}/git/ref/heads/main'))['object']['sha']
    checkout = subprocess.check_output(['git', 'rev-parse', 'HEAD'], text=True).strip()
    run = json.loads(gh('api', f'repos/{REPOSITORY}/actions/runs/{run_id}'))
    artifacts = [item for page in pages(f'repos/{REPOSITORY}/actions/runs/{run_id}/artifacts?per_page=100') for item in page['artifacts']]
    policy = None
    if event == 'workflow_run':
        try:
            policy = release_gpu_policy.derive(REPOSITORY, release_identity.check_exports()['version'], gh)
        except ValueError as error:
            policy = {'requiresGpu': False, 'error': str(error)}
    approved, reason = select(event, run, source, checkout, artifacts, policy)
    if approved:
        wanted = key(release_identity.check_exports()['version'], render_fingerprint.calculate()['sha256'], source)
        refusal = dedupe(attempts(os.environ.get('GITHUB_RUN_ID', ''), pages, _download), wanted,
                         event == 'workflow_run', os.environ.get('DIAGNOSED_FAILURE_RUN', ''))
        if refusal:
            approved, reason = False, refusal
        else:
            path = Path('artifacts') / KEY_FILE
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(json.dumps(wanted, indent=2) + '\n')
    expiry = (datetime.datetime.now(datetime.timezone.utc) + datetime.timedelta(hours=CAMPAIGN_HOURS)).replace(microsecond=0)
    outputs = {'run': str(approved).lower(), 'source': source, 'verification-run-id': run_id,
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
