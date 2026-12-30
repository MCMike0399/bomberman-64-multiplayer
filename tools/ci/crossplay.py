#!/usr/bin/env python3
"""Coordinate disposable three-OS game clients through Actions artifacts and an isolated staged server."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import platform
import re
import signal
import socket
import subprocess
import sys
import time
import urllib.error
import urllib.request
import zipfile
from desktop_rendering import report_matches
from release_gpu_policy import version

ROOT = Path(__file__).resolve().parents[2]
TARGETS = ('windows-x64', 'linux-x64', 'macos-arm64')
ARTIFACT = 'release-gate-crossplay'
RECEIPT = 'Blast-Circuit-crossplay.json'
# Every platform must see each actor move, carry an accepted bomb and that carried fuse burst in the live round.
ACTION_FIELDS = ('moved', 'bombOwners', 'bombBlasts')
CLOUDFLARED = 'https://github.com/cloudflare/cloudflared/releases/download/2026.10.5/cloudflared-linux-amd64'
CLOUDFLARED_SHA = 'e1bc0cf084fd9e590554fe769a86b1db46701c3f847a43d902f7b974a4e16298'


def clean_environment():
    environment = os.environ.copy()
    for name in ('GH_TOKEN', 'GITHUB_TOKEN', 'ACTIONS_RUNTIME_TOKEN', 'ACTIONS_ID_TOKEN_REQUEST_TOKEN'):
        environment.pop(name, None)
    return environment


def publish_json(path, value):
    """Each launcher owns its output directory. Readers treat file existence as readiness."""
    pending = path.with_name(path.name + '.tmp')
    try:
        pending.write_text(json.dumps(value) + '\n')
        pending.replace(path)
    finally:
        pending.unlink(missing_ok=True)


# One nested lifetime contract (seconds). crossplay.yml and its contract test
# must keep every wait inside its enclosing bound.
PEER_START_SECONDS = 1800      # clients wait for every peer to finish runner setup
SERVER_LIFETIME_SECONDS = 4800 # staging server/tunnel self-stop
TUNNEL_ATTEMPTS = 3
# trycloudflare rate-limits bursts (HTTP 429): three immediate attempts all failed within one second
# (PR #163, run 46358953103). Wait before each replacement tunnel instead.
TUNNEL_BACKOFF_SECONDS = (15, 45)
TUNNEL_RATE_LIMIT_BACKOFF_SECONDS = (60, 120)
TUNNEL_ATTEMPT_SECONDS = 90
# server-start waits for the owned server (<= 30 s), cloudflared download and every tunnel attempt.
SERVER_START_SECONDS = 60 + TUNNEL_ATTEMPTS * TUNNEL_ATTEMPT_SECONDS + sum(TUNNEL_RATE_LIMIT_BACKOFF_SECONDS) + 60
ARTIFACT_CAP_SECONDS = SERVER_LIFETIME_SECONDS - 300  # server-side wait ends before the server
CLIENT_SETUP_SECONDS = 600     # checkout, downloads, display/audio fixture, origin
CLIENT_READINESS_SECONDS = 300
CLIENT_READY_BARRIER_SECONDS = 300
CLIENT_ACTIONS_SECONDS = 300
CLIENT_FINAL_BARRIER_SECONDS = 120
CLIENT_FINISH_SECONDS = 600
CLIENT_MATCH_SECONDS = (CLIENT_READINESS_SECONDS + CLIENT_READY_BARRIER_SECONDS +
                        CLIENT_ACTIONS_SECONDS + CLIENT_FINAL_BARRIER_SECONDS + CLIENT_FINISH_SECONDS)
CLIENT_PROCESS_SECONDS = CLIENT_MATCH_SECONDS + 60
PERMANENT_GITHUB_ERRORS = ('HTTP 401', 'HTTP 404', 'Bad credentials', 'Resource not accessible', 'Not Found')
RATE_LIMITED_GITHUB = ('HTTP 429', 'rate limit')
CLIENT_GITHUB_ERROR = re.compile(r'HTTP 4\d\d')
# Server-side or transport failures: GitHub outages (run 41095133025 lost its
# server to 502s during an Actions incident) outlast five quick attempts.
SERVER_GITHUB_ERROR = re.compile(r'HTTP 5\d\d|TLS handshake timeout|connection reset|connection refused|i/o timeout|unexpected EOF', re.I)
SERVER_ERROR_RETRY_SECONDS = 300


def github(*args, attempts=5, pause=time.sleep, deadline=None, now=time.monotonic, run=subprocess.run, log=sys.stderr):
    # Read-only calls only. Retry bounded transient failures: 5xx/transport errors
    # back off for up to SERVER_ERROR_RETRY_SECONDS, other failures `attempts`
    # times. 4xx (except rate limits) is permanent. Never past deadline.
    attempt = 0; outage = 0
    while True:
        remaining = None if deadline is None else deadline - now()
        if remaining is not None and remaining <= 0: raise TimeoutError('GitHub API call exceeded its enclosing deadline')
        try:
            result = run(['gh', *map(str, args)], text=True, capture_output=True, timeout=min(60, remaining or 60))
        except subprocess.TimeoutExpired:
            attempt += 1
            if attempt >= attempts: raise
            wait = min(30, 2 ** attempt)
            pause(wait if deadline is None else max(0, min(wait, deadline - now())))
            continue
        if result.returncode == 0: return result.stdout
        error = result.stderr or ''
        print(f'gh {" ".join(map(str, args[:2]))} failed (exit {result.returncode}): {error.strip() or "no stderr"}', file=log, flush=True)
        attempt += 1
        limited = any(text in error for text in RATE_LIMITED_GITHUB)
        server = not limited and SERVER_GITHUB_ERROR.search(error) is not None
        permanent = any(text in error for text in PERMANENT_GITHUB_ERRORS) or (not limited and CLIENT_GITHUB_ERROR.search(error) is not None)
        if permanent or (outage >= SERVER_ERROR_RETRY_SECONDS if server else attempt >= attempts):
            raise subprocess.CalledProcessError(result.returncode, result.args, result.stdout, error)
        wait = 60 if limited else min(60, 2 ** min(attempt, 6), SERVER_ERROR_RETRY_SECONDS - outage) if server else min(30, 2 ** attempt)
        if server: outage += wait
        pause(wait if deadline is None else max(0, min(wait, deadline - now())))


def attempt_api_path():
    repository, run_id = os.environ['GITHUB_REPOSITORY'], os.environ['GITHUB_RUN_ID']
    attempt = os.environ.get('GITHUB_RUN_ATTEMPT', '1')
    return f'repos/{repository}/actions/runs/{run_id}/attempts/{attempt}'


def run_jobs(deadline=None, now=time.monotonic):
    return json.loads(github('api', f'{attempt_api_path()}/jobs?per_page=100',
                             deadline=deadline, now=now))['jobs']


def job_states(suffixes, jobs):
    # Reusable-workflow jobs carry the caller prefix: match their name suffix.
    return {suffix: next((job for job in jobs if job['name'].endswith(suffix)), None) for suffix in suffixes}


def attempt_started():
    """Start of this run attempt. Artifacts are run-scoped, so a rerun still sees
    every earlier attempt's artifacts (run 41095133025 attempt 2 read stale ones)."""
    return json.loads(github('api', attempt_api_path()))['run_started_at']


def fresh_artifacts(assets, since):
    """Newest unexpired artifact per name created in this attempt (at or after since)."""
    chosen = {}
    for item in assets:
        if item.get('expired') or (since is not None and item['created_at'] < since): continue
        best = chosen.get(item['name'])
        if best is None or (item['created_at'], item['id']) > (best['created_at'], best['id']): chosen[item['name']] = item
    return chosen


LISTING_ATTEMPTS = 7


def download_artifact(name, destination, since, run=subprocess.run, attempts=3, pause=time.sleep):
    """Download this attempt's artifact by exact ID, never by (possibly stale) name."""
    repository, run_id = os.environ['GITHUB_REPOSITORY'], os.environ['GITHUB_RUN_ID']
    # The listing is eventually consistent: Verification 46468343884 listed crossplay-origin-a1 to the
    # preceding wait and omitted it two seconds later. Ask again before treating it as absent.
    for listing in range(LISTING_ATTEMPTS):
        assets = json.loads(github('api', f'repos/{repository}/actions/runs/{run_id}/artifacts?per_page=100'))['artifacts']
        item = fresh_artifacts(assets, since).get(name)
        if item is not None: break
        if listing < LISTING_ATTEMPTS - 1: pause(5)
    if item is None: raise RuntimeError(f'No {name} artifact from this run attempt')
    for attempt in range(attempts):
        result = run(['gh', 'api', f'repos/{repository}/actions/artifacts/{item["id"]}/zip'], capture_output=True, timeout=120)
        if result.returncode == 0: break
        print(f'artifact {item["id"]} download failed: {result.stderr.decode(errors="replace").strip()}', file=sys.stderr, flush=True)
        if attempt == attempts - 1: raise RuntimeError(f'Could not download {name} ({item["id"]})')
        pause(2 ** (attempt + 1))
    destination.mkdir(parents=True, exist_ok=True)
    archive = destination / f'{name}.zip'; archive.write_bytes(result.stdout)
    with zipfile.ZipFile(archive) as bundle: bundle.extractall(destination)
    archive.unlink()
    return item


def wait_artifacts(names, timeout, alive=(), cap=0, now=time.monotonic, pause=time.sleep, jobs=None, since=None):
    """Wait for artifacts. With producers (alive[i] makes names[i]), a missing
    artifact whose producer has ended fails promptly, and the deadline extends up
    to cap only while every still-missing artifact's producer is alive. With since,
    only artifacts created in this run attempt count."""
    if not names: raise ValueError('An explicit artifact barrier is required')
    if alive and len(alive) != len(names): raise ValueError('Each artifact needs exactly one producing job')
    repository, run_id = os.environ['GITHUB_REPOSITORY'], os.environ['GITHUB_RUN_ID']
    deadline = now() + (max(timeout, cap) if alive else timeout)
    producers = dict(zip(names, alive))
    completed_misses = {}
    missing = list(names)
    try:
        while True:
            assets = json.loads(github('api', f'repos/{repository}/actions/runs/{run_id}/artifacts?per_page=100',
                                       deadline=deadline, now=now))['artifacts']
            present = fresh_artifacts(assets, since)
            missing = [name for name in names if name not in present]
            if not missing:
                return
            if producers:
                states = job_states([producers[name] for name in missing],
                                    jobs() if jobs else run_jobs(deadline=deadline, now=now))
                ended = []
                for suffix, job in states.items():
                    if not job or job['status'] != 'completed':
                        continue
                    conclusion = job.get('conclusion') or 'completed'
                    if conclusion == 'success':
                        # Job completion can reach the API before the uploaded artifact.
                        completed_misses[suffix] = completed_misses.get(suffix, 0) + 1
                        if completed_misses[suffix] < LISTING_ATTEMPTS:
                            continue
                    ended.append(f'{suffix} ({conclusion})')
                if ended:
                    raise RuntimeError('Artifact producer ended without its artifact: ' + ', '.join(ended))
            remaining = deadline - now()
            if remaining <= 0:
                break
            pause(min(5, remaining))
    except TimeoutError as error:
        raise RuntimeError('Timed out waiting for three-platform artifacts: ' + ', '.join(missing)) from error
    raise RuntimeError('Timed out waiting for three-platform artifacts: ' + ', '.join(missing))


def read_json(url):
    with urllib.request.urlopen(url, timeout=5) as response: return json.load(response)


def inspect_summary(receipt, revision, release, directory=None):
    if receipt.get('schemaVersion') != 1 or receipt.get('passed') is not True or receipt.get('revision') != revision or receipt.get('release') != release:
        raise RuntimeError('Three-platform Quick Play receipt does not match the released candidate')
    reports = receipt.get('reports', [])
    if [report.get('target') for report in reports] != list(TARGETS): raise RuntimeError('Three-platform receipt is missing a target OS')
    expected = set(receipt.get('roster', []))
    if len(expected) != 3 or not receipt.get('lobbyId') or type(receipt.get('deadline')) is not int:
        raise RuntimeError('Three-platform receipt is missing its shared public match')
    # Released v0.54.0 clients record the authority generation at the completed-action barrier.
    require_generation = version(release['version']) >= (0, 54, 0)
    for report in reports:
        target = report['target']; state = report.get('crossplay', {})
        if require_generation and (
                state.get('role') != target or state.get('passed') is not True or
                any(type(state.get(key)) is not int or state[key] < 1 or
                    state[key] != reports[0]['crossplay'].get(key) for key in ('match', 'epoch', 'round'))):
            raise RuntimeError('Clients did not witness the same match, authority epoch and round: ' + target)
        if (report.get('passed') is not True or report.get('revision') != revision or report.get('release') != release or
                report.get('runtimeErrors') != [] or type(report.get('assertions')) is not int or report['assertions'] <= 0 or not report.get('captures') or
                state.get('lobbyId') != receipt['lobbyId'] or state.get('deadline') != receipt['deadline'] or set(state.get('roster', [])) != expected or
                any(set(state.get(field, [])) != expected for field in ACTION_FIELDS) or state.get('resetObserved') is not True or
                state.get('hosting') != 'cluster' or state.get('firstGameplayServerTime', 0) < receipt['deadline'] or
                state.get('snapshots', 0) <= 4 or state.get('lastServerTime', 0) - state.get('firstServerTime', 0) < 5000 or
                not report_matches(target,state,'driver') or
                state.get('method') != 'forward_plus' or not state.get('adapter')):
            raise RuntimeError('Incomplete three-platform gameplay or renderer witness: ' + target)
        if directory is not None:
            import desktop_packages as desktop
            import download_formats
            if report.get('downloadSha256') != desktop.digest(directory / download_formats.FILES[target]):
                raise RuntimeError('Crossplay did not run the exact player download: ' + target)
            if report.get('serverArchiveSha256') != desktop.digest(directory / 'Blast-Circuit-server-dotnet10.zip'):
                raise RuntimeError('Crossplay did not run the exact staged server: ' + target)
    if not reports[1]['crossplay'].get('lateExcluded'): raise RuntimeError('Crossplay did not reject a late stranger')
    return receipt


def stop_child(process):
    if process.poll() is None:
        process.terminate()
        try: process.wait(timeout=5)
        except subprocess.TimeoutExpired: process.kill(); process.wait()


def launch(command, output, cwd=None):
    output.mkdir(parents=True, exist_ok=True)
    with (output / 'launcher.log').open('w') as log:
        process = subprocess.Popen(command, cwd=ROOT if cwd is None else cwd, env=clean_environment(), stdout=log,
                                   stderr=subprocess.STDOUT, start_new_session=os.name == 'posix')
    (output / 'launcher.json').write_text(json.dumps({'pid': process.pid, 'marker': str(output)}))
    return process


def stop_launcher(output):
    path = output / 'launcher.json'
    if not path.exists(): return
    state = json.loads(path.read_text()); pid = int(state['pid'])
    if os.name == 'posix':
        result = subprocess.run(['ps', '-p', str(pid), '-o', 'stat=,command='], capture_output=True, text=True)
        if result.returncode != 0: return
        if result.stdout.lstrip().startswith('Z'): return
        if state['marker'] not in result.stdout or os.getpgid(pid) != pid:
            raise RuntimeError('Refusing to stop a process outside this owned crossplay session')
        os.killpg(pid, signal.SIGTERM)
        deadline = time.monotonic() + 5
        while time.monotonic() < deadline:
            try: os.killpg(pid, 0)
            except ProcessLookupError: return
            time.sleep(.1)
        try: os.killpg(pid, signal.SIGKILL)
        except ProcessLookupError: pass
    else:
        command = subprocess.check_output(['powershell', '-NoProfile', '-Command',
            f'(Get-CimInstance Win32_Process -Filter "ProcessId = {pid}").CommandLine'], text=True)
        if not command.strip(): return
        if state['marker'] not in command: raise RuntimeError('Refusing to stop an unrelated Windows process')
        subprocess.run(['taskkill', '/PID', str(pid), '/T', '/F'], check=True, capture_output=True)


QUICK_ORIGIN = re.compile(r'https://[a-z0-9-]+\.trycloudflare\.com')
SSH_ORIGIN = re.compile(r'https://[a-f0-9]{14}\.app\.lhr\.life')


def ssh_tunnel_command(local, output):
    port = re.fullmatch(r'http://127\.0\.0\.1:([0-9]{1,5})', local)
    if not port or not 0 < int(port[1]) <= 65535:
        raise ValueError('Crossplay forwarding requires the owned loopback server')
    known = output / 'known_hosts'
    # ED25519 fingerprint published at https://localhost.run/docs/security
    known.write_text('localhost.run ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAILVqOuSMnyeGDVO1lG6EaG5In/dXABCchhmHKkuRU2s9\n')
    return ['ssh', '-F', '/dev/null', '-T', '-o', f'UserKnownHostsFile={known}', '-o', 'GlobalKnownHostsFile=/dev/null',
            '-o', 'StrictHostKeyChecking=yes', '-o', 'BatchMode=yes', '-o', 'PreferredAuthentications=none',
            '-o', 'ExitOnForwardFailure=yes', '-o', 'ServerAliveInterval=30', '-R', f'80:127.0.0.1:{port[1]}',
            'nokey@localhost.run', '--', '--output', 'json']


def ssh_origin(log):
    for line in log.splitlines():
        if not line.startswith('{'): continue
        try:
            event = json.loads(line)
        except ValueError:
            continue
        if isinstance(event, dict) and event.get('type') == 'run.localhost.tunnel.registered':
            data = event.get('data')
            if isinstance(data, dict):
                return SSH_ORIGIN.fullmatch('https://' + str(data.get('address')))
    return None


def open_tunnel(binary, local, output, expected, server, popen=subprocess.Popen, read=None, now=time.monotonic, pause=time.sleep, stop=None):
    """Start quick tunnels until one serves this exact candidate; return (origin, tunnel).

    Quick tunnels are an external free service; a fresh tunnel replaces one that exits or
    never serves the origin (runs 44214645756, 44226863581, 44252986567). A served origin
    with the wrong identity fails at once.
    """
    read = read or read_json; stop = stop or stop_child
    failures = []
    reason = None
    dns_failures = 0
    for attempt in range(1, TUNNEL_ATTEMPTS + 1):
        if attempt > 1:
            delays = TUNNEL_RATE_LIMIT_BACKOFF_SECONDS if reason == 'provider-rate-limited' else TUNNEL_BACKOFF_SECONDS
            pause(delays[attempt - 2])
        # Replacing the hostname cannot recover a provider-wide DNS failure.
        fallback = dns_failures == 2
        if fallback:
            print('Using the disposable SSH relay after two unresolved Quick Tunnel names', flush=True)
            command = ssh_tunnel_command(local, output)
            log_path = output / 'ssh-relay.log'  # Connection metadata stays on the disposable runner.
            environment = {'PATH': os.environ['PATH']}
        else:
            command = [str(binary), 'tunnel', '--no-autoupdate', '--protocol', 'http2', '--url', local]
            log_path = output / f'tunnel-{attempt}.log'
            environment = clean_environment()
        with log_path.open('w') as log:
            tunnel = popen(command, env=environment, stdout=log, stderr=subprocess.STDOUT)
        ready = False
        reason = 'no-public-url'
        try:
            deadline = now() + TUNNEL_ATTEMPT_SECONDS
            while now() < deadline and tunnel.poll() is None:
                if server.poll() is not None:
                    raise RuntimeError('Owned staging server exited')
                tunnel_log = log_path.read_text(errors='replace')
                match = ssh_origin(tunnel_log) if fallback else QUICK_ORIGIN.search(tunnel_log)
                if match:
                    if fallback or 'Registered tunnel connection' in tunnel_log:
                        try:
                            response = read(match[0] + '/game')
                        except urllib.error.HTTPError as error:
                            reason = f'public-url-http-{error.code}'
                        except urllib.error.URLError as error:
                            reason = 'public-dns-unresolved' if isinstance(error.reason, socket.gaierror) else 'public-url-unreachable'
                        except (OSError, ValueError):
                            reason = 'public-url-unreachable'
                        else:
                            if isinstance(response, dict) and 'release' in response:
                                if response['release'] != expected:
                                    raise RuntimeError('Staging origin identity differs from candidate')
                                ready = True
                                return match[0], tunnel
                            reason = 'public-url-returned-no-game-identity'
                    else:
                        reason = 'public-url-unregistered'
                pause(.5)
        finally:
            if not ready:
                stop(tunnel)
        if 'provisioning failed with status 429' in log_path.read_text(errors='replace'):
            reason = 'provider-rate-limited'
        if reason == 'public-dns-unresolved': dns_failures += 1
        failures.append(f'{attempt}:{reason}')
        print(f'Crossplay staging tunnel attempt {attempt} failed ({reason})', flush=True)
    raise RuntimeError(f'Disposable HTTPS staging origin did not become ready after {TUNNEL_ATTEMPTS} tunnels ({", ".join(failures)})')


def server_serve(directory, output):
    def cancelled(*_): raise KeyboardInterrupt('Crossplay staging cancelled')
    signal.signal(signal.SIGTERM, cancelled)
    if platform.system() != 'Linux': raise RuntimeError('Staging coordinator runs only on the disposable Linux runner')
    from promote_release import inspect_server
    from desktop_packages import digest
    metadata = json.loads((directory / 'server-build-metadata.json').read_text())
    inspect_server(directory, metadata['revision'], metadata['version'], release=metadata['release'])
    staged = output / 'server'
    with zipfile.ZipFile(directory / 'Blast-Circuit-server-dotnet10.zip') as archive: archive.extractall(staged)
    binary = output / 'cloudflared'
    urllib.request.urlretrieve(CLOUDFLARED, binary)
    if digest(binary) != CLOUDFLARED_SHA: raise RuntimeError('Staging tunnel binary checksum mismatch')
    binary.chmod(0o755)
    server = tunnel = None
    started = time.monotonic()
    try:
        with (output / 'server.log').open('w') as log:
            server = subprocess.Popen(['dotnet', str(staged / 'Blast-Circuit-server-dotnet10/Bomber.Server.dll'), '--urls', 'http://127.0.0.1:0'],
                cwd=output, env=clean_environment(), stdout=log, stderr=subprocess.STDOUT)
        deadline = time.monotonic() + 30
        local = None
        while time.monotonic() < deadline:
            if server.poll() is not None: raise RuntimeError('Owned staging server exited')
            match = re.search(r'Now listening on:\s+(http://127\.0\.0\.1:\d+)', (output / 'server.log').read_text(errors='replace'))
            if match:
                local = match[1]; break
            time.sleep(.1)
        if not local: raise RuntimeError('Owned staging server did not become ready')
        expected = dict(metadata['release'], revision=metadata['revision'])
        local_game = read_json(local + '/game')
        if not isinstance(local_game, dict) or local_game.get('release') != expected:
            raise RuntimeError('Loopback staging server identity differs from candidate')
        origin, tunnel = open_tunnel(binary, local, output, expected, server)
        publish_json(output / 'origin.json', {'schemaVersion': 1, 'origin': origin, 'revision': metadata['revision'],
            'release': metadata['release'], 'serverArchiveSha256': digest(directory / 'Blast-Circuit-server-dotnet10.zip')})
        while not (output / 'stop').exists() and time.monotonic() - started < SERVER_LIFETIME_SECONDS:
            if server.poll() is not None or tunnel.poll() is not None: raise RuntimeError('Owned staging service stopped during crossplay')
            time.sleep(.2)
    finally:
        for process in (tunnel, server):
            if process is not None: stop_child(process)
        publish_json(output / 'server-summary.json', {'schemaVersion': 1, 'stopped': True,
            'revision': metadata['revision'], 'release': metadata['release'], 'seconds': time.monotonic() - started})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('operation', choices=('validate-run', 'wait', 'download', 'server-start', 'server-serve', 'server-stop', 'aggregate'))
    parser.add_argument('--directory', type=Path, default=ROOT / 'artifacts')
    parser.add_argument('--output', type=Path, default=ROOT / 'artifacts/crossplay-server')
    parser.add_argument('--names', nargs='+', default=[])
    parser.add_argument('--timeout', type=int, default=900)
    parser.add_argument('--jobs', nargs='+', default=[], help='Artifact producers expected to stay alive until they upload')
    parser.add_argument('--cap', type=int, default=0, help='Hard ceiling in seconds for liveness-extended waits (at most ARTIFACT_CAP_SECONDS)')
    parser.add_argument('--run-id')
    args = parser.parse_args(); directory = args.directory.resolve(); output = args.output.resolve()
    if args.operation == 'validate-run':
        if not args.run_id or not args.run_id.isdigit(): raise RuntimeError('A successful exact-source native candidate run is required')
        run = json.loads(github('run', 'view', args.run_id, '--json', 'headSha,conclusion'))
        if run != {'conclusion': 'success', 'headSha': os.environ['CANDIDATE_SHA']}:
            raise RuntimeError('Three-platform test input does not match a successful native candidate run')
    elif args.operation == 'wait': wait_artifacts(args.names, args.timeout, args.jobs, min(args.cap, ARTIFACT_CAP_SECONDS), since=attempt_started())
    elif args.operation == 'download':
        if len(args.names) != 1: raise RuntimeError('Download exactly one artifact')
        download_artifact(args.names[0], directory, attempt_started())
    elif args.operation == 'server-start':
        process = launch([sys.executable, str(Path(__file__).resolve()), 'server-serve', '--directory', str(directory), '--output', str(output)], output)
        deadline = time.monotonic() + SERVER_START_SECONDS
        while not (output / 'origin.json').exists():
            if process.poll() is not None or time.monotonic() > deadline:
                detail = output / 'startup-failure.json'
                failure = json.loads(detail.read_text())['error'] if detail.exists() else 'startup deadline expired or launcher stopped'
                raise RuntimeError(f'Staging server failed: {failure}')
            time.sleep(.2)
    elif args.operation == 'server-serve':
        try:
            server_serve(directory, output)
        except RuntimeError as error:
            if not (output / 'origin.json').exists():
                (output / 'startup-failure.json').write_text(json.dumps({'error': str(error)}) + '\n')
            raise
    elif args.operation == 'server-stop':
        if output.exists():
            (output / 'stop').touch()
            deadline = time.monotonic() + 15
            while not (output / 'server-summary.json').exists() and time.monotonic() < deadline: time.sleep(.1)
            if not (output / 'server-summary.json').exists(): stop_launcher(output)
    else:
        reports = [json.loads((directory / target / 'crossplay-receipt.json').read_text()) for target in TARGETS]
        states = [report['crossplay'] for report in reports]
        if any(report.get('passed') is not True for report in reports): raise RuntimeError('A target client failed crossplay')
        if ([report.get('target') for report in reports] != list(TARGETS) or
                any(report.get('release') != reports[0]['release'] or report.get('revision') != reports[0]['revision'] for report in reports)):
            raise RuntimeError('Crossplay clients have mismatched platform or release identities')
        for field in ('lobbyId', 'deadline', 'roster'):
            if any(state[field] != states[0][field] for state in states[1:]): raise RuntimeError('Three platform clients disagree on ' + field)
        expected = set(states[0]['roster'])
        if len(expected) != 3 or any(any(set(state.get(field, [])) != expected for field in ACTION_FIELDS) or not state['resetObserved'] for state in states):
            raise RuntimeError('Missing cross-platform accepted movement/bomb/blast/countdown witnesses')
        if not next(state for state in states if state['role'] == 'linux-x64')['lateExcluded']:
            raise RuntimeError('Mixed-platform public gameplay admitted a late stranger')
        receipt = {'schemaVersion': 1, 'passed': True, 'targets': TARGETS,
            'release': reports[0]['release'], 'revision': reports[0]['revision'], 'lobbyId': states[0]['lobbyId'],
            'deadline': states[0]['deadline'], 'roster': states[0]['roster'], 'reports': reports}
        if len({report.get('serverArchiveSha256') for report in reports}) != 1 or not reports[0].get('serverArchiveSha256'):
            raise RuntimeError('Crossplay clients used different staged server archives')
        inspect_summary(receipt, receipt['revision'], receipt['release'])
        (directory / RECEIPT).write_text(json.dumps(receipt, indent=2) + '\n')
        print('PASS real Windows/Linux/Mac Quick Play: roster reset, real minute, shared match, accepted movement and carried bombs burst safely')


if __name__ == '__main__': main()
