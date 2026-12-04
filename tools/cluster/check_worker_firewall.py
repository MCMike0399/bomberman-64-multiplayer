#!/usr/bin/env python3
"""Exercise worker isolation inside a fresh root-owned network namespace on R13."""
import errno
import os
from pathlib import Path
import pwd
import socket
import subprocess
import sys
from contextlib import ExitStack

from worker_firewall import subordinate_uids


def listener(stack, address, port=0):
    family = socket.AF_INET6 if ":" in address else socket.AF_INET
    sock = stack.enter_context(socket.socket(family, socket.SOCK_STREAM))
    sock.bind((address, port))
    sock.listen()
    return sock


def switch_user(uid):
    os.setgroups([])
    os.setgid(65534)
    os.setuid(uid)


def check_connect(uid, address, allowed):
    child = os.fork()
    if child == 0:
        switch_user(uid)
        try:
            with socket.create_connection(address, timeout=2):
                pass
        except OSError as error:
            denied = error.errno in (errno.EACCES, errno.ECONNREFUSED, errno.EHOSTUNREACH)
            os._exit(0 if denied and not allowed else 1)
        os._exit(0 if allowed else 1)
    if os.waitpid(child, 0)[1] != 0:
        raise AssertionError(f"UID {uid} connecting to {address}, expected allowed={allowed}")


def check_worker_reply(worker):
    read_port, write_port = os.pipe()
    child = os.fork()
    if child == 0:
        os.close(read_port)
        switch_user(worker)
        with socket.socket() as server:
            server.bind(("127.0.0.1", 0))
            server.listen()
            server.settimeout(3)
            os.write(write_port, str(server.getsockname()[1]).encode())
            os.close(write_port)
            client, _ = server.accept()
            with client:
                client.sendall(b"ok")
        os._exit(0)
    os.close(write_port)
    try:
        with os.fdopen(read_port) as pipe:
            port = int(pipe.read())
        with socket.create_connection(("127.0.0.1", port), timeout=2) as client:
            if client.makefile("rb").read() != b"ok":
                raise AssertionError("Missing worker reply")
    finally:
        if os.waitpid(child, 0)[1] != 0:
            raise AssertionError("Worker listener failed")


def main():
    if os.path.samefile("/proc/self/ns/net", "/proc/1/ns/net"):
        sys.exit("Run in a fresh network namespace: unshare --net python3 check_worker_firewall.py")
    subprocess.run(["ip", "link", "set", "lo", "up"], check=True)
    worker = int(subordinate_uids("blast")[0].split("-")[0]) + 1
    ci = pwd.getpwnam("blast-ci").pw_uid
    mapped_ci = int(subordinate_uids("blast-ci")[0].split("-")[0]) + 1
    relay = pwd.getpwnam("blast").pw_uid
    with ExitStack() as stack:
        origin = listener(stack, "127.0.0.1").getsockname()
        backend = listener(stack, "127.0.0.1").getsockname()
        proxy = listener(stack, "127.0.0.1").getsockname()
        other = listener(stack, "127.0.0.1").getsockname()
        other6 = listener(stack, "::1").getsockname()[:2]
        other_host = listener(stack, "127.0.0.2", backend[1]).getsockname()
        for address in (origin, backend, other, other6, other_host):
            check_connect(worker, address, True)
        for uid in (ci, mapped_ci):
            check_connect(uid, backend, True)
        load = [sys.executable, str(Path(__file__).with_name("worker_firewall.py")),
                "--origin-port", str(origin[1]), "--backplane-port", str(backend[1]),
                "--deploy-probe-port", str(proxy[1])]
        for _ in range(2):
            subprocess.run(load, check=True)
            check_worker_reply(worker)
            for uid in (0, relay):
                check_connect(uid, proxy, True)
            for uid in (ci, mapped_ci, worker, 65534):
                check_connect(uid, proxy, False)
            for address in (origin, backend):
                check_connect(worker, address, True)
                check_connect(relay, address, True)
                for uid in (ci, mapped_ci):
                    check_connect(uid, address, False)
            for address in (other, other6):
                check_connect(worker, address, False)
                check_connect(mapped_ci, address, True)
            check_connect(worker, other_host, False)
    print("PASS worker replies, outbound limits, relay and CI isolation before and after reload")


if __name__ == "__main__":
    main()
