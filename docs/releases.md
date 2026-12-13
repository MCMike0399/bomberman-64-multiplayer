# Release pipeline

Release identity lives in [`Release.props`](../Release.props): semantic version,
monotonically increasing build number and protocol schema revision. Client and
server assemblies embed these values. `X-Blast-Protocol` is the exact token
`revision/version/build`; every published release invalidates all previous
release tokens, even when the schema revision stays the same. Increase the schema
revision for incompatible peer messages as well. Local play is unaffected.

Enabled [desktop clients](desktop-clients.md) are packaged and tested on their
target OS from the same trusted run. Native regression, saved startup, signed
updater transactions and the EXE/AppImage/DMG downloads are required before
promotion or host changes. The Mac updater format and public key are preserved.

Long-running platform work uses an [independent QA track](desktop-clients.md#independent-platform-qa)
with private exact-source drafts, a pinned diagnostic updater baseline and owned
staged servers. Mac stable releases may advance on `main` independently. Test
identities reserve no stable version; select the next available identity when
integrating the completed platform work. Stable publication still requires the
latest published updater baseline and exact current-main artifacts.

**v0.44.1/build 55/schema 6** is delivered. The [delivery receipt](verification.md#v0441-delivered)
records the exact CI artifacts, production rollout and signed update. Earlier clients advertise numeric `3`, `4` or branch-specific stage tokens and are rejected by the
new server before identity creation, queue/room admission or WebSocket upgrade.
Authenticated leave/cancel and operator endpoints preserve their existing policy.
Already-connected sessions are not evicted by changing source: deployment drains
and waits for rooms before replacing a process.

## Developer procedure

The startup gate allows 180 seconds for its single cold renderer launch and
90 seconds for each subsequent launch. Hosted Metal pipeline compilation has
measured 60–110 seconds; the first v0.38 candidate's 90-second cold-launch
deadline expired before its smoke, while all eight subsequent cases passed.
Receipts record each launch's deadline. There are no startup retries: crashes,
engine errors, missing captures and incorrect applied settings still fail.

1. Run `python3 tools/ci/release.py doctor --publish` first. This read-only audit
   reports missing repository/environment settings, credentials by name only,
   a live deployment runner or fresh autoscaler heartbeat, explicit worker placement and persistent state.
   Presence is not proof that a key matches, a host is reachable or runner
   isolation is correct; the protected workflow and operator drill establish those.
2. Prepare a new identity with `python3 tools/ci/release.py prepare 0.36.0`
   (use the intended next version). It increases the build and synchronizes
   exports. Add `--protocol N` for an incompatible schema. The preparation
   command rejects local downgrades; promotion independently compares published
   versions and builds (including releases later marked prerelease), including legacy ZIP plists. Run:

   ```sh
   bash tools/dev/bootstrap-kernel.sh
   python3 tools/ci/release_identity.py --sync
   python3 tools/qa/run.py --profile public
   python3 tools/qa/run.py --profile managed
   actionlint .github/workflows/*.yml
   ```

   Keep HEAD fixed from managed suite startup through server admission.
   The suite records the revision at startup and compares it with the revision
   embedded at publish time. Committing midway invalidated the first local
   run for [v0.61.0](verification.md#v0610-delivered).

   Write the player-facing changelog before pushing a release identity. Put it
   in `docs/release-notes/v<VERSION>.md` and group changes by what players will
   notice: new features, balance changes and fixes. Explain how to find new modes
   and whether online players need to update. For visual changes, include
   reviewed, redaction-free game viewport captures when available. Keep selected
   images under `docs/images/release-<version>/` with provenance in the
   [screenshot guide](screenshots.md), and use public, tag-pinned raw URLs in
   the changelog so the images render on GitHub Releases.
   Both manual and automatic publication insert these notes above the build
   details and append the exact previous-release comparison. Screenshots are
   documentation, not installer or updater assets.

3. Complete the changed area's gates in the [delivery guide](agents/testing-and-delivery.md).
   Merge/push through the project's authorized review process. Trusted main
   Verification builds and tests the client, portable server and cluster plugins,
   then runs the two [release gates](#release-gates) on the archived client.
   Both archive metadata receipts must match the source's exact release identity.
   `python3 tools/ci/release.py status` shows the run, each job and the release state.
   The server's pre-test per-file inventory includes the same plugin files used
   by the real fleet drill; mutation after testing prevents archive creation.
4. Dispatch **Release verified game** with the successful Verification `run_id`
   and version. `publish=false` prepares a signed draft without touching hosts.
   `publish=true` performs the deployment gate and publishes after it succeeds.
   An existing draft can be promoted only when its immutable tag and source
   commit match exactly; published tags cannot be moved or reused.
5. With `AUTO_RELEASE_ENABLED=true`, **Publish verified update** calls the same
   workflow when Verification or the [GPU qualification](workstation-ci.md#gpu-qualification)
   completes on main. A patch promotes after Verification. For a major/minor,
   the candidate can wait up to an hour for an already-started GPU run tied to
   that exact Verification. This covers the missing completion wake observed in
   [v0.52.0](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46989111923)
   after the workflow dispatched GPU qualification with `GITHUB_TOKEN`.
   The wait uses the candidate's read-only Actions token and ends if main moves.
   Failed or incomplete qualification leaves the release blocked. Existing versions
   are skipped before requesting the
   deployment runner. Promotion requires both `release-gate-gpu-windows-x64` and
   `release-gate-gpu-linux-x64` from that one run, each target receipt bound to the
   shared workstation host receipt (`Blast-Circuit-gpu-host.json`) that names both
   single-use runner jobs. Manual dispatch with `--gpu-run-id` remains available.

From a clean checkout of the verified commit:

```sh
python3 tools/ci/release.py dispatch --run-id 123456
python3 tools/ci/release.py dispatch --run-id 123456 --publish
python3 tools/ci/release.py dispatch --run-id 123456 --gpu-run-id 123457 --publish
```

The first command prepares a signed patch draft. The second explicitly deploys
and publishes a patch, and the third supplies the required GPU run for a
major/minor release. A major/minor draft also requires that run ID. Use actual
successful run IDs from the candidate's exact SHA. Build once in trusted CI;
reuse its exact artifacts for promotion. Do not repeat package/managed runs
locally after their required gates pass unless source, failures or unresolved
risks changed. Keep the source SHA, run ID and release identity together.

An initial deployment requires the verified commit still to be the current main
tip. A superseded queued rollout fails instead of rolling the fleet back. All manual
and automatic promotions share a single non-cancelling concurrency group.
The deployment job first signs the inspected client with the configured key and
verifies that key against the existing public key and verifies each generated signature. A missing/wrong signing key
therefore fails before draining or changing servers. Release credentials are
removed from the host adapter's subprocess environment.

### Release latency

The [2026-10-27 history review](release-pipeline-review.md) measured about twenty
minutes after merge for healthy releases and nearly an hour when publication
failed after rollout. The revised flow prepares the signed draft and verifies
its downloaded bytes **before draining servers**. One protected runner then
deploys, checks every worker's placement/gameplay/room retirement, rechecks release
identities and publishes under the same fleet lock. It downloads/signs the
candidate once and avoids a second runner allocation and duplicate match cycle.
Public anonymous-download verification still follows publication.

Documentation-only pushes (`README.md` and `docs/**/*.md`) run public contracts
without trusted builds or release gates. Desktop test fixtures can select
only the affected platforms on an already-published version. Missing
history and manual dispatch keep all trusted main lanes. Promotion requires
the full main evidence even if an earlier PR had an identical tree. The [DiveMac SDK cache](ci.md#toolchain-and-artifacts) holds the verified public tarball.
Public controller libraries and licenses use a separate cache keyed by OS,
architecture, SDK and controller tools. Their native initialization,
deployment target and exported-bundle checks still run after a cache hit.
`python3 tools/ci/release.py status` shows elapsed durations for verification
and publication jobs, including in-progress work.

#### Hosted Mac scheduling, 2026-12-08

The slowest Mac regression job took 41.1, 43.1 and 50.4 minutes on
[v0.55.1](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47712186255),
[v0.56.0](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47785059911)
and [v0.57.0](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47954186057).
The functional job finished in 22.6–23.3 minutes on those runs. It now also runs tours
22 onward on main. Moving those tours' recorded gameplay seconds while holding other
job costs fixed projects a longest job of 38.1, 40.0 and 40.5 minutes respectively.
The first [main run with the new layout](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48132884437)
finished the three Mac jobs in 38m 04s, 36m 12s and 36m 43s. Runner pickup, cold
starts and physical GPU qualification vary independently.

On that run the updater job waited 34m 54s and was cancelled before a Mac runner
acquired it. The version was already public. That case now checks the signed
baseline on Linux. A new version still runs install, rollback and saved High/fullscreen
relaunch on a disposable Mac. Promotion requires evidence of all three transactions.

#### Verification scope after v0.60.0

The [integration PR](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48909354415)
and [release](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48915079275)
used the same source tree but embedded different revisions. Both ran
all 25 tours. A [desktop test and documentation follow-up](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48921677026)
ran all 25 again and needed a retry after no peer met the normal host latency
limit. The [current plan](ci.md#installed-mac-coverage) separates PR feedback
from the signed main candidate and uses the free hosted slot when DiveMac
handles startup. Never substitute PR bytes for a release archive.

#### 2026-11-29 rework: one automatic pass for a minor release

v0.47.0 needed Verification (69 min, critical path the 57.7 min Mac `all`
tour), then GPU qualification (2h15m: Linux 134.5 min, Windows 68.8 min), then
promotion, each started only after the previous one finished
([Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46282710052),
[GPU](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46296107981)).
The Linux lane rendered the same 103k tour frames as Windows at about 20 fps
(capped at 30) against Windows' 55 fps, serially, on a host shared with other
CPU work, and tour-07/tour-21 hit hang guards smaller than the work they chain.

| Change | Effect |
| --- | --- |
| Verification starts the GPU lanes once their inputs exist (~20 min) | GPU no longer waits for every hosted lane; finalization still requires that Verification to pass |
| Linux remaining phase runs as parallel claim-queue workers | Same cases, fresh process each, same receipts; per-worker fps stayed at 17-28 in a 3-worker workstation trial |
| Tour timeouts cover the children they chain (contract test) | Removes the v0.47.0 hang-guard failures; game time and assertions unchanged |
| Publish verified update fires on either run | No manual promotion wait for majors/minors |
| A newer qualification cancels an older one | Both GPU lanes stop spending time on a superseded candidate |

Expected wall clock for a minor release: about 20 min to the GPU start (the
managed lane publishes the tested server), then the longer of the Windows lane
(about 70 min) and the rest of Verification, then finalization and promotion
(about 10 min): roughly 95-100 min, against 3.5 h for v0.47.0 without failures. Measured: v0.48.0 took
1 h 32 min from merge to publication (one deploy retry), with Verification
75 min and GPU qualification 60 min starting 15 min in. Compare the next run against these
numbers with `python3 tools/ci/release.py status --sha FULL_SHA` before claiming
the speedup.

#### 2026-11-30: lanes stop waiting for each other

Review of the v0.48.0/v0.48.1 night: v0.48.0 was published 4 h 29 min after its
release commit merged, not 1 h 32 min; the shorter figure counts only the third
candidate. Two candidates (2 h 35 min) died on a stale tour check and an
on-threshold menu pixel check that pull requests never ran, and on a crossplay
lane that could not be rerun. A pull-request cycle took 53-72 min, and a red
public contract skipped every other lane, so one branch needed a cycle per defect.

| Change | Effect |
| --- | --- |
| `Trusted server package` builds the server ZIP in its own short job; the managed lane tests that ZIP in parallel | Native lanes, Mac regression, crossplay and the GPU start no longer wait 12-20 min for the managed suites |
| `Verification scope` replaces the public contracts as the gate of the trusted lanes | One run reports every failing lane; public contracts are still required for promotion |
| Saved startups run in `Exported <target> saved startups`, beside the native checks | The hosted Windows lane (26-44 min, software rendered) splits into two parallel jobs |
| Ordinary runtime pull requests run the installed Mac functional, menu, water and shoreline cases | Setup miniature, menu preview and water checks fail before merge |
| `ci:tours` or a release identity change runs every hosted Metal tour on the PR | A stale tour check is found on the pull request; all three exact-source Mac receipts are joined before merge |
| The update gate starts after the startup gate | At most five hosted Mac jobs are ready at once, so the hour-long tour never queues behind a short gate |

Expected, not yet measured on a release: lanes and the GPU start about 6 min in,
Verification bounded by the Mac `all` tour (about 60 min) at roughly 67 min, and a
minor release at roughly 75-80 min including promotion. The Mac tour and both GPU
lanes are each close to an hour; a release cannot get meaningfully shorter until
those three are shortened together. A failed job can still be rerun only after
its whole attempt finishes (GitHub rule).

#### 2026-12-01: parallel Mac tours and Windows shortcut coverage

The two successful first-attempt Verification runs for
[v0.49.0](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46557680273)
and [v0.50.0](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46757047682)
took 68 and 65 minutes. In those runs the single Mac `all` job took 62 and
58 minutes, and DiveMac packaging took about five minutes. The v0.50.0
[GPU finalizer](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46758196894)
waited another 17 minutes for Verification after R11 and R13 had finished.
The same 25 tours ran in two jobs of 33 and 42 minutes on the
[v0.49.0 release PR](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46551391912).
Runner load and host contention can affect the result, so compare the same
jobs on the next release.

Main now runs the two tour jobs beside the Mac menu, water and headless network
cases. Promotion checks the joined receipt, every original leaf in order, three
native peer-room repeats, and identical DMG, client ZIP and server ZIP hashes.
Each tour runs its sequence in one process. To exercise transitions between
tours in a single process, run
`python3 tools/packaging/verify-mac-archive.py --directory <matching-artifacts>`
on an owned Apple Silicon test desktop. R11 and R13 qualify the actual Windows
and Linux downloads when the release policy requires native GPUs.

The v0.52 pipeline split the Mac tours after tour 16. In the
[v0.52.0](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46988167712)
and [v0.52.1](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47007533700)
hosted runs, the longer tour job took 45.0 and 46.7 minutes. Replaying each run's
25 Metal timings and spreading measured job overhead across its cases projects
38.2 and 39.1 minutes for the slower job after the change. These are estimates
from two runs. Recheck actual job time and queue delay on the next release.
Compare historical results by tour because the part names are reused.

The v0.50.0 Windows report exposed two gaps. The desktop archive test supplied
its own handoff, and its renderer check accepted a supported fallback. The
native Windows job now runs the launcher lifetime regression on Windows. The
archive test starts the old game from a DirectX 12 shortcut, requires explicit
DirectX 12 on the replacement's health report and launches that same shortcut
after installation or rollback. Its Windows receipt binds the Setup EXE hash.
The fixture stages the signed payload through the real installer API. Older
clients still run the launcher and updater they shipped with.

The [first v0.50.1 attempt](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46781956728)
hit three HTTP 429 responses while provisioning the disposable Quick Tunnel.
Crossplay clients now stop waiting once the staging job exits without an origin.
Promotion requires all three clients to complete a shared match.

#### v0.46.0 timing and pipeline changes

The final candidate took **9h49m18s** from Verification creation to publication,
including three Verification attempts and three promotion attempts.

| Phase | Observed elapsed | What the attempts show |
| --- | --- | --- |
| [Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/44577230710) | 2h43m18s | One Mac package was cancelled. The successful archived Mac regression took 73m42s including setup and evidence upload, with 53m09s in the continuous `all` tour. A first crossplay attempt lost its Mac runner. The passing crossplay attempt took about 16m. |
| [GPU qualification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/44606079637) | 1h52m22s | Linux took 110m11s on Alienware. Both Windows lanes ran in parallel and the paid builder job finished in 79m22s including its cleanup. |
| [Promotion and public verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/44624974949) | 5h15m32s | Attempt one queued for 3h56m38s and hit a .NET install permission error. Attempt two queued for 17s and hit a 900s artifact transfer deadline. Attempt three queued for 11s and took 18m16s including public verification. |

Verification starts staged three-OS Quick Play when the exact player downloads
and server are available. Independent platform regressions remain required.
For v0.46.0, the Mac regression ran `all` in one process and the other cases
on a separate hosted Mac. The canonical gate artifact joined their matching
source, release, payload hashes, scenarios and native peer repetitions.
Screenshots and logs were retained per part and workflow attempt.

The signing and rollout jobs receive smaller Verification archives. Mac
diagnostics alone accounted for most of the historical 873 MB Mac regression
artifact. The Windows and Linux updater fixtures go directly to native tests
in their own artifacts. Exact named run artifact downloads retry once on a
timeout or recognized transient network error, with a fresh extraction directory
per attempt. The privileged workstation runner installs the .NET SDK under
its job's writable temporary directory.

For the next candidate, follow the exact SHA with
`python3 tools/ci/release.py status --sha FULL_SHA`. It shows Verification, GPU
qualification, automatic publication and manual promotion, with separate queues
and execution for the current attempt and markers for reused jobs. Check the
first missed job in the attempt that ran it. A fresh deployment heartbeat
confirms the controller is reporting. Record the actual runner wait and any setup
failure separately. Compare a successful comparable run with the timestamps
above before reporting an observed speedup.

The updater fixture warms the actual installation path once and reuses it for
all three transactions. It waits for the installer's lock to disappear before
deleting files or starting another transaction. Receipts retain warmup,
per-transaction and per-attempt timings. The cold-start matrix and production
handoff/health deadlines remain release requirements. Compare the next trusted
run with the history review before claiming a measured delivery-time reduction.

### Fallback under host pressure

The protected production workflow requires public, primary and fallback routes.
The public and primary probes expect the preferred worker. The fallback must
have its own server ID and region. Each target must admit the current client,
reject obsolete clients, run an advancing match and clean up the room.
A fallback reporting `no_capacity` pauses publication and triggers rollout
recovery. Keep capacity admission active and retry when all workers are ready.
Standalone diagnostic probes can record such a fallback as deferred. Its receipt
sets `roomPlacementDeferred` to true and `connectionVerified` to false.

## Release gates

v0.35.0 passed every existing gate and still failed for players: saved High
crashed Metal before launch health, so the updater rolled every such user back.
The full graphical suite started on Medium; package smoke is headless. Two
trusted jobs launch the **exact archived client** after `package` in separate
disposable Mac guests with Metal. The update gate follows startup. Both run
alongside regression and use [DiveMac when ready](workstation-ci.md#signed-update-on-divemac)
or hosted `macos-15`.

| Job | What it does | Receipt artifact |
| --- | --- | --- |
| `Release gate: saved-settings startup` | `tools/qa/startup_gate.py` starts the bundle with no engine overrides from an isolated user-data directory containing saved preferences: Low/Medium/High × fullscreen/windowed to the menu, plus a local match per preset in fullscreen. Each launch must finish its smoke, save a real viewport capture and report the applied preset, window mode, size and GPU adapter; any engine error, crash or software renderer fails. | `release-gate-startup` |
| `Release gate: update from published` | `tools/ci/update_from_published.py` downloads the latest stable release anonymously, authenticates it through the signed updater manifest, and runs the production installer (`tests/Bomber.Update.Tests`) from it to the candidate: successful relaunch, deliberate failed-launch rollback, and relaunch with saved High/fullscreen before layout. | `release-gate-update` |

The Mac update fixture first checks that a legacy handoff reaches Mode
Select within 45 seconds. It then exercises replacement before its gameplay
warmup. The old app runs headless for that handoff so first-use pipeline
compilation cannot consume the 60 s exit budget. Other jobs may already
have populated the shader cache. The helper waits up to 45 s for the new PID
and up to 180 s total for a live game to finish graphics preparation.
[Hosted Metal measurements](verification.md) include 55 s of preparation
on a first launch. A failed attempt **without a native crash report** is
retried, up to three attempts. Any crash
report fails the gate immediately, and every failed attempt stays in the receipt.
Changing the runner alone does not prove that retries can be removed.

`promote_release.py` and `deploy_release.py` require both jobs to succeed and
download/re-validate both receipts for the exact version and build before any
signing, server drain or publication. A version that is already the latest
published release skips the update transactions; that run can never be promoted.
An explicit `--previous-version` baseline is for diagnosis only and is rejected.

Observed on hosted CI with published clients (2026-10-26/27): the startup gate
fails v0.35.0 with SIGSEGV in all three High cases (Low/Medium pass), while
v0.35.1 and v0.36.0 pass all nine (about 4.5 minutes, the first launch compiling
pipelines). The update gate from v0.34.0 fails v0.35.0 on the first attempt in the
saved High/fullscreen relaunch, with a SIGSEGV crash report and no retry; v0.35.1
to v0.36.0 passes. [Probe receipts](verification.md#release-pipeline-gates--source-verification). The gates prove
launch/update on a paravirtual GPU, not physical-controller input, native-GPU
performance or art approval. Run the startup gate locally only in a VM or with
`--host-desktop` on a desktop you own; it never touches the user's preferences.

## Operator setup (one time)

Since 2026-11-13 the `blast-deploy` autoscaler, adapter and the only production
node run on the [workstation](workstation-ci.md); the targets are `public` and
`primary`.

The repository supplies orchestration, artifact validation and live verification.
Host-specific SSH, service supervision, installation and credentials belong to
an **operator-installed deployment adapter**, not to arbitrary PR code. This
change does not install that adapter, register a runner, change GitHub settings,
expose worker routes or deploy the existing fleet.

Configure these settings before enabling automatic releases:

| Setting | Scope | Purpose |
| --- | --- | --- |
| `production` environment | GitHub Actions | Restrict deployment to trusted main; apply the organization's deployment protection rules. |
| `blast-deploy` runner label | Dedicated trusted runner | Python 3.11+, `gh`, network access to the public route and every worker, and the installed adapter. The workflow installs .NET SDK 10 for the dependency-free connection probe. Publishing uses this runner too, so private node origins remain private. |
| `BLAST_DEPLOY_AUTOSCALER_HEARTBEAT` | Repository variable | Operator controller refreshes this Unix timestamp while healthy. Doctor accepts a heartbeat no older than 90 seconds, so on-demand runners can start after dispatch. Stale/far-future/malformed values fail readiness. |
| `BLAST_DEPLOY_ADAPTER` | Production environment variable | Absolute executable path outside the checkout, e.g. `/opt/blast/bin/deploy-adapter`. |
| `BLAST_RELEASE_SERVER_URLS` | Repository or production environment secret | JSON object mapping **every admission route/worker** to its origin, including the public gateway, primary and fallback. Deployment and publication must see the same value. |
| `BLAST_DEPLOY_STATE_DIR` | Production environment variable | Absolute persistent directory outside checkout, owned by the runner user with mode 0700; journals, inspected artifacts and operator backups survive cleanup/reboots. |
| `BLAST_RELEASE_PLACEMENTS` | Repository or production environment secret | JSON mapping every target name to its expected `serverId` and placement `region`; probes fail if the selected worker differs. |
| `BLAST_UPDATE_SIGNING_KEY` | Existing release secret | Existing P-256 update signing key; do not rotate it. |
| `AUTO_RELEASE_ENABLED` | Repository variable | Enable only after a complete manual deployment/publish drill succeeds. |

Keep target origins and placement configuration in Actions secrets, not ordinary
variables: Actions prints step environments. The workflow additionally masks each
origin and hostname before use, because structured-secret redaction alone is not
sufficient ([GitHub guidance](https://docs.github.com/en/actions/reference/security/secure-use)).
Transport and subprocess exceptions retain diagnostics in private files and suppress
underlying exceptions in public tracebacks. Doctor can inspect secret names only;
shape/URL/placement validation occurs inside the protected job before host changes.

Example target secret shape (replace all example origins with configured routes):

```json
{"public":"https://game.example","primary":"https://primary.game.example","fallback":"http://127.0.0.1:18497"}
```

Placement configuration must have exactly the target keys, for example:

```json
{"public":{"serverId":"primary-worker","region":"primary"},"primary":{"serverId":"primary-worker","region":"primary"},"fallback":{"serverId":"fallback-worker","region":"fallback"}}
```

Give each independently verified worker an effective placement region. The probe
requests that region and asserts the returned server ID; fallback placement can
never masquerade as successful verification of the requested worker. Preserve
operator drains and capacity policies; an intentionally unavailable worker blocks
publication until its release policy is explicitly resolved.

The current gateway exposes `/game` but does **not** expose node-prefixed `/game`
routes (observed 2026-10-25). Use protected direct origins or operator tunnels for
workers. Do not weaken the gateway's operator/API allowlist to make a release
check pass. HTTP is accepted only on loopback; HTTPS certificates are verified.
Origins may include a routing prefix. Redirects, embedded credentials, duplicate
origins, query strings and empty target sets are rejected.

The activated operator controller starts an ephemeral runner only when a trusted
main release job is queued. Its operator-owned pre-job hook rejects other refs,
PR events and non-release workflows before their steps. Each worker unregisters
after its job; its private node tunnel is also stopped. A fresh controller heartbeat
allows manual dispatch while no privileged worker is idle. Controller programs,
SSH configuration and service locations remain in private operator documentation.

Runner job hooks must use a supported script extension. If the guard is Python,
point `ACTIONS_RUNNER_HOOK_JOB_STARTED` at an operator-owned `.sh` launcher that
executes it; a direct `.py` path fails during runner setup before checkout. Keep
the guard's allowlist intact and verify trusted release acceptance plus rejection
of PR, feature and unrelated workflow contexts. [Supported hook scripts](https://docs.github.com/en/enterprise-cloud%40latest/actions/how-tos/manage-runners/self-hosted-runners/run-scripts).

A runner with deployment access must be isolated from public PR workflows. Use
a runner group restricted to this trusted workflow where supported; otherwise
use an isolated deployment runner and require approval for all outside workflow
runs. A main-only job condition alone cannot protect a self-hosted runner from
an edited workflow. See [GitHub environment protection](https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments)
and the existing [runner restrictions](ci.md#graphical-runner-requirements).

## Adapter contract

The fixed executable receives two arguments: `PHASE /absolute/deployment.json`.
The context contains `schemaVersion: 1`, `runId`, `revision`, `release`,
`artifacts` (a persistent private directory containing inspected ZIPs/metadata),
`targets` (the configured origins) and `placements` (expected worker/region pairs). It contains no credentials. Keep operator
configuration/credentials outside the checkout. Commands are invoked as argv,
without shell interpolation. Each phase has a ten-minute timeout and must be
idempotent; use shorter bounded sub-operation timeouts and private operator logs.

| Phase | Required behavior |
| --- | --- |
| `drain` | Save previous state/runtime/config/plugin inventories. Drain **all** fleet servers through authenticated operator APIs before replacing any node. Keep admission fenced for the maintenance notice. Close any remaining public/private/waiting rooms through the authenticated operator API after the notice plus a 30-second allowance. Re-read the fleet and require zero rooms. Missing/unavailable fleet data fails closed. Return only the JSON evidence below on stdout. |
| `apply` | Verify the archive inventory while extracting safely into new versioned directories. Install the exact server **and both packaged plugins**. Preserve host secrets, mounts, resource limits and supervisor configuration. Replace/restart only the game services; retain previous runtimes. Do not rebuild on hosts or fetch another artifact. Keep the fleet drained until verification. |
| `rollback` | Drain any partially resumed nodes. Restore the saved runtime, plugins, configuration and service state on every changed target. Verify prior hashes and readiness before returning zero. A failed rollback must return nonzero and keep admission drained for operator recovery. |
| `resume` | Restore each target's original admission state, preserving any pre-existing operator drains. Must handle a partial drain or partially successful resume. |

Example drain evidence, with exactly the configured target keys:

```json
{"public":{"drained":true,"rooms":0},"primary":{"drained":true,"rooms":0},"fallback":{"drained":true,"rooms":0}}
```

Gateway aliases can share their owning worker's authenticated evidence. A public
lobby list is insufficient: it excludes private rooms. The adapter should use
authenticated `/realtime/v1/servers` plus `/servers/{id}/drain` and
`/servers/{id}/activate`, following [cluster operations](cluster-hosting.md).
Service startup must retain the drain (or enforce equivalent admission fencing)
across process replacement; draining an old process alone is insufficient.
The adapter owns this hardware/supervisor-specific behavior.

The orchestrator rejects malformed/partial/positive-room drain evidence. An apply
failure or any stale worker invokes rollback before resume. A failed rollback
leaves the fleet drained. A failed drain resumes the unchanged fleet. Publication
stays blocked after any deployment failure. Abrupt runner termination cannot run Python cleanup. The orchestrator now
fsyncs atomic mode-0600 context/journal files before and after every adapter
phase and retains inspected artifacts. A local advisory lock serializes rollout
and recovery; an incomplete journal blocks every subsequent rollout. Run all
fleet deployment jobs on the same dedicated runner/state volume; this is not
a distributed lock. The adapter must also persist its host-specific backups and
make rollback safe after partial `apply` or `resume`.

```sh
python3 tools/ci/deployment_state.py --state-dir /operator/blast-state --run-id 123456
python3 tools/ci/deployment_state.py --state-dir /operator/blast-state --run-id 123456 --recover
```

The first command prints phase/status only. Explicit recovery rolls back when
apply started, resumes only after rollback succeeds, and refuses to undo a
completed deployment. After successful recovery, retry the same verified run; its previous attempt is
archived privately under `history` before restaging. Never delete an incomplete
journal to bypass recovery.
Retain completed journals/artifacts until the following release is stable; prune
only completed directories under the operator's retention policy. Neither tool
prints target URLs, credentials or adapter output. These are private state files,
not CI upload artifacts.

The promotion helper bounds `gh run download` and `gh release download` at
900 seconds for large artifact transfers. Other GitHub operations retain 120
seconds; it adds no automatic retries. Gameplay, startup, crossplay and deployment
acceptance checks retain their own deadlines.

## Live checks and evidence

`/game` advertises `release` with version, build, protocol revision, admission
token and the compiled source commit. After apply, **every configured target**
must report that exact identity and a single matching response header. Checks
also require a nonempty `/realtime/v1/games`, reject an obsolete release token
at both identity admission and the socket door, and actually create one bounded
current guest identity. Tokens never enter receipts; probes create no rooms.
The managed gate separately proves real HTTP/WebSocket reservation/welcome and
gameplay against the exact staged server, including old/future/malformed tokens.
The live readiness probe is not a full public match or performance test.

After resume, a dependency-free .NET client creates a private `blast-room`,
asserts the expected owning worker, redeems its reservation over the actual
selected worker WebSocket, requires a matching handshake and authenticated
`sys.welcome`, starts a server-hosted match with one CPU and observes advancing
fight snapshots. It then leaves and waits for both seat removal and actual room
retirement (up to 85 seconds), so a one-room fallback has capacity for the next
probe. The full probe is bounded by 125 seconds per target. Failure triggers rollback. The managed gate runs the same
probe against the staged server. This proves worker placement, real simulation and room-capacity cleanup;
it does not replace public multi-player gameplay or capacity measurements.

Probe/build failures retain a mode-0600 log inside a private temporary directory
and report its path. These raw diagnostics are never included in uploaded
receipts; inspect them on the runner and remove them under operator retention.

Successful deployments upload `deployment-receipt.json` (30 days), containing
only source/release identity and per-target verdicts, including when final publication
fails. Publication stages all assets as a draft, downloads them and compares exact
bytes before server drain. An interrupted upload leaves the old fleet serving
and any partial release hidden as a draft. The protected deploy-and-publish CLI
runs the expensive match/retirement probe once after resume, followed by a cheap
live-identity recheck immediately before publishing. Standalone
`promote_release.py --publish` still requires fresh identity and match checks;
it accepts no receipt-based bypass. In addition to the existing updater manifest,
`Blast-Circuit-release.json` and its P-256 signature bind client/server ZIPs,
source/release metadata and the updater manifest as one delivery. The existing
updater format and public key stay unchanged. Ad-hoc app signing remains the
chosen policy; no Apple Developer ID or notarization is claimed. A publication failure after deployment
keeps the verified server. Rerun failed workflow jobs or use
`python3 tools/ci/release.py dispatch --run-id 123456 --publish --retry-deployed`
from the original clean verified checkout. The deployment job recognizes only a
matching durable success context and rechecks the live fleet without applying
again. Publication may finish after main advances because its authority is the
exact verified deployed candidate, subject to monotonic published version/build
checks, including releases marked prerelease after distribution. A newer deployed fleet fails the old candidate's live checks. Never
silently downgrade servers while retrying publication. Existing users may temporarily need to wait during this strict
release cutover. Zero-downtime old/new client coexistence is outside this policy.

The v0.31 activation is complete; future candidates still require review, merge,
trusted verification and explicit or opt-in automatic release. Public QA,
local managed/network results and mocked adapter tests cannot establish a real
host rollout or hosted CI run. Record those receipts separately when activated.

## Activation drill and completion receipt

Before enabling automatic publication, the operator must install and audit the
adapter outside the checkout, register the restricted runner, configure the
protected environment/targets/placements, and run a manual release drill. Exercise
a partial apply failure, failed rollback, interrupted runner and recovery against
an isolated equivalent fleet first. The repository tests use real fixture adapter
processes and fixture signing keys; they do not certify the production adapter.

A release is complete only with the exact Verification run, final client/server
archive hashes, signature verification, successful per-worker match/retirement
receipt, draft-download byte verification and published release URL. After
publication, the **Verify published release** job (`tools/ci/verify_published.py`)
downloads every asset anonymously, verifies both P-256 signatures and the signed
asset inventory, inspects both archives in place, and checks that the tag resolves
to the signed source, the latest stable channel points to the release and the bytes
equal the Verification artifacts. Its `published-release-receipt` (30 days) and
job summary replace the manual download checks; rerun it with
`python3 tools/ci/release.py verify-published --version X --run-id N`. Record
these in a dated repository verification note. Separate those from installation or
physical-device evidence. Failed setup ends with the missing prerequisite names,
not an improvised manual deployment. Automatic releases stay disabled until the
manual production drill has a retained receipt.

## Source verification — 2026-10-25 expansion

The expanded source passed the complete managed profile: 2,834 game checks,
343 client checks, 78 AI checks, 48 AI soak cases, real multiplayer/forced relay,
36 fleet checks and tested server/plugin packaging. The updated live-probe code
passed 78 checks against the staged server, including real match progress and
room retirement. Public contracts pass; 60 CI-tool tests include real temporary
P-256 signatures/tampering and fixture adapter recovery, plus malformed evidence,
version/build regression, upload interruption, private subprocess/TLS failures and
Actions masking regressions. The isolated server-staging CLI also has a fresh-process
contract that excludes host configuration.
All three workflows pass actionlint. Receipts remain in ignored
`artifacts/qa/review-expanded-managed` and `artifacts/qa/review-final-public`.

The read-only GitHub audit found no `production` environment, registered Actions
deployment runner, adapter path, persistent state setting or target/placement
configuration. The existing update-signing secret and trusted-build credentials
are configured by name. This is implemented and locally tested source, not a
production rollout, published v0.31 release or installed-app replacement.

## Production activation — v0.31

The first manual production release passed the protected workflow, per-worker
gameplay/retirement gates, signed draft download comparison and final publication.
Automatic publication is enabled after that drill. The operator controller starts
ephemeral workers on demand and refreshes its repository heartbeat; `doctor`
therefore accepts a healthy controller without requiring an idle privileged worker.
An operator-owned pre-job hook additionally limits those workers to the main
release workflows. Fork workflows require approval from all outside contributors.
The [delivery receipt](verification.md#v0310-delivered) supersedes the earlier
source-only setup audit above. Installed scripts, private host configuration and
recovery logs remain in operator storage.


## Desktop client release gates

Current package inspection requires the GPL project notice by default. The signed
v0.45.0 fault baseline and published v0.45.1 retain their MIT-era notice only when
their complete immutable source/release identity matches the reviewed historical
contract. Signature, inventory and hash checks remain mandatory before that
selection; see the [historical notice correction](history/historical-notice-contract-20261116.md).

Windows/Linux delivery source adds required native archived-game regression jobs.
Promotion requires complete core and graphical journey coverage, the nine saved
startup cases, actual game updater install/rollback receipts, and player-facing
EXE/AppImage/DMG downloads bound to the original portable archive. The native
job's updater fixture has a deliberately newer test-only identity and is never
published. Failed jobs retain allowlisted logs, receipts and captures. Missing,
stale, partial, wrong-platform or runtime-error evidence blocks delivery.
The existing Mac startup/update, monotonic identity, fleet rollout and anonymous
post-publication checks remain required. Read [desktop clients](desktop-clients.md)
for exact commands and remaining hardware/device evidence boundaries.


The integrated release additionally requires complete Mac archive regression and
`release-gate-crossplay`: all three packaged OS clients share one staged public
lobby, observe a roster reset and actual minute, then witness the same accepted
movement and carried bombs, each thrown clear and bursting in the live round. Its signed receipt binds player-download hashes and exact
release/source identity. Independent per-platform or helper-only passes do not
qualify. [Workflow and evidence boundary](ci.md#three-platform-archived-delivery).
