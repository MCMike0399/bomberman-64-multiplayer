# Workstation hosting, deployment and GPU qualification

User decision, 2026-11-13: one owned Linux workstation (Alienware Aurora R11,
Nobara 44, two NVIDIA GeForce RTX 2080 SUPER GPUs) runs the production game
node, the deployment runner and Linux real-GPU release qualification. It replaced
the Raspberry Pi primary / DiveMac fallback game nodes.

User decision, 2026-11-29: the paid AWS GPU builder is deleted ("use workstation
from now on"; AWS had cut the GPU instance quota to zero). Windows real-GPU
qualification now runs in the Windows Server 2025 VM `blast-wingpu` on the same
workstation, with the second GPU (GPU1) passed through. Nothing in this
repository uses AWS. Host paths, service names, credentials and network details
live in private operator documentation, not here.

## What runs where

| Role | Before | Now |
| --- | --- | --- |
| Production game node | Pi primary + DiveMac idle fallback | Workstation, sole node `blast-workstation` |
| Public gateway, Valkey coordinator | Edge gateway | Unchanged |
| Deployment runner (`blast-deploy`) | DiveMac autoscaler | Workstation autoscaler, single-use runners |
| Linux real-GPU qualification | Paid AWS campaign | Workstation `blast-gpu` Linux runner (container on GPU0), no per-run cost |
| Windows real-GPU qualification | Paid AWS campaign (retired 2026-11-29) | Workstation `blast-gpu` Windows runner (VM `blast-wingpu` on GPU1), no per-run cost |
| Hosted functional, Mac regression and crossplay lanes | GitHub-hosted | GitHub-hosted |
| Trusted main Apple Silicon package and saved-settings startup | GitHub-hosted | DiveMac with a recent readiness heartbeat, otherwise GitHub-hosted |

The Pi and DiveMac game containers and relays are stopped, not deleted; their
configuration and images remain for rollback. The edge gateway now has one
origin credential and one node route (`/nodes/workstation`). Capacity started at
the previous two-node total (9 rooms, 3 simulations, 1 peer relay) with a 2-CPU,
768 MiB container ceiling. That is a conservative starting point, not a measured
workstation limit; run the [capacity probe](cluster-hosting.md#capacity-and-failure-checks)
before raising it.

Keep Raspberry Pi available for its existing services and the documented rollback
topology. The Linux x64 Vulkan lane uses the workstation GPU.

## DiveMac package runner

The Verification package job can start on DiveMac while the hosted Windows,
Linux and server jobs run. It uses the existing package commands and uploads
the same ZIP, DMG and receipts. A second disposable guest runs the saved-settings
startup gate on those exact bytes. Hosted Mac regression, signed update, replay
and crossplay consume that same package. Same-repository PRs and reruns use
`macos-15`.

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
confirm the exact main job is assigned to that guest. The runner and guest are
discarded when the job exits. The controller refreshes `BLAST_DIVEMAC_READY_AT`
while the host is available (one 4-vCPU, 8 GiB guest). If the controller stops
advertising readiness, newly scoped runs select hosted macOS after two
minutes. To return to hosted immediately, stop the controller and set the
variable to `0`. If a DiveMac job failed after picking up the work,
rerun failed jobs. If it is still queued without a runner, cancel that
Verification run and dispatch a fresh one after clearing the heartbeat.

## Isolation boundaries

- Production and deployment run as an unprivileged service account with rootless
  Podman. The game container binds only loopback; its wstunnel relay is the only
  public exposure.
- GPU CI runs as a separate unprivileged account. Linux jobs execute in a fresh
  Ubuntu 24.04 container with the host GPU (GPU0) injected through NVIDIA CDI.
- Windows jobs execute in the VM `blast-wingpu`. GPU1 is bound to `vfio-pci`
  from boot and belongs to the VM; the host never uses it. The guest also has an
  emulated display adapter (no Vulkan) for VNC, so Vulkan sees only the NVIDIA
  GPU. The runner runs in the standard (non-administrator) `BlastQa` autologon
  desktop, not as a service and not elevated, so graphical tests get a real
  interactive session with a player's privileges.
- Both service accounts reach only the public internet. LAN, tailnet, Twingate
  and link-local destinations are dropped by host firewall rules.
- Every runner is single use (GitHub JIT configuration or `--ephemeral`). The host
  autoscaler issues `blast-gpu-linux-<epoch>-<hex>` runners labelled
  `[self-hosted, blast-gpu, Linux, X64]` and `blast-gpu-windows-<epoch>-<hex>`
  runners labelled `[self-hosted, blast-gpu, Windows, X64]`. An
  operator job-start guard, outside the checkout, rejects anything other than the
  allowed workflow on trusted `main` before any step runs: `promote.yml`/`release.yml`
  for `blast-deploy`, `gpu-qualification.yml` for `blast-gpu`.
- The workstation also hosts developer accounts with `sudo`. Anyone with root on
  the host can read production configuration and runner credentials; grant that
  access accordingly. The runner credential is a fine-grained token limited to
  this repository.

## GPU qualification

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
cancels an in-progress qualification (one workstation; an older main can no longer
be promoted); a manual dispatch queues instead. `gpu-start` never dispatches twice
for one Verification run and does not fail Verification if dispatch fails;
promotion of a major/minor then fails closed until a qualification passes.
Finalization stops waiting if main moves past the source.

Both lanes then run in parallel on their own GPU, each from the exact
Verification artifacts, with `EXPECTED_ADAPTER=RTX 2080 SUPER` (never llvmpipe,
WARP or the basic display adapter):

- **Linux** (`native`, container): Vulkan device check, original-High core
  captures, 2x resources, all-stage strict repeats, then the remaining phase as
  parallel workers on GPU0 (`BLAST_GPU_LINUX_WORKERS`, default 3; the repository
  variable of that name overrides it, `1` serializes). Each worker owns its Xvfb
  display, PulseAudio sink, server and TMPDIR and starts 90 s after the previous
  one. Workers claim graphical cases from one queue (`verify-desktop.py
  --claim-dir`), so every case still runs once in a fresh process; worker 1 first
  runs the package replay, saved startups and diagnostic repeats. The part
  receipts are merged into the one graphical receipt promotion checks.
- **Windows** (`native-windows`, VM): runner-side recheck of the Verification run,
  interactive-session/WDDM preflight that records every display adapter
  (`gpu_windows_desktop.py`), display and virtual-audio verification without
  installing anything (`windows-test-desktop.ps1 -VerifyOnly`), the core phase
  (Vulkan and D3D12 resource probes, game health with the default Vulkan launch
  and its startup validation, original-High Vulkan qualification with the D3D12
  diagnostic control, all-stage strict repeats), the installed-launcher
  first-frame crash/recovery guard, then the remaining phase (package replay and
  the complete graphical suite with the default renderer).

Both GPU jobs use a sparse checkout of the selected revision. It omits the
documentation screenshots and videos in `docs/images`, `docs/media` and
`docs/videos`, while keeping game source, test inputs, and packaging licenses.
In the R11 checkout trial the sparse fetch and checkout took 2 seconds and
stored 4.2 MiB of Git pack data. Qualification still consumes the same
Verification artifacts and runs every native check.

Each lane stages an exact-source receipt with `gpu_release_gates.py --target`.
A hosted `finalize` job waits for both, then binds both receipts to this run's two
single-use workstation jobs in one `Blast-Circuit-gpu-host.json` (job IDs, runner
names, labels, devices). It uploads `release-gate-gpu-windows-x64` and
`release-gate-gpu-linux-x64`, each with its target receipts plus the same host
receipt bytes. Promotion refuses a run without both artifacts, a host receipt that
does not name both jobs, or any differing shared file. Published-release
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

The `production` environment's adapter path, state directory, target origins
and placements point at the workstation. Targets are `public` and `primary`,
both expecting `blast-workstation`. `python3 tools/ci/release.py doctor --publish`
must pass before dispatch. The adapter drains to zero rooms, stages and verifies
the server ZIP, swaps the runtime into a fenced container, verifies mounted
hashes and live identity, resumes and plays a real match through every target.
It rolls back on failure.

The 2026-11-13 activation drill reinstalled the published v0.45.1 server through
that adapter transaction on the live node without publishing anything: drain,
fenced apply, identity `6/0.45.1/57` and real connections on both targets passed
in 28 seconds.

## Reboot and recovery

Production, the relay, both runner controllers, the Windows VM and the firewall
start at boot. GPU0 stays on the NVIDIA driver for the host; GPU1 is reserved for
the VM from boot through `vfio-pci`. Runtime GPU rebinding, resets or hot
passthrough are never allowed, and reboots need the owner's approval with Blast
drained first. (History: the first Windows VM attempt on 2026-11-13 hung the host
kernel during runtime passthrough; the boot-time reservation replaced it.)
The relay uses public DNS resolvers because the Twingate client owns the system
resolver and needs an interactive login after boot. After a host reboot, verify
the public `/realtime/v1/games` endpoint, the fleet view, both controller
heartbeats, the VM's autologon desktop and one placement probe.
The workstation is the only production game node (owner decision 2026-11-29).
The edge relay accepts only the workstation origin, and the retired Pi and
DiveMac server containers are stopped with no restart policy. Do not add another
game node, or move production off the workstation, without the owner.
