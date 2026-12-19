#!/usr/bin/env python3
"""Serve trusted Apple Silicon package, startup and update jobs in disposable Tart guests."""

import argparse
import json
import os
from pathlib import Path
import re
import shutil
import signal
import subprocess
import tempfile
import time
import uuid

from divemac_egress import PROXY, PROXY_PORT, guest_egress


REPO = 'MCMike0399/bomberman-64-multiplayer'
API = 'repos/' + REPO
WORKFLOW = '.github/workflows/ci.yml'
JOBS = {'package': 'Trusted Apple Silicon package',
        'startup-gate': 'Release gate: saved-settings startup',
        'update-gate': 'Release gate: update from published',
        'mac-local': 'Exported macos-arm64 regression (tours-4)'}
TOUR = 'pr-tour'
TOUR_NAME = 'Exported macos-arm64 regression (tours-1)'
READY = 'BLAST_DIVEMAC_READY_AT'
RUNNER_HOME = '/Users/admin/blast-ci-runner'
RUNNER_TOOLS = RUNNER_HOME + '/network-tools'
PROVISION_SECONDS = 240
PICKUP_SECONDS = 90
PERMIT_SECONDS = 40
JOB_MINUTES = {'package': 26, 'startup-gate': 26, 'update-gate': 45, 'mac-local': 95, TOUR: 95}


def gh(*args, payload=None):
    return subprocess.check_output(['gh', 'api', *args], text=True, timeout=20,
                                   input=None if payload is None else json.dumps(payload))


def fetch(path):
    return json.loads(gh(API + path))


def heartbeat(stamp, publish_tour=False):
    gh('--method', 'PATCH', API + '/actions/variables/' + READY, '--input', '-',
       payload={'value': str(stamp)})
    signals = ['BLAST_UPDATE_READY_AT']
    if publish_tour:
        signals.append('BLAST_TOUR_READY_AT')
    for signal_name in signals:
        try:
            gh('--method', 'PATCH', API + '/environments/divemac-routing/variables/' + signal_name,
               '--input', '-', payload={'value': str(stamp)})
        except (subprocess.CalledProcessError, subprocess.TimeoutExpired):
            print(f'{signal_name} update failed. Previous signal expires in 120 seconds.', flush=True)


def eligible(run, source):
    return (re.fullmatch(r'[0-9a-f]{40}', source) is not None
            and run.get('path') == WORKFLOW and run.get('head_sha') == source
            and run.get('head_branch') == 'main' and run.get('run_attempt') == 1
            and run.get('event') in ('push', 'workflow_dispatch')
            and (run.get('head_repository') or {}).get('full_name') == REPO)


def pr_identity(run):
    """Bind the Actions head, current ready PR and GitHub's test merge separately."""
    pulls = run.get('pull_requests', [])
    if (run.get('event') != 'pull_request' or run.get('path') != WORKFLOW
            or run.get('run_attempt') != 1 or len(pulls) != 1
            or (run.get('head_repository') or {}).get('full_name') != REPO):
        return None
    number = pulls[0].get('number')
    if type(number) is not int or number <= 0:
        return None
    pr = fetch(f'/pulls/{number}')
    head, base = pr.get('head') or {}, pr.get('base') or {}
    if (pr.get('state') != 'open' or pr.get('draft') is not False
            or (head.get('repo') or {}).get('full_name') != REPO
            or (base.get('repo') or {}).get('full_name') != REPO or base.get('ref') != 'main'
            or head.get('sha') != run.get('head_sha') or head.get('ref') != run.get('head_branch')
            or not re.fullmatch(r'[0-9a-f]{40}', head.get('sha') or '')):
        return None
    merge = fetch(f'/git/ref/pull/{number}/merge')['object']['sha']
    if merge != pr.get('merge_commit_sha') or not re.fullmatch(r'[0-9a-f]{40}', merge):
        return None
    return number, merge


def current_candidate(run, stage):
    current = fetch(f"/actions/runs/{run['id']}")
    if current.get('id') != run['id'] or current.get('head_sha') != run['head_sha']:
        return False
    if stage == TOUR:
        return pr_identity(current) == (run['pr_number'], run['merge_sha'])
    return eligible(current, fetch('/git/ref/heads/main')['object']['sha'])


def job_label(run, stage):
    return f"blast-divemac-{stage}-{run['id']}"


def workflow_jobs(run):
    jobs = fetch(f"/actions/runs/{run['id']}/attempts/1/jobs?per_page=100")['jobs']
    result = {}
    stages = {TOUR: TOUR_NAME} if run.get('event') == 'pull_request' else JOBS
    for stage, name in stages.items():
        matches = [job for job in jobs if job.get('name') == name and job.get('labels') == [job_label(run, stage)]
                   and job.get('head_sha') == run['head_sha']]
        if len(matches) == 1:
            result[stage] = matches[0]
    return result


def next_job(pr_tours=None):
    source = fetch('/git/ref/heads/main')['object']['sha']
    runs = fetch(f'/actions/workflows/ci.yml/runs?branch=main&head_sha={source}')['workflow_runs']
    for run in runs:
        if run.get('status') in ('queued', 'in_progress') and eligible(run, source):
            for stage, job in workflow_jobs(run).items():
                if job['status'] == 'queued':
                    return run, stage, job
    if not pr_tours or any(run.get('status') in ('queued', 'in_progress', 'waiting', 'requested', 'pending')
                           for run in runs):
        return None
    # GitHub can keep the whole run queued while its exact-label tour awaits a runner.
    active = {}
    for status in ('queued', 'in_progress'):
        page = fetch(f'/actions/workflows/ci.yml/runs?event=pull_request&status={status}&per_page=100')
        active.update((run['id'], run) for run in page['workflow_runs'])
    for run_id in sorted(active):
        run = active[run_id]
        if run.get('run_attempt') != 1 or pr_tours not in ('auto', run.get('head_sha')):
            continue
        job = workflow_jobs(run).get(TOUR)
        if job and job['status'] == 'queued':
            identity = pr_identity(run)
            if identity:
                number, merge = identity
                return dict(run, pr_number=number, merge_sha=merge), TOUR, job
    return None


def guest_hook(run, stage):
    ref = f"refs/pull/{run['pr_number']}/merge" if stage == TOUR else 'refs/heads/main'
    sha = run['merge_sha'] if stage == TOUR else run['head_sha']
    job = 'mac-regression-parts' if stage == TOUR else stage
    event = ('"${GITHUB_EVENT_NAME-}" == pull_request' if stage == TOUR else
             '( "${GITHUB_EVENT_NAME-}" == push || "${GITHUB_EVENT_NAME-}" == workflow_dispatch )')
    return f"""#!/bin/bash
set -euo pipefail
# An ordinary hook failure can still leave always() steps eligible.
deny() {{
  /usr/bin/pkill -KILL -x Runner.Worker
  exit 1
}}
[[ "${{GITHUB_REPOSITORY-}}" == {REPO} && "${{GITHUB_REF-}}" == {ref} &&
   "${{GITHUB_SHA-}}" == {sha} && "${{GITHUB_RUN_ID-}}" == {run['id']} &&
   "${{GITHUB_RUN_ATTEMPT-}}" == 1 && "${{GITHUB_JOB-}}" == {job} &&
   "${{GITHUB_WORKFLOW_REF-}}" == {REPO}/{WORKFLOW}@{ref} &&
   {event} ]] || deny
for ((i=0; i<{PERMIT_SECONDS}; i++)); do
  [[ ! -f {RUNNER_HOME}/permit ]] || exit 0
  sleep 1
done
deny
"""


def guest_command(tart, vm, *command, stdin=None, timeout=30):
    subprocess.run([tart, 'exec', '-i', vm, *command], stdin=stdin, check=True, timeout=timeout)


def await_guest(tart, vm, machine, deadline):
    while machine.poll() is None and time.monotonic() < deadline:
        try:
            if subprocess.run([tart, 'exec', vm, '/usr/bin/true'], timeout=5,
                              stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL).returncode == 0:
                return
        except subprocess.TimeoutExpired:
            pass
        time.sleep(2)
    raise RuntimeError('Tart guest did not become ready')


def await_assignment(tart, vm, runner, name, run, stage, job):
    deadline = time.monotonic() + PICKUP_SECONDS
    confirmed = False
    while runner.poll() is None and time.monotonic() < deadline:
        try:
            current = fetch(f"/actions/jobs/{job['id']}")
            if (current.get('id') != job['id'] or current.get('run_id') != run['id']
                    or current.get('run_attempt') != 1 or current.get('head_sha') != run['head_sha']
                    or current.get('name') != (TOUR_NAME if stage == TOUR else JOBS[stage]) or current.get('labels') != [job_label(run, stage)]
                    or current.get('status') == 'completed'):
                break
            if current.get('status') == 'in_progress' and current.get('runner_name'):
                if current['runner_name'] != name:
                    break
                if not current_candidate(run, stage):
                    break
                if time.monotonic() < deadline and runner.poll() is None:
                    confirmed = True
                    break
        except (subprocess.CalledProcessError, subprocess.TimeoutExpired):
            # An unavailable read leaves the guest waiting with no permission.
            pass
        time.sleep(2)
    if confirmed:
        guest_command(tart, vm, '/usr/bin/touch', RUNNER_HOME + '/permit')
        return
    raise RuntimeError('GitHub did not assign the selected job to this guest')


def start_runner(tart, vm, encoded):
    command = f"""
cd {RUNNER_HOME} || exit 1
export PATH={RUNNER_TOOLS}:/opt/homebrew/bin:/usr/local/bin:/usr/bin:/bin:/usr/sbin:/sbin
export http_proxy={PROXY} https_proxy={PROXY}
export HTTP_PROXY={PROXY} HTTPS_PROXY={PROXY}
export no_proxy=localhost,127.0.0.1,::1 NO_PROXY=localhost,127.0.0.1,::1
IFS= read -r config && exec ./run.sh --jitconfig "$config"
"""
    runner = subprocess.Popen([tart, 'exec', '-i', vm, '/bin/bash', '-c', command], stdin=subprocess.PIPE)
    with runner.stdin:
        runner.stdin.write((encoded + '\n').encode())
    return runner


def serve(args, run, stage, job):
    name = f"blast-divemac-{run['id']}-{uuid.uuid4().hex[:8]}"
    machine = runner = registration = None
    subprocess.run([args.tart, 'clone', args.base_vm, name], check=True, timeout=60)
    try:
        machine = subprocess.Popen([args.tart, 'run', '--no-graphics', '--no-audio', '--no-clipboard',
                                    '--no-usb-accessories', '--net-softnet-block', '@host', name])
        await_guest(args.tart, name, machine, time.monotonic() + PROVISION_SECONDS)
        with args.runner_archive.open('rb') as archive:
            guest_command(args.tart, name, '/bin/bash', '-c',
                          f'mkdir -m 700 {RUNNER_HOME} && tar -xzf - -C {RUNNER_HOME}',
                          stdin=archive, timeout=120)
        with tempfile.TemporaryFile() as hook:
            hook.write(guest_hook(run, stage).encode())
            hook.seek(0)
            guest_command(args.tart, name, '/bin/bash', '-c',
                          f'cd {RUNNER_HOME} && cat > job-started.sh && chmod 700 job-started.sh && '
                          f'printf "ACTIONS_RUNNER_HOOK_JOB_STARTED={RUNNER_HOME}/job-started.sh\n" > .env',
                          stdin=hook)
        guest_command(args.tart, name, '/bin/bash', '-c', f"""
set -eo pipefail
mkdir {RUNNER_TOOLS}
cat > {RUNNER_TOOLS}/ssh <<'EOF'
#!/bin/bash
exec /usr/bin/ssh -o 'ProxyCommand=/usr/bin/nc -X connect -x 127.0.0.1:{PROXY_PORT} %h %p' "$@"
EOF
chmod 700 {RUNNER_TOOLS}/ssh
""")
        with guest_egress(args.tart, name):
            if fetch('/actions/permissions/fork-pr-contributor-approval')['approval_policy'] != 'all_external_contributors':
                raise RuntimeError('Public fork workflows must require outside-contributor approval')
            if not current_candidate(run, stage):
                raise RuntimeError('Candidate changed while the guest was booting')
            registration = json.loads(gh('--method', 'POST', API + '/actions/runners/generate-jitconfig',
                                         '--input', '-', payload={'name': name, 'runner_group_id': 1,
                                                                  'labels': [job_label(run, stage)]}))
            runner = start_runner(args.tart, name, registration['encoded_jit_config'])
            await_assignment(args.tart, name, runner, name, run, stage, job)
            print(f"Assigned {stage} job {job['id']} to {name}", flush=True)
            if runner.wait(timeout=JOB_MINUTES[stage] * 60):
                raise RuntimeError('GitHub runner exited unsuccessfully')
    finally:
        if machine and machine.poll() is None:
            machine.terminate()
            try:
                machine.wait(timeout=30)
            except subprocess.TimeoutExpired:
                machine.kill()
                machine.wait(timeout=10)
        if runner and runner.poll() is None:
            runner.terminate()
            runner.wait(timeout=10)
        try:
            if registration:
                # A JIT runner deregisters after a completed job. Delete any abandoned registration.
                current = fetch('/actions/runners?per_page=100')['runners']
                if any(entry['id'] == registration['runner']['id'] and entry['name'] == name for entry in current):
                    gh('--method', 'DELETE', API + f"/actions/runners/{registration['runner']['id']}")
        finally:
            subprocess.run([args.tart, 'delete', name], check=True, timeout=30)


def ready(tart, base_vm):
    pressure = subprocess.check_output(
        ['/usr/sbin/sysctl', '-n', 'kern.memorystatus_vm_pressure_level'], text=True, timeout=10)
    # macOS reports normal (1), warning (2) or critical (4) as dispatch flags.
    if pressure.strip() not in ('1', '2'):
        return False
    guests = json.loads(subprocess.check_output([tart, 'list', '--format', 'json'], text=True, timeout=15))
    local = [vm for vm in guests if vm['Source'] == 'local']
    return (any(vm['Name'] == base_vm and vm['State'] == 'stopped' for vm in local)
            and not any(vm['State'] == 'running' for vm in local))


def main(argv=None):
    import fcntl

    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--tart', required=True)
    parser.add_argument('--base-vm', required=True)
    parser.add_argument('--runner-archive', type=Path, required=True)
    parser.add_argument('--pr-tours', metavar='SHA_OR_AUTO', help='Admit a PR head SHA for the pilot, or auto')
    args = parser.parse_args(argv)
    if args.pr_tours and args.pr_tours != 'auto' and not re.fullmatch('[0-9a-f]{40}', args.pr_tours):
        parser.error('--pr-tours requires an exact PR head SHA or auto')
    if not args.runner_archive.is_file() or not shutil.which('softnet'):
        parser.error('Install the verified runner archive and isolated Softnet launcher first')
    lock_path = Path(tempfile.gettempdir()) / f'blast-circuit-gpu-{os.getuid()}.lock'
    last_beat = 0
    attempted_job = None
    launches = 0
    try:
        with lock_path.open('a') as lock:
            while True:
                try:
                    available = False
                    try:
                        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
                        available = ready(args.tart, args.base_vm)
                    finally:
                        if not available and last_beat:
                            heartbeat(0, bool(args.pr_tours))
                            last_beat = 0
                    if available:
                        selected = next_job(args.pr_tours)
                        if selected:
                            if selected[2]['id'] != attempted_job:
                                attempted_job = selected[2]['id']
                                launches = 0
                            # Retry a launch only while GitHub still reports that exact job queued.
                            if launches < 2:
                                launches += 1
                                heartbeat(0, bool(args.pr_tours))
                                last_beat = 0
                                serve(args, *selected)
                        elif not selected and time.monotonic() - last_beat >= 45:
                            heartbeat(int(time.time()), bool(args.pr_tours))
                            last_beat = time.monotonic()
                except BlockingIOError:
                    pass
                except (OSError, ValueError, KeyError, RuntimeError, subprocess.SubprocessError) as error:
                    message = str(error) if isinstance(error, RuntimeError) else type(error).__name__
                    print(f'DiveMac runner: {message}', flush=True)
                finally:
                    fcntl.flock(lock, fcntl.LOCK_UN)
                time.sleep(10)
    finally:
        if last_beat:
            heartbeat(0, bool(args.pr_tours))


def shutdown(_signum, _frame):
    raise SystemExit(0)


if __name__ == '__main__':
    signal.signal(signal.SIGTERM, shutdown)
    main()
