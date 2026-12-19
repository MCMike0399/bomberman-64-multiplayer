# Workstation hosting, deployment and GPU qualification

Since December 3, 2026, R11 is preferred for new Blast rooms. R13
(Alienware 2) provides fallback capacity and runs the protected deployment
coordinator and Linux GPU qualification. R11 also runs Windows GPU
qualification in `blast-wingpu`, with the RTX 2080 SUPER reserved from boot.

## What runs where

| Role | Host |
| --- | --- |
| Preferred game node `blast-r11` | R11, via the shared public gateway |
| Fallback game node `blast-workstation` | R13, via the shared public gateway |
| Public gateway and Valkey coordinator | Edge gateway |
| Deployment runner `blast-deploy` | R13, one single-use runner per job |
| Linux GPU qualification `blast-gpu` | R13, rootless RTX 3090 container with two parallel workers |
| Linux GPU qualification `blast-gpu-burbi` | burbi-box, rootless NVIDIA L4 container with one worker |
| Windows GPU qualification `blast-gpu` | R11, Windows Server 2025 VM `blast-wingpu` on GPU1 |
| Functional and crossplay lanes | GitHub-hosted |
| Trusted main Apple Silicon package and saved-settings startup | DiveMac with a recent readiness heartbeat, otherwise GitHub-hosted |
| Signed update from the latest published Mac client | Fresh DiveMac guest with both main and updater heartbeats, otherwise GitHub-hosted |

Public clients use one game origin. Reservations select `/nodes/r11` or
`/nodes/workstation` according to the owning worker. Each worker has nine room
slots, three simulation slots, one relay slot, and a 2-CPU, 768 MiB container
ceiling. Run the [capacity probe](cluster-hosting.md#capacity-and-failure-checks)
before raising these limits.

## DiveMac package runner

The Verification package job can start on DiveMac while the hosted Windows,
Linux and server jobs run. It uses the existing package commands and uploads
the same ZIP, DMG and receipts. A second disposable guest runs the saved-settings
startup gate on those exact bytes. The startup guest also checks both native replays and all arena inputs from
the DMG. A third fresh guest can run the signed update on the same ZIP.
On main with DiveMac available, four hosted regression jobs start beside
startup. Quick Play uses the fifth hosted slot. After crossplay, a hosted job
runs tours 16–18. After the update gate, DiveMac runs tours 19–20, water
and menu preview in a fresh guest with the exact `blast-divemac-mac-local-<run id>` label. Install the
matching controller before enabling this layout. Regression and crossplay
consume the same package. Reruns use `macos-15`. Ready PRs can request the first tour shard as described below.

The controller in [divemac_runner.py](../tools/ci/divemac_runner.py) needs a
stopped Apple Silicon Tart guest with the macOS SDK and Python 3 available,
the checksum-verified GitHub Actions ARM64 runner archive, and a Softnet
launcher blocking the guest's host bridge. With DiveMac's VPN active, virtual
NAT can time out on public internet requests. [divemac_egress.py](../tools/ci/divemac_egress.py)
carries the guest's allowlisted HTTPS and GitHub SSH through Tart's control
channel. It uses a per-job SSH key, a guest loopback listener, and a private
host Unix socket. Verify public GitHub connectivity and denied host, LAN and
tailnet access before enabling the controller. The guest has no host shares,
clipboards, USB devices, operator credentials or data. Install both controller
modules outside the workflow checkout. The controller needs repository Actions read,
Administration write for JIT registration, and Variables write for the
heartbeat. Host API credentials stay on the host. All outside-contributor
workflows must require approval.

One guest serves one job. Before the GitHub runner starts a step, the guest
hook verifies the workflow identity and waits for the operator controller to
confirm the exact main job is assigned to that guest. Assignment confirmation reads the selected GitHub job by ID and rechecks its
run, attempt, source, label, runner and current main. A temporarily unavailable
API leaves the guest waiting inside the original permit window. The runner and
guest are discarded when the job exits. The controller refreshes `BLAST_DIVEMAC_READY_AT`
while the host is available (one 4-vCPU, 8 GiB guest). The controller clears
the heartbeat on its first poll that detects critical memory pressure, a busy
guest or desktop lock, or a failed readiness probe. Green (normal) and yellow
(warning) permit a single guest. Red (critical) and unknown readings prevent
new launches. A change in pressure does not interrupt an active job. Newly scoped runs then select hosted
macOS. If the controller disappears without clearing the heartbeat, it expires
after two minutes. To return to hosted immediately, stop the controller and set the
variable to `0`. If a DiveMac job failed after picking up the work,
rerun failed jobs. If it is still queued without a runner, cancel that
Verification run and dispatch a fresh one after clearing the heartbeat.

### Signed update on DiveMac

Create the variable `BLAST_UPDATE_READY_AT` with value `0` in the secret-free
`divemac-routing` environment. Install the update-capable controller while
idle and verify it refreshes both that timestamp and `BLAST_DIVEMAC_READY_AT`.
A missing or stale update signal keeps older controllers on hosted updates.
For a new version, the first main attempt reserves the update guest at scope
time. After startup exits, the controller authorizes only the exact
`blast-divemac-update-gate-<run id>` assignment for current main. The job
has 40 minutes and the controller allows 45 minutes. Already-published builds
keep the Linux identity check. A failed-job retry uses hosted macOS even
when the original scope outputs are reused.

### Ready-PR tour on DiveMac

The secret-free `divemac-routing` GitHub environment holds the variable
`BLAST_TOUR_READY_AT`, initially `0`. Give the controller permission to update
that environment variable. The scope job reads it when its runner starts.
Repository variables are captured earlier and can expire during hosted queueing.
The separate main heartbeat keeps serving main package and startup jobs.

For a pilot, install the controller outside the checkout while idle and start it
with `--pr-tours <full PR head SHA>`. Once its heartbeat is fresh, set the
repository variable `BLAST_DIVEMAC_PR_TOUR` to that same SHA **before** opening
the PR or marking it ready. The first attempt can send `tours-1` from the
[selected Mac plan](ci.md#installed-mac-coverage) to the guest.
The remaining parts stay hosted. The controller checks the live PR, repository,
base branch, head, test-merge revision and exact assigned job before permitting
checkout. Compare the resulting renderer, tour receipts, pickup time and total
job duration with hosted runs. The tour has a 90-minute workflow limit and a
95-minute controller watchdog.

After a successful pilot, `auto` on both sides admits an eligible ready PR.
A stale heartbeat, earlier active first-attempt PR in automatic mode, active
main release or unavailable routing API selects hosted at scope time. PR retries
always use hosted macOS. They cannot claim the guest even when GitHub keeps a
[retry listed as queued](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46917239048).
A superseded head of the same PR cannot hold the slot after a push. Look for
`Mac tours:` in the Verification scope log to see the selected route, a
competing run ID or the failed queue lookup. Main jobs have priority when
the controller selects work. An assigned tour runs to completion on its
single guest. A release arriving during that tour sees the withdrawn heartbeat
and can use hosted macOS. GitHub cannot retarget a job already queued for a
particular label. If the host disappears after selection, rerun the affected
job on the same revision after the attempt finishes. Disarm new selections by
clearing the repository variable; allow any already-routed job to finish
before disabling the controller option.

## Isolation boundaries

- Production and deployment run as an unprivileged service account with rootless
  Podman. The game container binds only loopback; its wstunnel relay is the only
  public exposure.
- GPU CI runs as a separate unprivileged account. Linux jobs execute in a fresh
  Ubuntu 24.04 container with the selected GPU injected through NVIDIA CDI.
- Windows jobs execute in the VM `blast-wingpu` on R11. GPU1 is bound to `vfio-pci`
  from boot and belongs to the VM; the host never uses it. The guest also has an
  emulated display adapter (no Vulkan) for VNC, so Vulkan sees only the NVIDIA
  GPU. The runner runs in the standard (non-administrator) `BlastQa` autologon
  desktop, not as a service and not elevated, so graphical tests get a real
  interactive session with a player's privileges.
- Service accounts have scoped public-internet egress and DNS on each host.
  The Windows runner broker is available only from the R11 VM network.
- Every runner is single use (GitHub JIT configuration or `--ephemeral`). The
  R13 controller issues `blast-gpu-linux-<epoch>-<hex>` runners labelled
  `[self-hosted, blast-gpu, Linux, X64]`. The R11 controller issues
  `blast-gpu-windows-<epoch>-<hex>` runners labelled `[self-hosted, blast-gpu, Windows, X64]`. An
  operator job-start guard, outside the checkout, rejects anything other than the
  allowed workflow on trusted `main` before any step runs: `promote.yml`/`release.yml`
  for `blast-deploy`, `gpu-qualification.yml` for `blast-gpu`.
- Root access to each host includes access to its service configuration and
  runner credentials. Each runner credential is limited to this repository.

## GPU qualification

On December 19, 2026, the default Linux qualification changed to run R13
and burbi-box together. The `linux-host` dispatch choices are `both`, `r13`,
`burbi-box` and `automatic`. Automatic reads `BLAST_GPU_LINUX_HOST` and
defaults to `both` when unset. A single-host run still covers the entire
suite. Check both controllers before dispatch. Queued jobs stay on their
selected hosts.

On burbi-box, `blast-burbi-runner` creates one single-use `blast-burbi-linux-*`
runner for a queued trusted main job with labels
`[self-hosted, blast-gpu-burbi, Linux, X64]`. It requires `blast-ci-firewall`.
The container has four CPUs and 12 GiB of memory. Burbi-box runs one tour worker.
The separate label and prefix keep R13 from claiming or deleting its runners.
The burbi-box job guard allows only the Linux qualification job and the
[Burbi-box GPU gameplay check](../.github/workflows/burbi-gpu-smoke.yml) on main.

The controller resolves the current GPU UUID through CDI before registration
and probes Vulkan in a disposable container. On a hardware change, verify
the adapter in [the Linux plan](../tools/ci/gpu_linux.py) and the controller
against what the game reports. Keep `BLAST_GPU_LINUX_HOST=r13` while the
driver is unavailable. Earlier Tesla T4 receipts retain their device identity.

Dispatch the gameplay check to verify registration, the physical Vulkan
adapter and a windowed High match in the checksum-pinned v0.63.0 AppImage.
Confirm the runner exits and its registration disappears. This check
produces no release qualification receipt.

Since 2026-11-29 trusted main Verification starts `gpu-qualification.yml` itself
(job `Start workstation GPU qualification`, `early=true`) as soon as both desktop
packages, both player downloads and the server exist (about 6 minutes in since
2026-11-30, when the server package moved to its own short job; the managed lane
tests that archive in parallel and finalization still requires it to pass), when
the release policy requires real GPUs (major/minor versions). Both lanes then run
beside the hosted lanes instead of after them. `finalize` binds receipts only
after that same Verification run has succeeded; it waits up to 90 minutes, so a
rerun of failed hosted jobs still counts. Manual dispatch remains available for any
complete, successful current-main Verification run:

```sh
gh workflow run gpu-qualification.yml -f verification-run-id=<Verification run>
```

`select` runs `tools/ci/gpu_select.py` once for both lanes: current main only,
the exact Verification (still running is allowed only for an early start, which
needs just the GPU inputs), the major/minor policy for early starts, and dedupe.
Each run is titled `GPU qualification of Verification <run>` and keeps a
`gpu-qualification-key` artifact (version, render fingerprint, source, Verification
run). Only attempts on the same source count, because promotion needs exact-source
receipts: a passing attempt is not requalified, a running one blocks another, and a
failed attempt is never retried automatically. A cancelled attempt tied to another
Verification run (superseded, or replaced by a rerun) does not block. After
diagnosis, dispatch again with `-f diagnosed-failure-run=<that run>`. An early run
cancels an in-progress qualification when a newer main supersedes it. A manual
dispatch queues behind the active qualification. `gpu-start` never dispatches twice
for one Verification run and does not fail Verification if dispatch fails;
promotion of a major/minor then fails closed until a qualification passes.
Finalization stops waiting if main moves past the source.

All selected hosts run in parallel from the same Verification artifacts.

- **Linux** runs the Vulkan device check, original High captures, 2x resources
  and all-stage strict repeats on each selected adapter. In a combined run,
  [the Linux plan](../tools/ci/gpu_linux.py) assigns disjoint cases to the
  two GPUs. R13 runs the terrain and water preset transitions, replay, saved
  startups and diagnostic repeats. Burbi-box takes the gameplay and menu
  groups. Both retain their own High checks and the same preparation budget.
  R13 uses two workers (`BLAST_GPU_LINUX_WORKERS`), staggered by 90 seconds
  with separate Xvfb, PulseAudio, server and TMPDIR instances. Workers on
  the same host share an atomic claim directory. Burbi-box has one worker.
  The hosted finalizer checks each worker's identity, adapter and case list,
  joins all parts against the exact Verification archives, and retains both
  High results and the burbi-box job identity in the Linux and host receipts.
- **Windows** (`native-windows`, R11 RTX 2080 SUPER): runner-side recheck of the Verification run,
  interactive-session/WDDM preflight that records every display adapter
  (`gpu_windows_desktop.py`), display and virtual-audio verification without
  installing anything (`windows-test-desktop.ps1 -VerifyOnly`), the core phase
  (Vulkan and D3D12 resource probes, game health with the default Vulkan launch
  and its startup validation, original-High Vulkan qualification with the D3D12
  diagnostic control, all-stage strict repeats), the installed-launcher
  first-frame crash/recovery guard, then the remaining phase (package replay and
  the complete graphical suite with the default renderer).

All GPU jobs use a sparse checkout of the selected revision. It omits the
documentation screenshots and videos in `docs/images`, `docs/media` and
`docs/videos`, while keeping game source, test inputs, and packaging licenses.
In the R11 checkout trial the sparse fetch and checkout took 2 seconds and
stored 4.2 MiB of Git pack data. Qualification still consumes the same
Verification artifacts and runs every native check.

Each target has one exact-source receipt. The hosted `finalize` job waits
for every selected runner and binds both target receipts to this run’s
single-use workstation jobs in one `Blast-Circuit-gpu-host.json` (job IDs, runner
names, labels, devices). It uploads `release-gate-gpu-windows-x64` and
`release-gate-gpu-linux-x64`, each with its target receipts plus the same host
receipt bytes. Promotion refuses a run without both artifacts, a host receipt that
does not name every required job, or any differing shared file. Published-release
verification still accepts the signed historical v0.45-v0.46 shape, whose Windows
receipt was bound to the retired AWS cleanup audit; promotion and signing never do.

Windows VM requirements, provisioned outside this repository: PowerShell 7
(`pwsh`), Git, the NVIDIA driver in WDDM mode, a desktop of at least 1648x1080, and
the pinned VB-CABLE driver installed once as Administrator (`. tools/packaging/windows-audio.ps1;
Install-BlastAudio`) with both audio services Automatic and its endpoint as the
default device. Python and .NET come from the setup actions in the job.

Pass `--gpu-run-id` to `python3 tools/ci/release.py dispatch` (or use the dispatch
input) with the successful `gpu-qualification.yml` run when promoting a
major/minor release. The hosted validation job checks the workflow identity
and both target artifacts before asking for the deployment runner.
Visual sign-off remains a separate human judgment.

## Deployment

The `production` environment uses one deployment adapter and journal on
R13. The protected adapter stages the same verified archive on both workers
through the scoped R11 deployment bridge. The `public` and `primary` checks
expect `blast-r11`; the `fallback` check expects `blast-workstation`.
Run `python3 tools/ci/release.py doctor --publish` before dispatch. The adapter
drains both workers to zero rooms, applies the archive with placement fenced,
verifies mounted hashes and live release identity, then resumes and runs real
connection and cleanup probes. It rolls back on failure.

On December 11, the build 78 transaction recovered without applying the
archive. Each authenticated fleet view listed only its own worker. For
drain, R13 queries both owners directly through its local endpoint and the
restricted R11 probe, checks each response's node ID and takes only its
own row. The [drain helper](../tools/ci/drain_backstop.py) and operator
adapter must be installed together under the deployment lock. The close
callback takes the owning server ID and lobby ID. Before resume, check
that both fenced replacements see both temporary server IDs and can read
hosted rooms after the five-second registration lifetime. A split view at
this point fails apply and triggers rollback. Run
`python3 -m unittest discover -s tools/ci -p test_drain_backstop.py` for
split views, incorrect routing, admission and room closure.

R11’s restricted SSH dispatcher starts the worker adapter in the Blast service
directory. The deploy login’s private home prevents the service account from
opening Podman there. When reinstalling the bridge, verify container inspection
from the effective service directory as well as the archive upload and
preparation phases. If a transaction fails, inspect the coordinator journal and
the failed worker’s private log. Recover the saved transaction before retrying
the same verified release. [Locked recovery procedure](releases.md#adapter-contract)

The 2026-11-13 activation drill reinstalled the published v0.45.1 server through
that adapter transaction on the live node without publishing anything: drain,
fenced apply, identity `6/0.45.1/57` and real connections on both targets passed
in 28 seconds.

## Reboot and recovery

R13 starts its game container, relay, deploy controller, Linux GPU controller and
firewall at boot. After a reboot, verify the public `/realtime/v1/games` endpoint,
fleet view, deploy and Linux controller heartbeats, and a player placement probe.

R11 starts the game container, relay, worker firewall and Windows GPU
controller at boot. The controller starts `blast-wingpu` on demand. R11’s GPU1 is reserved from boot through
`vfio-pci`. Reboots require the owner’s approval, and GPU ownership changes
require a planned reboot. After R11 restarts, verify the Windows controller,
the VM’s autologon desktop and real GPU qualification.

Before taking either worker offline, drain it and confirm zero hosted
rooms and players in the authenticated fleet view. Keep its owning-node
route available while those rooms finish. Each live worker needs a unique
node ID, region and relay credential. Use the current operator rollback
configuration to keep gateway order, worker placement and protected
deployment targets consistent.

## R13 game worker firewall

The production Podman container uses host networking. Its nonroot game process
runs under a subordinate Linux UID allocated to `blast`. The game initiates TCP
connections to the IPv4 loopback origin for its health check and to the local
Valkey tunnel for matchmaking. Player WebSocket and HTTP responses travel in
the reply direction. The host relay and deployment runner use the base account.

[The worker firewall](../tools/cluster/worker_firewall.py) enforces those paths
for the production account's subordinate UIDs. It also denies the `blast-ci`
account and its subordinate UIDs access to the game and backplane ports on local
addresses. Reserve the production account's subordinate range for the game.
On R13 the loopback verification proxy to R11 accepts connections only from
root and the deployment account. The R13 drop-in passes its port to the
firewall loader. Omit that option on workers without the proxy.
Keep the container nonroot, with all capabilities dropped and privilege
escalation disabled. When changing the backplane or origin ports, update the
firewall arguments in the same maintenance window.

On R13, test the rules with the actual Podman account allocations in a fresh
network namespace using the checkout command below.

```sh
sudo unshare --net python3 tools/cluster/check_worker_firewall.py
```

Install `worker_firewall.py` as a root-owned file under `/usr/local/libexec`.
Install [the drop-in](../deploy/cluster/worker-firewall.conf) under
`/etc/systemd/system/blast-egress.service.d/` and run `systemctl daemon-reload`.
The enabled host egress service loads the policy at startup. Run the loader
directly as root to replace the live `inet blast_worker` table atomically.

```sh
/usr/bin/python3 -I /usr/local/libexec/worker_firewall.py --origin-port 18496 --backplane-port 16379 --deploy-probe-port 18497
```

Check the worker's mapped identity with `podman top blast-cluster-server-1 huser user comm`
as the production account. Verify container health and a public client match.
To roll back this policy, remove its systemd drop-in, reload systemd, and run
`nft delete table inet blast_worker` as root.
