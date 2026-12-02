#!/usr/bin/env python3
"""Compare paired capacity receipts from two socket routes to the same worker."""
import argparse
from datetime import datetime
import json
import math
from pathlib import Path
from urllib.parse import urlsplit


def socket_authority(url):
    parsed = urlsplit(url)
    if parsed.scheme not in ("https", "wss") or not parsed.hostname:
        raise ValueError("A route comparison requires two TLS socket origins.")
    return parsed.hostname, parsed.port or 443


def statistic(client, series, quantile):
    sample = client[series]
    value = sample[quantile]
    if type(value) not in (int, float) or not math.isfinite(value) or value <= 0 or sample["count"] <= 0:
        raise ValueError(f"Missing valid {series} observations.")
    return value


def read_trial(path, origin, server):
    receipt = json.loads(path.read_text())
    if (receipt["schemaVersion"] != 2 or receipt["passed"] is not True or receipt["errors"] or
            not receipt["reconnectRequested"] or not receipt["waitRetired"]):
        raise ValueError(f"Load, reconnect and room retirement must pass in {path.name}.")
    rooms = receipt["rooms"]
    if len(rooms) != receipt["count"] or any(room["server"] != server or room["cleanupErrors"] for room in rooms):
        raise ValueError(f"Worker placement or cleanup differs in {path.name}.")
    if any(len(room["clients"]) != receipt["humans"] for room in rooms):
        raise ValueError(f"Missing client results in {path.name}.")
    clients = [client for room in rooms for client in room["clients"]]
    if any(client["error"] or socket_authority(client["connectOrigin"]) != origin for client in clients):
        raise ValueError(f"Socket routes differ from the requested origin in {path.name}.")
    reconnect = rooms[0]["reconnectMs"]
    if type(reconnect) not in (int, float) or not math.isfinite(reconnect) or reconnect <= 0:
        raise ValueError(f"Missing reconnect result in {path.name}.")
    advanced = rooms[0].get("reconnectAdvancedMatch")
    if advanced is True:
        raise ValueError(f"Reconnect includes a rematch in {path.name}. Repeat the pair.")
    if advanced is not False:
        raise ValueError(f"Missing reconnect match result in {path.name}.")
    workload = (receipt["admissionToken"], receipt["seconds"], receipt["inputHz"], receipt["count"],
                receipt["humans"], receipt["bots"], tuple(room["stage"] for room in rooms),
                tuple(client["compressed"] for client in clients))
    started = datetime.fromisoformat(receipt["started"])
    completed = datetime.fromisoformat(receipt["completed"])
    if started.utcoffset() is None or completed.utcoffset() is None or completed <= started:
        raise ValueError(f"Invalid trial timing in {path.name}.")
    return started, completed, workload, {
        "inputAckP95Ms": max(statistic(c, "inputAckLatencyMs", "p95") for c in clients),
        "snapshotGapP99Ms": max(statistic(c, "arrivalGapMs", "p99") for c in clients),
        "reconnectMs": reconnect,
    }


def compare(pairs, edge, direct, server):
    if len(pairs) < 3 or edge == direct:
        raise ValueError("Supply at least three trial pairs and two different TLS origins.")
    runs = []
    starts = set()
    reference = None
    previous_end = None
    previous_first = None
    for edge_file, direct_file in pairs:
        row = {}
        timing = []
        for name, path, origin in (("edge", edge_file, edge), ("direct", direct_file, direct)):
            started, completed, workload, row[name] = read_trial(path, origin, server)
            if started in starts or reference is not None and workload != reference:
                raise ValueError("Trial receipts must be distinct and have identical workloads and compression.")
            starts.add(started)
            reference = workload
            timing.append((started, completed, name))
        first, second = sorted(timing)
        if first[1] > second[0] or (previous_end is not None and previous_end > first[0]):
            raise ValueError("Trials must run sequentially on the shared worker.")
        if first[2] == previous_first:
            raise ValueError("Alternate which socket route runs first in each pair.")
        previous_end, previous_first = second[1], first[2]
        runs.append(row)

    gains = [row["edge"]["inputAckP95Ms"] - row["direct"]["inputAckP95Ms"] for row in runs]
    spread = max(max(row[k]["inputAckP95Ms"] for row in runs) - min(row[k]["inputAckP95Ms"] for row in runs)
                 for k in ("edge", "direct"))
    max_gap_regression = max(row["direct"]["snapshotGapP99Ms"] - row["edge"]["snapshotGapP99Ms"] for row in runs)
    max_reconnect_regression = max(row["direct"]["reconnectMs"] - row["edge"]["reconnectMs"] for row in runs)
    return {
        "trials": runs,
        "inputAckGainRangeMs": [min(gains), max(gains)],
        "inputAckRunSpreadMs": spread,
        "maxSnapshotGapRegressionMs": max_gap_regression,
        "maxReconnectRegressionMs": max_reconnect_regression,
        "directMeetsTimingCriteria": min(gains) >= 15 and min(gains) > spread
        and max_gap_regression <= 10 and max_reconnect_regression <= 250,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--edge-origin", required=True)
    parser.add_argument("--direct-origin", required=True)
    parser.add_argument("--server", required=True)
    parser.add_argument("--pair", action="append", nargs=2, type=Path, required=True, metavar=("EDGE", "DIRECT"))
    args = parser.parse_args()
    try:
        result = compare(args.pair, socket_authority(args.edge_origin), socket_authority(args.direct_origin), args.server)
    except (KeyError, TypeError, ValueError, OSError) as error:
        parser.error(str(error))
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
