#!/usr/bin/env python3
"""Workstation Windows VM preflight: interactive desktop session, WDDM GPU and recorded adapters.

The VM `blast-wingpu` runs its single-use runner in the standard BlastQa autologon desktop (not a
service), with GPU1 passed through and an emulated display adapter kept for VNC. That emulated
adapter has no Vulkan driver, so it is recorded but never a failure. The game checks that follow
(depth probe, game health, High captures) still require every used device to be the expected
physical adapter; this preflight only refuses a session where they could not be meaningful.
Never graphics qualification by itself.
"""
import argparse
import json
import os
from pathlib import Path
import re
import shutil
import socket
import subprocess
import time

ADAPTER_QUERY = ("$ErrorActionPreference='Stop'; @(Get-CimInstance Win32_VideoController | ForEach-Object {@{name=[string]$_.Name;"
                 "compatibility=[string]$_.AdapterCompatibility;driverVersion=[string]$_.DriverVersion;status=[string]$_.Status;"
                 "pnpDeviceId=[string]$_.PNPDeviceID}}) | ConvertTo-Json -Depth 3")
FIREWALL_QUERY = ("$ErrorActionPreference='Stop'; @{profiles=@(Get-NetFirewallProfile | ForEach-Object {@{name=$_.Name;"
                  "enabled=[string]$_.Enabled;defaultInbound=[string]$_.DefaultInboundAction;defaultOutbound=[string]$_.DefaultOutboundAction}});"
                  "categories=@(Get-NetConnectionProfile | ForEach-Object {[string]$_.NetworkCategory});"
                  "enabledInboundBlockRules=@(Get-NetFirewallRule -Direction Inbound -Action Block -Enabled True).Count} | ConvertTo-Json -Depth 4")
STANDARD_USER = 'BlastQa'
SOFTWARE = ('llvmpipe', 'lavapipe', 'swiftshader', 'warp', 'basic render')


def session():
    import ctypes
    import getpass
    identifier = ctypes.c_ulong()
    if not ctypes.windll.kernel32.ProcessIdToSessionId(os.getpid(), ctypes.byref(identifier)):
        raise RuntimeError('Cannot observe the actual Windows session')
    return {'sessionId': identifier.value, 'user': getpass.getuser(), 'administrator': bool(ctypes.windll.shell32.IsUserAnAdmin())}


def nvidia(run):
    text = run(['nvidia-smi', '--query-gpu=name,driver_model.current,driver_version', '--format=csv,noheader'])
    rows = []
    for line in filter(None, (line.strip() for line in text.splitlines())):
        name, model, version = (part.strip() for part in line.split(',', 2))
        rows.append({'name': name, 'driverModel': model, 'driverVersion': version})
    return rows


def vulkan_devices(text):
    return [match.strip() for match in re.findall(r'deviceName\s*=\s*(.+)', text)]


def evaluate(report, expected):
    """Return failure reasons; an extra non-Vulkan display adapter is recorded, never refused."""
    errors = []
    expected = expected.casefold()
    if report['session'].get('sessionId') in (None, 0):
        errors.append('Runner is not in an interactive desktop session (session 0 is a service)')
    # Players run as standard users: an elevated runner could qualify a build that only works elevated.
    if report['session'].get('administrator') is not False:
        errors.append('Runner is not a standard (non-administrator) user')
    if str(report['session'].get('user', '')).casefold() != STANDARD_USER.casefold():
        errors.append('Runner is not the provisioned standard QA user ' + STANDARD_USER)
    gpus = [row for row in report['nvidia'] if expected in row['name'].casefold()]
    if not gpus:
        errors.append('nvidia-smi does not report the expected adapter')
    elif any('WDDM' not in row['driverModel'] for row in gpus):
        errors.append('Expected adapter is not on the WDDM display driver model')
    if not any(expected in row.get('name', '').casefold() for row in report['adapters']):
        errors.append('Windows display adapters do not include the expected GPU')
    devices = report.get('vulkanDevices')
    if devices is not None:
        if not any(expected in name.casefold() for name in devices):
            errors.append('Vulkan does not enumerate the expected adapter')
        report['vulkanSoftwareDevices'] = [name for name in devices if any(word in name.casefold() for word in SOFTWARE)]
        report['vulkanOnlyExpected'] = bool(devices) and all(expected in name.casefold() for name in devices)
    return errors


def udp_self_probe(timeout=3.0):
    """Diagnostic only: self-addressed UDP on loopback, the host address and a wildcard bind."""
    import ipaddress
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as route:
        route.connect(('192.0.2.1', 9))  # selects the default-route address; sends nothing
        host = route.getsockname()[0]
    result = {'hostAddressScope': 'private' if ipaddress.ip_address(host).is_private else 'other', 'cases': {}}
    for name, bind, target in (('loopback', '127.0.0.1', '127.0.0.1'), ('host', host, host), ('wildcard-to-host', '0.0.0.0', host)):
        with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as receiver, socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sender:
            receiver.bind((bind, 0)); receiver.settimeout(timeout); start = time.monotonic()
            sender.sendto(b'blast-gpu-probe', (target, receiver.getsockname()[1]))
            try:
                delivered = receiver.recvfrom(64)[0] == b'blast-gpu-probe'
            except OSError:
                delivered = False
            result['cases'][name] = {'delivered': delivered, 'seconds': round(time.monotonic() - start, 3)}
    return result


def run(output, expected):
    if os.name != 'nt' or os.environ.get('GITHUB_ACTIONS') != 'true':
        raise SystemExit('Run only inside the workstation Windows VM GitHub Actions job')
    def command(arguments):
        return subprocess.check_output(arguments, text=True, timeout=60)
    output.mkdir(parents=True, exist_ok=True)
    report = {'schemaVersion': 1, 'expectedAdapter': expected, 'runnerName': os.environ.get('RUNNER_NAME', ''),
              'scope': 'Workstation Windows VM session/adapter preflight; never graphics qualification', 'errors': []}
    report['session'] = session()
    report['nvidia'] = nvidia(command)
    adapters = json.loads(command(['pwsh', '-NoProfile', '-Command', ADAPTER_QUERY]) or '[]')
    report['adapters'] = adapters if isinstance(adapters, list) else [adapters]
    vulkaninfo = shutil.which('vulkaninfo')
    report['vulkanDevices'] = None
    if vulkaninfo:
        result = subprocess.run([vulkaninfo, '--summary'], capture_output=True, text=True, timeout=60)
        (output / 'vulkaninfo.txt').write_text(result.stdout + result.stderr)
        report['vulkanDevices'] = vulkan_devices(result.stdout)
    else:
        report['vulkanNote'] = 'vulkaninfo unavailable; the game depth probe/health/High checks record the Vulkan device'
    report['errors'] = evaluate(report, expected)
    report['passed'] = not report['errors']
    (output / 'session.json').write_text(json.dumps(report, indent=2) + '\n')
    network = {'schemaVersion': 1, 'scope': 'Diagnostic only; no raw addresses; never a qualification verdict'}
    try:
        network['firewall'] = json.loads(command(['pwsh', '-NoProfile', '-Command', FIREWALL_QUERY]))
    except Exception as error:
        network['firewallError'] = type(error).__name__
    try:
        network['udpSelfProbe'] = udp_self_probe()
    except Exception as error:
        network['udpSelfProbeError'] = type(error).__name__
    (output / 'network-diagnostics.json').write_text(json.dumps(network, indent=2) + '\n')
    print(json.dumps({'passed': report['passed'], 'errors': report['errors'], 'adapters': [row.get('name') for row in report['adapters']]}))
    return 0 if report['passed'] else 1


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--output', type=Path, default=Path('artifacts/windows-gpu-desktop'))
    parser.add_argument('--expected-adapter', default=os.environ.get('EXPECTED_ADAPTER', ''))
    arguments = parser.parse_args()
    if not arguments.expected_adapter:
        parser.error('--expected-adapter (or EXPECTED_ADAPTER) is required')
    raise SystemExit(run(arguments.output, arguments.expected_adapter))
