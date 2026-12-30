# Verification and delivery

Deployment (since 2026-11-13) and all real-GPU qualification (since 2026-11-29:
Windows in the workstation VM, Linux in a workstation container) run on the owned
[workstation](workstation-ci.md). One `gpu-qualification.yml` run produces both
promotion artifacts. The major/minor graphics policy is unchanged.

The canonical entry point is `python3 tools/qa/run.py --profile PROFILE`. CI calls the same commands used locally. Each profile writes receipts beneath `artifacts/qa`; gameplay evidence keeps the existing per-run playtest summaries and traces. A successful public PR check does not imply that private builds, Metal rendering or physical controllers were tested.

| Profile/job | Environment | Evidence and boundary |
| --- | --- | --- |
| `public` | Every PR and main push, hosted Ubuntu | Python syntax, tracked private-file boundary, Markdown link/anchor resolution, tool contract tests (`tools/{ci,cluster,packaging,party,playtest,qa}`), deterministic PCM tests. No kernel credentials. Proven documentation-only PRs and pushes stop here; manual dispatch and unknown history run all enabled lanes. |
| `server` | Main and same-repository runtime PRs, hosted Ubuntu, about 2 min | Portable Release server and plugin publish, staging, a real boot with release admission and one connection, then the server ZIP every other lane consumes. |
| `managed` | Main and same-repository runtime PRs, hosted Ubuntu, beside the native lanes | Managed gameplay/client/AI/audio checks, then real HTTP/WebSocket smoke, adaptive relay and the fleet drill against the extracted server ZIP from `server` (`--server-archive`). Run locally without that option, it builds the same ZIP first. |
| `headless` | Main and same-repository runtime PRs, hosted Ubuntu, Godot .NET | Resource import/build and simulation scenarios. No screenshot/rendering claim. |
| `graphical` | Trusted main, isolated macOS ARM64 Metal runner | Windowed real Godot journeys and actual viewport captures. No physical-controller claim. |
| `package-export` | Hosted macOS ARM64 on PRs and retries. Trusted main can use [DiveMac](workstation-ci.md#divemac-package-runner). | Self-contained Apple Silicon export, bundle/signature checks and exported-app headless smoke. The installed DMG runs the network journeys against the packaged server. The local `package` profile also runs them before archiving. Artifact is ad-hoc signed. |
| Release gates | Trusted main after `package`. Startup uses DiveMac when available. New versions exercise the updater in a fresh DiveMac guest when its controller advertises update support, otherwise on hosted macOS ARM64. For an already-published version, Linux checks the same signed baseline and archived app identity. | The archived app on paravirtual Metal: saved-settings startup for every preset/display mode, then an actual signed update from the latest published release. Required for deployment/publication. See [release gates](releases.md#release-gates). |

## Enabling trusted builds

Trusted private CI is configured with a dedicated read-only dependency deploy key and KERNEL_CI_ENABLED. The pinned checkout bootstrap was tested with that scoped key. The native graphical runner remains disabled and unregistered; skipped graphical checks are not evidence of a passing rendering suite. The workflow describes these capabilities in the public job summary.

An administrator must configure these repository Actions settings:

| Setting | Type | Value |
| --- | --- | --- |
| `KERNEL_REPOSITORY` | Secret | Authorized GitHub `owner/repository`, supplied by the owner. Never commit its private origin. |
| `KERNEL_DEPLOY_KEY` | Secret | Preferred: a repository-scoped read-only SSH deploy key, without a passphrase. |
| `KERNEL_READ_TOKEN` | Secret | Alternative: fine-grained token with **Contents: read** only on that dependency repository, or equivalent short-lived GitHub App installation token. |
| `KERNEL_CI_ENABLED` | Variable | `true` after the repository and one authentication secret exist. |
| `BLAST_DIVEMAC_READY_AT` | Variable | Unix time refreshed by the owner-operated DiveMac controller. An absent, stale or zero value selects hosted macOS. |
| `MACOS_QA_ENABLED` | Variable | `true` only after the graphical runner meets the isolation and session requirements below. |

The pinned dependency revision is `c1463bf5b95cf57545d103f1d49695bf5cc9053d`, matching `tools/dev/bootstrap-kernel.sh`. This development commit adds an optional minimum lobby step rate. Both game registrations use it for [input and relay delivery](smart-multiplayer.md#input-and-relay-timing). The kernel cluster agent defaults to disabled. Blast.Cluster retains placement and admission with [optional in-process pressure](cluster-hosting.md#optional-in-process-pressure). Existing WebSocket compression remains opt-in. Kernel unit, real-socket negotiation and independent HTTP consumer checks validate the transport change. `tools/ci/bootstrap_kernel.py` fetches that exact revision into the ignored `burbuja-kernel/` directory. It prefers the scoped SSH deploy key and uses GitHub host keys obtained over HTTPS from the official metadata API. Alternatively, its temporary askpass helper reads the token from the environment; it never writes the token into a URL or Git config, and it suppresses private-origin diagnostics. Temporary deploy-key/known-hosts/askpass files are removed on exit. Credentials are scoped to that bootstrap step, with no credential cache. There is no private-checkout cache or workspace artifact.

The bootstrap step supplies the ephemeral workflow token as `GITHUB_METADATA_TOKEN` only for the HTTPS [metadata request](https://docs.github.com/en/rest/meta/meta#get-github-meta-information), avoiding the [shared IP quota for anonymous API requests](https://docs.github.com/en/rest/using-the-rest-api/rate-limits-for-the-rest-api); this needs no additional configured secret and the token is excluded from private Git subprocesses.

The user-approved functional lane accepts main pushes/manual dispatches of main
and **same-repository PRs only**. The public event's head repository must exactly
equal this repository; fork PRs get public contracts only. This trusts collaborators
who can create branches here with the pinned private dependency during hosted
builds. Never enable `pull_request_target`, fetch an arbitrary fork ref with
credentials, or put private source/key files in artifacts or caches. Protect main
and review workflow/tool changes. The self-hosted Metal job and Mac release
startup/update gates remain main-only.

Draft PRs run the public profile while their author iterates. Marking a same-repository
PR ready selects checks for the diff against its base. It also starts the
network interruption workflow if the changed paths affect that workflow.
All network interruption jobs check out the PR test merge, including stacked PRs.
Windows and macOS each run both short network fault campaigns on one native
runner. Linux baseline and candidate run concurrently on separate runners.
Each variant verifies its runtime, starts fresh loopback sessions and uploads its
own evidence. A failure in either variant fails the job.
Measurement artifact names include the run attempt so retries preserve
earlier evidence.

When only C# or project files directly under `Bomber.Startup.Tests`,
`Bomber.DesktopUpdate.Tests` or `Bomber.DesktopUpdate.GameTests` change
with optional Markdown docs, run public contracts and the real Windows
and Linux native jobs with fresh packages, downloads and a server. This
includes Windows launcher checks and installed updates and rollback. This
path excludes Mac work, GPU dispatch, full managed, saved-startup sweeps
and crossplay. On main it requires a match to the latest published version.
A mixed product change or unknown base keeps normal game verification.
Manual dispatch always requests all lanes.

Ready game PRs build managed/network and headless suites, all three
packages, Windows/Linux native headless, startup, renderer recovery and updater
cases, the installed Mac functional and graphical suites, and the real three-OS
staged match. All three installed clients play local and private Team Battle through the result
and rematch. The Mac PR suite also checks the rendered shoreline blast. The standalone
eight-player case uses a real 30 FPS cap on Windows and Linux. The hosted Mac
uses fixed-step engine timing for this functional check. All eight clients must
qualify a host under the normal connection limits and exchange gameplay snapshots.
The first graphical case on each Mac desktop gets a separate 240-second cold
boot budget. The shoreline, first tour and controller popup cases keep that
allowance even on a warm desktop. After the driver attaches, their
catalog deadlines remain 120, 300, and 180 seconds respectively. Cold Metal
used 168 seconds before the first tour attached on PR #209 and 176 seconds
before controller-popups attached on PR #212. Both startup and scenario
timeouts still fail the job.
[First tour receipt](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47905093287/job/146945165053)
· [Controller popup receipt](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48187780359/job/147910953887)

The archived Metal `tour-21` watchdog is 1,200 seconds. On PR #209, its first
leaf, `stage-scenery`, completed in 813 seconds after driver attachment.
The tour was advancing through Orrery Keep at 870 seconds and reached 844
assertions before the former 900-second process limit. The longer watchdog is
only for this Metal archive run. All three leaves, their assertions and the
other platform deadlines are unchanged.
[Scenery tour diagnostics](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47920951438/job/146989149598)

## Installed Mac coverage

[Verification scope](../tools/ci/verification_scope.py) reads the complete
push or PR range, including both sides of renames. The producer and join
use the same [tour plan](../tools/ci/desktop_validation.py). Each part
installs the DMG and runs against the matching server.

- Ready game PRs run tours 01, 04, 07–09, 11–15, 17 and 18 plus the
  functional, menu, water, Team Battle and shoreline cases. This includes
  movement, bomb actions, results, rematch, lighting and real eight-player
  host selection. Stage code and stage journeys add tour 21 on its own
  desktop. Missing history, catalog, graphics-settings, selector, playtest
  tooling or packaging changes select full coverage.
- A focused result has scope `pr-regression`. PR joins upload
  `Blast-Circuit-macos-arm64-pr-regression`. Promotion requires the full
  main receipt from the exact source revision and rejects partial cases.
- With DiveMac available, main runs six parts. Four hosted jobs immediately
  start tours 01–05, 06–15, 21 and the other cases with tours 22 onward.
  Quick Play gets the fifth hosted slot before tours 16–18. DiveMac takes
  tours 19–20, water and menu preview after startup and update. A full PR with DiveMac runs five parts,
  with DiveMac taking the first. Without DiveMac, main runs three hosted
  groups immediately and two more after crossplay and update. Full hosted
  PRs keep three groups to leave capacity for network tests. All full
  layouts require all 25 tours in catalog order, three fresh peer repeats,
  consistent hashes and zero runtime errors. The selected layout survives
  individual job retries.

The hosted PR builder
runs both native authority replays and captures every arena’s inputs from the finished
DMG before uploading it. For stage inputs,
each OS installs its download once, checks its archive and assembly hashes, then launches a fresh
process for every arena in the stage catalog. A failed arena retains its own receipt
and the suite continues collecting the remaining arenas before reporting failure. Dedicated jobs own these checks
on Windows and Linux. On main the Mac startup job runs both replays and every
arena after the saved-settings checks, using the DMG from the same package. The three-platform comparison requires all
three collections and their exact source and download identities. Shared Quick Play
installs the three player downloads and exercises a single live match. Both the staged
server and the joined match receipt must match the requested game revision, including
when a diagnostic uses a newer test runner with an older download.

For a red public contract, the job log includes bounded failure tails for the
public boundary, CI contract, startup and desktop updater checks. A failing managed test records public test file and line locations when the .NET stack supplies them. Failed .NET builds report bounded diagnostic codes such as `NU1301` and
`MSB4236`. For a failed Mac export, look for `exportPhase` and any
`buildErrorCodes` in the package receipt. Only recognized phase names
and numeric diagnostic codes are copied from the private log. The native cohort names the stage,
target and first changed inventory path for captured-input mismatches. Crossplay
checks the staged server identity on loopback, then waits for the HTTPS tunnel
to register before probing the public URL. Retained logs distinguish rate
limiting, an unregistered tunnel, public DNS or HTTP failures, and a response
missing the identity. A staging failure leaves crossplay red. If GitHub reports a
successful producer before its artifact appears, the barrier checks the listing up
to seven times within the existing deadline. A cancelled or failed producer with
a missing artifact ends the wait immediately. Only this attempt's evidence counts.

The native cohort reuses each validated builder trace for a stage's captured
and raw comparisons. On the retained Rock Garden and Greedy Trap inputs from
run 46786713754, three local trials took 20.0–20.2 seconds, down from
26.0–26.7 seconds. All nine comparison reports were byte-identical, including
the failing Windows Greedy Trap comparison. Hosted workflow wall time has its
own runner and artifact-transfer costs.

Before signing, promotion checks the complete Mac regression and requires
the successful native comparison job and one unexpired
`native-contract-comparison` artifact. Its replay status, complete stage list
and all three archive and download bindings must match the candidate.
Crossplay uses the original player-download and
server artifacts alongside these checks. The Windows and Linux packaged updater
fixtures are separate outputs of their package jobs and are consumed by the
native updater gates.

## Graphical runner requirements

Developer macOS runs default to the [isolated local desktop](../tools/playtest/README.md#isolated-macos-desktop).
The dedicated CI desktop explicitly passes `--desktop shared`, retaining native
hardware coverage without nesting a VM. This does not change runner registration
or enable the optional graphical job.

The optional job selects `[self-hosted, macOS, ARM64, blast-metal]`. It needs a logged-in Aqua session with an active display and working Metal, the exact Godot 4.7.2 .NET editor at `/Applications/Godot_mono.app`, Python 3.11+, and .NET 10. Use a dedicated disposable runner, not a developer's everyday login. Avoid concurrent graphical sessions and provide enough disk space for captures; runner job timeout is 30 minutes. The optional USB controller libraries and physical controllers are separate capabilities and are not silently inferred from simulated controller checks.

GitHub warns against self-hosted runners in public repositories because PRs can alter workflow code. A job's main-only `if` condition is not a security boundary against a modified workflow. Before registering this runner, require approval for **all** outside-contributor workflow runs and use an isolated, ephemeral machine with no personal files, persistent credentials or access to production/private networks. Where available, restrict an organization runner group to the selected trusted workflow. If those controls cannot be enforced, keep `MACOS_QA_ENABLED` unset and run graphical QA locally instead. This change does not register or provision a runner. See [GitHub's secure-use guidance](https://docs.github.com/en/actions/reference/security/secure-use) and [runner setup constraints](https://docs.github.com/en/actions/how-tos/manage-runners/self-hosted-runners/add-runners).

Standard hosted macOS ARM64 is used for export, not as evidence that native Metal rendering has been exercised. GitHub documents the [hosted runner architectures and limitations](https://docs.github.com/en/actions/reference/runners/github-hosted-runners); an active graphical session must be verified for the graphical lane.

## Toolchain and artifacts

The editor and .NET export templates come from the official Godot 4.7.2 release. `tools/ci/install_godot.py` verifies checked-in SHA-512 hashes before extracting downloads; update the project SDK, the installer version/hashes and export-template version together. .NET uses the current supported `10.0.x` servicing SDK. Managed builds run with `-m:1` to avoid competing Godot/MSBuild workers. Godot's [command-line import and export interface](https://docs.godotengine.org/en/stable/tutorials/editor/command_line_tutorial.html) supports headless CI; headless execution does not provide rendered-image evidence.

The [Mac SDK action](../.github/actions/mac-dotnet/action.yml) keeps hosted setup
on 10.0.x. DiveMac caches only the public SDK tarball for .NET setup. It includes
the runtime, so the guest can skip the separate LTS lookup and runtime download
that failed during [v0.61.0 packaging](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/49003656777/job/150726075934).
On a version change update the ARM64 tarball version and SHA-512 together from
[Microsoft's release metadata](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json).
The installer hash keys the cache. Both hits and fresh downloads must match
the pinned digest before extraction.

Actions are pinned to immutable commits. Public PRs receive read-only repository permissions; checkout never persists GitHub credentials. The package job caches four public SDL/libusb libraries and licenses, keyed by OS/architecture, SDK and controller-tool hashes. Private dependency checkouts, compiled game outputs and credentials stay outside caches, which [PRs can read](https://docs.github.com/en/actions/reference/workflows-and-actions/dependency-caching#restrictions-for-accessing-a-cache). Cache restoration still passes the native initialization/deployment-target and bundle checks. The package job runs beside managed and headless to shorten the critical path; promotion still requires every trusted job, including both release gates, to pass for the same run. The separate optional Metal lane must also pass when rendering approval is required; a package artifact alone does not establish that.

The public job also installs version-pinned actionlint v1.7.12 and validates all
three workflows, including the reusable deployment/publication path. Release
identity/export drift and deployment failure fixtures run in the public contracts.

`tools/ci/stage_reports.py` stages only JSON/JSONL receipts, `junit.xml`, and PNG/MP4/WAV evidence beneath the canonical QA output. It excludes source trees, compiled build directories, hidden paths, symlinks and raw logs. Workflows upload only that staging directory (seven-day retention) and the explicitly named app/server ZIPs and identity receipts (14-day retention), never `.` or the whole `artifacts/` tree. Raw logs remain available locally for diagnosis. Do not put credentials into scenario scripts, trace state or report text.

The macOS ZIP preserves bundle permissions and symlinks via `ditto` and ships with a SHA-256 checksum receipt plus source/bundle identity metadata. It contains the exported game, managed runtime dependencies and required notices; it does not contain the kernel source checkout. The package profile includes the SDL/USB backend required for Switch 2 USB support. On Darwin ARM64 it builds `tools/controllers/bootstrap-sdl.sh` from checksum-pinned archives when any required library/license is missing, then audits all four files in the exported bundle. Existing complete local binaries can be reused. The artifact feature manifest records this backend, and draft promotion rejects missing manifests or missing archived libraries/licenses. Inclusion does not establish fresh physical-controller validation.

## Portable server delivery

The `server` profile (also the first part of a local `managed` run) publishes `src/Bomber.Server` in Release with `--self-contained false -p:UseAppHost=false`, stages compiled runtime dependencies plus the entrypoint/deps/runtimeconfig files, and excludes private source, symbols, kernel documents, schemas and local/production host configuration. It copies only the game’s tracked public `appsettings.json` defaults directly from product source; the realtime worker role serves the game protocol without mounting unused kernel portal assets. It starts that exact staged `Bomber.Server.dll` on a fresh Kestrel-assigned loopback port, checks release admission and one real connection, stops only its owned process group, then archives the same delivery. A file/hash inventory is captured before that boot; runtime-created data or configuration is excluded, changes to staged binaries fail packaging, and an independent runtime-file allowlist is enforced again at archive/promotion time. Since 2026-11-30 the long checks no longer run before the archive exists: the `managed` lane verifies the ZIP against its SHA-256 receipt, extracts it and runs the network smoke, adaptive relay and fleet drill on the extracted bytes while the native lanes already use the same ZIP. A ZIP that fails those checks fails Verification, and promotion requires both the `Trusted server package` and `Trusted managed and network` jobs. `tools/ci/package_server.py` owns staging/ZIP/metadata; the Actions artifact is `Blast-Circuit-server-dotnet10`.

On the intended hardware, install ASP.NET Core Runtime 10 (or .NET SDK 10), verify the ZIP checksum, extract the server directory, then run:

```sh
dotnet Bomber.Server.dll --urls http://127.0.0.1:18496
```

Service supervision, external binding, reverse proxy/TLS, authentication policy, storage and rollback belong to the host operator. The artifact supplies no host credentials/configuration and makes no remote-deployment claim. Framework dependence means it needs the matching runtime on the host; this is separate from the self-contained macOS game client.

## Deployment boundary

Verification delivers downloadable, tested client/server artifacts. **Release
verified game** validates a successful trusted main run, required jobs, source,
archive inventories, bundle identity and the canonical `Release.props` contract.
It creates a signed draft by default. Explicit publication prepares and verifies
the complete signed draft before running a protected
`production` deployment on a dedicated `blast-deploy` runner through an
operator-installed adapter. It requires authenticated drained/empty-fleet
evidence, applies the exact server/plugins, verifies every configured worker and
public admission route, and invokes rollback on deployment failure. Deployment and
publication share one runner, artifact directory and fleet lock. The just-completed
placement/gameplay/retirement checks cover the publication; a final live
identity/admission recheck precedes exposing the signed client update. The opt-in
**Publish verified update** workflow calls this same workflow; it has no separate
publication bypass. Existing exact-source drafts can be promoted, but published
tags are immutable. Superseded main runs cannot deploy or publish.

The server ZIP includes the runtime-only `Blast.Cluster` and `Realtime.Redis`
plugins from the same managed run. Their inventories are frozen before the real
fleet drill, which runs against those staged copies; packaging rejects mutation
after testing. An ordinary standalone server does not enable cluster plugins
without operator configuration. Keep private settings outside the artifact.

See [release procedure, required settings, adapter contract and recovery](releases.md)
for activation. A configured adapter and protected runner are prerequisites;
this source does not provision them or alter existing hosts. Deployment tests
use fixtures until an operator performs a real rollout drill. Client artifacts
remain ad-hoc signed; Apple Developer signing/notarization and installation on
players' Macs are separate from the authenticated update signature.

## Extending verification

Add gameplay scenarios to the canonical playtest manifest and assign them to the appropriate QA profile. Keep graphical-only behavior out of the headless profile. Prefer actual input and observable assertions; scene startup, a nonzero screenshot count, or a missing optional capability does not independently prove the requested behavior. A timeout, missing receipt, runtime error or failed assertion must fail the corresponding profile. Keep build/server ownership in the shared orchestrator rather than adding background server processes to YAML.

For workflow changes run `actionlint .github/workflows/*.yml`; `.github/actionlint.yaml` declares the custom runner label. `python3 tools/ci/public_checks.py` and the standalone audio suite are safe from a clean public clone. Validate private profiles in an authorized checkout before enabling the trusted jobs.


## Three-platform archived delivery

Desktop delivery requires native Windows/Linux full gameplay, graphical and
saved-startup journeys, real signed game updater install/rollback transactions,
Windows uninstall after updating, complete DMG-installed Mac regression and the
mixed Windows/Linux/Mac Quick Play witness. The shared server is the exact staged
portable archive. Mac tests retain the signed update from the latest published
release and saved-High/fullscreen regression. No private source is needed on
native runtime runners: pure updater integration projects link their public
implementation files and the archived games include their runtimes.

`desktop-candidate.yml` can test separately prepared exact-source draft assets
before merge, at the maintainer's `desktop-validation` PR label. Draft retrieval
has contents-write permission on a disposable download-only runner that never
checks out or executes PR code. Runtime jobs receive read-only artifact access.
The private kernel build boundary remains trusted main. Newer updater fixture
identities are explicitly test-only and are not publication assets.

`crossplay.yml` is shared by candidate and trusted verification. It starts an
owned temporary server and hash-pinned Quick Tunnel. [DNS publication](https://github.com/cloudflare/cloudflared/issues/1835)
can take over 20 minutes. Keep the registered hostname during DNS misses,
with 25 minutes of extra wait shared across attempts. The client waits up
to 35 minutes for the origin. Gameplay timeouts remain unchanged. Keep the exact HTTPS identity check. In release PR
#248, attempts 5 and 7 reached the lobby through a free SSH relay but all
three clients lost updates when gameplay started. A successful HTTP probe
alone did not establish that the relay could carry the match.
Each client publishes an
attempt-scoped setup artifact once its platform setup and origin download finish.
All three setup artifacts are required before any game starts warming its renderer.
The rendered-ready and action barriers then require a shared real-minute match
and accepted actions before the jobs stop their owned processes. Retry the staging
server and all three clients in the same attempt, since their origin and barriers
are attempt-scoped. GitHub credentials are removed
from game and tunnel environments. Allowlisted receipts/captures survive failures;
raw guest/server traces remain private. Promotion requires the aggregate parity
job and receipt; signatures and anonymous publication verification bind it to
all three actual downloads. No production room is used for this pre-release test.
