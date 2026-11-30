"""Carry the disposable runner's public HTTPS and GitHub SSH over Tart exec."""

from contextlib import contextmanager
from http.server import BaseHTTPRequestHandler
import ipaddress
from pathlib import Path
import re
import select
import shlex
import socket
import socketserver
import subprocess
import tempfile
import threading
import time


PROXY_PORT = 43128
SSH_PORT = 43129
PROXY = f'http://127.0.0.1:{PROXY_PORT}'
PUBLIC_SUFFIXES = ('github.com', 'githubusercontent.com', 'githubassets.com',
                   'blob.core.windows.net', 'visualstudio.com', 'vsassets.io',
                   'microsoft.com', 'aka.ms', 'nuget.org', 'pypi.org', 'pythonhosted.org')
SSH_DIRECTORY = '/Users/admin/blast-ci-egress'


def destination(authority):
    match = re.fullmatch(r'([a-zA-Z0-9.-]+):(443|22)', authority)
    if not match:
        raise ValueError('Invalid CONNECT authority')
    host, port = match[1].lower(), int(match[2])
    if port == 22 and host == 'github.com':
        return host, port
    if port == 443 and any(host == domain or host.endswith('.' + domain) for domain in PUBLIC_SUFFIXES):
        return host, port
    raise ValueError('CONNECT target is outside the public build services')


def public_connection(host, port):
    addresses = socket.getaddrinfo(host, port, type=socket.SOCK_STREAM)
    for family, kind, protocol, _, address in addresses:
        ip = ipaddress.ip_address(address[0])
        if ip.is_global and not ip.is_multicast:
            upstream = socket.socket(family, kind, protocol)
            try:
                upstream.settimeout(12)
                upstream.connect(address)
                return upstream
            except OSError:
                upstream.close()
    raise OSError('No reachable public address for CONNECT target')


class ConnectHandler(BaseHTTPRequestHandler):
    timeout = 30

    def log_message(self, *args):
        # GitHub URLs can contain signed credentials. The proxy logs no requests.
        pass

    def do_CONNECT(self):
        try:
            host, port = destination(self.path)
        except ValueError:
            self.send_error(403)
            return
        try:
            upstream = public_connection(host, port)
        except OSError:
            self.send_error(502)
            return
        with upstream:
            self.send_response(200, 'Connection established')
            self.end_headers()
            sockets = {self.connection: upstream, upstream: self.connection}
            try:
                while readable := select.select(list(sockets), [], [], 300)[0]:
                    for source in readable:
                        chunk = source.recv(65536)
                        if not chunk:
                            return
                        sockets[source].sendall(chunk)
            except OSError:
                pass


class ConnectServer(socketserver.ThreadingMixIn, socketserver.UnixStreamServer):
    daemon_threads = True
    request_queue_size = 64


def setup_guest(tart, vm, public_key):
    config = f"""ListenAddress 127.0.0.1:{SSH_PORT}
PidFile {SSH_DIRECTORY}/sshd.pid
HostKey {SSH_DIRECTORY}/host
AuthorizedKeysFile {SSH_DIRECTORY}/client.pub
AllowUsers admin
PermitRootLogin no
PasswordAuthentication no
KbdInteractiveAuthentication no
AllowTcpForwarding remote
PermitListen 127.0.0.1:{PROXY_PORT}
GatewayPorts no
AllowAgentForwarding no
X11Forwarding no
PermitTTY no
LogLevel ERROR
"""
    command = """
set -eo pipefail
mkdir -m 700 "$1"
umask 077
printf '%s\n' "$2" > "$1/client.pub"
printf '%s\n' "$3" > "$1/sshd_config"
/usr/bin/ssh-keygen -q -t ed25519 -N '' -f "$1/host"
/usr/bin/sudo -n /usr/sbin/sshd -t -f "$1/sshd_config"
cat "$1/host.pub"
"""
    return subprocess.check_output([tart, 'exec', vm, '/bin/bash', '-c', command, '--',
                                    SSH_DIRECTORY, public_key, config], text=True, timeout=30).strip()


def stop(process):
    if process and process.poll() is None:
        process.terminate()
        try:
            process.wait(timeout=10)
        except subprocess.TimeoutExpired:
            process.kill()
            process.wait(timeout=5)


@contextmanager
def guest_egress(tart, vm):
    # The only host endpoint is a Unix socket in a private temporary directory.
    # SSH reaches a guest loopback-only process through Tart's control channel.
    with tempfile.TemporaryDirectory(prefix='blast-ci-egress-', dir='/tmp') as temporary:
        path = Path(temporary)
        key = path / 'client'
        subprocess.run(['/usr/bin/ssh-keygen', '-q', '-t', 'ed25519', '-N', '', '-f', key],
                       check=True, timeout=20)
        alias = 'blast-ci-guest'
        host_key = setup_guest(tart, vm, key.with_suffix('.pub').read_text().strip())
        hosts = path / 'known_hosts'
        hosts.write_text(alias + ' ' + host_key + '\n')
        endpoint = path / 'proxy.sock'
        daemon = tunnel = None
        with ConnectServer(str(endpoint), ConnectHandler) as proxy:
            thread = threading.Thread(target=proxy.serve_forever, daemon=True)
            thread.start()
            try:
                daemon = subprocess.Popen([tart, 'exec', vm, '/usr/bin/sudo', '-n', '/usr/sbin/sshd',
                                           '-D', '-e', '-f', SSH_DIRECTORY + '/sshd_config'])
                subprocess.run([tart, 'exec', vm, '/bin/bash', '-c',
                                f'for ((i=0;i<10;i++)); do /usr/bin/nc -z 127.0.0.1 {SSH_PORT}'
                                ' && exit 0; sleep 1; done; exit 1'], check=True, timeout=15)
                command = shlex.join([str(tart), 'exec', '-i', vm, '/usr/bin/nc', '127.0.0.1', str(SSH_PORT)])
                tunnel = subprocess.Popen(['/usr/bin/ssh', '-F', '/dev/null', '-NT', '-i', str(key),
                                           '-o', 'BatchMode=yes', '-o', 'StrictHostKeyChecking=yes',
                                           '-o', f'UserKnownHostsFile={hosts}', '-o', 'ExitOnForwardFailure=yes',
                                           '-o', 'ConnectTimeout=10', '-o', f'ProxyCommand={command}',
                                           '-R', f'127.0.0.1:{PROXY_PORT}:{endpoint}', f'admin@{alias}'])
                for _ in range(3):
                    check = subprocess.run([tart, 'exec', vm, '/usr/bin/curl', '-fsS', '--max-time', '8',
                                            '--proxy', PROXY, 'https://api.github.com/meta'],
                                           stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=12)
                    if check.returncode == 0:
                        break
                    if tunnel.poll() is not None:
                        raise RuntimeError('Tart egress tunnel exited before GitHub connectivity check')
                    time.sleep(1)
                else:
                    raise RuntimeError('DiveMac guest could not reach GitHub through its egress proxy')
                yield
            finally:
                stop(tunnel)
                stop(daemon)
                proxy.shutdown()
                thread.join(timeout=5)
