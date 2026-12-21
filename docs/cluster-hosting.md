# Public cluster operations

The shared service is `https://blast.burbuja-lab.dev`. Players use that address for
Quick Play and private rooms. A previously saved custom server address remains a
device-local choice.

R11 hosts the preferred game node `blast-r11` at `/nodes/r11`. R13 hosts
the fallback `blast-workstation` at `/nodes/workstation`. Both use the same
release and placement order through the shared gateway. Raspberry Pi and
DiveMac retain stopped copies from earlier deployments. `Blast.Cluster`
registers the `blast-primary-fallback` placement policy.
[Workstation hosting](workstation-ci.md).

For adaptive rooms it first ranks available execution capacity compatible with
the requested hosting preference, then uses the configured node order. Empty
coordination slots alone do not imply capacity to run another match. The kernel filters full/draining
servers and owns atomic capacity claims; HTTP gateway ordering alone does not
implement lobby placement.
Quick Play places waiting rooms on workers configured to run dedicated matches.
When those workers are busy, their configured order decides where the room waits.

```mermaid
flowchart LR
    Players --> Gateway[blast.burbuja-lab.dev: HTTPS gateway]
    Gateway --> Primary[R11: blast-r11]
    Gateway --> Fallback[R13: blast-workstation]
    Primary <--> Coordinator[Private gateway Valkey]
    Fallback <--> Coordinator
```

A dedicated match runs on its room’s owning node; a peer match runs on a qualified
player with that same node providing signalling and reserved relay fallback. The common API shares guest identity,
join codes and matchmaking through a dedicated authenticated Valkey backplane.
Reservations route sockets to each owning node via
`/nodes/r11/realtime/v1/connect` or `/nodes/workstation/realtime/v1/connect`.
The gateway strips the node prefix and exposes only player endpoints.

A worker outage ends the matches owned by that worker. The other worker can
accept new rooms when it has compatible capacity. Both workers depend on the
gateway and its private coordinator.

## Resource and service boundaries

The checked-in [Compose template](../deploy/cluster/compose.yaml) limits each game
worker to one CPU, 384 MiB including swap, 256 processes/threads and low relative
CPU priority. These are ceilings, not reserved memory. Lobby limits are explicit
per-node operator configuration and must come from measured workloads.

Native, supervised game tunnels expose only the game origin and the authenticated
backplane. The Pi has its own game-tunnel credential, with no SSH private key or
general access credential. Existing SSH tunnels, network routing, native services
and unrelated Docker stacks are independent.

Private deployment state lives in each operator's `Developer/blast-circuit-cluster`
directory: `.env`, `relay.env`, the Compose file, verified `runtime` and two plugin directories. The Pi
uses a user systemd `blast-relay` service; the Mac uses launchd
`dev.burbuja.blast-relay`. The game container is `blast-cluster-server-1`.
The gateway owns dedicated `blast-relay` and `blast-backplane` systemd services.
Never print secret environment files or full container inspection output.

## Build and update

Keep both nodes on the same verified portable server runtime and kernel revision.
The image supplies ASP.NET, curl and the nonroot account; the exact verified CI
runtime is mounted read-only at `/app`. Verify the runtime inventory, not merely
the base image tag. Pre-create `runtime/plugins/Realtime.Redis` and
`runtime/plugins/Blast.Cluster` for the child mounts. The worker writes its
ephemeral framework keys under its home directory, outside the runtime mount.
Build optional plugins from that exact source, separately from the portable server:

```sh
dotnet publish burbuja-kernel/plugins/Burbuja.Plugins.Realtime.Redis -c Release -m:1 -o artifacts/cluster-plugins/Realtime.Redis
dotnet publish src/Bomber.Cluster -c Release -m:1 -o artifacts/cluster-plugins/Blast.Cluster
dotnet run --project tests/Bomber.Cluster.Tests
```

Transfer only runtime DLLs, dependency/runtime JSON and reviewed `plugin.json`
manifests; exclude PDBs, private source, test files and host configuration. Retain
SHA-256 inventories, the server release metadata and the kernel commit with the
deployment receipt. Neither plugin is implicitly enabled in an ordinary standalone
server. Cluster hosts mount both plugins and select the policy explicitly.

`BLAST_NODE`, `BLAST_REGION`, `BLAST_ROUTE`, `BLAST_MAX_LOBBIES`, the verified image
and backplane connection differ by host. Both nodes share the guest-signing and
operator credentials. The backplane address points to each node's own protected
tunnel, so neither worker depends on reaching the other worker. Resolve current
tailnet addresses when a service needs an explicit bind or container host mapping.

Before a restart, query the authenticated local `/realtime/v1/servers`
fleet view, drain the target, and wait for its hosted rooms to empty. The
authenticated view includes the private rooms that also prevent a restart.
Starting in v0.55.0, a drain sends a countdown to each connected room,
including player-hosted matches. The server ends any room still occupied
when its warning elapses. The default notice is 120 seconds.
`Blast:MaintenanceNoticeSeconds` can shorten the interval on owned test
servers. The deploy adapter always allows the full 120-second warning. A drain pauses new
starts and admission into its rooms. Existing members can reconnect and
receive the current countdown. New Quick Play tickets use active servers.
Activating before the deadline cancels closure and resumes admission.
The protected adapter closes stragglers after the warning budget and
verifies that all affected workers are still drained and report zero rooms.
The first cutover from v0.54.0 uses the same bounded wait and operator close.
Existing v0.54.0 clients cannot display the in-room countdown.
For a release that changes the admission token, the single deployment
coordinator drains both workers before applying the verified runtime.
It verifies mounted hashes and the live release on both workers before
restoring placement and running a real match for each required target.
Keep the prior runtime and configuration for rollback.

Cluster sockets opt in to WebSocket compression, with compression history disabled
between messages. Older clients/servers may decline negotiation. The protocol's
uncompressed input-size limit remains enforced. Credentials travel in HTTP/upgrade
requests, outside game frames. See the kernel's opt-in compression contract and
[Microsoft's transport guidance](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/websockets?view=aspnetcore-10.0#compression).

### Readiness prerequisite for retiring legacy lobbies

Before deploying a server that removed the old `blast` lobby ID, confirm that
both host-resident Compose health checks use `blast-room`. A release package
replaces runtime bytes, not the operator's Compose file. The old exact-ID
health check would mark the new worker unhealthy even when the game is online.
Both the current and rollback runtimes advertise `blast-room`. Change the probes
under the normal drain procedure if still needed and verify container health
before restoring placement. LAN operators should likewise regenerate their
Compose context with the updated private-room check.

## Adaptive execution limits

From v0.29, `BLAST_MAX_LOBBIES` limits coordination rooms independently of
`BLAST_SIMULATIONS` (active dedicated matches) and `BLAST_PEER_MATCHES` (active
player-hosted matches with relay fallback reserved). Only `blast-room` and `blast-online` accept reservations. The retired
standalone modes are no longer registered. Peer capacity defaults to zero until guarded hardware measurements
pass. Keep the established physical CPU/memory ceilings during rollout.
[Adaptive rooms](smart-multiplayer.md) defines selection and recovery.

The verified v0.29.1 configuration is Pi **8 rooms / 2 simulations / 1 peer** and
DiveMac **1 room / 1 simulation / 0 peers**. The existing 1-CPU/0.5-CPU and
384-MiB ceilings remain unchanged. [Measured loads and qualification limits](smart-multiplayer-release-029.md#measured-operating-limits) distinguish room
capacity from simultaneous gameplay and retain the busy fallback limitation.


## Capacity and failure checks

### Pressure-aware placement extension

`Blast.Cluster` 1.3.0 defaults to reading `BlastCluster:AdmissionFile`, configured as
`/run/blast-admission/placement.json`. The host mounts the **directory**
`./admission` read-only, so atomic file replacements become visible inside Docker
(a single-file bind would retain the old inode). The document contains Unix
`at` and `excludedServers`. Fresh exclusions filter placement before the kernel
makes its atomic capacity claim. They also defer new simulation/relay claims inside existing rooms, while
preserving active claims and permitting releases. They do not alter operator
drains, move active matches, or change configured CPU/memory limits. Empty exclusions restore
the normal primary-first policy, even while the fallback still hosts rooms.

The private Burbuja host monitor observes CPU, thermal/power state, memory reserve
and protected-service health. Three consecutive bad samples defer new rooms;
six healthy samples restore preference. `tools/cluster/admission_publish.py`
publishes those recommendations on both game hosts. Its source inventory remains
private. Heavy transcription runs on the compute host, and its offline training
workers lower priority while transcription or realtime demand needs headroom.

A missing, corrupt, oversized, future-dated or older-than-90-second placement
snapshot falls back to the existing measured, resource-capped placement policy.
Thus the monitor is not a new availability dependency for the game. Heavy file
compute uses a separate fail-closed admission policy because its input can wait.
Manual drains remain authoritative throughout monitoring failure or recovery.

#### Optional in-process pressure

For a single Linux worker, load only the `Blast.Cluster` plugin from the
matching server archive. Point `Kernel__PluginsDirectory` at a directory
containing just the `Blast.Cluster/` subdirectory. These example environment
settings use the in-memory backplane and keep the cluster HTTP routes off the
game listener.

```ini
Kernel__NodeId=host-a
Realtime__Servers__0__Id=pool-a
Realtime__Placement=blast-primary-fallback
BlastCluster__ServerOrder__0=pool-a
BlastCluster__UseKernelPressure=true
Cluster__Enabled=true
Cluster__Role=all
Cluster__Http=false
```

List each eligible server ID in the placement order. An unlisted worker will
receive no rooms even when idle. Kernel pressure requires a registered agent
and explicit realtime server IDs or a `Kernel:NodeId` for the implicit server.

For an existing [Compose deployment](../deploy/cluster/compose.yaml),
`BLAST_KERNEL_PRESSURE=true` selects the agent and enables the kernel module.
The template still needs a private backplane, a public route and a placement
order matching the deployment. Replace the legacy Pi and Mac entries before
using it on other hosts. To return to file monitoring, set
`BLAST_KERNEL_PRESSURE=false` and recreate the worker.

The plugin ignores the file while the agent is selected. Local pressure
excludes all realtime servers on this worker. Controller advice excludes
server IDs matching reported node IDs. Placement reads advice on each
request and claim admission refreshes once a second.

The pinned kernel's built-in load and memory sensors support Linux and macOS.
Linux can also report thermal zones (the Compose threshold defaults to 78 °C).
An absent or expired local verdict adds no exclusion. Fresh samples with
no usable sensor data count as pressure. Three consecutive bad samples defer
new work until six healthy samples clear the verdict. Use file monitoring
on hosts without working sensors.

Keep file monitoring for the public fleet. Each Compose worker runs its own
controller, so it cannot report another worker's pressure. The agent also
lacks the host monitor's protected-service health checks.

#### Deployment checks

Update the matching server and plugins together when Kernel contracts change.
Use the protected fleet deployment for release changes that affect admission.
Preserve credentials and measured physical ceilings, and back up the old
runtime, plugins and Compose file. Before promotion, run `dotnet run --project tests/Bomber.Cluster.Tests`
and the public/managed QA profiles; verify both public sockets after installation.
`tools/cluster/placement-probe.mjs` verifies one owned private room and waits for
its **60-second empty-room retirement**, not merely seat removal. A zero-player
room still consumes capacity during that timeout, especially on a one-room node.

The 2026-10-24 extension passed 19 placement checks and the public/managed suites.
Public probes verified the updated fallback and primary, forced-pressure overflow
to the fallback, and recovery to the primary. An early overflow probe correctly
received no-capacity while its previous empty fallback probe room still owned the
only slot; subsequent checks retained that failure and waited for retirement.

The capacity probe uses real HTTP reservations, eight participants per room and
normal authoritative inputs. It exercises all three stages, maximum permitted rule
caps, repeated action edges at the client's actual 30 Hz cadence, and optional Hard
CPUs. Deaths, pickups and rematches remain real. Maximum configured item caps do
not prove all players simultaneously acquired maximum inventory; receipts retain
actual bombs, blasts, items, living players and accepted event counts.

```sh
dotnet build tests/Bomber.Performance.Probe -c Release -m:1
python3 tools/cluster/guard.py --output artifacts/capacity/pi-2x8 --hosts pi -- \
  dotnet tests/Bomber.Performance.Probe/bin/Release/net10.0/Bomber.Performance.Probe.dll \
  --capacity https://blast.burbuja-lab.dev artifacts/capacity/pi-2x8.json 120 2 8 0 pi
```

Repeat with `1 7` for one client plus seven Hard CPUs per room, and with the
fallback region/host. Increase room counts only after the previous stage and its
guard pass. Run generators off the game host. The guard records service identities,
HTTP/DNS response times, memory, swap, thermal and container health, and stops only
its child generator when a threshold or observation fails. A separate monitor SSH
connection avoids competing with diagnostic game traffic in a shared SSH stream.
Each host must first have a private `Developer/blast-circuit-cluster/monitor.json`
listing the existing endpoints and systemd units to protect; start from the
[generic example](../deploy/cluster/monitor.example.json). Keep personal service
inventories out of Git. An absent/invalid monitor configuration fails the run.

Receipts distinguish decoded snapshot bytes from actual network traffic, generation
gaps from delivery gaps, and a rejected load from a passing capacity stage. Warmup
is excluded from timing distributions. The probe fails above 150 ms p99 generation
or 300 ms p99 delivery gaps, on protocol errors, missing gameplay, wrong placement,
or failed seat cleanup. The `--direct-node` diagnostic bypasses public socket routing
and must never be presented as public-endpoint evidence.

After capacity tests, verify primary preference, overflow at the configured limit,
fallback during an owned game-node stop, surviving matches on the other node, and
primary preference after recovery. Do not stop an entire machine or its other
services to simulate a game-node failure. Final resource limits and measured results
belong in the dated verification receipt, not extrapolations from idle lobby counts.

### R13 capacity and gameplay route qualification

Use a disposable R13 worker with the release candidate, a 2-CPU quota, 768 MiB,
compression enabled, nine room slots, six simulation slots and one relay slot.
Give it its own lobby namespace and guest signing key. Use an off-host generator
and record the worker identity, CPU throttling, tick drops, memory pressure, GPU
qualification job, production health and seat cleanup. Measure 120 seconds of
six eight-player Top Rules matches. Repeat as one human and seven Hard CPUs per
room. Repeat six dedicated matches with one eight-player forced-relay match
during Linux GPU qualification. Qualify these workloads before increasing the
production limit.

Keep the production origin in place during the experiment. Use two protected
TLS endpoints reaching the same disposable worker. The edge endpoint serves
matchmaking and issues the normal node-prefixed socket reservation. The direct
endpoint accepts WebSocket upgrades at `/realtime/v1/connect`. Limit test
ingress to generator networks. Restrict the API and operator endpoints to their
existing boundary. Record any missing route or workload before making a decision.

Build `tests/Bomber.Performance.Probe` in Release. Set `PROBE` to the resulting
DLL and `EDGE`, `DIRECT`, `REGION` and `SERVER_ID` to the disposable endpoints
and placement. Run at least three pairs from each client network, alternating
which arm goes first.

```sh
dotnet "$PROBE" --capacity "$EDGE" edge-1.json 120 6 8 0 "$REGION" \
  --expect-server="$SERVER_ID" --stage=top-rules --reconnect --wait-retired
dotnet "$PROBE" --capacity "$EDGE" direct-1.json 120 6 8 0 "$REGION" \
  --expect-server="$SERVER_ID" --stage=top-rules --reconnect --wait-retired --socket-origin="$DIRECT"
python3 tools/cluster/compare_routes.py --server "$SERVER_ID" \
  --edge-origin "$EDGE" --direct-origin "$DIRECT" \
  --pair edge-1.json direct-1.json --pair edge-2.json direct-2.json \
  --pair edge-3.json direct-3.json
```

The probe times the latest acknowledged input from send attempt to the receipt
of a state snapshot on the same socket. It reports snapshot gaps and checks a
retained seat with fresh input after opening a replacement socket. Qualification
also needs the product client's automatic reconnect check and representative WAN
and mobile paths. A normal rematch can satisfy the retained-seat check. Repeat
the pair if either reconnect crossed a match boundary to keep rematch time out
of the route comparison. The comparator checks sequential trials and alternating
order, and looks for worst-client p95 acknowledgment
improvement of at least 15 ms in every pair, larger than the observed spread.
It allows up to 10 ms of added p99 snapshot gap and 250 ms of added reconnect
time per pair. Compare the receipts and protected-service health before changing
route advertisement. Use the existing gateway reservation route for rollback.

### R11 and R13 production capacity, December 3, 2026

On December 3 (Mexico City time), an off-host macOS client generator exercised
the public gateway at v0.53.0
(build 68, source `8490ded`). It placed private Top Rules matches on each worker
in turn and checked the owning server ID and reservation route. Each room had
eight WebSocket clients sending ordinary input at 30 Hz. Each trial required
40 seconds of gameplay, advancing input acknowledgments, bomb activity, a
retained-seat reconnect, and room retirement. The probe excluded the first
ten seconds from its steady-state timings.

One-room and two-room stages passed on both workers. At the configured
three-simulation limit, the table shows the range across three completed
trials per worker. For each trial the latency and gap figures use the worst
individual client. Run-to-run spread matters most on R13.

| Worker | Simultaneous rooms / clients | p95 input acknowledgment | p99 snapshot arrival gap | p99 server timestamp gap | Reconnect |
| --- | --- | --- | --- | --- | --- |
| R11 | 3 / 24 | 84.9–87.7 ms | 105.6–110.3 ms | 99 ms | 238–353 ms |
| R13 | 3 / 24 | 102.1–227.9 ms | 101.3–136.1 ms | 99 ms | 340–452 ms |

A fourth R11 attempt stopped when host CPU idle fell to 6%, below the 15%
guard. Its incomplete data is excluded from the ranges. The game cgroups
recorded zero CPU-quota throttles across the full-load trials. The fleet
returned to zero rooms and players and all simulation permits were available.
The results support keeping R11 preferred and retaining three simulations per
worker. They cover one client network and staggered room creation. Simultaneous
load on both workers, seven Hard CPUs per match and mobile paths need separate
measurements before increasing capacity.

To repeat the gameplay workload, build the version-matched Release probe and
start with one room. Run this command under host and protected-service monitoring.
Increase `ROOMS` only after gameplay, host health and retirement pass. Use
`workstation-r11` / `blast-r11` for R11 or `workstation` /
`blast-workstation` for R13, and a fresh receipt path per trial.

```sh
dotnet "$PROBE" --capacity https://blast.burbuja-lab.dev "$RECEIPT" 40 "$ROOMS" 8 0 \
  "$REGION" --expect-server="$SERVER_ID" --stage=top-rules --reconnect --wait-retired
```

During the v0.53.1 hardware qualification, 62 host samples between 01:32 and
02:20 UTC on December 4 recorded successful HTTP health checks for both game
workers. R13 ran two Linux GPU test workers. Its OCR health endpoint returned
HTTP 200 in all 62 samples (0.8–2.5 ms), available host memory reached a minimum
of 2.04 GiB, and the host paged out 1.35 GiB over the sampling window.
Neither game container recorded an OOM kill. The OCR endpoint measures service
readiness. Inference latency and the savings versus three parallel GPU test
workers would need a matched workload comparison.
