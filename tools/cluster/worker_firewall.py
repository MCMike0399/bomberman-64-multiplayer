#!/usr/bin/env python3
"""Load the R13 host-network worker policy as a single nftables transaction."""
import argparse
import pwd
import subprocess


def subordinate_uids(account):
    output = subprocess.check_output(["getsubids", account], text=True)
    ranges = []
    for row in output.splitlines():
        _, owner, first, count = row.split()
        start, size = int(first), int(count)
        if owner != account or start < 1 or size < 1 or start + size > 2**32 - 1:
            raise ValueError(f"Invalid subordinate UID allocation for {account}")
        ranges.append(f"{start}-{start + size - 1}")
    if not ranges:
        raise ValueError(f"No subordinate UIDs allocated to {account}")
    return ranges


def port(value):
    number = int(value)
    if not 1 <= number <= 65535:
        raise argparse.ArgumentTypeError("Expected a TCP port from 1 through 65535")
    return number


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--origin-port", type=port, required=True)
    parser.add_argument("--backplane-port", type=port, required=True)
    parser.add_argument("--deploy-probe-port", type=port,
                        help="Loopback verification proxy on the deployment coordinator")
    args = parser.parse_args()
    probe_rule = ""
    if args.deploy_probe_port is not None:
        if args.deploy_probe_port in (args.origin_port, args.backplane_port):
            parser.error("The verification proxy needs its own port")
        deploy = pwd.getpwnam("blast").pw_uid
        probe_rule = (f"ip daddr 127.0.0.1 tcp dport {args.deploy_probe_port} "
                      f"meta skuid != {{ 0, {deploy} }} counter reject with tcp reset")
    worker = ", ".join(subordinate_uids("blast"))
    ci = ", ".join([str(pwd.getpwnam("blast-ci").pw_uid), *subordinate_uids("blast-ci")])
    ports = f"{args.origin_port}, {args.backplane_port}"
    # The game answers inbound player sockets and initiates only its health check
    # and Valkey connection. The host-side relay and deploy runner use the base UID.
    rules = f"""table inet blast_worker
delete table inet blast_worker
table inet blast_worker {{
    chain output {{
        type filter hook output priority filter - 5; policy accept;
        ct direction reply accept
        {probe_rule}
        meta skuid {{ {ci} }} fib daddr type local tcp dport {{ {ports} }} counter reject with tcp reset
        meta skuid {{ {worker} }} ip daddr 127.0.0.1 tcp dport {{ {ports} }} accept
        meta skuid {{ {worker} }} counter reject with icmpx type admin-prohibited
    }}
}}
"""
    subprocess.run(["nft", "-f", "-"], input=rules, text=True, check=True)


if __name__ == "__main__":
    main()
