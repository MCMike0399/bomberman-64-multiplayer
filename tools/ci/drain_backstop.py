"""Wait behind the deployment admission fence and close remaining rooms."""
import time


def workers(fleet, server_ids):
    rows = fleet.get("value")
    if not isinstance(rows, list) or any(not isinstance(row, dict) for row in rows):
        raise RuntimeError("Invalid authenticated fleet inventory")
    result = {}
    for server_id in server_ids:
        matches = [row for row in rows if row.get("serverId") == server_id]
        if len(matches) != 1 or matches[0].get("state") not in ("active", "draining"):
            raise RuntimeError("A deployment worker is missing or has an invalid admission state")
        result[server_id] = matches[0]
    return result


def owner_view(read_worker, owner):
    view = read_worker(owner)
    if not isinstance(view, dict) or view.get("nodeId") != owner:
        raise RuntimeError("Authenticated deployment probe reached the wrong worker")
    return view


def read_owners(read_worker, server_ids):
    """Peer discovery can expire during an outage. Each worker owns its local inventory."""
    return {"value": [workers(owner_view(read_worker, owner), (owner,))[owner] for owner in server_ids]}


def verify_rejoined(read_worker, server_ids, *, suffix=""):
    """Require reciprocal discovery and working hosted-room queries after restart."""
    server_ids = tuple(server_ids)
    expected = [owner + suffix for owner in server_ids]
    for owner in server_ids:
        for row in workers(owner_view(read_worker, owner), expected).values():
            if row["state"] != "active" or not isinstance(row.get("hosted"), list):
                raise RuntimeError("A deployment worker has not rejoined the active fleet")


def wait_for_fence(read_fleet, server_ids, *, clock=time.monotonic, sleep=time.sleep):
    server_ids = tuple(server_ids)
    if not server_ids:
        raise ValueError("The admission fence needs worker identities")
    until = clock() + 30
    while clock() < until:
        if all(row["state"] == "draining" for row in workers(read_fleet(), server_ids).values()):
            return
        sleep(1)
    raise RuntimeError("Deployment workers did not confirm the admission fence")


def inventory(fleet, server_ids):
    result = {}
    for server_id, worker in workers(fleet, server_ids).items():
        if worker["state"] != "draining":
            raise RuntimeError("A deployment worker is no longer drained")
        count, hosted = worker.get("lobbies"), worker.get("hosted")
        if type(count) is not int or count < 0 or not isinstance(hosted, list):
            raise RuntimeError("Authenticated hosted room inventory unavailable")
        ids = set()
        for room in hosted:
            room_id = room.get("lobbyId") if isinstance(room, dict) else None
            if not isinstance(room_id, str) or not room_id or room_id in ids:
                raise RuntimeError("Invalid hosted room identity")
            ids.add(room_id)
        result[server_id] = (count, ids)
    return result


def finish_draining(read_fleet, close_room, server_ids, *, notice_seconds=120, clock=time.monotonic, sleep=time.sleep):
    """The adapter must drain every target before calling this function.

    close_room(server_id, lobby_id) returns the operator API status. The caller owns endpoint
    selection, request authentication and the deployment transaction lock.
    """
    server_ids = tuple(server_ids)
    if type(notice_seconds) is not int or not 5 <= notice_seconds <= 120 or not server_ids:
        raise ValueError("The drain requires worker identities and a 5–120 second notice")
    force_at = clock() + notice_seconds + 30
    settle_by = force_at + 30
    submitted = set()
    evicted = 0
    while True:
        snapshot = inventory(read_fleet(), server_ids)
        if all(count == 0 and not ids for count, ids in snapshot.values()):
            return evicted
        now = clock()
        if now >= settle_by:
            raise RuntimeError("Deployment workers did not confirm zero rooms after the maintenance deadline")
        remaining = {(owner, room) for owner, (_, rooms) in snapshot.items() for room in rooms} - submitted
        if now >= force_at and remaining:
            owner, room_id = min(remaining)
            status = close_room(owner, room_id)
            if status not in (200, 202, 204, 404):
                raise RuntimeError("Authenticated maintenance room close failed")
            evicted += status != 404
            submitted.add((owner, room_id))
            continue
        sleep(min(1, (force_at if now < force_at else settle_by) - now))
