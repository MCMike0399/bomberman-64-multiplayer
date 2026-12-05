# Peer hosting in private lobbies

Choose **Player hosted** when creating a private room. The owner shares the
code, edits rules and starts matches. A different player may run the simulation.
[Adaptive multiplayer rooms](smart-multiplayer.md) covers Automatic, Server only
and worker placement. The separate standalone peer and random lobby APIs are
retired.

The cluster authenticates membership and reserves fallback relay capacity.
Gameplay uses encrypted direct WebRTC channels when healthy, otherwise the
authenticated WebSocket relay. The HUD shows **Direct P2P**, **P2P + relay**,
or **Relay**. Switching route does not change the simulation owner.

## Failure behavior

- Losing the selected authority returns everyone to the same lobby with the
  same code and rules. The interrupted match awards no winner. The room owner
  can start a new match with at least two humans.
- A guest leaving or reconnecting does not reset a healthy match. Retained
  seats can reconnect without reclaiming authority. New seats have to wait.
- Host or match changes invalidate old peer epochs. Silent direct-link loss
  can fall back to the relay without resetting the match.
- A worker failure ends its rooms. Worker failover applies to new rooms.

## Boundaries

The coordinator assigns signalling/relay sender identity from the authenticated
connection. Guests can send input only to the elected host; only that host can
send stage/state snapshots to guests. A versioned handshake prevents older clients from starting an unsupported peer
match; clients that do not negotiate within ten seconds are removed with an
update message. Frame size, per-connection traffic, relay
byte budgets, client buffers and rendering payloads are bounded. Player-hosted
stage/state/result shapes are validated before presentation.

Peer hosting trusts the host to run fair game rules; it is not an anti-cheat
service. Direct peers necessarily learn each other's connection addresses.
Private rooms are protected by their shareable code, not a separate account or
friend-approval system. Keep codes and raw connection traces out of public logs.

Peer authority uses a monotonic real-time clock at 30 Hz, independently of
rendered frames. Signalling has a separate bounded outbound queue so initial
eight-player stage/appearance traffic cannot evict ICE offers or answers.
Loopback sessions use local candidates without an Internet STUN lookup.

The client uses the official [Godot WebRTC extension](https://github.com/godotengine/webrtc-native)
1.2.2-stable, pinned by SHA-256 in
[the bootstrap](../tools/networking/bootstrap_webrtc.py). It wraps libdatachannel,
ICE, DTLS and SCTP. Native binaries remain ignored build dependencies; packaging
includes the required notices. [Cloudflare's public STUN endpoint](https://developers.cloudflare.com/realtime/sfu/get-started/connection-patterns/)
provides public address discovery. If STUN or direct UDP cannot work, the game
uses its existing cluster relay; it does not depend on a separately provisioned
TURN service.

## Verification entrypoints

- `dotnet run --project tests/Bomber.Game.Tests -- --online-rooms`: minimum human
  count, FIFO admission, authenticated routing, host transfer, stale generations
  and host lease expiration.
- `dotnet run --project tests/Bomber.Client.Tests`: real simulation snapshots
  plus malformed and oversized rendering payload rejection.
- `dotnet run --project tests/Bomber.Smoke -- SERVER --peer-only`: three actual
  HTTP/WebSocket clients, forced relay gameplay, departure and stalled-host
  takeover. `--quick-only` checks public waiting rooms and automatic start.
- `python3 tools/playtest/run.py --scenario peer-rooms --start-server --build`:
  real WebRTC links, gameplay, direct packet counters, silent-link failure and
  relay recovery, replacement direct connections, eight-player direct delivery, real-time pacing,
  and graphical UI captures. The standalone `peer-capacity` scenario retains the
  eight-player signalling-burst regression.
- The opt-in `peer-external` harness scenario runs independent processes on
  different machines. Start a creator, read its private `peer-external.json`,
  then start two processes with `--peer-code=CODE`. All use the same
  `--playtest-server=URL`. It asserts direct gameplay and a replacement host.
  It is excluded from the automatic suite because it needs external peers.

Local loopback checks, cross-machine checks, public cluster routing, rendered
screenshots and arbitrary Internet/NAT compatibility are distinct evidence.
Consult [verification](verification.md) for the actual tested release receipts.

## Online stage protocol 2 (v0.28)

Protocol 2 introduced layered-stage admission in v0.28; protocol 3 added adaptive
authority and packet semantics in v0.29. Protocol 4 removed Fast equipment,
accelerated bomb motion and retired item exclusions; preserving `motionRate` at
1 alone does not preserve those semantics. Greedy Trap adds the required
`X-Blast-Protocol: 6` gate so protocol-4 loadout-compatible clients cannot
receive an unsupported arena. This requires a coordinated client/server release;
the map PR does not deploy either component. Both
the gateway-facing API and actual worker echo the supported version. Older
clients receive an actionable update error before receiving incompatible game
state. Health/readiness, operator authentication and leaving or
cancelling retain their existing paths. The client also rejects older API/worker
responses before consuming gameplay, which covers a mixed-version fleet.

Peer hello uses the same revision. A mixed peer roster cannot start, and
incompatible clients receive an update notice. Lower terrain cells are validated
as one bounded optional layer, including fractional ramps and authored wall
heights; a third layer or malformed lower cell is rejected before rendering.


## Native signalling order regression

The desktop verification pass found that the native extension rejects ICE
candidates before a remote SDP has been installed. `GodotPeerLink` now retains
a bounded 128-candidate queue until the remote description succeeds, validates
candidate/media lengths and clears pending candidates on disposal. This changes
transport preparation only; gameplay rules and rendering are unchanged.
`peer-ice-order` reproduces the old failure with actual native connections by
delivering candidates first, then requires a real data packet after connection.
It is required in archived regression on each OS. Capacity/recovery tests retain
their Direct P2P assertions and bounded native-state diagnostics; a valid relay
match and a healthy direct path remain separate witnesses.
