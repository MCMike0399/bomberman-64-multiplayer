# v0.63.0 delivered

[Blast Circuit v0.63.0](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.63.0) was published at 2026-12-14T02:32:19Z
from `abaeb8a9be2fe8fc14dd0fa836ca3f591b8563ce`, build 82, token `10/0.63.0/82`.
[Release PR #244](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/244) combined #241–243. The desktop downloads
include adaptive arenas and High graphics improvements. The iOS export
is available in source only.

- [Main Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/49181148320) passed on the first
  attempt. During PR verification the Mac disk image verifier reported
  temporary resource unavailability. The package job passed on retry.
- [GPU qualification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/49181741172) passed on Windows
  and Linux, including the combined host receipt. The automatic candidate
  timed out while both jobs were queued.
- [Deployment and public verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/49198513218)
  used the verified main and GPU runs. Public, primary and fallback passed
  connection checks with no deferred room placement. All 44 anonymous
  downloads, both signatures, tag, latest stable channel and CI byte
  comparisons passed. [Signed inventory](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/download/v0.63.0/Blast-Circuit-release.json)

| Verified archive | SHA-256 |
| --- | --- |
| `Blast-Circuit-linux-x64.zip` | `ff76c34598aa7f2daceba2be34b7935f1c86bc678d2e87644005186ebcb070ae` |
| `Blast-Circuit-macos-arm64.zip` | `204c2300a454945a85a77c58f6df3b4baedb1c610a1700e501c97bddf303edc2` |
| `Blast-Circuit-server-dotnet10.zip` | `ebc39c4450b3a04916534723429e0fd654bcb5e3a79805467b73d27e93e67ae3` |
| `Blast-Circuit-windows-x64.zip` | `f616f9844356819a8abbecf4615837113719759a3a83de2e350f96d27da9814f` |

# v0.62.0 delivered

[Blast Circuit v0.62.0](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.62.0)
was published at 2026-12-13T02:00:12Z from
`29b38cf654e120460f6768c97d6d25799b83fa1f`, build 81, token `10/0.62.0/81`.
[Release PR #239](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/239)
combined #234 and #236–238. The Windows marker fix from #235 shipped in v0.61.0.

- [PR Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/49044122045)
  selected four Mac parts. DiveMac completed the first part. The selector
  now ignores hosted-only retries and superseded heads of the same PR.
- [Main Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/49047826934)
  passed in 64m 14s across two attempts. Memory pressure withdrew DiveMac
  readiness before merge. The three hosted Mac parts queued for 2–4 seconds
  and ran for 31m 04s to 42m 52s. All 25 tours, three native peer repeats,
  nine saved-settings launches and three-platform Quick Play passed on the
  first run. The signed update job waited 3 seconds for a Mac. Its first
  transaction attempt missed the previous helper's menu deadline without
  a native crash report. Install, rollback and saved High/fullscreen from
  v0.61.0 passed on the second attempt. The fresh DiveMac update guest
  remains untested in production CI.
- [Windows native checks](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/49047826934/job/150870877652)
  timed out after peer host silence interrupted the Field of Grass match.
  The cause of the stall remains unknown. Rerunning that job and its
  dependents on the same packages passed 108 meadow assertions in 33.8s.
- [Windows and Linux GPU qualification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/49048317151)
  passed on attempt one in 59m 22s, including the wait for Verification.
- [Deployment and public verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/49053570215)
  verified draft bytes before rollout. The gateway, primary and fallback
  passed connection, match and cleanup checks with no deferred placement.
  All 44 assets downloaded anonymously. Both signatures, the tag, latest
  stable channel and comparison with CI passed.
  [Signed inventory](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/download/v0.62.0/Blast-Circuit-release.json)

| Verified archive | SHA-256 |
| --- | --- |
| `Blast-Circuit-linux-x64.zip` | `5984542ce3834ee88f5f108fe9d5f96fe17e36372de3b6975ed8264a2dc0a1e1` |
| `Blast-Circuit-macos-arm64.zip` | `1e4cf049373724980e11b1a1147e906cf029e2e914a22f786d29d89eded92b66` |
| `Blast-Circuit-server-dotnet10.zip` | `0e166d86b34bdf31b1b06623064e31136a5ef2a6cf20edb8b355067db1a668d0` |
| `Blast-Circuit-windows-x64.zip` | `dc5a7bf5389d5b3c85aaba6ef82638283391e961fdbeaedabdd6f91d94787738` |

# v0.61.0 delivered

[Blast Circuit v0.61.0](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.61.0)
was published at 2026-12-12T19:48:14Z from
`65328b036019a337e75b979cc38ee05fa1a3f994`, build 80, token `10/0.61.0/80`.
[Release PR #233](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/233)
combined #228–232. [PR #235](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/235)
addressed Windows startup marker contention before publication.

- [Main Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/49011636503)
  passed on attempt two. The initial HTTPS tunnel failed before any client joined.
  Restaging and rerunning all three clients passed Quick Play parity. Nine Mac
  saved-settings cases and three signed updater transactions from v0.60.0 passed.
- [Windows and Linux GPU qualification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/49012214794)
  passed on attempt one for that same Verification run.
- [Deployment and public verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/49017766079)
  verified draft bytes before deployment. The gateway, primary and fallback passed
  connection, match and room cleanup checks with no placement deferred. All 44
  assets downloaded anonymously. Both signatures, tag, latest stable channel and
  byte comparison against Verification passed.
  [Signed inventory](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/download/v0.61.0/Blast-Circuit-release.json)

| Verified archive | SHA-256 |
| --- | --- |
| `Blast-Circuit-linux-x64.zip` | `26cf3d71d86caef3baf4f3e28c385f4b46be0a7387361ad91f974c036becae0e` |
| `Blast-Circuit-macos-arm64.zip` | `c9e14545edb8ea7abc188f9cef5699a31a4738de8a820dc9a98251dae127be6d` |
| `Blast-Circuit-server-dotnet10.zip` | `26917f8a641fbde82d45732c2feb27dcf7d7ed1e64d9dd42fdb784d689e9395f` |
| `Blast-Circuit-windows-x64.zip` | `2dec6146ed73b54d8a17048fee3ff7dcf45310b63938b8ed4b8174606df86ace` |

# v0.60.0 delivered

[Blast Circuit v0.60.0](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.60.0)
was published at 2026-12-12T02:49:21Z from
`9244326c0d8432bfb56ba8cd4935dfce3a8b221e`, build 79, token `10/0.60.0/79`.
[Release PR #227](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/227)
included the unpublished build 78 changes from #224 and both heads from #225
and #226. The previous public version was v0.58.2.

- The combined candidate passed 18 public and 37 managed steps locally,
  including 120 gameplay soak scenarios, eight simultaneous clients, nine
  relay checks and 45 fleet checks.
- [Main Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48915079275)
  took 56m 31s across two attempts. The first Windows launcher fixture failed
  deleting its temporary player executable. The affected job ran again against
  the original downloads and passed 40 startup and 59 updater checks before
  completing packaged gameplay. The original lock owner remains unknown.
- DiveMac packaged and smoke-tested the Mac app in 3m 06s with a controller
  cache hit. Its next guest took 7m 02s for the nine saved-settings launches
  on Apple Paravirtual, both replays and all arena inputs. The three hosted
  Mac regression parts took 30m 38s to 37m 48s and covered 25 tours and three
  native peer repeats. These are single-run timings. The signed Mac update
  from v0.58.2 passed install, rollback and saved High/fullscreen on attempt one.
- The packaged Windows, Linux and Mac clients joined the same Quick Play match.
  Each observed movement and blasts from all three players with zero runtime
  errors. Cross-platform replay and arena input comparison passed.
  [Windows and Linux hardware qualification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48915718305)
  passed against that same Verification run.
- [Protected rollout and public verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48920933158)
  passed with direct drain inventories from both owners and reciprocal discovery
  before resume. The gateway, primary and fallback all passed release admission,
  advancing match and room cleanup checks without deferral. The tag and latest
  channel matched, all 44 assets downloaded anonymously, both signatures
  verified and 35 files matched Verification byte for byte.
  [Signed inventory](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/download/v0.60.0/Blast-Circuit-release.json)

| Verified archive | SHA-256 |
| --- | --- |
| `Blast-Circuit-linux-x64.zip` | `b2a3992e2617a3e9304a354a466cd110e4e8e2b43e9ca6f314374c119d2cfc80` |
| `Blast-Circuit-macos-arm64.zip` | `2f20d26f62ad4a51fb427ea16e615e92c5469c67d3818569358d64dae402fe87` |
| `Blast-Circuit-server-dotnet10.zip` | `162655f873c2f309c45d0872c0c365466f030fb82549e739e89d07ef78edb5b2` |
| `Blast-Circuit-windows-x64.zip` | `d78d1f8bb2c1abd44cfc5dbc6c64f5fdc483d733bd3ad5b2bcbd091b7161a817` |

# v0.58.1 delivered

Blast Circuit v0.58.1, build 76, was published at 2026-12-09T09:58:10Z.
The release token is `10/0.58.1/76` and the signed source is
`f90e782bf360781a768b87516c8461f2f23d4dbd`.
[Downloads and player changelog](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.58.1)

- [PR #217](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/217)
  passed all 37 checks. The local regression reproduced older transaction
  folders being skipped and verified their removal while preserving unfinished
  stages, other installations and recovery copies.
- Main Verification passed on its first attempt in 46m 19s. The Windows
  Setup and Linux AppImage runs each passed successful installation,
  failed-launch rollback and saved High/fullscreen relaunch. Their next
  ordinary launch cleared the completed stage. The macOS signed update gate
  started from v0.58.0 and removed staging in all three transactions.
  Saved-settings startup and three-platform Quick Play also passed.
  [Exact-main Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48267167821)
- The protected rollout verified the public gateway, primary and fallback
  worker at the signed revision. Anonymous verification confirmed the latest
  stable tag, all 39 assets and both manifest signatures. It matched 30
  assets byte for byte to main Verification.
  [Deployment and publication](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48275147876)
  [Signed asset inventory](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/download/v0.58.1/Blast-Circuit-release.json)

# v0.58.0 delivered

Blast Circuit v0.58.0, build 75, was published at 2026-12-09T04:26:33Z.
The release token is `10/0.58.0/75` and the signed source is
`e88f44a1101b4e098eef5dfd5f201bfdfb8d8cae`.
[Downloads and player changelog](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.58.0)

- #210 through #214 shipped together via #216 on the PR verification pipeline
  from #215. The release adds Forge, expanding fireball damage, Up & Down
  player cutaways, sharper nameplates and a new victory celebration.
- Integration PR Verification passed all 37 checks after a same-source Quick Play
  retry. The first attempt hit staging tunnel rate limits. Both full Mac regression
  jobs passed on that first attempt in 49m 58s and 51m 42s.
  [Candidate verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48203987751/attempts/2)
- Main Verification passed on attempt 2. The original tour-18 run reached all
  eight direct peers but the room stayed in the lobby awaiting host placement.
  The DiveMac startup job also queued for over 52 minutes without an assignment.
  Cancelling the stalled attempt and retrying the incomplete and failed jobs
  retained the passing evidence. Hosted Metal passed the affected tours, all nine
  saved-settings launches and signed install, rollback and High/fullscreen relaunch
  from v0.57.0. Main Verification took 1h 33m 53s across both attempts. The three
  successful Mac regression jobs took 40m 02s, 26m 23s and 36m 32s.
  [Exact-main Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48215445567/attempts/2)
- Windows and Linux hardware qualification passed and both receipts bound to
  that same Verification run. The hardware jobs took 45m 13s on Windows and
  41m 05s on Linux, and the finalizer waited for main Verification.
  [GPU qualification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48216279882)
- The protected rollout verified placement, an advancing match and retirement
  through the public gateway and on R11 primary and R13 fallback. The public
  gateway reports the signed commit and build. Anonymous verification passed
  for all 44 assets and both manifest signatures. The receipt binds 35 artifacts
  byte for byte to trusted CI. Publication took 1h 42m 27s from merge and
  anonymous verification completed at 04:27:45Z.
  [Rollout and public verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/48227427696)

# v0.57.0 delivered

Blast Circuit v0.57.0, build 74, was published at 2026-12-08T01:33:57Z.
The release token is `10/0.57.0/74` and the signed source is
`fa406af406a13e84c04be029968ea06ffa303a6d`.
[Downloads and player changelog](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.57.0)

- #207 and #208 shipped together via #209. Hurry hazards follow the countdown
  and the Medium and Low presets have distinct rendering budgets.
- The integration retained hosted macOS runner cancellations and two bounded
  Metal tour timeouts. The first tour now budgets cold startup separately.
  The scenery tour has a Metal archive-only process deadline that lets all
  three leaves complete. Neither change removed an assertion. Final PR
  Verification passed after retrying the runner cancellations.
  [Final integration verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47935811304)
- Exact-main Verification passed on attempt 1. All 25 Mac tours, native
  Windows/Linux, three-platform Quick Play, nine saved-settings launches, and
  three signed update transactions from v0.56.0 passed.
  [Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47954186057)
- Both physical GPU lanes passed and bound their receipts to Verification.
  [GPU qualification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47955100869)
- Protected rollout verified placement, connection, match progression and
  cleanup through the public gateway, R11 primary and R13 fallback. Anonymous
  verification checked all 44 assets, both P-256 signatures, latest stable and
  byte equality with CI. The published Pyramid screenshot matches the source.
  [Deployment and published verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47962447004)
  [Signed asset inventory with all archive hashes](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/download/v0.57.0/Blast-Circuit-release.json)

# v0.56.0 delivered

Blast Circuit v0.56.0, build 73, was published at 2026-12-07T11:12:08Z.
The release token is `10/0.56.0/73` and the signed source is
`930b546fc58dd29e28e357c38816c327a33e5b36`.
[Downloads and player changelog](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.56.0)

- PRs #202–#205 shipped together via #206. They add the In the Gutter harbor
  and aimed songbird, the centered Up & Down crown and crossings, darker Night
  with new arena lamps, and ghost traversal through cover and interior pillars.
- The first integration PR run showed the Top Rules wall opening at Night, but
  the darker gloves missed the daytime brightness cutoff. The updated check
  retained the 20-pixel requirement as a difference against a matched capture
  with the opening closed. The rebuilt Vulkan journey passed 128 assertions
  with 77 qualifying Night pixels open and zero closed. All 57 PR checks passed
  on the corrected candidate.
  [Final PR verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47773777627)
- Exact-main Verification completed on attempt 3 using the same archived
  build. Attempt 1 retained a native peer-connect stall in other-cases and
  missing fight snapshots in the eight-peer tour. Other-cases passed on
  attempt 2, when GitHub cancelled the tour shard without assigning a runner.
  The tour passed on attempt 3. All 25 Mac tours, native Windows and Linux,
  three-platform Quick Play, nine Mac saved-settings startups and the first
  signed-update attempt from v0.55.1 passed.
  [Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47785059911)
- Both physical GPU lanes passed and bound their receipts to that Verification.
  [GPU qualification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47785940490)
- The protected rollout verified connection, match progression and cleanup
  through the public gateway, R11 primary and R13 fallback. Anonymous
  verification checked all 44 assets, both signatures, the latest stable tag
  and byte equality with CI. All three public changelog screenshots matched
  the tagged source.
  [Deployment and published verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47806652260)
  [Signed asset inventory with archive hashes](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/download/v0.56.0/Blast-Circuit-release.json)

# v0.55.1 delivered

Blast Circuit v0.55.1, build 72, was published at 2026-12-06T23:40:50Z.
The release token is `10/0.55.1/72` and the signed source is
`d3f030b883ee18af14a9911d72d8c6b8105ddfc7`.
[Downloads and player changelog](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.55.1)

- PRs #197, #198 and #199 ship the menu and arena seam fixes, the In the
  Gutter songbird and current cues, and the ghost possession and pickup changes.
  The lobby changes from #192 remain included from v0.54.0.
- The first integrated Mac verification retained an eight-peer host lease
  timeout during tour 18. The same build passed the shard on rerun. The first
  main run then exposed a separate Linux fixture race: the queued seat removal
  cancelled the replacement host's pending Start. PR #201 waits for both
  survivors to see the final roster and preserves the direct gameplay check.
- Exact-main Verification passed all 25 Mac tours, the Windows and Linux
  native checks, cross-platform Quick Play, nine Mac saved-settings startups,
  and the signed update from v0.55.0.
  [Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47712186255)
- The rollout verified connection, match progression and cleanup through the
  public gateway, R11 primary and R13 fallback. Anonymous verification checked
  all 39 assets, both signatures, the latest stable tag and byte equality with
  the qualified downloads. This patch used the standard patch graphics policy.
  [Deployment and published verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47717036539)

# v0.55.0 delivered

Blast Circuit v0.55.0, build 71, was published at 2026-12-06T03:47:52Z.
The release token is `10/0.55.0/71` and the signed source is
`899bd34c65fbfb5bddd505e9d25726e5ba192859`.
[Downloads and player changelog](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.55.0)

- PR #196 adds a server-controlled maintenance countdown to the lower-left
  room message box. At the deadline the server ends the match. The warning
  can be cancelled before then, and reconnecting clients receive the time
  that remains. The old v0.54.0 clients could not display the warning during
  this first rollout.
- Exact-main Verification passed. Its 10-check maintenance journey kept a
  player on Pause through the deadline, confirmed that both sessions ended
  and read back zero rooms while the worker remained drained. All 25 Mac
  tours, Windows and Linux native packages, saved settings, the signed update
  from v0.54.0 and a shared three-platform Quick Play match passed.
  [Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47597692408)
- Both physical Vulkan campaigns passed 28 cases and their host receipts
  bound to that same Verification. Windows used an RTX 2080 SUPER on R11,
  and Linux used an RTX 3090 on R13.
  [GPU qualification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47598231674)
- Automatic promotion completed on its first attempt. The protected launch
  verified connection, match progression and room cleanup through the public
  gateway, the R11 primary and the R13 fallback. All three reported the same
  signed identity. Anonymous verification checked all 44 assets, both signatures,
  the latest stable tag and byte equality with the qualified downloads. The
  public release screenshot matched the tagged source.
  [Deployment and published verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47601179974)
  [Signed asset inventory](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/download/v0.55.0/Blast-Circuit-release.json)

# v0.54.0 delivered

Blast Circuit v0.54.0, build 70, was published at 2026-12-05T21:55:04Z.
The release token is `10/0.54.0/70` and the signed source is
`b6d64ebd6f827a5174f06164cc68945292543296`.
[Downloads and player changelog](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.54.0)

- The release contains PRs #187–#194. The public release includes a
  [player changelog](release-notes/v0.54.0.md) and four reviewed gameplay
  screenshots, each verified through its public tag URL.
- Earlier exact candidate runs retained two Mac test failures. The
  eight-player private-room fixture now gives each guest one paced owner,
  instead of measuring artificial delay across seven guest engine frames.
  The shoreline fixture waits for all three accepted pumps with the longer
  charge. Vulkan confirmed 0/25 fire pixels with shipped water and 25/25
  with depth writes removed. Neither fix loosens the game or test thresholds.
  Final packaged Mac tours, native desktop checks, saved settings, the signed
  update from v0.53.1 and the shared three-platform Quick Play match passed.
  [Final Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47567928482)
- Both physical GPU jobs passed and bound their receipts to that Verification.
  [Windows and Linux GPU qualification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47568483456)
- Automatic selection stopped on a GitHub HTTP 502 while reading the GPU run.
  The protected manual dispatch reused the same verified artifacts after both
  hardware jobs passed. Live connection, advancing match and room cleanup
  passed through the public gateway, R11 and R13. Both workers report protocol
  10 and advertise only private rooms and public Quick Play. Their staged
  host-local discovery probes now check `blast-room`.
- Anonymous verification checked all 44 assets, both signatures, the stable
  tag and byte equality with the qualified downloads.
  [Deployment and published verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47573370150)

# v0.53.1 delivered

Blast Circuit v0.53.1, build 69, was published at 2026-12-04T02:52:20Z.
The release token is `9/0.53.1/69` and the signed source is `693dd571e3bdb327ed84874a2452a35a1a657813`.
[Release downloads](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.53.1)

- The final controller revision passed 18 local public checks. The same game
  and server tree passed 37 local managed steps on R11.
  The managed suite included 120 AI soak scenarios and an extracted-package
  multiplayer journey through two workers and a shared coordinator.
  [Trusted Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47241974808)
- The version-specific graphics policy qualified the Windows GPU on R11 and
  the Linux GPU on R13 for this patch.
  [Physical GPU qualification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47244224329)
- The protected deployment required a real advancing match and cleanup through
  the public route, R11 and R13. The first attempt stopped before applying
  the runtime because R11's service account could not enter the deploy login's
  home. Both old workers still passed live matches. The coordinator recovered the
  journal after the bridge working-directory fix. The same signed draft passed
  all three matches on the second attempt and the fleet returned to zero rooms
  and players. The anonymous verifier checked all 44 assets, the signatures,
  the latest stable tag and byte equality with the Verification packages.
  [Deployment and published verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47250541200)

The first release with the new Mac tour split ran tours 1–16 in 37m35s and
17–25 in 38m53s. The slower partition took 48m36s on v0.53.0.
The two new jobs queued for 10m04s and 4s respectively, bringing their combined
wall time from job creation to completion to 47m39s. These timings cover one
release with the new split. [v0.53.1 tour jobs](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47241974808)
[Previous release tour jobs](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/47196234460)

DMG verification keeps the same image across transient retries. Promotion waits
for its exact GPU campaign. The Mac runner controller confirms the selected
job by ID and retries failed reads within the original permission deadline.
R13 restricts its R11 verification proxy to the deployment account and root.
The worker firewall passed its namespace isolation check twice. Both game
processes ran with zero effective capabilities and read-only runtime mounts.
Both workers retained their existing simulation limits. [Measured production lobby capacity](cluster-hosting.md#r11-and-r13-production-capacity-december-3-2026)

# v0.50.1 delivered

Blast Circuit v0.50.1, build 64, was published on **2026-12-02 at 03:37:59 UTC**.
The source is `b5c359de81941523d133d35282c9310aa0ade07e` with protocol token
`8/0.50.1/64`. [Signed downloads and Windows recovery instructions](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.50.1)

The Windows launcher exits with the engine during an update. The updater
preserves a shortcut's explicit Vulkan or DirectX 12 choice across the update
restart and rollback. Players whose older release stalls can run Windows Setup
in the original installation folder.

- Exact-main Verification passed on attempt two. The packaged Windows shortcut
  gate covered installation, rollback and saved High/fullscreen. Both Mac tour
  parts, nine saved-settings startups and three signed Mac update transactions
  from v0.50.0 passed. Attempt one hit an unavailable crossplay staging origin.
  The failed-jobs rerun reused the successful packages and checks and passed
  the three-platform Quick Play match.
  [Verification 46791455823](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46791455823)
- Protected deployment verified the release token, connections and room
  placement on both production targets. Anonymous verification of all 39
  published assets confirmed signatures, CI byte equality, the tag and the
  latest stable channel.
  [Publication 46803263132](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46803263132)

| Archive | SHA-256 |
| --- | --- |
| Mac | `248b39ec2309d99c77499ec32fbbbb74f83e465f4eea96544f064bbcfa8120e2` |
| Windows | `5c6026aa7429f4396e22db32bbeb1d8e1f3e2c8ed01a77713ed68e0f7bb52d62` |
| Linux | `fbe9746205b7a166460144f7d89d13b06a8caf7934a42864c41fab67c0a29ed4` |
| Server | `94fea4a1c8d659986eb5762d61dc32d88000531a20f9d83289f6ed7609539567` |

# v0.50.0 delivered

Blast Circuit v0.50.0, build 63, was published on **2026-12-01 at 23:22:35 UTC**.
The source is `409402a4dcdd0a050c6c374ab7420f77346c68b2` with protocol token
`8/0.50.0/63`. [Signed downloads and player notes](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.50.0)

The release adds latched bomb carry and direct aiming with the mouse or right
stick. All 56 checks passed on [PR #170](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/170)
before merge. A follow-up fixture change confirms native cursor arrival and
stability before checking the landing ring. The original Windows package
passed 235 assertions on a focused R11 rerun. The same package with the revised
test assembly passed 250 assertions and recorded five native cursor observations.

- Main Verification passed for the release commit, including the complete
  Mac tour, saved-settings startup, signed update from v0.49.0, packaged replay
  and three-platform Quick Play.
  [Verification 46757047682](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46757047682)
- R13 Linux and the R11 Windows VM both passed physical GPU qualification.
  The workflow bound both exact-source receipts to the same Verification run.
  [GPU qualification 46758196894](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46758196894)
- The protected manual deployment verified release identity and real room
  placement on both production targets. Anonymous post-publication verification
  passed for all 44 assets, including signatures, CI byte equality, tag and
  latest stable channel.
  [Publication 46768331255](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46768331255)

| Archive | SHA-256 |
| --- | --- |
| Mac | `255bcbef48bf3590eea1832524488195dc93e61211da02675de583a7ef4451c0` |
| Windows | `30c66d3f7b62f78964c9fd726883d1a0767184b341a72ce65726fd95ce5e5be6` |
| Linux | `5cc8a89d7dcc1e1542a0e54bf167856c6aa3e4feac378d6bbe82f7f0673914a8` |
| Server | `9697ca76a839d45ee840c5f8cfdfc2df0ceb9de2ddf71ed66600643433f8a724` |

## R13 multiplayer baseline (2026-12-01)

The public placement probe opened a private room on `blast-workstation`, received
the owning worker's WebSocket welcome through `blast.burbuja-lab.dev`, and
confirmed room retirement. The gateway and R13 loopback reported `8/0.50.0/63`.

The capacity tests used an isolated R13 service rebuilt from the v0.50.0 tag
and pinned kernel. It ran with a 2-CPU quota, a 768 MiB memory ceiling and
WebSocket compression. The dedicated probe used `--capacity` with Top Rules,
eight participants per room, 35 seconds per trial and ordinary gameplay input
at 30 Hz. Combined trials also ran one eight-player `--peer-capacity` match
through the relay. The generators ran on R13 loopback after the off-host private
route proved unavailable. Each dedicated trial passed its gameplay, timing and
seat cleanup checks.

| Concurrent workload | Trials passed | Worst-client p99 generation gap | Worst-client p99 arrival gap |
| --- | ---: | ---: | ---: |
| 1 dedicated match, 8 clients | 3/3 | 98–99 ms | 98.8–99.8 ms |
| 3 dedicated matches, 24 clients | 3/3 | 99–100 ms | 99.1–101.0 ms |
| 3 dedicated matches, 24 clients, with one 8-client relay | 2/2 | 99 ms | 99.7–99.9 ms dedicated, 115.2–119.2 ms relay |
| 3 dedicated matches, 3 clients and 21 Hard CPUs | 2/2 | 99–100 ms | 99.4–100.3 ms |
| 6 dedicated matches, 48 clients | 2/2 | 99–101 ms | 100.5–105.2 ms |

The ranges report the worst client per trial. A normal 15 Hz snapshot interval
is about 67 ms. Peak server CPU across five-second windows reached 1.09 cores.
Peak cgroup memory was 106.4 MiB. There were zero tick overruns, dropped ticks and
CPU-throttled periods. The six-match results show isolated host headroom.

The live capacity configuration remains nine rooms, three dedicated simulations
and one peer relay. Qualifying a higher limit requires the public transport,
an off-host generator and testing alongside R13's GPU workload. Twelve fresh
HTTPS reads of `/realtime/v1/games` from R11 had a median time to first
byte of 138.2 ms (58.4–140.8 ms). R13 loopback HTTP measured 0.75 ms (0.38–0.94 ms).
An off-site comparison over established WSS connections is needed to isolate
the effect of the gateway route.

The initial dedicated-only Quick Play candidate passed 46 public matchmaking checks and
the managed product Quick Play journey, including the full countdown and roster
changes. The Linux native `peer-adaptive-regression` journey passed 30 assertions,
including direct loss and relay fallback, a replacement host starting a fresh
match in the same room, and eight-player direct WebRTC. A separate managed
adaptive-room run verified same-room takeover with two survivors and accepted
gameplay from the replacement authority. The production probe used v0.50.0.

### R13 follow-up qualification rehearsal

A v0.50.1 source build on the isolated R13 worker passed the 120-second
dedicated and forced-relay probes launched together. Six dedicated matches
had 48 scripted clients. The relay had eight more. Worst-client p95 input
acknowledgment was 34.9 ms on the dedicated path. Worst-client p99 snapshot
arrival gaps were 99.6 ms dedicated and 117.9 ms for relay. Peak server
CPU over five seconds was 1.31 cores and peak cgroup memory was 127.2 MiB.
There were zero tick overruns, dropped ticks or throttled periods.

The workload used R13 loopback. R11's private route to the isolated listener
was unavailable. Off-site WSS latency, GPU qualification contention and the
production capacity increase are pending the
[R13 qualification recipe](cluster-hosting.md#r13-capacity-and-gameplay-route-qualification).

The source movement preview passed the manual headless Godot journey on R11.
Under a short upstream pause, the enabled pose moved while the received
server position stayed fixed. The journey checked the arena wall, accepted
bomb escape and return to the same match after proxy jitter and a socket reset.
Review follow-up passed 51 public matchmaking checks and 12 movement preview
checks. The 14-assertion headless journey also confirmed that a neutral pose
settles on acknowledged authority after reconnect.

# v0.49.0 delivered

Blast Circuit v0.49.0, build 62, was published at **2026-12-01 03:11:54 UTC**.
The source is `7bea672d442356397cb32f590a87dedc6d9b735e`, with protocol token
`8/0.49.0/62`. [Signed downloads and player notes](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.49.0)

The release adds the Pause menu free camera and improves ghost possession,
helmet grip animation and eliminated CPU pursuit. It also includes the earlier
software-renderer startup improvements. [Free camera #167](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/167) · [Ghosts and CPUs #168](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/168) · [Startup #159](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/159)

- All 58 pull request checks passed on `eafbc30` before the release merge.
  [Release PR #169](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/169)
- Main Verification passed on its first attempt in 68 min 5 s. The continuous
  Mac tour step ran for 60 min 28 s. Nine Mac startup cases, the three signed
  update transactions from v0.48.1 and three-platform Quick Play passed.
  [Verification 46557680273](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46557680273)
- Windows and Linux physical-GPU qualification ran in parallel with Verification.
  Both target receipts and the combined workstation receipt passed on the first
  attempt. [GPU qualification 46558411533](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46558411533)
- The protected rollout verified connections and room placement on both configured
  targets, public and primary. Anonymous post-publication verification passed for
  all 44 assets and confirmed the signatures, CI byte equality, tag and latest
  stable channel. Merge to publication took 72 min 5 s.
  [Publication 46566256164](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46566256164)

| Archive | SHA-256 |
| --- | --- |
| Mac | `07071b62647f4e018f8a6ab75d7ead4919a5be6d479286d2d42c3f79adc7b89b` |
| Windows | `9d90a25af7b095f24fdbdd78cd8e35f5e37b46fb0d0d939b80ea397f32560d73` |
| Linux | `f1216139da9a53cfa721ec6f148abb507d7eadb6f48a51313f8983a1b791064e` |
| Server | `4564fd72a71ce87e3df9df2304f5f6eec943fe1a4506f7e5b5f4ac0cab78d511` |

# v0.48.1 delivered

Published **2026-11-30 08:55:38 UTC**: [v0.48.1 / signed downloads](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.48.1).
Identity: **v0.48.1/build 61/protocol 8**, source
`484b1427`, token `8/0.48.1/61`. A patch release, so release policy
requires no new real-GPU campaign.
[PR #152](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/152) keeps a carried timed bomb's fuse burning, so a carrier
cannot camp with it. [PR #158](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/158) gives the interruption lane an explicit
startup budget; [PR #162](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/162) replaces a stalled native peer pair once;
[PR #163](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/163) waits a bounded 90 s for deployed servers to listen and
retries quick-tunnel rate limits.

- [Exact-main Verification 46368459230](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46368459230) passed on attempt two
  (attempt one: a trycloudflare 429 and a cold Mac 20.2 s graphics preparation;
  the failed jobs re-ran unchanged).
- [Protected deployment and publication 46384902442](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46384902442) passed
  on its first attempt, including the post-publication anonymous verification
  of all 39 assets; v0.48.1 is the latest stable release.
- Merge-to-publish wall clock: 2 h 11 min including the one re-run.

# v0.48.0 delivered

Published **2026-11-30 05:26:28 UTC**: [v0.48.0 / signed downloads](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.48.0).
Identity: **v0.48.0/build 60/protocol 8**, source
`ba593fa5`, token `8/0.48.0/60`.
Gameplay and presentation: [#149](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/149) richer arena surroundings,
[#150](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/150) sliding past shallow terrain contacts, [#151](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/151) dusk
paper-countryside menus, [#153](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/153) key and button remapping,
[#154](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/154) one layered menu trail with a quit prompt, [#155](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/155)
more decisive CPUs. Pipeline: [#156](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/156) starts GPU qualification from
Verification and runs the Linux lane as three parallel workers;
[#160](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/160) and [#161](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/161) fix a crossplay re-run gap and two stale
test witnesses.

- [Exact-main Verification 46349925191](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46349925191) passed on attempt one
  (75 min). [GPU qualification 46351469990](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46351469990) started 15 min into
  Verification and passed in 60 min; the Linux lane took about 53 min against
  134.5 min for v0.47.0.
- [Protected deployment and publication 46357736325](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/46357736325) passed on
  attempt two. Attempt one probed the new server about 4 s after the adapter
  returned, before it listened, and rolled back cleanly; production stayed on
  v0.47.0 throughout. PR #163 makes the readiness wait permanent.
- Merge-to-publish wall clock: 1 h 32 min including the deploy retry, against
  3.5 h for v0.47.0.

# v0.45.1 delivered

Published **2026-11-04 13:39:34 UTC**: [v0.45.1 / signed downloads](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.45.1).
Identity: **v0.45.1/build 57/protocol 6**, source
`68002f2c28314d2ed91301cf37088bea1d408d1a`, token `6/0.45.1/57`.
[PR #103](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/103)
delivers the 15-second Connecting retry;
[PR #104](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/104)
adds movement-silence safety, truthful inbound/input-ACK interruption feedback,
bounded recovery and terminal native-peer handling.
[PR #105](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/105)
separates large artifact-download budgets from control-plane requests.

- [Exact-main Verification 41788411766](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/41788411766)
  passed all required gates on attempt two. Mac complete graphical regression
  passed 5,910 assertions with 598 captures; three fresh native peer processes
  each passed 21 assertions. All nine startup cases passed on each platform.
  Mac signed update from the actual published v0.45.0 passed install,
  deliberate failed-launch rollback and saved High/fullscreen on attempt one.
  Windows/Linux updater transactions use packaged fixtures.
- Fresh staged Windows/Linux/Mac crossplay and exact observable replay/input
  equality passed. The earlier source fault matrix retains 21 accepted candidate
  rows, including a healthy 600-second control, against immutable signed v0.45.0
  binaries: [network qualification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/41689854341).
- [Protected deployment and anonymous verification 41837022202](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/41837022202)
  passed. Public, primary and fallback verified the exact identity, real
  connections, placement and advancing matches without deferral. A separate
  post-publication probe rejected the actual `6/0.45.0/56` token at guest
  admission, the socket endpoint and a real WebSocket Upgrade on every node.
  Anonymous verification checked all 39 assets, trusted CI byte equality,
  tag/source and latest stable; all four P-256 signatures were independently
  verified after publication. All 44 v0.45.0 asset IDs, sizes and digests are unchanged.
- [Production Quick Play 41841585799](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/41841585799)
  passed on its first fresh cohort. Actual Windows, Linux and Mac clients
  installed anonymous signed public downloads, shared roster/countdown reset,
  a real minute and match, accepted movement/bombs and late-entry exclusion.
  Parity passed; all three raw runtime logs contain no error markers.
  The three gameplay captures were visually inspected.

The first Windows native ICE-order trial remained Connecting at its original
five-second deadline despite timely signalling. Its cause remains unexplained.
A fixed, nonqualifying comparison of five fresh processes per frozen payload
passed all 20 cases; both reviewers then accepted one complete normal Windows
requalification. That unchanged native/updater/guard/nine-startup gate passed;
the original failure and diagnostic remain separate. No gate waiver was used.
Raw scans of all 15 Mac and 18 positive Windows logs found no runtime errors.
Mac peer repeats one/two retained AudioStreamWAV/AudioStreamPlaybackWAV ObjectDB
shutdown warnings; repeat three was clean. Warning metadata may miss midline
warnings, so raw logs remain authoritative. No audio fix is claimed.

The free patch policy records rendering fingerprint
`e1cc16127553af978e40155cab48fe17b629c014b67774a66543a7e5f72d39d1`
and its conservative transport/UI warning. No new paid GPU campaign, hardware
pixel/performance equivalence, physical-controller certification, Apple
notarization or local app installation is claimed. AUTO was restored to its
original true setting; paid HOLD stays true. The bounded deployment executor
unregistered and stopped its tunnel; the persistent autoscaler remains unloaded.

Archive SHA-256:

- Mac: `58276ef6349e445ce7914e751d62bf18fd7e802820cc42c1df1b80313d55b43d`
- Windows: `a57ec1a73c124a61f3c295e2fca95d1f074acd5b1d953568628f92e5e4d07699`
- Linux: `985c566e923550874513bd64c69335e58abacdee617125c239028d33ee8fe50d`
- Server: `f99f4e4d91ab8b35577c82b4268babc5b2354c1da0a763690c1e4ed9966e7f67`

# v0.44.1 delivered

Published **2026-10-28 22:46:05 UTC**: [v0.44.1 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.44.1).
[PR #71](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/71)
fixes Blizzard Battle moving-wall deaths falling through to the burned animation:
`avalanche` and `columns` now share the existing crush effect. Blizzard Battle,
Greedy Trap and Top Rules retain focused [screenshots and provenance](images/avalanche-crush-fix/README.md).
Identity: **v0.44.1/build 55/schema 6**, source
`b5479a437ff89a7f751c9bc05338f97985bc2682`, token `6/0.44.1/55`.

- Focused source headless checks passed (31 assertions); rebuilt export on the
  isolated macOS Metal desktop passed 32 assertions with 13 screenshots and no
  runtime errors/warnings. Agent-inspected art is not user approval.
- Local public and full managed/network profiles and workflow lint passed.
  [Trusted Verification 40780597731](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40780597731)
  passed public, managed/network, headless, package and both archived-client gates.
  All nine preset/display startup cases passed; update from v0.44.0 passed install,
  deliberate failed-launch rollback and saved High/fullscreen on attempt one.
  The optional full Metal journey lane was skipped.
- [Rollout and public verification 40782111597](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40782111597)
  passed. Public, primary and fallback all verified the exact identity and real
  connections/room placement without deferral. Anonymous verification checked all
  ten assets, both P-256 signatures, latest stable, tag/source identity and byte
  equality with CI archives. Retained artifacts: `deployment-receipt`,
  `published-release-receipt`, `release-gate-startup`, `release-gate-update`.
  No local app installation or physical-controller certification was performed.

Archive SHA-256:

- Mac: `38fc9887454a8fa030314076020656fa99cbe29742c167651d46a4dfb7d88642`
- Server: `05daf41cb91dec8fd747d88088f2f41370991a2148052d7c4acf78fe88468058`

# v0.44.0 delivered

Published **2026-10-28 19:38:21 UTC**: [v0.44.0 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.44.0).
[Release PR #69](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/69)
merges #66 (closing-wall crush), #67 (round/match announcements before Results)
and #68 (interactive CPU difficulty). Identity: **v0.44.0/build 54/schema 6**,
source `532847a602b16bb20cf9628500e70a92acd1948d`, token `6/0.44.0/54`.
Windows/Linux #52/#53/#57 remain separate.

- Combined local public QA and workflow lint passed. Managed QA passed 4,012
  game, 377 client, 98 AI, 20 audio and 23 cluster checks, 72 AI soaks,
  78 release connection checks, complete network smoke, nine forced-relay
  checks and 36 fleet checks. An initial local dependency-symlink NuGet path
  conflict was resolved with an isolated checkout of the unchanged pinned kernel.
- Each original PR retains its focused exported Metal evidence and screenshots:
  [wall deaths](images/closing-wall-death/README.md),
  [round endings](round-ending.md), and
  [difficulty captures](images/bot-difficulty/manifest.json). Selected captures
  were inspected during integration; no new full graphical sweep, native GPU
  benchmark, physical-controller certification or user art approval is claimed.
- [Trusted Verification 40750984226](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40750984226)
  passed public, managed/network, headless, Apple Silicon package and both
  archived-app gates on GitHub-hosted macOS. All nine preset/display startup
  cases passed on Apple Paravirtual Metal. Update from v0.43.0 passed install,
  deliberate failed-launch rollback and saved High/fullscreen on attempt one.
  The optional full Metal journey lane was skipped.
- [Production rollout and public verification 40754890793](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40754890793)
  passed. Public, primary and fallback all verified the exact identity, real
  connection and room placement without deferral. Anonymous verification checked
  all ten assets, both P-256 signatures, latest stable, tag/source identity and
  byte equality with the trusted CI archives. Retained Actions artifacts:
  `deployment-receipt`, `published-release-receipt`, `release-gate-startup`
  and `release-gate-update`. No local app installation was performed.

Archive SHA-256:

- Mac: `8814819b8993ec4a9e1d6238c170fe8aa2dcf7bfa951e0ba5fc2e7e5d8acd53e`
- Server: `101ed11b4127675e0c0021dd52a11956de49b37c636e3d7659df3f9430e17565`

# v0.43.0 delivered

Published **2026-10-27 20:43:54 UTC**: [v0.43.0 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.43.0).
[Combined release #64](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/64)
integrates #55, #56 and #58–#63: Quick Play countdown/permissions, Pyramid framing,
active-blast damage, denser randomized cover, post-match arena selection and zero
starting collected upgrades, pickup personality, the Greedy Trap waterwheel
canal and comic mishap poses. **v0.43.0/build 53/schema 6**, source
`8bc6dccc848e5a01f77a95ae05c94dd89db7c7d5`, token `6/0.43.0/53`.
Windows/Linux #52/#53 and their draft integration #57 remain outside this release.

- Integration retained a failing isolated Metal witness for the post-match editor
  re-enabling a lone anonymous Quick Play owner's controls after countdown
  cancellation. Public controls now remain read-only; private hosts keep their
  editor. The final regression passes.
- Local public, managed/network, exported headless, package and workflow checks
  passed. Managed coverage includes 4,007 game, 377 client, 98 AI, 19 audio and
  23 cluster checks, 72 AI soaks, 78 release connection, nine relay and 36 real
  fleet checks, plus the complete real network smoke.
- The final combined export passed `battle-polish-regression`: 15 journeys,
  1,333 assertions, 148 captures and zero runtime errors/warnings on isolated
  Metal. Reviewed cover, framing, map flow, pickups, canal and mishap captures.
  This is agent art inspection, not a claim of user approval.
- [Trusted Verification 40578490262](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40578490262)
  passed public, managed/network, Godot headless, Apple Silicon package and both
  archived-client gates. All nine saved-settings startup cases passed on Apple
  Paravirtual Metal. The signed update from v0.42.1 passed install, deliberate
  failed-launch rollback and saved High/fullscreen on attempt one. The optional
  full CI Metal journey was skipped; local focused graphical evidence is above.
- [Protected rollout and public verification 40580292089](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40580292089)
  passed. Public, primary and fallback verified the exact identity, connections
  and room placement without deferral. Anonymous downloads of all ten assets,
  both signatures, latest stable identity and byte equality with the tested
  client/server archives were verified.
- The CI Mac archive was installed at the canonical application path. All 228
  files/symlinks match the inspected archive; strict signing and Launch Services
  smoke passed on the native M5 Pro: High, windowed, 59 snapshots, a reviewed
  viewport capture and no runtime errors. The task's duplicate export and old
  installed backup were removed after verification. Other sessions' QA bundles
  were left under their ownership. This is a launch check, not a GPU benchmark
  or physical-controller validation.
- Published archive SHA-256: Mac `c338216ad4d19284d6fff08a7c40dfc23abe5b3f8f1f3833a12faa3b1bf71836`;
  server `ccd15d72ef4fa99c2dbb94b01bc763ad68ad0d0ba0c4e306a8d944317603e911`.

# v0.42.1 delivered

Published **2026-10-27 17:18:49 UTC**: [v0.42.1 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.42.1).
[PR #49](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/49) softened character highlights;
[PR #50](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/50) extended the finish to bombs, pickups and painted scenery.
[Release identity #51](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/51)
prepared **v0.42.1/build 52/schema 6**, source `cea93b368881ffcf9f948c5622d966128750b8e1`.

- Focused rebuilt exports passed isolated Metal `model-profile` (13 checks/five
  captures) and `asset-audit` (79 checks/one gallery), with zero runtime errors or
  warnings. Reviewed character and bomb/pickup captures remain with their
  [provenance](images/character-highlights/manifest.json).
- Local public and complete managed/network profiles and actionlint passed.
  An initial local managed run failed the release-identity check because its
  source revision changed during the run; a fresh run on the committed release
  identity passed all 26 steps, including the 72-case AI soak and fleet drill.
- [Trusted Verification 40546632454](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40546632454)
  passed public, managed/network, Godot headless, Apple Silicon packaging and both
  archived-client gates. All nine saved-settings cases passed on Apple
  Paravirtual Metal; the signed update from v0.42.0 passed install, deliberate
  failed-launch rollback and saved High/fullscreen on attempt one. The optional
  full CI Metal journey was skipped. The archived High gameplay capture was reviewed.
- [Protected rollout and public verification 40548737990](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40548737990)
  passed. Public, primary and fallback targets verified the exact revision/token,
  connections and room placement without deferral. Anonymous downloads of all
  ten assets, both signatures, latest stable identity and byte equality with the
  tested client/server archives were verified.
- Published archive SHA-256: Mac `d4dbc08eb35bf0a10d25b542af2954a9b59b3a2cb215423600c3791da6ee9f07`;
  server `1f6c46c96ec3be1fb381b0637d3da0fb14705dcbad55dcdb9b2fdab288f93bac`.

Existing users receive the signed in-game update. No local installation or
native GPU performance measurement was performed for this release.

# v0.42.0 delivered

Published **2026-10-27 16:32:42 UTC**: [v0.42.0 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.42.0).
The combined [PR #48](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/48)
merged release cutover #45, water reflection fix #46 and living stage scenery #47.
Release identity: **v0.42.0/build 51/schema 6**, source
`08a3433ed5da52f37c05bef984c4f46ae4aef36c`.

- Local public and managed profiles and actionlint passed on the combined candidate.
- [Trusted Verification 40539186248](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40539186248)
  passed public, managed/network, Godot headless, Apple Silicon package and both
  archived-client release gates; the optional CI Metal journey was skipped.
  All nine saved-settings cases passed on Apple Paravirtual Metal; the signed
  update from v0.41.0 passed install, rollback and High/fullscreen on attempt one.
- [Protected rollout and public verification 40541314790](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40541314790)
  passed. Public, primary and fallback targets all verified their exact identity,
  connections and room placement without deferral. Anonymous downloads, both
  signatures, latest stable identity and archive equality with the trusted build
  were verified.
- Published archive SHA-256: Mac `34818491185ddaa3ee1bbe3afbbaee5e00ceeb0b94e91dab7195c912e104d34e`;
  server `652c4f1fd3ca78b885950d319cb8888b9ae3c25d816831ab2e8705e55c40d376`.

The originating PRs retain their focused isolated Metal visual evidence. Native
M5 Pro performance and a local installation were not checked for this release.

# v0.40.0 delivered

Published **2026-10-27 06:24:15 UTC**: [v0.40.0 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.40.0).
[PR #41](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/41) adds
screen-space scene reflections to High water, lowers Low to a 75% render scale,
leaves Medium unchanged and carries the release identity
**v0.40.0/build 48/schema 6**, token `6/0.40.0/48`.
Immutable release source: `e2d62453ad8256ba130d29fe509ab9e0ce351b8c`.

- Before merge: local `public` and `managed` profiles passed on the release
  identity (26 managed steps); actionlint passed. Isolated Metal VM journeys on
  the final tree: `graphics-settings` 547, `stage-lighting` 260, `visual-glitches`
  56, `first-use-rendering` 36, `map-preview-loading` 357, `render-surface-startup`
  16, `stage-scenery` 349, `greedy-trap` 198, `presentation` 52, `display-settings`
  57, `menu-preview` 764, `up-and-down` 151, `top-rules` 94 and `setup` 105 checks,
  all passing. The full `graphical` profile stops at the pre-existing
  `performance-metrics` failure on main ("Settings Back stays above the input footer").
- [Trusted Verification 40458928369](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40458928369)
  passed public, managed/network, Godot headless, Apple Silicon packaging and both
  required archived-client gates; the optional CI Metal journey was skipped.
- The archived client passed all nine saved-settings startup cases on hosted
  `VirtualMac2,1` with Apple Paravirtual Metal; the slowest launch took 79.757 seconds.
- The signed v0.39.1 to v0.40.0 updater passed install, deliberate failed-launch
  rollback and saved High/fullscreen relaunch on attempt two. Attempt one failed
  at the fresh install's relaunch health deadline; its diagnostics hold a
  `GODOT_SMOKE_OK` game log and no crash report, the documented crash-free retry case.
- [Protected rollout and publication 40460479677](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40460479677)
  passed validation, deployment, publication and public verification. The
  deployment receipt confirms the exact release identity and verified connections
  on the public, primary and fallback nodes.
- The published-release receipt confirms anonymous downloads of all ten assets,
  both P-256 signatures, tag/source identity, the latest stable channel and byte
  equality with the Verification run's client/server archives and metadata.

Published archive SHA-256:

```text
Mac:    90a751ea320aa8af1d1c63a6bf7b200af2cc4d5e70a745adc70e88ff877c9149
Server: f8a4f87e80bba499bde2a38368eb365ce8b8276a90184e6e74cc5261e0b39c42
```

The PR retains its focused graphical evidence and the user's eye-test decisions
(water reflections accepted; subsurface figures and the wider shadow kernel
withdrawn). No native FPS ladder was recorded for this change: four benchmark
attempts lost foreground focus to the desktop in use. The gates establish
archived-client launch and update on paravirtual Metal, not native GPU
performance or physical-controller behavior. No local installation was
performed; users receive the signed in-game update.

# v0.39.0 delivered

Published **2026-10-27 04:35:53 UTC**: [v0.39.0 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.39.0).
Merged both ready PRs: [cooler rendering and sharper labels #36](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/36)
and [approved walk-hop timing #37](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/37).
[Release identity PR #38](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/38)
prepared **v0.39.0/build 46/schema 6**, token `6/0.39.0/46`.
Immutable release source: `4a1c095a2778e58e96b6326d4e78b4a4d5dd8282`.

- [Trusted Verification 40448752051](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40448752051)
  passed public, managed/network, Godot headless, Apple Silicon packaging and both
  required archived-client launch gates. Local public QA passed all eleven steps;
  actionlint and release/export identity checks passed.
- The archived client passed all nine saved-settings startup cases on hosted
  macOS 15.7.9, `VirtualMac2,1`, Apple Paravirtual Metal. The slowest launch took
  79.055 seconds. The High gameplay capture was visually inspected.
- The signed v0.38.0 to v0.39.0 updater passed install, deliberate failed-launch
  rollback and saved High/fullscreen relaunch on attempt two. Attempt one failed
  with a test-cleanup `DirectoryNotFoundException`; its diagnostics contain no
  game crash report. The gate retains that failed attempt in its receipt.
- [Protected rollout and publication 40450245728](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40450245728)
  passed validation, deployment, publication and public verification. Its
  deployment receipt confirms the exact release identity and live match/cleanup
  probes for public, primary and fallback targets.
- The published-release receipt confirms anonymous downloads of all ten assets,
  both P-256 signatures, signed inventory, tag/source identity, latest stable
  channel and byte equality with the original CI client/server archives.
  Player-facing release notes describe the changes.

Published archive SHA-256:

```text
Mac:    a853bd28b4734d44f258ace8c66d7427b387bdb9103d36c83c8602993ca606c1
Server: a5b861b4a5fe88ad436e40d92a3392fc2ddfa677b43a21e6e30f79ee18dde0e0
```

The PRs retain their focused graphical evidence and the user's visual acceptance.
The optional full CI Metal journey was skipped. Required launch/update gates
establish archived-client behavior on paravirtual Metal, not a fresh complete
graphical gameplay suite, native GPU performance or physical-controller test.
No local installation was performed; users receive the signed in-game update.

# v0.38.0 delivered

Published **2026-10-27 01:44:36 UTC**: [v0.38.0 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.38.0).
Merged all four open ready PRs: [pointer aiming and diagonal throws #32](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/32),
[frame-rate cap #33](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/33),
[sudden-death walls, Blizzard collision and fireballs #34](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/34),
and [archived-client release gates #35](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/35).
Immutable release/tag source: `bfc7ded5e1ba4813539fabd23b8e36fdbd68480b`.
Identity: **v0.38.0/build 45/schema 6**, token `6/0.38.0/45`.

- [Trusted Verification 40432837691](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40432837691)
  passed public, managed/network, headless, package and both required archived-client
  launch gates. Managed checks cover 2,889 game, 377 client, 98 AI and 72 soak cases,
  plus real WebSocket, relay, admission, match cleanup and fleet tests.
- The archived app passed nine saved-settings startup cases on hosted macOS 15.7.9,
  `VirtualMac2,1`, Apple Paravirtual Metal. The slowest launch took 72.564 seconds.
  The actual signed v0.37.0 → v0.38.0 update passed install, intentional rollback and
  saved High/fullscreen relaunch on its first attempt.
- The first candidate's [run 40431267106](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40431267106)
  failed its first cold startup at 90 seconds, with no engine error in its log;
  the other eight startup cases and all updater transactions passed. The gate now
  budgets 180 seconds for the single cold launch, retaining 90 seconds for later
  launches, all nine cases and fatal crash/error/capture/settings checks. A deadline
  regression, public checks and documentation checks passed locally before the
  final trusted run. The earlier failed run was not promoted.
- [Protected rollout and publication 40433948077](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40433948077)
  passed candidate, validation, deployment, publication and post-publish verification.
  Its `deployment-receipt` confirms public, primary and fallback identities and live
  match/cleanup probes for this exact commit/token.
- The `published-release-receipt` confirms anonymous downloads, both P-256 signatures,
  signed inventory, tag/source identity, latest stable channel and byte equality
  with both original CI archives. Player-facing release notes describe the changes.

Published archive SHA-256:

```text
Mac:    8145631d0c1951003593a60f8f334dd8d0bce141406d9e4a4153aeb022c9c4f4
Server: 8e86db81441da110f1c621359dfaade30447e4bfe20ea6fb16d54a1db2161306
```

The PRs retain their focused graphical evidence. The optional full CI Metal journey
job was skipped; the new launch gates establish actual archived-client rendering
and updating, not a new complete gameplay graphical suite, physical controller
feel, native GPU performance or user art approval. No local app installation was
performed; existing users receive the signed update through the normal updater.

# Release pipeline gates — source verification

**2026-10-27, source change; no release.** v0.35.0 passed every existing gate,
yet players with saved High graphics crashed on launch and the updater rolled
them back. The full Metal suite starts on Medium and package smoke is headless,
so nothing launched the shipped archive with saved High before layout.
This change adds two required launch gates on the archived client, runs packaging
beside the managed tests, and verifies each published release automatically.
[Design and policy](releases.md#release-gates).

Pull requests cannot fetch the private dependency, so the trusted jobs first run
on main after merge. Before merging, a temporary branch-only workflow ran the new
tools on hosted `macos-15` (`VirtualMac2,1`, macOS 15.7.9, Apple Paravirtual
Metal) against **published** clients. The updater transactions there were
compiled against the published v0.36.0 client libraries:

| Run | Observation |
| --- | --- |
| [40421429400](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40421429400) | Startup gate: v0.35.0 exits -11 (SIGSEGV) in High fullscreen/windowed menu and High gameplay; its six Low/Medium cases pass. v0.35.1 and v0.36.0 pass 9/9. The first launch takes 70–86 s and the rest 22–35 s. |
| [40424460727](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40424460727) | Launch timing: the first launch on a runner takes 78 s (55 s of it pipeline preparation); a repeat or a fresh copy at a new path takes about 19 s. |
| [40427644206](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40427644206) | v0.35.0 at default Medium, relaunched through Launch Services with the windowed override, passes 3/3, so Medium is not its failure. A healthy v0.36.0 update was rolled back once in two runs (missed the health deadline). |
| [40428409395](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40428409395) | The v0.35.0 crash report was written about 30 s after its rollback, so a retry started before the report existed. Diagnostics now wait for reports and count them across all attempts. |
| [40429596808](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40429596808) | Final policy: v0.34.0 to v0.35.0 passes install and rollback, then fails the saved High/fullscreen relaunch with an `EXC_BAD_ACCESS`/SIGSEGV report, which fails the gate immediately. v0.35.1 to v0.36.0 passes twice, once after one crash-free retry. |

Earlier probe runs established the fixture changes. The fixture's old app now
runs headless while the helper waits: first-use pipeline compilation exceeded the
helper's 60 s handoff. The candidate is warmed under the guest's home, and the
fixture's own per-case budget is 180 s. The installer's 60 s handoff, 45 s health
deadline, signatures and rollback are unchanged.

Local checks: the `public` profile passed. It includes 75 CI-tool and 25 QA-tool
unit tests with real fixture P-256 signatures, tampering, crash-aware retries and
gate-receipt rejection. All workflows pass actionlint 1.7.12, documentation
links resolve, and the game and updater fixture build. A headless source smoke
emitted the new settings report, which the gate parser reads. `verify_published.py`
passed against live v0.36.0 and v0.37.0. Each run downloaded every asset
anonymously and found them byte-identical to Verification
[40410931197](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40410931197) and
[40421664611](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40421664611),
in 9–16 s.

Historical pre-merge limitations (superseded by the v0.38 delivery above): the trusted gate jobs, the settings report from a freshly built
client and the post-publish job have not yet run on main. The first main push
exercises the gates and fails closed. Hosted paravirtual Metal establishes launch
and update behavior, not native-GPU performance, physical controllers or art
approval. A healthy relaunch can still miss the 45 s deadline there, so
crash-free attempts may retry; a self-hosted Metal runner would remove that.
Trusted Verification becomes about 17 minutes instead of 14 (public, package,
then the update gate; up to about 24 with retries). The release time saved is the
local full-suite and manual post-publish checks that routine releases no longer
need.

# v0.37.0 delivered

Published **2026-10-27 00:01:03 UTC**: [v0.37.0 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.37.0).
[Integration PR #31](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/31) merged
[CPU agency #29](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/29) and
[exact shader early-outs #30](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/30),
preserving both original heads. Immutable release/tag source:
`acdf475599726fa14d717040c4d28c945edcab79`. Identity: **v0.37.0/build 44/schema 6**,
token `6/0.37.0/44`. Released at the user's request; agent checks are not approval of fun.

- Local gates on the exact release tree passed. They covered public; managed
  (2,880 game, 354 client, 98 AI including agency, 72 soak scenarios with a longest
  open stationary window of 1.43 s, plus release, network, relay and fleet steps);
  headless; package; and the complete exported **57-journey Metal suite**
  (5,001 assertions, 496 captures, zero runtime errors; known SCTP teardown
  warning only). Static framing and map-preview captures matched v0.36 exactly.
- Shader early-outs were proven byte-identical on native M5 Pro Metal across
  36 battle configurations
  ([method](performance-research.md#gpu-pass-costs-and-exact-shader-early-outs-2026-10-26)).
  CPU agency evidence is in [cpu-agency.md](cpu-agency.md).
- [Trusted Verification 40421664611](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40421664611)
  passed on the merge commit; the optional CI Metal job remains skipped.
- [Protected deployment and publication 40423218510](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40423218510)
  passed candidate, validate, deploy and draft. Server-hosted CPUs therefore run the
  new policy. The public `/game` endpoint then reported `0.37.0`, build `44`, token
  `6/0.37.0/44` and revision `acdf4755`.
- Hashes come from the published checksum assets; signatures were verified by the
  protected workflow. No independent local signature check or installed-app
  replacement was performed (the personal app updates through the signed updater).

Published archive SHA-256:

```text
Mac:    52a71a82bf1d6d2574d77c20f1c9e7fbdb7fac08050e75524ff51261a6d2478b
Server: 7e7b85ea9d7707641886093cd58fd12a7fbed6a728abee30835f8f4047dca1a2
```

# v0.36.0 delivered

Published **2026-10-26 22:32:37 UTC**: [v0.36.0 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.36.0).
[Performance PR #25](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/25) is merged.
Immutable release/tag source: `77285697f89ad43d2640b96a410d0db067a9b782`.
Identity: **v0.36.0/build 43/schema 6**, token `6/0.36.0/43`.

The release reduces CPU and memory overhead without visual or gameplay changes.
These include indexed procedural meshes, cached HUD drawing, one snow-buffer upload,
packed cover bits and structured local messages. Allocations per frame fall by
40–50%. Native frame rate is equivalent within run-order noise. It also fixes
QA preference files that were PID-named, which rebooted guests reuse.
[Measurements, method and limits](performance-research.md#v036-integration-re-check-2026-10-26).

- Local gates on the exact merged tree passed: public, managed, headless,
  package and the complete exported 57-journey Metal suite (5,002 assertions,
  496 captures, zero runtime errors; known SCTP teardown warning only).
- [Trusted Verification 40410931197](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40410931197)
  passed on the merge commit. The optional Metal job remains skipped in CI.
- [Protected deployment and publication 40412728738](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40412728738)
  passed candidate, validate, deploy and draft. The public `/game` endpoint then
  reported `0.36.0`, build `43`, token `6/0.36.0/43` and revision `77285697`.
- Asset hashes below come from the published checksum and release manifest
  assets. Signatures were verified by the protected workflow. An independent
  local signature check and an installed-app replacement were not performed.

Published archive SHA-256:

```text
Mac:    d295ac1b3ecc2375ab814345714f6b34b09ac4d6cac1b81fc85e5ddd7a6e926e
Server: 0bfbb3464c33c0dec28e47699034b5301b0779a0181978724ee9aa179cc96a8c
```

# v0.35.1 delivered

Published **2026-10-26 21:39:23 UTC**: [v0.35.1 / startup hotfix](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.35.1).
[PR #28](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/28) is merged.
Immutable release/tag source: `8b760883062945a4a0bd1bbc49987e7208a6382d`.
Identity: **v0.35.1/build 42/schema 6**, token `6/0.35.1/42`.

This corrects the real user's update rollback after v0.35.0. Saved High graphics
could enable contact shading while a newly created menu had a 2×2 render target,
requesting five depth mip levels and crashing Metal before launch health passed.
`RenderSurface` now retains its authored/last valid target until both output
sizes reach 32 pixels. High quality, signature checks, failed-version suppression
and the 45-second launch deadline remain intact. The newer patch is offered to
clients that recorded v0.35.0 as failed; clearing their receipt is unnecessary.

- [Trusted Verification 40403718100](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40403718100)
  passed public, managed/network, Godot headless and Apple Silicon packaging on
  the final merge. The optional hosted Metal lane remains skipped; local Metal
  and actual updater evidence are recorded below.
- [Protected rollout/publication 40405684614](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40405684614)
  passed every job. Public, primary and fallback report this source/token with
  both `passed` and `connectionVerified` true, including selected-worker gameplay
  and room retirement. Signed draft-download comparisons and final live checks
  preceded publication. An independent public identity/admission probe passed.
- Independent public downloads verified both P-256 signatures, all five signed
  asset hashes/sizes, the updater payload, Mac identity/controller metadata and
  all 55 server/plugin inventory entries. Client/server archives, checksums and
  metadata match CI byte for byte. All ten assets are public, and the anonymous
  latest stable feed and immutable tag point to this hotfix. ZIPs were inspected
  in place; the user's running app was preserved during diagnosis and testing.

Published archive SHA-256:

```text
Mac:    f2f7ea4301dbd62f89dc53133243f25ee4c33ac1aeecc8ebffe8ca815325904e
Server: fa8039715672d2ce86de6a2f9165058347234351e26a12e2ce39db9e16e444d8
```

## Startup reproduction and actual updater verification

The user's failed-update receipt and native crash logs were retained privately.
The updater's recorded candidate PID matched the crash; macOS crash metadata
still labelled the bundle with its previous version. The minimal graphical
`render-surface-startup` fixture then reproduced the exact invalid-mipmap error
and native crash with High active before layout. Medium did not reproduce that
renderer error. The corrected export passed **16 focused assertions / one
capture**, including actual High rendering at 32×32, with no errors or warnings.

The real macOS updater fixture passed three isolated-VM transactions: successful
installation, rollback of a deliberately broken executable, and installation
whose new process loads saved High/fullscreen settings before layout. Each
expected app was verified still running after helper exit. The fixture's process
lookup now recognizes Launch Services' canonical `/private/var` paths as well as
`/var`, preserving ownership checks and cleanup. Its first PID-lookup failure and
an earlier guest-agent startup timeout remain retained as failed test attempts.

Affected exported Metal `menu-ux` passed **14 journeys, 1,871 assertions and 110
captures**, with zero runtime errors or warnings. All captures were reviewed in
five contact sheets. It covers startup, all map-preview presets, saved display
restart, navigation, controllers, setup/layout, tutorial and real online play.
The clean source candidate `54aa1dd` has the final merge's exact file tree.
Local package checks passed; trusted CI independently passed the full managed,
network, headless and exported package gates. This hotfix used the affected
menu suite and actual updater transactions; the complete 57-journey `all` suite
was not rerun. VM Metal does not establish new physical-controller or native-host
throughput coverage.

The v0.35.0 full suite started with default Medium and changed to High after
layout, so its green result missed saved-High startup. Its earlier intermittent
startup crash should have blocked publication pending diagnosis. The new
regression belongs to `all` and `menu-ux`; the updater's VM-only
`--high-fullscreen` fixture locks down the ordinary launch path as well.

Ignored evidence: `artifacts/update-startup-failure/` (private failure witnesses,
red/green fixtures, actual updater transactions and reviewed menu captures) and
`artifacts/release-v0351/` (CI/published assets, signatures and rollout receipts).

# v0.35.0 delivered

**Subsequent correction:** [v0.35.1](#v0351-delivered) fixes the saved-High startup
crash that caused a real update rollback after this release.

Published **2026-10-26 20:10:36 UTC**: [v0.35.0 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.35.0).
[Integration PR #27](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/27)
merged the ready [visual fixes #24](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/24)
and [arena scenery #26](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/26),
preserving both original heads in main. Performance PR #25 remains a draft and
is excluded. The immutable release/tag source is
`ed6b1bca82fa71df5e4a23533c1ee310f05e408c`.
Identity: **v0.35.0/build 41/schema 6**, exact admission token `6/0.35.0/41`.

- [Trusted Verification 40390555477](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40390555477)
  passed public, managed/network, Godot headless and Apple Silicon packaging on
  the final merge. CI's optional Metal job remains skipped; the passing local
  exported Metal evidence below is separate.
- [Protected deployment and publication 40392658284](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40392658284)
  passed every job. Public, primary and fallback each report the exact source
  and token with both `passed` and `connectionVerified` true. Selected-worker
  gameplay, room retirement, signed draft-download byte comparisons and final
  live checks preceded publication.
- Independent public downloads verified both P-256 signatures, all five signed
  asset hashes/sizes, Mac identity/controller metadata and the complete 55-file
  server/plugin inventory. Both archives, checksum receipts and build metadata
  match their trusted CI downloads byte for byte. All ten assets are public;
  the anonymous latest stable feed and immutable tag resolve to this release.
  A separate public identity/admission probe passed. ZIPs were inspected in place;
  the personal installed app was not replaced.

Published archive SHA-256:

```text
Mac:    1ef1e4cec467480cd53ee0cee4d51910bb0c2e8e5ac094f6caf786a1d782bae7
Server: 1be73fa10d53f064c879db53508e499f59ecfa2a3912f951bd581df0ec9227e2
```

## Combined source and Metal verification

The clean local candidate `435a19ec1088afb4527d792c20ec66a2f9e26cb6` has exactly
the final merge's file tree. The test-catalog merge preserves both PRs' journeys
and focused suites. Rendering changes retain authority terrain and gameplay rules.

The rebuilt export passed the complete **56-journey Metal Forward+ suite:
4,966 assertions, 495 captures, zero runtime errors**. Two occurrences of the
known SCTP stream-reset warning appeared during peer teardown. All 495 captures
were reviewed in 21 contact sheets, with full-size rear-ring explosion, Temple
stair, shoreline, castle, Blizzard and fresh-process display checks.
The additional exported `menu-preview` journey passed **714 assertions / 40
captures**, with zero runtime errors or warnings; its captures were reviewed in
two more contact sheets. Together these runs cover every journey in both PRs'
focused visual/scenery suites. The display restart child retained its own
six-assertion / one-capture passing receipt.

Public contracts and workflow lint passed. Local and trusted CI managed gates
passed 2,878 game, 354 client, 81 AI, 19 audio, 23 cluster and 72 soak checks,
plus release admission, 78 release connection/cleanup, real network smoke,
nine forced-relay and 36 fleet checks. Local and CI headless core/peer/adaptive/
slow-poll counts were 1,740/19/9/10; exported package counts were 255/19/9/10.

Graphical correctness used a dedicated **1920×1200 macOS desktop with Apple
Paravirtual Metal**. This is renderer and synthetic-input evidence, without new
native-host throughput, sustained thermal or physical-controller measurements.
Agent image review does not establish user approval of the art direction.

An initial 1600×1000 guest diagnostic crashed in Metal texture initialization
(`Too many mipmaps requested`) before the harness attached. Its failed receipt
is retained. A subsequent dedicated display run passed 61 assertions plus six
in its fresh executable; the complete suite above also passed that restart.
No product fix or relaxed readiness/focus deadline is claimed for the initial
crash. One public run was blocked by the sandbox denying `ps`; the complete
unsandboxed rerun passed. Failed attempts are not counted as passing evidence.

Ignored evidence remains under `artifacts/release-v035/`: all local/CI receipts,
review sheets, initial failures, exact CI and published assets, deployment
receipt, public probe and independent signature/hash comparison receipts.

# v0.34.0 delivered

Published **2026-10-26 18:21:33 UTC**: [v0.34.0 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.34.0).
[Integration PR #23](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/23)
and original PRs #19–#22 are merged, preserving their commit ancestry. The immutable
release/tag source is `450df7e2616309ccb13fbd444b8249da8dd7f386`.
Identity: **v0.34.0/build 40/schema 6**, exact admission token `6/0.34.0/40`.

**Explicit verification exception:** the user authorized publication with the
complete 54-journey graphical gate unfinished after VM Metal/startup stalls.
Native host GPU checks were skipped because the desktop was locked. These are
recorded gaps; neither the incomplete local run nor CI's skipped optional Metal
job is a passing full graphical result. This exception applies to this release.

- [Trusted Verification 40371910806](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40371910806)
  passed public, managed/network, Godot headless and Apple Silicon packaging on
  the exact merge SHA. Managed receipts include 2,878 game, 354 client, 81 AI,
  19 audio, 23 cluster, 72 soak, 79 release connection/cleanup, nine forced-relay
  and 36 fleet checks, plus the complete real network smoke.
- [Protected deployment and publication 40373747578, attempt 2](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40373747578)
  passed every job. Public, primary and fallback each report the exact source
  and token with `passed` and `connectionVerified` true. Selected-worker matches,
  room retirement, signed draft-download comparison and final live checks all
  preceded publication.
- Independent published downloads verified both P-256 signatures against the
  shipped public key, all five signed asset hashes/sizes, archive checksums,
  ARM64 Mac identity/controller manifest and all 55 server/plugin inventory
  entries. Both archives, checksum receipts and metadata files match trusted CI
  byte for byte. All ten assets are public; the anonymous latest feed and tag
  resolve to this release. ZIPs were inspected in place.
- Independent read-only checks verified all 55 installed and mounted files on
  each worker, both plugin directories, active state and preserved configuration
  and resource caps. A separate public real match/room-retirement probe passed,
  and the previous `6/0.33.0/39` client token was rejected with update feedback.

## Published hashes and signatures

The signed delivery manifest binds these exact assets:

| Asset | Bytes | SHA-256 |
| --- | ---: | --- |
| `Blast-Circuit-macos-arm64.zip` | 67378561 | `572c2fb4f24de5c803dfa828d137169523235d0ab93e50d2a80f242db2a0dfda` |
| `Blast-Circuit-server-dotnet10.zip` | 4285967 | `a006eef5b3828983243908beb4993b191a9cbcee0af51465bd04185697862a8c` |
| `Blast-Circuit-update.json` | 131 | `648a52b67fca50d92eb5681d97d089a712802b411e68e90a81cf6aa083e79d65` |
| `build-metadata.json` | 585 | `ac1089a85e4306287bd08eea34298cb64b818622cdf0eaf2acf53b6b53eaa536` |
| `server-build-metadata.json` | 6358 | `9d72ae0c02cbd63d8ea6660ef11f612856468ebbc28994efebd7472940c2bb16` |

Public P-256 signature receipts (base64 DER, verified with SHA-256):

```text
Blast-Circuit-update.json.sig:
MEUCIHPTa4+GRKqbGIr1hDT+UWe6O7ZpT6czPd8RyfQnWz9aAiEAxc/Bk5YZHQicNo/qD6LFcj5ALgkY7eUjrBtgPXXBkdA=
Blast-Circuit-release.json.sig:
MEQCIEVmUqOQpn7KaQ86rrIUIem+kTDPYTEHyuovw+vcgkTVAiAFBZmBPa9sBNSU0vAVCiNJljBLaQjkzbwbC2VI1XOfnA==
```

## Review, local evidence and limitations

The release adds the saved F3/Settings performance bar (#19), prepared/cached
arena previews (#20), body-height overhead explosion hits (#21) and gravity-based
ghost/covered-ledge falls (#22). Standards review found one integration-test
ownership defect; spec review found none. Commit `919c8c4` scopes Rock Garden's
five-column/sixteen-boulder assertions to the gameplay ArenaView, excluding
hidden cached miniatures. Its tree equals the final merge tree.

Fresh candidate gates ran entirely on **DiveMac: Apple M5, 10 CPU cores,
10 GPU cores, 16 GB RAM, macOS 26.6.2**. Public, managed/network, headless and
package passed. Local managed release-connection checks numbered 78; hosted CI
above numbered 79. Headless core/peer/adaptive/slow-poll assertions were
1,635/19/9/10; exported package/peer/adaptive/slow-poll were 255/19/9/10.
Actual libusb/SDL startup, macOS 14 imports, strict signing and the controller
bundle audit passed. The personal installed app was not replaced.

Partial exported graphical evidence used real isolated macOS Metal Forward+
on Apple Paravirtual (Apple5). First-use rendering, all six cached miniatures at
every preset and performance metrics completed before a display-restart child
startup timeout. That run reached 474 assertions and 37 captures; every retained
capture was inspected, with full-size metrics/settings/HUD checks. Further
attempts retained a second restart timeout, guest-agent readiness failures and a
Metal preparation stall in a separate release-only VM. An experimental parent
rendering change was removed. No deadline or assertion was relaxed. These VM
results establish no native M5 throughput or new physical-controller coverage.

## Protected rollback and retry

Attempt 1 failed its fallback match-creation probe while CPU-reserve admission
excluded the idle fallback (zero available simulations with configured limit one).
The workflow withheld publication and completed rollback/resume. Independent
hashes verified both workers restored to v0.33.0 with all 55 files, configuration
and resource caps preserved. After host headroom recovered through the normal
monitor policy, attempt 2 reused the same trusted CI artifacts and succeeded.
No admission threshold, worker limit, signing key or production configuration
was changed to obtain a passing gate.

Ignored receipts remain under `artifacts/qa/review-v034-*` and
`artifacts/review-v034/`: local/hosted gates, retained failures and captures,
review sheets, exact CI/published downloads, deployment receipt, independent
signature/hash/feed/public-match checks and both worker inventories.

# v0.33.0 delivered

Published **2026-10-26 15:17:05 UTC**: [v0.33.0 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.33.0).
[PR #18](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/18) is merged;
the immutable release/tag source is `93d5d469df586a8a24b3659e46bb34ac68a5e766`.
The release is **v0.33.0/build 39/schema 6**, with exact admission token
`6/0.33.0/39`.

- [Trusted Verification 40344675351](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40344675351)
  passed public, managed/network, Godot headless and Apple Silicon packaging.
  CI's optional Metal lane remains skipped; the complete local exported Metal
  suite and native M5 Pro measurements are recorded separately below.
- [Protected deployment and publication 40346963595](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40346963595)
  passed every job. Public, primary and fallback report the exact source and
  admission token, with both `passed` and `connectionVerified` true for each.
  The workflow required selected-worker gameplay and room retirement before
  publication, then downloaded and compared the draft assets before publishing.
- Independent CI and published downloads verified archive checksums, the Mac
  identity/controller manifest, all 55 server/plugin file hashes, both P-256
  signatures and all five signed asset hashes/sizes. All ten assets are public;
  the latest stable feed and immutable tag point to this release. An independent
  public identity/admission probe also passed. ZIPs were inspected in place;
  the personal installed app was not replaced.

Published archive SHA-256:

```text
Mac:    0973019603e982b15d84292927ce11077c9ebbb4f9ac974bf618b86b37e70c06
Server: d4cf34ad06e93e7e632083343363e1643d85fe8c9bbf805977a23459770b10e5
```

## Refactor integration and local verification

The feature-folder/namespace restructure retains v0.32 display preferences and
gallery behavior. Integrating main exposed a `SessionSettings` import failure
in the newer gallery partial. Its code and existing Godot UID now live under
`journeys/rendering`, importing the relocated `Bomber.Client.Sessions` namespace.
No gameplay or graphics tuning was changed.

The clean local candidate `fa02034` has the same tree as the final merge. Public,
headless and package gates passed. The complete exported macOS Metal suite passed
**51 journeys, 4,236 assertions and 412 captures, with zero runtime errors**.
All captures were reviewed in 18 contact sheets, with selected full-size checks
of the model, settings, castle and Greedy Trap. One known SCTP stream-reset
warning occurred during teardown.

Managed checks passed on the combined source before its merge commit: 2,854 game,
354 client, 80 AI, 19 audio, 23 cluster, 72 soak, 78 release connection/cleanup,
real network smoke, nine forced-relay and 36 fleet checks. Later local gates ran
on the clean committed candidate. Headless core/peer/adaptive/slow-poll counts
were 1,528/19/9/10; exported package counts were 255/19/9/10. Trusted CI above
independently tested the final merge and built the delivered artifacts.

Native Apple M5 Pro Metal compared the inventory-verified local v0.32 export
against v0.33 at 1920×1200, with identical .NET 10.0.12 runtime configurations,
all presets and real eight-player battles. Both completed runs passed 47
assertions with zero errors/warnings. Apple Metal HUD battle GPU medians
(Low/Medium/High) were 2.84/6.62/9.42 ms before and 2.93/6.17/8.86 ms after.
Frame p95 values were 10.998/8.593/8.747 ms before and 12.377/10.586/8.745 ms
after; menu timing also varied. Shared desktop workloads limit frame-latency
comparisons. Two supplementary attempts were rejected by foreground-focus
assertions and remain retained; no focus or timing checks were relaxed.
These are brief native rendering/GPU measurements, not statistical latency
equivalence, sustained thermal or new physical-controller coverage.

Ignored evidence remains under `artifacts/pr18/`: merge witness, all QA receipts,
reviewed images, native measurements and interrupted trials, exact CI artifacts,
deployment receipt and independent published-signature/hash verification.

# v0.32.0 delivered

Published **2026-10-26 09:15:01 UTC**: [v0.32.0 / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.32.0).
The immutable release/tag source is `2a18e3f9e183da0edd6a0135b3c5605c3bb37e4d`.

- [Trusted Verification 40294601175](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40294601175)
  passed public, managed/network, Godot headless and Apple Silicon packaging.
  CI's optional Metal lane remains skipped; native and isolated Metal evidence
  below was completed on the rebuilt candidate before pushing.
- [Deployment and publication 40296241825, attempt 2](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40296241825)
  passed all jobs. Public, primary and fallback routes report the exact release,
  source and `6/0.32.0/38` admission token; each deployment receipt has both
  `passed` and `connectionVerified` true. The protected workflow required actual
  selected-worker gameplay and room retirement before publication.
- Independent downloads confirmed the latest stable feed, both P-256 signatures,
  all five signed asset hashes/sizes, the Mac identity/controller manifest and
  the complete 55-file server/plugin inventory. All ten assets are published.
  ZIPs were inspected in place; the personal installed app was not replaced.

Published archive SHA-256:

```text
Mac:    344a4d27c69359e9cb0a788acf1973011a67521274b041028aae019a1ea7bc8c
Server: 4bf484d7e019c7877b65c599d151612938f2cc41c30e343270cf44546688b6b5
```

The first publication attempt failed during runner setup, before checkout or
any deployment. Its operator hook pointed directly to Python, which the runner
rejects. A supported shell launcher now executes the unchanged Python security
guard. Seven real wrapper checks accept trusted manual/automatic main releases
and reject PR, feature, wrong-repository, CI and push contexts. The successful
protected retry also exercised the actual hook. Private launcher backup and guard
hash receipts remain on the operator host. [GitHub hook requirements](https://docs.github.com/en/enterprise-cloud%40latest/actions/how-tos/manage-runners/self-hosted-runners/run-scripts).
No game binaries were rebuilt for the retry; it reused the exact trusted CI run.

## Local candidate verification

**v0.32.0/build 38/schema 6** adds saved display mode and resolution controls. Windowed mode fits the chosen size to the current
screen; fullscreen caps 3D rendering while retaining sharp menus. Both choices
save immediately and restore at startup; F11 and Alt+Enter save the same mode.
[Behavior and ownership](agents/input-and-ui.md).

- Public and complete managed/network gates passed: 2,854 game checks, 354 client
  checks, 80 AI checks, 72 soak cases and the real staged-server/network/fleet gates.
- Packaging passed native libusb/SDL startup, strict signatures and exported
  package/peer/adaptive/slow-poll checks. The rebuilt app passed all **51 graphical
  journeys: 4,236 assertions, 412 captures, zero runtime errors or warnings** on
  isolated macOS Metal Forward+.
- The same export passed the focused display journey on **native Apple M5 Pro
  Metal**: 61 assertions / five captures. Its fresh executable restored the saved
  mode and resolution (six further assertions / one capture). Actual images were
  inspected, including fullscreen, restart restoration, the 1024 x 640 Settings
  layout and both visible update actions.
- Ordinary fullscreen startup, without the QA window override, passed seven
  assertions / two captures in the isolated Metal desktop. QA files remain
  separate from personal preferences. These are functional/rendering checks,
  not new GPU throughput or physical-controller claims.

Local receipts remain under ignored `artifacts/display-settings/`. An early
50-second VM child-launch trial timed out; its failing receipt was retained.
The final child budget is bounded at 90 seconds and passes in both the native
focused run and the complete exported regression. No user settings are changed
by these tests. Hosted CI, production rollout and signed publication are
independently recorded above; v0.31 below is the previous delivered baseline.

# v0.31.0 delivered

2026-10-25 local time (published **2026-10-26 00:05:08 UTC**): the combined
PR #15 is merged and **v0.31.0/build 37/schema 6** is published to users.
[Download / signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.31.0).
The immutable release source and tag target is
`dc310b4c6230911af339071c14811404b25d97de`.

- [Trusted main Verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40245910907)
  passed public, managed/network, Godot headless and Apple Silicon packaging.
  The optional CI Metal lane remains disabled; the prior full 51-journey source
  verification and the exact CI archive's 36-assertion / three-capture isolated
  Metal first-use replay are separate local evidence.
- [Production deployment and publication](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40247433062)
  passed validate, deploy and publish jobs. The operator-installed adapter's
  two-worker drills proved partial-apply rollback, interrupted-run recovery,
  failure fencing, refusal of room admission while fenced, and successful real
  matches/room retirement before production use.
- Both raspberrypi and DiveMac run the exact **55-file server/plugin inventory**
  from that CI artifact and report `6/0.31.0/37`. Mounted-file checks passed on
  both containers. Both are healthy and active; final authenticated fleet
  observations showed zero rooms and players. Physical resource limits and host
  configuration remain preserved: Pi one CPU, DiveMac half a CPU, both 384 MiB
  memory/swap, 128 CPU shares and 256 PIDs; coordination/execution caps remain
  8/2/1 and 1/1/0 respectively.
- Public and both direct worker routes passed exact identity, old-token rejection,
  current admission, actual selected-worker server-hosted gameplay and room
  retirement. Matching server deployment preceded client publication.
- Independent public downloads verified the latest-stable feed, **both P-256
  signatures** and every signed asset hash/size. The ten assets are published;
  the existing updater manifest/public key remains compatible with installed
  updater-capable clients. The app is ad-hoc signed; Developer ID/notarization
  remains deferred as requested.

Published archive SHA-256:

```text
Mac:    ef472a20c35c0b0772c8db2a87d54dbfae53c452946950fd95a501bf5129fb88
Server: b60cd4e9df349d22972e2b55041b3c3a97a940607ce29034845499e4b042d593
```

The protected production environment, target/placement secrets and persistent
operator recovery state are configured. Automatic releases are enabled. A private
controller starts ephemeral runners only for queued trusted main release jobs;
an operator pre-job hook rejects other refs/events/workflows before steps.
The controller heartbeat supports dispatch while no privileged runner is idle.
Private configuration, raw diagnostics and service paths remain outside Git.

The exact CI Mac ZIP was inspected on the host and extracted only inside the
owned QA guest; its temporary guest bundle was deleted and the VM stopped.
The personal installed app was not replaced. Existing users receive the signed
update through Settings. [Pre-merge findings and full source evidence](review-release-031.md)
remain a dated record; their formerly missing production prerequisites are now
activated. Future releases follow the [release runbook](releases.md).

# v0.31 reviewed candidate

PR #15 now combines the reviewed #13, #14, #16 and #17 changes with the expanded
release workflow. The exact candidate passed public, managed, headless, package
and all 50 exported graphical journeys, plus Greedy Trap network traversal:
4,217 assertions and 408 captures across both runs.
[Review findings, negative witnesses, complete evidence and activation limits](review-release-031.md).
This is source verification; v0.30.0 remains the recorded delivered release.

# Release pipeline source verified locally

2026-10-25: the release/protocol worktree prepares **v0.30.0/build 36/schema 4**.
It has not been published, deployed or installed. The current delivered baseline
below remains v0.29.1. [Release procedure and operator setup](releases.md).

Before merging the newer main gameplay changes, canonical `managed` and `public` gates passed. Managed evidence includes
2,910 game checks, 341 client checks, 65 AI checks, 19 audio cues, 23 cluster
contracts, the 48-scenario AI soak, 72 real admission/worker checks, full network
smoke, nine forced-relay checks, the new 13-check real release connection/cleanup
probe, and all 36 two-process Valkey fleet checks. The final server archive has
55 inventoried files, including 13 plugin files. An independent promotion-time
inspection verified its SHA-256, release identity and every runtime file hash.
All three workflows pass actionlint 1.7.12; documentation links and whitespace
checks pass. Receipts are in ignored `artifacts/qa/release-gate-managed` and
`artifacts/qa/release-public-final`; raw diagnostics remain local.

Failures were retained: the initial new-release token/publication tests failed
before implementation; an old peer-error wording assertion was updated to the
release-specific contract. A later fleet run exited 137, and its retry failed
at Valkey startup. The harness now requires a bounded host-side RESP PING before
starting workers; an isolated fleet rerun and the complete final gate pass.
The SIGKILL's cause was not established. Only the label/identity-checked orphan
test container was stopped; production services were untouched.

These are local source/tooling results. They do not establish hosted Actions,
Mac export/installation, public gameplay, or a deployed host adapter. The
protected runner, operator adapter and complete target-origin configuration
remain activation prerequisites. No signing key or production setting changed.

# v0.30.0 delivered

2026-10-25: **v0.30.0/build 36** is published and deployed on both maintained game
workers. [Release and signed update](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.30.0).
The immutable release source is `158cd3c64606781e70650919dd04c27286a11a24`.
[Trusted verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40227505286)
passed public, managed/network, Linux headless and Apple Silicon packaging jobs;
[publication](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40228380467)
passed. The optional CI Metal job remains disabled; the local Metal evidence is
recorded below, separately.

Independent verification checked the update signature, archive checksums, bundle
version/build, **228 Mac bundle files**, and **42 portable server runtime files**.
The Mac ZIP was inspected in place. The downloaded official server, paired with
the exact 15 plugin files planned for deployment, passed another 36-check local
fleet drill before rollout.

Both raspberrypi and DiveMac now match all 42 official runtime and 15 plugin
hashes. Both containers are healthy, active and advertise protocol 4. Each update
drained its node and waited for empty rooms, retained rollback, and preserved the
existing environment/Compose files and physical limits. Pi retains 8 rooms / 2
simulations / 1 peer allowance at one CPU; DiveMac retains 1 / 1 / 0 at half a CPU.
Both retain 384 MiB memory/swap ceilings, 128 CPU shares and 256 PIDs. Pressure
exclusions were not overridden; these checks do not establish new fleet capacity.

A bounded three-client private match through the public endpoint passed admission,
manual start, authority agreement and shared simulation checks. Final authenticated
fleet observations showed both nodes with zero rooms and players. Legacy/headerless
admission is rejected with update guidance on both workers. The personal installed
app was not replaced; users receive the published signed update through Settings.

# v0.30.0 combined verification

Six PRs (#7–#12) were independently reviewed against their declared bases.
The user explicitly deferred the later-arriving #13 and #14 to a future release. The diorama
PR #10 was the first GitHub merge, after its full graphical suite, package,
managed/network gates and matched native GPU comparison. Its authored water,
terrain, lighting, toy materials and proportions are preserved.

## Standards

The applicable standards are the [gameplay safety and protocol rules](agents/gameplay-and-ai.md),
[completion gates](agents/testing-and-delivery.md), and [directional focus contract](agents/input-and-ui.md).

- #7: the remote forecast could approve a lethal chain by retaining a crate that
  the first blast destroys. This violated the conservative-danger invariant.
  A real command reproduced owner death; paired soft-cover/permanent-wall checks
  now reject the lethal attack while preserving safe attacks behind solid terrain.
- #8: the shorter falls failed the unchanged stock-pressure completion gate.
  Directed pursuit resolved Hard; Medium still had a 244-tick gap. Rechecking
  engagement after orientation fixed the overdue farming press. Physics and the
  240-tick limit remain unchanged.
- #9: removing Fast settings and motion while advertising protocol 3 violated
  the shared online contract. Protocol 4 now gates HTTP, the actual worker socket
  and peer hello, with v0.30 update guidance. Old protocol-3 admission was retained
  as a real failing witness before correction.
- #12: horizontal lobby actions were registered as a vertical column. A real
  two-client journey reproduced Right staying on Start. Horizontal footer routes
  now preserve Copy-code access and reach Leave when that column is empty.
- #12 follow-up: the navigation test assumed unvisited focus columns. The full
  suite exposed that assumption; a small red reproduction restored Round time
  correctly. QA now seeds known history through real controls and explicitly
  verifies remembered selection, passing 198 focused assertions.

Standards: five findings resolved; the initial compatibility finding required
coordinated client/server delivery. No confirmed blocking standards findings remain.

## Spec

- #10's promise that haze stays outside gameplay used axial depth for radial
  fog. An inspection view measured haze starting at 20.245619 units against
  23.009295 units of playable radial extent. Separate radial fog/axial DOF bounds
  and all-five-stage inspection coverage fix it without changing the look.
- #7's promise to include owner-threatening chains missed cover destroyed earlier
  in that same chain; the authority witness and forecast correction above close it.
- #8 met its falling-mechanics specification but initially missed the requested
  regression-free release condition. The retained stock-pressure test now passes.
- #9's complete Fast removal needed mixed-version rejection; keeping a constant
  motionRate field was insufficient. The new handshake coverage closes that gap.

Spec: four findings resolved, including compatibility and visual-boundary errors.
These overlap the standards findings; they are separate review axes, not nine
distinct bugs. No confirmed blocking spec findings remain.

The item-density and menu-grid integration also preserves both PRs' intent:
40% independent default drops, 60/30/10 category shares, equally weighted remaining
bomb types, six-item default practice caches, explicit small training pools,
Haste retaining Red equipment, and navigation through the eleven-item grid.

The final candidate is v0.30.0/build 36. Local receipts live under ignored
artifacts/review/final-*; the baseline/negative witnesses remain beside them.
Public, managed/network, headless and package gates pass. Managed totals are
2,834 game, 337 client, 78 AI, 19 audio and 23 cluster checks; the 48-case soak's
longest open stationary window is 1.70s. Real network smoke, nine relay checks
and the 36-check fleet recovery drill pass. Headless core has 1,246 assertions;
peer/adaptive checks have 19/nine. The export smoke has 255 assertions plus the
same peer/adaptive checks. Existing shutdown-only SCTP/ObjectDB warnings remain
visible; no runtime error filters or functional thresholds were relaxed.

The focused menu suite passed all ten journeys, 1,379 assertions and 72 captures
with zero errors/warnings; all captures were inspected. The complete candidate
export passed all **48 graphical journeys, 3,624 assertions and 343 captures**,
with zero runtime errors. All captures were reviewed in contact sheets, with
full-size inspection of important material, shoreline, cache, Haste and fall views.
The first combined run retained a failing navigation-history test; after the
198-check focused correction, the rebuilt package and full graphical gate passed.

The exact v0.30.0/build 36 export also passed 47 native M5 Pro benchmark assertions
with zero errors/warnings at 1920×1200. Menus and eight-player Temple battles held
approximately 120 FPS. Battle frame p95 was 9.10/8.82/8.79 ms for Low/Medium/High;
Metal GPU median was 5.43/5.68/7.55 ms. These are short same-machine observations,
not thermal/endurance or other-device guarantees. The earlier matched diorama
before/after comparison below isolates its rendering cost. Physical controller
input and Apple notarization are not claimed.

The runtime source tested here is `040bae0`; the release integration retains that
runtime tree while adding merge history and documentation. Final publication and
shared-worker receipts are recorded separately after the trusted CI run.


# Menu navigation — source verification

2026-10-25: controller/keyboard menu navigation source work on
`t3/menu-navigation-ux`, based on `b0f7b8e`. The
[input guide](agents/input-and-ui.md#menus-focus-and-hotplug) records the routes,
column shortcuts, Start targets and Back behavior. This is a verified source
change using a rebuilt temporary export; it does not change the installed or
published v0.29.1 by itself.

- `dotnet build Bomberman64Multiplayer.csproj --nologo -m:1`: zero warnings/errors.
- `menu-navigation --headless`: 188 assertions pass. Retained negative receipts
  reproduce Start selecting Roster Back, item-grid row jumps and absent held-D-pad
  repeat before their corrections.
- `menu-ux` in the isolated macOS desktop: **1,373 assertions, 72 captures**, all
  ten journeys complete, zero runtime errors/warnings, Metal Forward+ on the
  guest's Apple paravirtual GPU. The rebuilt app includes the final tutorial
  return/hint and real pending-connection cancellation checks.
- `public` QA, documentation links/anchors and diff whitespace checks pass.

The graphical suite visits every menu, tests complete Tab cycles and native
popups, checks three controller families, resizes menus, reviews dense layouts,
keeps pause/settings session continuity, completes/retries tutorials and starts a
real two-human HTTP/WebSocket match. Capture review includes visible focus,
column prompts, settings/advanced/online layout, the eight-seat roster, lessons,
results, pause and the real waiting room. The suite also checks Save/Continue
Back-loop prevention and returning to the active tutorial lesson.

Final ignored receipts: `artifacts/menu-ux-verified/20261025T175658.961370Z-menu-ux/`
(`runner-summary.json`, `summary.json`, captures and tested app/server inventories)
and `artifacts/menu-ux-public-final/summary.json`. Earlier exploratory failures
remain under `artifacts/menu-navigation-*` and `artifacts/menu-ux-final/`; the
final successful receipt supersedes them. The runner stopped its owned VM and
removed its temporary app payload.

Controller evidence uses synthetic canonical events and the production Switch
USB publication bridge, with real guest window/application focus. This is not a
new physical-pad or native Mac GPU performance observation, nor user approval of
how navigation feels. No server deployment or release is implied.

# Adaptive multiplayer v0.29.1 delivered

2026-10-25: adaptive public/private rooms and the merged Rock Garden preview fix
are published as **v0.29.1/build 35**. Both healthy shared workers match the
verified official runtime and matching plugins. The Pi passed guarded 24-player
public load and eight-room admission checks; DiveMac's busy-host guard remained
in force. [Exact evidence, capacities and limitations](smart-multiplayer-release-029.md).

# Diorama polish — independent review

2026-10-25: reviewed PR #10 against `b0f7b8e`, preserving its authored shaders,
palette, toy materials, geometry and animation. The review found a camera-bound
error: Godot depth fog uses radial view distance, while depth of field uses axial
depth. An oblique inspection of actual Temple terrain reproduced haze starting
at 20.245619 units with playable bounds extending to 23.009295 units. The retained
red graphical run failed that assertion before the correction.

`BattleCameraRig` now measures both quantities with the effective camera transform,
including projection offsets. The green `graphics-settings` journey covers all
five stages, every preset and oblique views: **389 assertions, 21 captures, zero
runtime errors or warnings**. Representative captures were inspected. Public,
complete managed/network (including the 48-case AI soak and 36-check fleet drill),
and package gates pass; the package gate includes exported-app peer/adaptive checks.
Local receipts are under ignored `artifacts/review/diorama-*`.

The complete graphical gate on that corrected export passed **all 47 journeys,
3,396 assertions and 334 captures**, including peer takeover, eight-peer rooms,
adaptive hosting, all arenas and tutorial. There were **zero runtime errors**.
The native WebRTC backend emitted its existing SCTP stream-reset warnings during
teardown; those remain visible in the receipt. No assertion or error filter was
relaxed. This fresh pass supersedes the original PR's incomplete full-suite evidence
below; it does not claim those previously observed intermittent failures are fixed.

Matched native Release exports use .NET 10.0.12 and Godot 4.7.2 on an M5 Pro,
1920×1200, with the QA VM stopped. Both `graphics-benchmark --metal-hud` runs passed
47 assertions with no runtime errors/warnings. The ordinary eight-player Temple
battle retained approximately 120 FPS (the display's pacing limit):

| Preset | Before/after frame p95, ms | Before/after Metal GPU median, ms | Before/after Metal GPU p95, ms |
| --- | --- | --- | --- |
| Low | 8.83 / 8.84 | 4.36 / 4.52 | 5.40 / 5.51 |
| Medium | 8.99 / 8.98 | 4.70 / 5.78 | 5.61 / 6.34 |
| High | 8.98 / 8.86 | 5.37 / 7.94 | 5.98 / 8.45 |

The extra effects have measurable cost, especially High's SSIL. These are short
same-machine observations, not sustained thermal or other-device guarantees.
Metal HUD reports command-buffer duration including possible gaps; Godot's own
Metal GPU counters remain unavailable. Native before/after battle captures were
inspected alongside the VM captures. Physical controllers were not exercised.

# Diorama polish — original source verification

2026-10-25: water, depth-cue, material, terrain and lighting polish described in
the [rendering guide](agents/visuals-and-animation.md#diorama-polish-2026-10-25).
Source work for review; no release, installation or server change. All graphical
evidence comes from the isolated macOS Metal guest (paravirtual GPU).

| Gate | Observed result |
| --- | --- |
| `public` profile | Passes |
| Focused graphical | `stage-lighting`, `graphics-settings` (new SSIL, depth-of-field, depth-cue and clear/opaque water assertions), `first-use-rendering`, `presentation`, `model-profile`, `menu` pass |
| Full graphical, final source | Engine passes all 47 journeys, 3,311 assertions, 330 captures; the runner rejected one shutdown-time `Handle is not initialized` C# error after WebRTC peer teardown, which did not recur |
| Full graphical, repeat | Rendering journeys pass; fails at the eight-peer `peer-rooms` step |
| `peer-rooms` standalone | Fails at eight-peer snapshots on this branch; unchanged `main` at `d11b001` also fails it in the same guest (lobby stall, timeout), so this is the existing eight-peer limitation |
| Render timing (VM) | Render-thread CPU ~0.3–1.2 ms per preset, one extra draw call (seabed); guest GPU timing unavailable, so native GPU cost still needs `graphics-benchmark` |

The full graphical gate is therefore **not green**, for a reason that predates
this work. Before/after captures are in `docs/media/diorama-polish/`.

# Integrated v0.28 delivered

2026-10-24: the combined stages, tutorial, reference-informed explosions and review
fixes passed all local gates and exact-main CI. v0.28.0/build 33 is published with
a verified update signature; both shared workers match the official runtime. [Exact evidence, captures and delivery status](stages-release-028.md).
The independent PR receipts below are historical inputs to that combined review.

# Top Rules castle — source verification

2026-10-24: original procedural reconstruction of the castle arena identified
in the [Nintendo manual and original gameplay footage](top-rules-research.md).
The [gameplay guide](agents/gameplay-and-ai.md#top-rules-castle-2026-10-24)
records the two-story support model and explicit project tuning. This is source
work for PR #3, separate from release publication and installation.

| Gate | Observed result |
| --- | --- |
| Managed, after integrating peer-hosting main | 2,736 game, 313 client, 62 AI, 19 audio and 19 cluster checks pass |
| Deterministic AI soak | All 48 combinations pass; longest stationary window with a safe exit 1.93s, below the 12s limit |
| HTTP/WebSocket | Full smoke passes, including cluster and peer-hosted Top Rules stair descent/lower traversal, guest observation, host takeover and stale-host recovery |
| Rebuilt headless source | 942 core assertions plus 19 peer-room assertions pass; the three-player direct WebRTC journey uses Top Rules, and the eight-peer burst retains the temple |
| Exported-app graphical regression | Eight affected journeys, 775 assertions, 87 captures, zero runtime errors/warnings in an isolated macOS Metal Forward+ desktop |

The graphical journeys are `first-use-rendering`, `graphics-settings`,
`stage-lighting`, `setup`, `top-rules`, `framing`, `precision-aim` and `network`.
They retain the fresh-process shader check first. Capture review includes all
three quality presets, all four lighting variants, 16:9/16:10 framing, the menu
miniature and ordinary four/eight-player castle views. The castle journey uses
real inputs through every staircase and both stories, ceiling-aware throwing,
actual crate destruction/collection and an equipment death-drop beneath a
bridge, followed by inward sudden-death walls.

![Four-player castle opening](media/top-rules-castle.png)

[Night capture](media/top-rules-night.png). These are actual viewport images of
this project's original meshes/materials, not original-game assets.

Regression witnesses retained before correction include a falling Temple CPU
entering a crate (Hard/seven CPUs/seed 64, maximum open idle 13.23s → .53s),
a lower equipment mesh using the bridge's height despite a correct snapshot,
fast descending shots crossing a slab, short-pillar collision beneath tall
castle masonry, and coplanar court/foundation surfaces causing gray patches on
Low. The native journey checks actual pickup-node height, wall crowns and
separate court/foundation planes; reviewed Low/High captures confirm the depth
fix. Numeric geometry checks do not substitute for that visual review.

The native run preceded the peer-hosting base merge; arena rendering and the
castle journey are unchanged by that merge. The merged source then passed the
managed and headless gates above. Peer payload checks now accept fractional
stairs and bound underpass indices and wall crowns before rendering; real
peer-hosted castle frames reach the composition root. Graphical peer-hosting UI
coverage from main is recorded separately below. Virtual-GPU correctness and
synthetic inputs do not establish native GPU throughput or physical gamepad coverage.

Ignored receipts: `artifacts/top-rules-validation/castle-native-pass/`,
`headless-delivery/`, `managed-delivery/`, `public-delivery/`, and the subsequent
`artifacts/top-rules-peer-integration/` managed/headless/peer-castle-final gates.
Earlier failing receipts remain alongside the passing runs. The temporary owned
QA VM was stopped and its slot handed to the waiting Rock Garden task.

# Rock Garden reconstruction verification — PR #4

2026-10-24. [Rock Garden](rock-garden.md) is rebuilt from the supplied screenshots
and [cited original references](rock-garden-research.md). Actual rendered captures
are included in the stage contract. Tested runtime: `83601e6`; subsequent evidence
edits do not change game code.

- Public profile passes, including documentation, boundaries and QA contracts.
- Managed profile passes: 2,731 game, 309 client, 53 AI, 19 audio and 19 cluster
  checks; all 36 AI soaks; real HTTP/WebSocket checks for 2–8 humans and seven bots.
- Focused Rock Garden exported graphical journey passes 61 assertions with ten
  captures and zero runtime errors/warnings. It includes four/eight-seat starts,
  traversal, walls, actual boulder destruction and pickup, fireballs, local pause
  and CPU combat. Low/Medium/High, all four lighting variants and framing also
  pass in the broad graphical run.
- The broad graphical run completes **42 of 43 journeys**, with 2,832 passing
  assertions and 272 captures. Its final eight-peer capacity assertion fails:
  the host lease expires and the room returns to the lobby before direct fight
  snapshots arrive. This case uses the existing Sunken Temple stage. The full
  graphical gate is therefore **not green**.
- Fresh standalone eight-peer capacity checks pass both headlessly (four
  assertions) and graphically (five assertions, one capture). The combined
  sequence still reproduces the host-lease failure. Production lease/takeover
  rules are unchanged; this remains a documented integration limitation.

The fixture now waits for complete connected rosters and polls live sessions
through pending joins. QA also respects the catalog's 900-second full-suite
budget and compares online lighting with the latest accepted server round.
Earlier failures and final receipts remain under ignored `artifacts/rock-garden/`.
Graphical evidence comes from an isolated macOS Metal guest; it does not certify
physical controllers or native Mac GPU throughput.

# Peer hosting verification — v0.27.0 delivered

2026-10-24: **0.27.0/build 32** adds persistent random lobbies and player-hosted
rooms. The [connection contract](peer-hosting.md) distinguishes cluster authority,
direct peer traffic, relay fallback and fresh-match host takeover. [Trusted CI](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40145403090)
and [signed publication](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40145957975)
passed for `0fa367a334c70b73cdf28e2c597ed7b5178f9a13`.
[v0.27.0 is published stable](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.27.0).

| Gate | Observed result |
| --- | --- |
| Public contracts | Pass, including pinned WebRTC archive integrity/path checks and independent QA receipt directories |
| Managed | 2,727 game, 304 client, 53 AI, 19 audio and 19 cluster checks; all 36 AI soaks pass |
| Real HTTP/WebSocket | Random waiting-room admission, two-human start gate, manual leader start, peer relay gameplay/results, stalled-host election, socket interruption and former-host reconnect pass; legacy 2–8-player coverage remains passing |
| Headless | 868 core assertions and 18 real peer assertions pass |
| Exported package | 252 package assertions plus 18 direct/relay/election/eight-player assertions pass; native controller compatibility and signature checks pass |
| Full graphical regression | 42 journeys, 2,768 assertions, 262 captures and zero runtime errors in the isolated Metal desktop |
| Final focused peer UI | 19 assertions, 5 captures, zero errors/warnings on the frozen export, including eight direct players |
| Cross-machine peer play | Three independent processes on Macintosh and DiveMac use the public primary route, exchange direct gameplay, retain the room after host departure and exchange new direct packets in replacement match 2 |

The graphical review included the updated online choices, the disabled one-player
start state, room labels and actual peer battles. Physical controller behavior,
new native GPU throughput and arbitrary Internet NAT/firewall combinations are
not established by these checks. Intermittent SCTP stream-reset warnings during
intentional connection teardown remain visible in receipts; no runtime error was
accepted as a pass. Later host-recovery refinements retain focused exported-peer
verification, rather than claiming the earlier full render run covered new code.

Two failures were retained and fixed: an eight-player initial roster/snapshot
burst evicted 12 ICE messages from a shared outbound queue, leaving two peers on
relay; and a fixed render clock could accelerate player-hosted authority in a
headless run. Separate bounded signalling traffic and a monotonic 30 Hz authority
clock pass the retained eight-peer regression. Reconnect and lobby-stall checks
also guard a restored roster and replacement-host eligibility.

The public random-lobby probe, forced-relay gameplay/results and real retained-seat
reconnect probe passed. Both cluster nodes received the exact published
runtime serially after authenticated drain/empty checks. Each mounted runtime
matched all 42 published file hashes; public random-lobby, relay gameplay/results
and retained-seat reconnect checks were repeated against that installation. Private configuration, kernel/plugin
pins, limits and other services were preserved; rollback directories remain.
**Limit:** the full-capacity cluster load probe was refused by the existing guard
because the fallback had less than 10% idle CPU (and its monitor still referenced
an intentionally stopped service). Its pressure admission also rejected a bounded
new-room probe with `no_capacity`. No fallback-load success, higher capacity or
live cluster-node migration is claimed. Functional direct play through the public
primary and eight-peer transport tests are separate passing evidence.

The public Mac download independently passed the P-256 update signature,
size/SHA-256, source/version/build, native WebRTC/notices and safe archive checks.
All **228 app files** were inventoried in place; no public app bundle was extracted
or installed over the user's app. Archive SHA-256:
`2618601594f03dd0738cb2d9396a296a4bee2b0178d61d7cc315648fe2e1e4b1`.
Task-created remote test bundles were identity-checked and removed. The shared
checkout moved to another active task, so its work and export were preserved.

The initial Linux CI import failed twice. A fresh minimal extension project
reproduced the crash; pre-registering the verified extension in Godot's ignored
registry passed the same import. The bootstrap preserves other entries and keeps
strict failures. The full isolated Linux reproduction then passed 868 core and 18
peer assertions, followed by passing official Linux CI. Engine/dependency pins
were unchanged; no failed import was accepted as a successful retry.

Local evidence is retained under ignored `artifacts/p2p/`, including failed
reproductions, frozen gates, captures and cross-machine receipts. Published-asset,
installation and final live receipts are in `artifacts/p2p/release-027/`.

# PR #1 regression verification — v0.26.2 delivered

2026-10-24: functional verification of the codebase refactor, prepared as
**0.26.2/build 31**. The tested local export is from `90d71c2`; subsequent
verification-document edits do not change its runtime. [PR #1](https://github.com/MCMike0399/bomberman-64-multiplayer/pull/1)
merged at `081754b9ee580ded19f5ac3372bd7fbdb6a0ecd3`.
[Trusted verification](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40138710624)
and [signed publication](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40139306645)
passed; [v0.26.2 is published stable](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.26.2).

The public downloads independently passed source/version/build identity, archive
checksums, the update manifest's P-256 signature, native-library compatibility
and startup, and the complete 217-file Mac / 42-file server inventories. Mac ZIP
SHA-256: `9f8bc281fcaa863f3d667aef4d4ac72d4784e50f05a99b5172aae584ceee11da`.
The exact public Mac archive was temporarily extracted, matched against all 217
archive files and strictly code-signature verified, then passed a graphical
`package-smoke` in the isolated Metal desktop: **271 assertions, 16 captures,
zero errors/warnings**. Its temporary bundle was removed afterward.

Both shared game nodes were drained and checked empty before serial installation
of the public server inventory. Each passed a public one-human/one-bot match with
authoritative movement and human bomb placement, and each test room retired.
The primary produced 255 snapshots and the fallback 256 in their bounded probes.
Resource limits and private configuration were preserved; other sampled container,
user-unit and HTTP states were unchanged. Rollback copies remain on their hosts.
The primary still matched all 42 running release files at the final audit. A
separate, user-confirmed P2P task subsequently replaced the fallback with a
`0.27.0-candidate`; that concurrent deployment was preserved and is outside this
release's certification. No user app installation was replaced. Task-created
comparison worktrees and launchable Mac bundles were cleaned up after retaining
archives and receipts.

On Apple M5/macOS 26.6.2, Godot 4.7.2 mono, SDK 10.0.400 and kernel `64ec8db`:

| Gate | Observed result |
| --- | --- |
| Public contracts and audio | Local suite and GitHub PR check pass, including the new native-startup failure gate |
| Managed and network | 2,705 game, 145 client, 53 AI, 19 audio and 19 cluster checks; all 36 AI soaks; real 2–8-client HTTP/WebSocket, matchmaking, reconnect and private-party lifecycle checks pass |
| Headless gameplay | All 21 journeys, 868 assertions pass |
| Release package | 217-file app, strict signature, native controller startup and 252 exported-app assertions pass |
| Complete native Metal gameplay | All 41 journeys in catalog order, 2,750 assertions, 257 captures, zero runtime errors/warnings and zero focus retries; approximately 408 seconds including launch |
| Display | Fullscreen launch, F11 and Alt+Enter transitions pass: 7 assertions, 2 captures |
| Existing client compatibility | Published v0.26.1 client against the refactored server: 70 assertions, 4 captures, zero runtime errors |
| Actual updater | Signed fixture feed/download, running-app handoff, successful new launch and failed-launch rollback to v0.26.1 pass |

The complete graphical run covers local/practice sessions, every stage and lighting
variant, graphics and advanced settings, keyboard and synthetic pad mappings,
focus/hotplug, terrain, ghosts, all bomb/aim/carry/kick/grapple paths, pickups and
temporary effects, AI difficulties, flooding, actual results/rematches, and a real
two-client online journey. Capture review included menus, eight-seat standings,
character views, aiming overlays, lighting/flooding and combat. The actual audio
mix was non-silent and unclipped, with zero discarded capture frames. Physical
inventory found no gamepads; synthetic tests and native backend loading do not
establish new physical button/rumble coverage or artistic approval.

**Release blocker found and fixed:** a fresh controller build with the macOS 27
SDK detected `pipe2`, then crashed on macOS 26.6.2 inside libusb initialization.
The failure reproduced without Godot by calling libusb directly. Both libraries
now target the app's macOS 14 minimum, and libusb uses its existing `pipe`/`fcntl`
fallback. A new package gate checks imports/minimum OS and calls actual libusb/SDL
initialization, including reused libraries. It rejects the original binary;
the rebuilt backend and full native gameplay pass. No gameplay rules changed.

Native real-time benchmarks at 1920×1200 passed all 47 checks for Low/Medium/High
menus and actual eight-player combat. An initial comparison against the public
v0.26.1 archive showed a High-preset difference, but that archive bundles .NET
10.0.13 while these local builds use 10.0.11. A clean pre-refactor `0a4dba4`
worktree rebuilt with the same local toolchain and byte-identical controller
libraries measured 73.5 menu / 42.8 battle FPS on High, versus 73.3 / 44.9 on the
repeated candidate run. This did not reproduce a refactor-specific slowdown.
All samples are retained; short-run variation, unavailable Godot GPU counters
and the different published toolchain prevent stronger performance claims.

Evidence is under ignored `artifacts/pr1-release/`, particularly
`graphical-native-complete/playtest/20261024T220648.422430Z-all/`,
`package-native-fix/`, `old-client-new-server/`, `update-integration/`, and the
four benchmark directories. Earlier failures remain: native startup before the
fix, unavailable focus on the locked desktop, and an isolated VM run that reached
AI testing but exhausted its 600-second process budget. The next VM attempt was
intentionally cancelled when the native desktop became available. The final
native suite used a 1,200-second budget with unchanged scenarios/assertions and
an owned ephemeral server; no tests were skipped to obtain the pass.

# Codebase restructure — source verification (no release)

2026-10-24, branch `refactor/codebase-structure`: a pure reorganization (feature
folders, partial splits, tool/doc moves; see the [codebase map](agents/codebase-map.md)).
No version bump: the release baseline remains **v0.26.1/build 30** below.

Fresh worktrees of this branch and of `main` (`0a4dba4`), kernel `64ec8db`, Godot
4.7.2 mono and .NET 10.0.400 on Apple Silicon: `public`, `managed`, `headless` and
`package` passed. Compared with `main`, the game, client, AI, audio and cluster
suite logs and the 36-scenario AI soak receipt were identical (excluding timings);
network smoke passed; the headless playtest had the same 868 checks; and the packaged
app had the same 217-file list, identity `io.github.mcmike0399.blastcircuit`
0.26.1/30, strict codesign and the same 252 `package-smoke` checks. Line-multiset
comparisons confirmed that the split files moved members verbatim.

Not run: graphical/windowed Metal QA (no isolated VM on the verifying Mac),
physical controllers and installation. A checkout with an older `.godot/` cache
logs old-path autoload errors on its first import after pulling; a second import
or deleting `.godot/` clears them.

# UI layout polish and smoother menu characters — v0.26.1 delivered

2026-10-24: Online, Advanced settings, Settings, Lobby and Results text/fields now
stay inside their boxes (vector `ArcadeToggle`, fitted arena preview, suit dial,
standings fitted to the projected 3D board, taller lobby seats, period ellipses).
Menu character previews and the backdrop render every frame on Medium/High (30 Hz
on Low) with a shadowed key/fill/rim studio rig. Version **0.26.1/build 30**.

Isolated-VM receipts under `artifacts/playtest/`: the new `ui-layout` scenario plus
`results`, `menu`, `advanced-settings`, `wasd-navigation`, `setup`, `player-settings`,
`party-polish`, `network` and `graphics-settings` passed with zero runtime errors
(pre-bump export); `ui-layout` and `results` passed again on the installed export.
That build (labelled 0.26.0/29) was installed locally at the user's request: 217
files matched, strict codesign and LaunchServices smoke (59 snapshots) passed.
Receipt: `artifacts/ui-polish-install-20261024/` (the historical pre-release installation).

**Published and installed 2026-10-24:** [v0.26.1](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.26.1)
ships **0.26.1/build 30** from `46cf598ff8b105c0e141ef1c22149f5cd11cda5e`, including
UI commit `7769b54` and the optional pressure-aware cluster plugin. The exact
[Verification run](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40129951585)
passed public, managed/network, headless and Apple Silicon package gates;
[publishing](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40130620187)
completed successfully. The release is stable, neither draft nor prerelease.

Both archive checksums, source/identity receipts and the server's per-file
inventory passed. The update manifest's P-256 signature verified against the
public key shipped in the client. Mac ZIP SHA-256:
`e34e64fb449bb7308c44e6799363476d209646469ff8f7942a828c66762431f2`.
The installed public archive matched all **217 files**, passed strict recursive
code-signature checks, and passed a fresh windowed LaunchServices smoke with
**59 snapshots** and an inspected viewport capture. Identity-checked cleanup
left only the canonical installed app. Receipts: `artifacts/release-0261/`,
including `verification.json` and `install/{receipt.json,gameplay.png,cleanup-after.json}`.

The public service's read-only game catalog still advertises Blast at 30 Hz and
2–8 players. Client protocol, game authority and server source are unchanged
from v0.26.0; the shared runtime was not redeployed for this UI release. The
optional placement-plugin update has separate [cluster evidence](cluster-hosting.md).
No bare-metal frame-rate measurement of the full-rate menu previews, Apple
notarization, new physical-controller validation or user approval of the look
is claimed.

# Graphics presets, native profiling and first-use preparation — source preview

2026-10-24: Low/Medium/High graphics preferences, output-resolution menu worlds,
consistent MSAA, filtered stone/water detail, preset shadow/SSAO budgets and
cached idle plaques are implemented. The compact models, movement, simulation
rules and server-owned lighting remain unchanged. Effects render once during
startup preparation and after preset changes, before control returns.
[Research and budgets](graphics-research.md), [engine evaluation](engine-upgrade-research.md).

The final staged client is **v0.26.0/build 29**, including the concurrently authored
public-host default/compression negotiation. It remains on Godot **4.7.2**. This
preview was subsequently installed on the user's Mac at their explicit request.
All 217 installed files match the verified archive, strict signature checks pass,
and LaunchServices smoke passed on the M5 Pro with 59 gameplay snapshots and an
inspected viewport capture. The previous installed bundle and extraction copy
were removed after verification. Receipt: `artifacts/graphics/install-20261024/`.
This graphics work has not published that client. Shared-server delivery,
the new kernel pin and compressed-server load validation belong to the separate
hosting work; a local graphical pass does not certify those operations.

Receipts under `artifacts/graphics/`:

- `public-final`: public boundaries, CI/playtest/QA/cluster tooling contracts and
  audio passed.
- `combined-final/playtest/20261024T185954.677983Z-all`: the combined exported
  client passed **40 scenarios, 2,739 assertions and 251 captures**, with zero
  runtime errors. This includes first-use checks, native settings/navigation,
  live preset changes, all stages/lighting, effects, controllers and real local
  WebSocket sessions against the owned guest server.
- Visual review then found diagonal self-shadow marks at grazing sun angles.
  Only the Morning/Afternoon bias multiplier changed afterward. The rebuilt
  final export passed `final-lighting-export/20261024T191607.639726Z-stage-lighting`:
  **146 assertions, 24 captures, zero runtime errors**. The afternoon marks were
  visibly reduced; all twelve stage/time views and flooded shoreline views were
  retained. This focused check covers the final lighting-only adjustment.
- `final-app-files.json` matches all **217 files** of that tested final export;
  strict deep codesign verification passed. The preview ZIP also matches that
  inventory: `Blast-Circuit-graphics-preview-20261024.zip`, SHA-256
  `0a7fb6f89851ee074ee6ee32a964ec9be7a80682c3234c301eab0d23c1497ad9`.
  The two temporary app bundles were archived and identity-checked cleanup removed
  them, preserving the installed v0.25.0 app. Build ownership is released in
  `artifacts/graphics/coordination.md`.

The first-use regression is red-capable. With `--cold-effects`, the latest
negative control created **five Surface and one Draw pipeline** and recorded a
**293.1 ms** frame interval. Normal preparation produced zero new synchronous
pipelines in all six first/repeated trials across Low/Medium/High, including
garbage collection. The focused warm run's worst intervals were 6.9–14.1 ms;
the full combined suite also recorded zero synchronous pipelines, with one
unrelated 25.8 ms interval. These fixed-step VM intervals identify initialization
stalls; they are not native GPU benchmarks. Preparation itself took 3.32–4.20
seconds in the guest runs and is shown as a loading/settings step.

Native M5 Pro checks separately passed. The stable-engine eight-player benchmark
at 1920×1200 recorded approximately 120 process FPS for all presets. First-use
explosions on the M5 also created zero synchronous pipelines. The evaluated 4.8
beta produced valid internal GPU times and a successful independently collected
Apple HUD report; it is not adopted because a sufficient gameplay benefit has
not been established. Instrumentation/preparation differed between engine runs,
so their frame rates are not a matched engine speedup comparison.

The harness now supports explicit native hardware benchmarks and process-local
`--metal-hud` capture without global privacy/HUD changes. Interrupted foreground
trials remain failed receipts. The isolated guest retains its known optional
Switch USB `_pipe2` warning; this work makes no new physical-controller,
Windows/Linux, HDR, sustained-thermal or macOS Game Mode claim. Image review is
agent evidence, not user artistic approval.

# Advanced match rules and temporary items — v0.25.0

The 2026-10-24 change adds a dedicated Advanced settings page for local/practice
and waiting online rooms. Each destroyed block independently rolls the configured
chance (55% by default), without the former guaranteed opening reward. Item
lifetime, authored block amount, blast/bomb caps, effect duration and twelve
item exclusions share local/server validation. Default caps are five; normal
starting inventory remains one fire / up to three bombs.

Initial map/training items previously used an unlimited lifetime. The retained
`--item-expiration` regression failed before the fix and now passes for both
battle and practice. Every item source uses the configured lifetime, with a
three-second visual blink. Tiny/Big combine size and speed; Haste/Slow are
speed-only project extensions. The [Nintendo manual research](status-items-research.md)
distinguishes those choices from the original game's documented behavior.
Collision dimensions remain unchanged; temporary states expire and reset.

Local receipts under `artifacts/iteration25/`:

- `public-retry`: public/CI/harness contracts and original audio pass. The first
  sandboxed attempt could not inspect its own child processes.
- `managed-final`: 2,705 game, 143 client, 53 AI and 19 audio checks, all 36 AI
  soaks, verified portable server packaging and real HTTP/WebSocket smoke.
  The network test edits advanced rules, observes the peer's accepted settings,
  and starts a match whose cover and inventory follow those rules.
- A newly exposed Rock Garden Easy / seven bots / seed 64 stall reproduced with
  `--soak --idle-regression`. Collision recovery had ignored small steering
  commands that movement accepts. Its longest open stationary window fell from
  16 seconds to 1.93 seconds; the full 36-case soak also passes at 1.93 seconds.
- `headless`: 868 checks across 21 scenario leaves. `package-final2`:
  v0.25.0/build 28 exported, signed and passed 252 bundled smoke assertions.
- `graphical-final2/playtest/20261024T171024.662672Z-all`: the final v0.25.0
  export passed all 38 leaves, 2,477 assertions and 233 captures with zero runtime
  errors in the isolated Metal VM. Advanced settings, Tiny/Big models, the
  before/after expiration arena and live room settings captures were inspected.
  The new journey also verifies Haste/Slow pickup, expiry and restored scale.
  The final game suite was rerun after moving the practice pickups and retained
  all 2,705 passing checks (`game-after-pickup-placement.log`).

Delivery completed on 2026-10-24: runtime source
`daa5f95d55f0c81256e9bd5199ec21a15d74e250` is on main.
[Verification 40115267087](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40115267087)
and [signed publication 40115771346](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40115771346)
succeeded; [v0.25.0 is the stable public release](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.25.0).
The downloaded update signature, checksums, source/version metadata, 217 Mac
runtime files and 42 server runtime files were verified. The established shared
service was updated only after complete lifecycle logs showed no active/waiting
public or private rooms. It is healthy, with all 42 running files matching the
public artifact, unchanged network exposure and the previous runtime retained.
Live production-client checks passed for advanced edits, eight-player rooms,
manual start, real results/rematch, leadership transfer, movement, bomb actions,
aiming and reconnect; the temporary operator tunnel was closed afterward.
Receipts: `public-release/verified-release.json`, `ci-result.json`,
`publication-result.json`, `server-deploy.log` and `deployed-network.log` beneath
`artifacts/iteration25/`. The local tested app was archived with all 217 hashes
verified; identity-checked cleanup removed its temporary launchable export and
preserved the existing installed app. No manual local installation was requested.

Earlier graphical attempts retained useful failures: the new practice items
were moved off ramps onto flat ground; the new witness was scoped to the arena
rather than menu preview models, and waits for accepted pickup snapshots.
Native hardware coverage and Apple notarization are not claimed by VM evidence.

# Isolated agent QA — 2026-10-24

Graphical macOS QA now runs the unmodified exported game in a dedicated local
macOS VM. Native focus, mouse hit testing, production input, actual Metal
Forward+ rendering and the existing assertions remain active inside that desktop.
The host has no VM window, input capture, clipboard sharing or audio pass-through.
The guest uses 4 CPU cores / 8 GiB RAM and stops after each run. A separate
explicit `--desktop shared` mode retains native hardware verification on a test
machine. No production service or installed game was changed.

The v0.24 exported app completed the same **37 scenario leaves**, **2,425
assertions**, **225 captures** and **zero runtime errors**, including actual
HTTP/WebSocket play against an owned, self-contained guest server and real audio
mix capture. Source authority, input and rendering code and the scenario catalog
were unchanged. The recent native baseline had 2,426 assertions: its bounded
network loop received one extra peer snapshot and repeated the same lighting
assertion. Both runs asserted that comparison and peer movement; the alternate
lighting preference varied with the server's selected lighting. No scenario or
assertion path was removed.

The guest runner took **235.169 seconds**, versus **232.049 seconds** for the
recent native baseline (different sessions, not a controlled GPU benchmark).
The host observer recorded 229 samples, 26 pointer changes, no VM foreground
activation and a minimum 34% system-wide free-memory reading. Launcher process
RSS/CPU values are not total guest resource usage. The user reported normal work
with no interruption or noticeable slowdown. Menu, night-stage and network
captures were visually inspected; this is not new artistic approval.

Receipts are under `artifacts/isolated-qa/`: `graphical/summary.json`,
`graphical/playtest/20261024T124419.329218Z-all/`,
`native-baseline.json` and `coverage-comparison.json`. The separate menu trial
passed 30 checks / 7 captures; real fullscreen toggles passed 7 checks / 2 captures.
The walk recording passed 52 checks / 5 captures and exported a 19.4-second
30 FPS MP4 whose 582 frames were fully decoded. Sampled video frames were
visually inspected. The default source-export path also passed 30 menu checks /
7 captures and cleaned up its temporary bundle. Public tooling/audio checks and
workflow lint also passed. Failure receipts retain the initial signature
copy issue; using `ditto` preserves the macOS signing metadata. The actual image
was independently verified against OCI manifest
`sha256:4aaa751fa7538902d73c767f27a066fc87e83f183069da4e4b5022863abd4c77`;
the standard downloader failed, and a checksum-verified HTTP/1.1 transfer
completed it. This was a one-time setup operation, not a new runtime dependency.

Limits: the guest is macOS **26.6.2**, using **Apple Paravirtual device (Apple5)**.
The existing optional USB library needs `_pipe2` from macOS 27 and reports a
loader warning in this guest. Synthetic controller tests still pass; USB backend
loading, physical buttons/rumble, native GPU/display performance and physical
speaker output require compatible native hardware checks. Those paths remain
available explicitly; VM receipts do not certify them. The default fails if the
VM is unavailable rather than taking over the developer's desktop.

# v0.24.0 stage lighting — delivered, 2026-10-23

All three stages now support **Morning, Midday, Afternoon and Night**. Settings →
Local lighting saves a personal choice for local play. Online snapshots carry
the server's choice: the match seed selects the first variant and successive
rounds cycle all four without consuming gameplay randomness. Late joins and
reconnects use the same snapshot, and local preference edits cannot override it.
The v0.23.1 **35% ordinary item drop probability** is preserved.

Lighting profiles coordinate sunlight/moonlight, fill, ambient, sky, fog and
water. Procedural sky reflections replace the fixed daytime water tint; filtered
fine ripples, depth-limited shoreline foam and wet stone relief improve surface
response. A close flood capture exposed foam along submerged tile seams; vertical
depth gating removes that grid while retaining exposed contact edges. No terrain,
collision, character proportions or authority water rules changed.

Source gates passed **1,475 game / 143 client / 53 AI / 19 audio checks**, **36 AI
soaks**, a real staged-server network smoke, and **868 headless assertions**.
The final windowed graphical run completed **37 scenarios, 2,426 assertions,
225 captures and zero runtime errors**, including all twelve stage/time views,
night aiming, real flooding, settings persistence and server lighting precedence.
Normal arena views and four close shoreline views were visually inspected.
This does not imply user artistic approval or new physical-controller testing.

Source receipts: `artifacts/iteration24/{baseline,first-look,managed,headless,graphical}`;
final native run `graphical/playtest/20261023T232734.727626Z-all/`.
The rebuilt **v0.24.0/build27** Mac export passed **252 package-smoke assertions**
and the complete **37-scenario graphical suite: 2,426 assertions, 225 captures,
zero runtime errors**. The four exported lighting looks were reviewed, and the
strict recursive signature check passed. Its 217-file/symlink inventory and a
local archive are retained under `artifacts/iteration24/`.

Runtime source `4f774e8ce9858e2f414c41694e8c947b82cd4d3a` is pushed to main.
[Verification 40040566256](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40040566256)
and [signed publication 40041286969](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40041286969)
passed. [v0.24.0](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.24.0)
is published with matching Mac/server artifacts. The public manifest signature,
archive checksums, source/version metadata, bundle identity and server inventory
were independently verified. The Mac ZIP is 64,744,057 bytes, SHA-256
`9bf50e059b8d08f3061a170454142be9b2e6d35303488f482a9fedf2e7650a89`.
A partial CLI download timed out; an HTTP/1.1 resume completed it and the final
hash matched. The three AppleDouble license metadata entries are outside the
217 runtime app files and were checked against their corresponding ZIP members.

The existing shared server runs the exact published runtime: **42 running file
hashes matched**, the game registration endpoint is healthy, and network exposure
is unchanged. Complete process lifecycle logs confirmed no active or waiting
public/private rooms before the restart; the previous deployment is retained for
rollback. One bounded release-matched exported-client journey through a temporary
operator SSH tunnel passed **50 assertions / 3 captures / zero runtime errors**.
The actual two-player match was visually inspected and the tunnel was closed.

Unrelated QA-launcher work began during publication. Its new isolated default
rejected a custom server before launching; the successful final check used the
runner and catalog frozen from the release commit. Those ongoing edits were
preserved and excluded from this release. No local app replacement, party sharing
or public hosting configuration was performed.

Delivery receipts: `artifacts/iteration24/{release-public,release-package,release-graphical,public-release,ci-result.json,publication-result.json,server-deploy.log,server-runtime-verified.json,deployed-network}`.

# v0.23.1 item drop tuning — delivered, 2026-10-23

Ordinary destroyed blocks now drop an item with **35% probability**, down from
70%, to reduce clutter. Each spawn area's guaranteed opening fire/bomb reward,
regional cover layout and weighted item mix remain unchanged. Local and online
matches use the same authoritative rule.

The existing real-destruction regression first failed at a 70.6% ordinary drop
rate. After tuning, 32 seeds per stock map measured 34.1% on Sunken Temple,
34.6% on Rock Garden and 33.9% on Up & Down, with opening rewards and all eight
item types preserved. Managed verification passed **1,473 game / 143 client /
53 AI / 19 audio** checks, **36 AI soak scenarios**, and complete HTTP/WebSocket
smoke against the staged Release server. Public checks, **868** headless core
assertions, the **25**-assertion opening-loot journey and **252** rebuilt Mac
package assertions also passed. The first sandboxed managed run could not start
its temporary server; the outside-sandbox retry passed the full profile.

The v0.23.1/build26 export passed all **36 windowed scenarios: 2,268 assertions,
201 captures, zero runtime errors**. The actual court reward capture was reviewed;
strict recursive code-signature verification also passed. Controller coverage
remains synthetic, with no new physical-device claim.

Receipts: `artifacts/loot-rate-tuning/{red.log,managed-retry,public,headless,loot-opening,package,graphical}`.

Source `845cc4179c35233cc7ccc958b7b4b8123278a645` is pushed to main.
[Verification 40038592623](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40038592623)
and [signed publication 40039336510](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40039336510)
passed. [v0.23.1](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.23.1)
was published successfully. The public update signature, Mac archive hash,
bundle identity/version and server inventory were independently verified.

The existing server now runs the exact published v0.23.1 runtime, with all **42**
file hashes verified and a healthy game registration endpoint. There were no
active or waiting rooms at cutover; the previous deployment remains available
for rollback. One real client lobby/match journey through a temporary operator
SSH tunnel passed **37 assertions / 3 captures / zero runtime errors**. It used
the v0.23.1 exported app and release-matched runner/catalog, preserving unrelated
source work that began during CI. The full multi-client suite already passed
against CI's staged artifact, so it was not repeated on the live host.

The user clarified that the service is intended for all users and the former
same-Wi-Fi friends-party workflow is no longer active. The
[shared-server guide](online-server.md) now owns routine deployment scope;
public hosting is deferred to a separate task. No LAN party setup, sharing ZIPs,
local app replacement or public endpoint changes were part of this release.

Public Mac ZIP: 64,733,322 bytes, SHA-256
`c93ce00b97e76b8c14551d3be9b40b5b16a47e5eb3f457eea184af8502609eed`.
Delivery receipts: `artifacts/loot-rate-tuning/{public-release,ci-result.json,publication-result.json,server-deploy.log,server-runtime-verified.json,deployed-network}`.

# v0.23.0 sandbox and lobby update — delivered, 2026-10-23

Implemented the wider five-tier Pyramid with rear water pitfalls, larger legacy
arenas and more cover, leader-only room-rule editing, two replaceable equipment
slots, bouncing/fast bombs and Focus, timed charging, heavier charged throws,
blue amplified red-bomb explosions, fuse-free remote bomb art, and ghost/bomb
interaction removal. The latest bounce correction is explicit: ordinary rolls
ricochet from walls; only charged throws rebound from ground. Stop still works.

Final local gates passed before the release commit/push: **1,473 game / 143 client /
53 AI / 19 audio** checks, **36 AI soak scenarios**, and real HTTP/WebSocket smoke
against the staged Release server. Public contracts passed. Headless core passed
**868** assertions; rebuilt Apple Silicon package smoke passed **252**. The final
export completed **all 36 windowed scenarios in one run: 2,268 assertions,
201 captures, zero runtime errors**. Reviewed captures include the wider Pyramid,
rear fall, both lobby settings buttons, live room-rule editor, ordinary rolling
bounce bomb and blue blast. Controller input coverage is synthetic, not a new
physical-device claim.

Receipts: `artifacts/iteration23/{cover-public,cover-managed,cover-headless,cover-package}`
and `cover-graphical-retry/playtest/20261023T201421.112911Z-all`. Focus interruptions and
superseded geometry/test assumptions remain in earlier receipts. The final run
includes ordinary input/real pickups, shared throw projection, expiry and equipment
sharing, host settings reaching the guest, and a real two-client match.

New regressions exposed and fixed: slight stick input must override Focus; ghosts
must not kick or grab bombs; AI chain prediction must include the authority's
half-cell margin; timed escape movement must permit crossing threatened tiles
before the fuse; failed orient/place attempts must resume navigation. Final soak
has no stationary-with-open-exit failure. Stock Pyramid's larger-map first-pressure
budget is eight seconds (old smaller map: six), retaining five threats per 30 seconds,
a maximum eight-second gap, and zero self-deaths in its four seeded fixtures.

The final follow-up adds map-specific regional quotas and clustered cover, rather
than uniform density: 90 Pyramid blocks emphasizing the lower court, 110 balanced
Rock Garden blocks, and 88 Up & Down blocks on wider platforms/outer pockets.
Fire/Bomb each receive 35% of ordinary drops. Layout and opening-reward checks
cover 32 seeds per map; a native journey reaches the lower court, destroys cover,
retreats, and collects its actual reward. The richer loot layout permits farming
detours; CPU goals now distinguish useful upgrades and rival threats from crate
farming. Its fixed stock pressure cases produce five to seven threats in 30 seconds
with no self-deaths. The previous six-threat minimum is superseded explicitly.

[Verification 40018017728](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40018017728)
and [automatic publication 40018980790](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40018980790)
succeeded for source `62d5378ba735ec133f01495aa9045a0dd939e3d7`.
[v0.23.0](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.23.0)
is published with signed update metadata and matching Mac/server artifacts.
All required CI jobs passed; the optional hosted Metal lane was skipped, with
actual rendering evidence supplied by the local exported run above.

The public manifest signature, archive hashes, version/source metadata and all
42 server runtime files were independently verified. The chosen Docker host now
runs that exact runtime; the previous deployment was retained for rollback.
The complete remote HTTP/WebSocket smoke passed through the existing LAN relay
in **81.3 seconds**, including 2–8 humans, reconnect, party lifecycle and seven CPUs.

The production updater from the actual installed v0.22 app downloaded the public
release and completed a healthy **v0.22 → v0.23** in-place replacement. The installed
v0.23.0/build25 app matches all **217** public archive files/symlinks and passes strict
recursive code-signature verification. Its normal-map reward journey passed
**43 assertions / 6 captures**; its actual remote lobby/settings/game journey passed
**37 assertions / 3 captures**, both with zero errors. The Downloads ZIP and existing
party share now contain the exact public ZIP; identity-checked cleanup leaves only
`~/Applications/Blast Circuit.app` launchable.

Public Mac ZIP: 64,733,282 bytes,
SHA-256 `957a1d54e3b1541f0d1cfdea5e61f3d1b76ac4087c1b720d48e52e72fcd8e4ac`.
Delivery receipts are under `artifacts/iteration23/public-release`,
`installed-public-update`, `installed-cover`, `installed-network`, and the
`divemac-*`/cleanup receipts. The v0.22 history below remains dated evidence.

# v0.22.0 combined release — 2026-10-23

The party-polish work below is now integrated with the server performance patch:
room-code copying, saved/chosen names, first-to-two defaults and explicit timing,
kick-stop input, pyramid downhill traversal/rear closure, water-ghost recovery,
four-second snapshot history and server performance diagnostics.

The merged Release server passed **950 gameplay cases** (including the 789-case
pyramid sweep), **143 client / 52 AI / 19 audio** checks, **36 AI soak scenarios**,
and the complete real HTTP/WebSocket smoke. Headless core passed **895** assertions;
package smoke passed **258**. The combined exported app completed **all 34 native
scenarios in one passing run: 2,288 assertions, 184 captures, zero runtime errors**.
Receipts: `artifacts/iteration22-combined/managed-fixed`, `headless`, `package`,
and `graphical/playtest/20261023T182011.666245Z-all`. Actual lobby/copy confirmation,
ghost return and setup captures were reviewed.

Integration exposed a real short-input problem: a press and release delivered in
one server step overwrote each other before simulation. A deterministic authority
regression first failed on a batched bomb tap, then passed for bomb and kick-stop.
Humans now retain up to 16 action transitions, consume one per tick with the newest
movement axes, and clear the queue on disconnect/round/respawn resets. The network
stop test also uses the temple's clear row, avoiding random nearby cover that can
stop a bomb before a round trip completes. Its brief Stop tap is observed by a
second client, including stationary X/Z afterward. The failed first merged network
receipt is retained under `artifacts/iteration22-combined/managed`.

The performance-only change was measured separately against the v0.21 baseline;
see [server performance](server-performance.md). Those same-state comparisons must
not be confused with the intentional gameplay changes in this combined version.
[Verification 40003769404](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40003769404)
and [automatic publication 40004810095](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/40004810095)
succeeded for merge `89d90a8082e7a091fad1f5318eff94e543336bf5`.
The [v0.22.0 release](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.22.0)
was downloaded and independently checked against its signed manifest and app/server
inventories. DiveMac runs that exact verified CI server; its complete real network
smoke passed in **81.9 seconds**, including queued Stop and chosen/blank names.

The actual installed v0.21 updater then fetched the public v0.22 release, verified
it, replaced the app and confirmed a healthy relaunch. All **217 installed files**
match the published archive and strict signature verification passed. The published
app passed the feature journey (**36 checks / 5 captures**) and real DiveMac network
journey (**32 checks / 2 captures**), with zero runtime errors. Receipts are under
`artifacts/iteration22-combined/published` and `real-update`. The current ZIP is also
in Downloads. SHA-256: `a583fff7dc1752c4bf571f419c7ea8bea5d14e2acae2a6fa702af6014e571bc7`.

A fresh production 3-human/3-CPU sample averaged **7.5 KB snapshots / 0.322 MB/s
aggregate snapshot traffic**, versus roughly **26 KB / 1.07 MB/s** in the clean
baseline probe. These different-seed live samples are descriptive; the controlled
performance-only comparison established the byte/allocation reduction separately.
Rare delivery jitter remains possible; it is not represented as eliminated.

# Party-polish source verification before integration — 2026-10-23

Implemented lobby Copy code with clipboard confirmation; explicit name editing and
saved name/server URL; chosen names on the character and HUD with seat fallback;
first-to-two wins and an explicit 1:00 normal + 1:00 sudden-death default; immediate
water rise; water/void ghost returns to dry ground; a sealed rear temple passage;
and a separate kick-stop command (O / period / right shoulder).

The original [Nintendo manual](https://manuals.plus/m/a8e88edc86a9ce47e982bda2351d4c7d9fe8c079505b31257b5768b4c5e9907e)
confirms N64 R stops a kicked bomb. The product keeps keyboard R as a remote alias,
uses controller R/RB/R1 for stop, retains timed fuses and continues gravity when
stopping an airborne kick. This is a project mapping, not an exact physics claim.

The bomb report reproduced at four mirrored diagonal courtyard stair entries.
The center had descended slightly while its trailing radius still overlapped the
upper floor; the next rolling sweep treated that existing overlap as an uphill
wall. Allowing only shrinking existing overlap fixes it without weakening pillars,
new uphill contacts or placement. The exhaustive fixture covers **789** downhill
cardinal/diagonal edge and alignment cases on exact pyramid terrain, with cover
removed to isolate geometry. A native journey also kicks across a real stair corner.
Water casualties previously became ghosts at the water plane and were eliminated
again on the next movement tick. They now return to clear dry land and stay on it.
Ghosts remain disabled during sudden death and when the room disables comeback.

Managed validation passed **947 gameplay cases, 143 client checks, 52 AI checks,
19 audio checks, 36 AI soak scenarios and real HTTP/WebSocket smoke**, against the
staged Release server: `artifacts/qa/party-polish-managed-final/summary.json`.
The focused native feature journey passed **36 assertions / 5 captures**, and the
controller journey passed **767 assertions / 13 captures**, both with zero runtime
errors. Receipts: `artifacts/playtest/20261023T171231.458679Z-party-polish` and
`artifacts/playtest/20261023T173434.663953Z-controllers`.

Final headless core passed **895 assertions**, zero runtime errors
(`artifacts/qa/party-polish-headless`). All **34** windowed catalog scenarios have
passing completed-leaf coverage: the full run in `artifacts/qa/party-polish-graphical-complete`
completed 33 scenarios before the new network-name assertion mistakenly used a
local-player lookup. After correcting that helper, the separate native network
journey passed **32 assertions / 2 captures**, including actual clipboard content,
chosen-name meshes and HUD text. The same owned server then passed the expanded
2–8-client smoke, including a queued brief Stop tap observed by the other client
and an empty-name guest becoming P1. Receipt: `artifacts/qa/party-polish-network`.
The full-run receipt remains failed; composed completed-leaf coverage is recorded
explicitly in `artifacts/qa/party-polish-windowed-coverage.json`, with no missing
catalog leaves. Reviewed actual online, setup, ghost, diagonal-kick, lobby and
network gameplay captures. Before/fixed ledge receipts are retained in
`artifacts/qa/party-polish-repro`.

The first UI test incorrectly assigned server text programmatically (Godot does
not emit TextChanged for that); the corrected test types through native input.
Visual review corrected clipped timing copy and badges overlapping names.
The full suite caught and corrected a disabled Copy code button taking controller
focus, plus old win-target expectations. Earlier failed receipts are retained.
Performance-task changes were moved into an independent checkout before final
verification; they are not included here. No installed app, release or external
server is changed by this source verification. Controller evidence is synthetic,
not a fresh physical-device observation.

# v0.21.0: persistent parties, player settings and signed updates — 2026-10-23

Private rooms now wait for an authenticated leader's Start game command, including
solo-host rooms with CPUs. A completed match returns all connected players to the
same room/code after results; the next match also needs the leader to start it.
Disconnect transfers leadership. Esc/Start opens a game menu; local authority
pauses, while online authority continues with neutral local inputs. Settings saves
volume, vibration (off by default) and automatic update checks (on by default).

| Check | Result |
|---|---|
| Gameplay / client / AI / audio | **152 / 139 / 52 / 19** checks passed |
| AI soak | **36 scenarios**, longest eligible safe idle 1.63 seconds |
| Staged server HTTP/WebSocket | Full smoke passed, including eight production party clients, manual start, same-room results/rematch and leader transfer |
| Headless core / bundled smoke | **895 / 258 assertions**, zero runtime errors |
| Full rebuilt export | **2,245 assertions, 179 captures**, zero runtime errors |
| Actual DiveMac Docker route | Full network smoke passed in **75.0 seconds**; installed native journey **27 assertions, 2 captures**, zero runtime errors |
| macOS updater integration | Real app handoff and successful launch passed; a deliberately broken signed executable restored and relaunched the previous app |
| Publication tooling | Public contracts, signature/download boundaries, promotion guards and actionlint passed |

Final receipts: `artifacts/iteration21-delivery/`; updater installation/rollback:
`artifacts/iteration21-party/update-integration`. The installed v0.21.0/build22
matches all 217 validated export files, passes strict signature verification,
and Launch Services smoke produced 58 snapshots with zero stderr. A fresh ZIP is
also in Downloads for the one-time upgrade from pre-updater builds.

The initial authority regression failed because a solo room with bots generated
state without a leader command. The first full GUI run exposed an obsolete test
expecting the lobby's sole Leave button to retain focus; the lobby now also has
Settings. The updated check verifies real analog navigation to Settings, and the
complete exported run above passed. Earlier receipts remain under
`artifacts/iteration21-party/`.

Vibration tests cover disabled-by-default behavior, saved configuration, backend
routing and one pulse per accepted event, not fresh physical motor observation.
The updater fixture verifies signatures, archive checks and the production
installer in isolated locations; it is not evidence of a published GitHub release.
The user authorized publishing v0.21 and enabling signed releases after successful
trusted main verification. The public release workflow is gated by those checks;
its hosted run and published assets are separate from the local receipts above.

The public release is now [v0.21.0](https://github.com/MCMike0399/bomberman-64-multiplayer/releases/tag/v0.21.0), built from `c9febec6df5a396b2ca923d4a060c102a0c80744`.
[Verification 39982931556](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/39982931556)
passed public, managed/network, headless and clean Apple Silicon packaging; the
optional self-hosted Metal job stayed disabled. [Automatic publication 39983991742](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/39983991742)
signed and published the checked artifacts. The downloaded release's signature,
app hash, identity/source metadata and server inventory were independently verified.
The production updater discovered v0.21 from v0.20 through the real public feed,
verified/downloaded it, and correctly offered nothing to an already-current v0.21.

The canonical installed app and Downloads ZIP were then replaced with the exact
published CI artifact (all 217 files matched; strict signature passed). That build
passed Launch Services smoke with **57 snapshots**, the real DiveMac network
journey with **27 assertions**, and settings/menu/haptic routing with **35
assertions**, all without runtime errors. The published ZIP SHA-256 is
`e96fba1ff14652dda02841d336d4046a127ed9d2c88459ca301343b416135058`.
Receipts: `artifacts/iteration21-delivery/published`. Future new-version main builds
publish automatically only after the required verification gates pass.

# v0.20.0: gripping cartoon scamper — 2026-10-23

The walk was rebuilt after the user again found it stiff and cheap-looking; see [iteration twenty](history/iteration20-walking.md). The new movement check reproduced planted-boot skating at **.948** of body speed before the change (`artifacts/iteration20-walk-red`); the rebuilt gait measures **.04–.08** across 30/60/120 FPS. Gameplay rules, speed, collision, networking and controls are unchanged.

| Check | Result |
|---|---|
| Movement (source) | **69 assertions**, including skating, hidden tuck/slide, antenna follow-through |
| Recorded `walk-feel` (source) | **52 assertions**, side/three-quarter/battle camera, frames inspected |
| Full source graphical journey | **2,203 assertions, 177 captures**, zero runtime errors (`artifacts/iteration20-graphical`) |
| Bundled package smoke | **258 assertions**, zero runtime errors (`artifacts/iteration20-package`) |
| Full exported Mac journey | **2,202 assertions, 177 captures**, 32 scenarios, zero runtime errors (`artifacts/iteration20-exported-graphical/playtest/20261023T144212.754142Z-all`) |

The installed **v0.20.0** (build 21) app matches all **217** tested export files, passes strict signature verification, and produced **57 gameplay snapshots** with zero stderr in Launch Services smoke. Identity-checked cleanup removed the v0.19.1 backup and the export, leaving only `~/Applications/Blast Circuit.app`. Receipts: `artifacts/iteration20-install`. Before/after clip: `artifacts/iteration20-walk-compare.mp4`. The new walk is mechanically verified, not yet approved by the user.

# v0.19.1: adjacent Switch B charging — 2026-10-23

The user's physical Switch 2 follow-up found Y+A still uncomfortable. Printed **B** is now an additional primary/bomb input: hold **Y** and tap **B** to ready/pump, then release Y to throw. A remains available, X remains remote detonation, and menu B remains Back. Both held-button sampling and short-tap buffering recognize the alias. HUD hints, Controls, and the README teach the new combination.

The rebuilt exported app passed **764 controller assertions with 13 captures and zero runtime errors**, including Y+B creation, held B pumping once, a sub-frame B pump, A compatibility, X remaining remote-only, release-Y flight, and neutral arming. Receipt: `artifacts/iteration19-b-charge-controls/20261023T141935.379905Z-controllers`. Package/headless smoke passed **248 assertions** in `artifacts/iteration19-b-charge-package`. The Y+B gameplay capture and Controls screen were visually inspected. This is synthetic native-path verification, not a new physical-controller observation. Simulation, networking and other controller-family mappings are unchanged by this follow-up.

The installed **v0.19.1** app matches all **217** tested export files, passes strict signature verification, and produced **58 gameplay snapshots** with zero stderr in Launch Services smoke. Identity-checked cleanup leaves only the canonical installed app. Installation receipts: `artifacts/iteration19-b-charge-install`.

## Iteration nineteen: controller carry, cursor aiming and blast-vulnerable knockdowns — 2026-10-23

| Check | Result |
|---|---|
| Gameplay / client / AI / audio | **139 / 123 / 52 / 19** checks passed |
| AI soak | **36 scenarios**, longest eligible safe idle 1.63 seconds |
| Real HTTP/WebSocket smoke | Passed against the exact newly staged Release server, including retained cursor aim |
| Source headless core | **885 assertions**, zero runtime errors |
| Full exported Mac journey | **2,184 assertions, 176 captures**, zero runtime errors, 169.696 seconds |
| Final exported controller follow-up | **756 assertions, 12 captures**, zero runtime errors |
| Final bundled package smoke | **248 assertions**, zero runtime errors |
| Public contracts | Passed, including process cleanup and bundle identity checks |

The complete exported run is `artifacts/iteration19-delivery-graphical/playtest/20261023T134026.118677Z-all`. Its controller, aim-input and reticle trials all completed on their first attempts. Visual review then caught one stale B-carry label in the Controls panel. Only that panel's static/live label copy changed afterward. The rebuilt final export passed `artifacts/iteration19-final-package` and the full controller scenario at `artifacts/iteration19-final-controls/20261023T134407.112609Z-controllers`, also with no focus retries. The complete gameplay suite is explicitly the run before that narrow panel-copy correction.

The first graphical attempt exhausted its real-focus retries; the next completed input checks but exposed a stale reticle test that still pressed S to shorten a throw. The test now uses W to move a south-facing cursor inward and stops on accepted range, preserving its obstructed-warning assertion. A separate 40-check reticle run and the complete run above pass. Earlier failures remain under `iteration19-exported-graphical*`; they are not counted as successful runs. A public-profile process test initially encountered sandbox-denied `ps`; the final unsandboxed profile passed. Managed/source/package/public receipts use the corresponding `iteration19-*` directories.

The new controller recipe promotes **L/LB/L1 carry**, with **Y/X/Square** face alternatives for Switch/Xbox/PlayStation. Hold **ZR/RT/R2** and steer the target with either stick or D-pad. Keyboard retains **J bomb, K carry, L aim, I remote**; L + WASD moves the target in arena directions. Both input families share a 6-cell/second cap and fine-start ramp. The 0–9-cell range lets the cursor cross through the carrier; close self-lobs retain their actual hit risk. There is no target lock. The [research note](history/iteration19-controls-research.md) compares three designs against primary sources and records the selected policy and limits.

A retained failing authority test reproduced a remote bomb knocking down a player, exploding beside them, and failing to kill despite overlap. `KnockDown` wrote the same timer checked by blast damage. Contact now uses an independent 0.35-second impact cooldown; blast damage still respects real heart/respawn protection. Grounded stunned players can be hit again after the cooldown. Tests cover normal and practice snipes, heart consumption without repeated lingering-blast damage, and chained falling-bomb knockdowns. The native `grapple` journey collects a real remote pickup, kicks its bomb into another human seat, and detonates during impact flight; the death event and practice respawn are observed. Red/green logs remain in `artifacts/iteration19-regressions`.

The installed **v0.19.0** app matches all **217** files in the validated export, passes strict recursive signature verification, and completes Launch Services gameplay smoke with **58 snapshots** and zero stderr. `artifacts/iteration19-install` retains manifests, logs and cleanup receipts. Identity-checked cleanup removed the previous backup and the export; only `~/Applications/Blast Circuit.app` remains launchable in the scanned locations.

Updated Controls, keyboard aim, blocked-reticle and remote-snipe captures were visually reviewed. Controller events are synthetic, including Switch values through the production six-axis sampler; this does not certify fresh physical hardware behavior or human-rated comfort. The portable server was staged and tested on an owned ephemeral loopback listener. Existing external servers require the matching new build; this pass does not deploy them. Hosted CI evidence is separate from these local verification receipts.

## Iteration eighteen: coordinated walking and keyboard correction — 2026-10-21

| Check | Result |
|---|---|
| Whole-rig movement | **59 checks**, including body/shoulder/head motion at 30/60/120 FPS |
| Full exported Mac journey | **2,064 assertions, 172 captures, zero runtime errors** |
| Headless core / bundled package smoke | **840 / 247 assertions** passed |
| Final walking recording | **52 checks, 5 captures**, 608 decoded frames / 20.2667 seconds |
| Native reticle recording with new keys | **40 checks, 15 captures**, 413 decoded frames / 13.7667 seconds |
| Tooling | Public contracts pass, including six duplicate-app cleanup safety tests |

The full exported run is `artifacts/iteration18-final-graphical/playtest/20261022T022345.367662Z-all` (162.332 seconds including build/import). Reticle inputs lost real application focus twice; the existing bounded retry restarted whole trials and the third completed. Functional assertions were not selectively retried. A later visual review found that the new three-quarter *inspection camera* hid the actor behind the court wall. Only that harness camera was corrected; a fresh export/package smoke and focused 52-check walking recording verify the final view. Gameplay rendering, controls and motion are identical to the full passing run.

The body was moving, but too subtly to carry the gait. A new whole-body regression failed on .024-unit lateral travel before the change. A waist pivot now separates shoulder follow-through from hip motion; opposite arms share the foot phrasing, the head counterbalances, and the stride cadence slows while player speed remains unchanged. Head proportions and fixed short legs remain intact. [Measured bounds, rig details and limits](history/iteration18-walking.md).

Keyboard controls are **J bomb, K carry, L aim, I remote**, with Shift/R aliases. Native checks verify K+J pickup, K+L simultaneous hold/aim, release-L retention, and release-K throw. Space has no gameplay action. The reticle has no new labels. Controller mappings and second-keyboard controls are unchanged; synthetic tests do not certify fresh physical-controller behavior.

The final [walking clip](videos/walk-personality.mp4) contains 397 frames / 13.2333 seconds at 1×, 1280×800/30 FPS. Source `iteration18-final-walk-clear/20261022T022833.287351Z-walk-feel` segments are [199,340) side, [344,472) three-quarter, and [476,604) normal battle camera. Every section was decoded and visually inspected; actor movement comes from ordinary inputs. The full [reticle clip](videos/throw-reticle.mp4) comes from `iteration18-reticle-video/20261022T022900.857695Z-reticle` and distinguishes normal match actions, separate renderer contracts and actual Results cleanup. Screenshots and controls in README were refreshed.

The installed v0.18.0 app matches all 217 export files and passes strict signature verification. Duplicate app bundles are removed only after installation and launch verification, using exact identity and payload checks; ZIPs, receipts and unrelated applications are preserved. Eight duplicate bundles were removed; the final filesystem inventory and Spotlight both report only `~/Applications/Blast Circuit.app`. Its Launch Services gameplay smoke produced 58 snapshots and zero stderr. Two renamed backups had no Launch Services registration; that explicit missing-entry case is now handled and tested, while unrelated errors stop deletion. Final cleanup evidence is retained under `artifacts/iteration18-install`. Hosted checks are verified after push; local Metal evidence remains separate from the intentionally disabled hosted GPU lane.

## Iteration seventeen baseline — 2026-10-21
| Check | Result |
|---|---|
| Gameplay / client / AI / audio | **136 / 118 / 52 / 19** checks passed |
| AI long-match matrix | **36 scenarios**, longest eligible safe idle 1.63 seconds |
| Exact staged server and real HTTP/WebSocket smoke | Passed, **51.8 seconds**, including two-client aim; portable server packaged |
| Full exported Mac regression | **2,028 assertions, 171 captures, zero runtime errors**, 105.096 seconds including build/import |
| Headless core / bundled package smoke | **828 / 235 assertions** passed |
| Exported text-free reticle recording | **40 checks, 15 captures**, 406 decoded frames at 30 FPS |
| Exported walking recording | **36 checks, 4 captures**, 473 decoded frames at 30 FPS |
| Installed app | **v0.17.0**, all 217 files match export, strict signature and Launch Services smoke passed |

The final full run is `artifacts/iteration17-final-graphical/playtest/20261022T001243.090587Z-all`. It exercises the exported app with an owned ephemeral local server, not an old running developer server. Managed, public, headless and package receipts are under their corresponding `artifacts/iteration17-final-*` folders. No new physical-controller certification is inferred from synthetic input events. The installed app produced 57 gameplay snapshots and zero stderr. The matching project-owned localhost server was refreshed; external servers were not changed.

The missing reticle was reproduced in a normal local Sunken Temple match with a bomb overhead. Cover produced an `Obstructed` endpoint, but the old renderer only showed a landing marker. Safe endpoints now have an outlined ring; blocked/unsafe endpoints an X; offscreen endpoints an edge arrow. There are **no reticle text labels**. A second regression ends a real duel while its winner still carries a bomb and verifies that Results clears the overlay. [Diagnosis and checks](history/iteration17-reticle.md).

Keyboard play uses WASD + Space carry, J bomb/pump, K aim and L remote; Shift/R remain aliases. Native input checks confirm that K cannot also carry/release a bomb. [Observed Persona 5 Royal PC UI and design limits](history/iteration17-keyboard-research.md).

Walking retains short fixed legs and approved head proportions. The old return curve exceeded intended reach by 40% and compressed almost an entire body drop into one 30 FPS frame. Bounded eased reaches and a symmetric bounce reduce actual maximum leg angle from .671 to .480 radians and maximum per-frame body-Y change from .0240 to .0139, with smaller glove/shoulder swings. Measurements establish continuity, not subjective charm. The [new walking clip](videos/walk-personality.mp4) is 269 frames / 8.9667 seconds at 1×: 4.7 seconds with an inspection camera, then 4.2667 seconds with the normal battle camera. Source is `iteration17-final-walk-video/20261022T001628.599125Z-walk-feel`; selected source frames are [196,337) and [341,469). Both segments were decoded and visually inspected.

The [text-free reticle recording](videos/throw-reticle.mp4) is the full 406-frame / 13.5333-second export from `iteration17-final-reticle-video/20261022T001520.532290Z-reticle`. It contains normal local keyboard play, explicitly separate renderer contracts, and an ordinary duel ending while carrying. It is not a performance benchmark. README screenshots were refreshed from the final exported run, including model angles, current controls, temple, enlarged pickup icon and clean reticle.

Loot now has balanced nearby temple cover, an opening fire/bomb reward per spawn area and a 60% later drop chance. Pickup symbols scale 1.30× while plates stay unchanged. The native `loot-opening` journey uses ordinary movement, placement, fuse, blast survival and collection; it verifies inventory and model removal without editing actor state.

AI tests reproduced both reached-goal loitering and refusal to take a necessary ramp detour. In matched stock-Pyramid Medium seed64, pressure rose 4→7 over 30 seconds and longest gap fell 12.27→6.93 seconds with no bot death. Other seeds/difficulties vary; normalized soak pressure rose 1.83% overall, 1.20% Medium, 26.47% Hard, while Easy fell 14.51%. No speed, inventory, cooldown or escape-safety advantage was added. [Fixture definitions, measured tables and limits](../tests/Bomber.Ai.Tests/README.md).

Local Mac signing remains ad-hoc. Hosted graphical CI remains intentionally disabled; local Metal captures supply that evidence. Hosted verification for this commit is checked after push, separately from these local receipts.

## Iteration sixteen baseline — 2026-10-21
| Check | Result |
|---|---|
| Gameplay / client / AI / audio | **134 / 118 / 36 / 19** checks passed |
| AI long-match matrix | **36 scenarios** passed |
| Published server and real network | Existing 2–8-player/reconnect/bot smoke plus two-client precision aim passed (51.7 seconds); exact staged server packaged |
| Final exported Mac regression | **1,928 assertions, 153 captures**, zero runtime errors (134.078 seconds) |
| Exported package smoke | **218 assertions**, headless bundled-asset/motion/throw checks |
| Focused native aim input | **103 assertions, four captures**, actual keyboard and canonical controller paths |
| Compact-leg motion | **45 assertions**, including fixed limb length, hip attachment and continuity at multiple sampling rates |
| Normal-speed aim recording | **32 assertions, seven captures**, 335 decoded frames at 30 FPS |

The full exported run is `artifacts/iteration16-verified-all/playtest/20261021T222206.448549Z-all`. A subsequent direction review found right/left aiming mirrored on the stage; a new all-cardinal regression reproduced it, and right now turns clockwise. The correction was verified with 134 game checks, 103 native input checks, real network aim/server tests and a rebuilt exported-app smoke/aim recording. The earlier full UI suite was not represented as a new run after that narrow correction. Its complete controller attempt passed first time with **zero focus retries**. Package evidence is `artifacts/iteration16-direction-package`; managed/server delivery evidence is `artifacts/iteration16-direction-managed`. The preceding core-headless run (`artifacts/iteration16-headless3`) passed 783 assertions; later test-only snapshot waits add explicit accepted-state checks, and the final exported suite above exercises them. No fresh physical-controller certification is inferred from synthetic events.

The user rejected the extending white legs. A regression measured 2.49× stem extension and a .27-unit hip gap in the prior animation. The final legs retain fixed length and hip attachment; boot pitch/reach/recovery are continuous. The suit is about 8% slimmer while helmet, gloves and boot sizes preserve the chibi silhouette. [Inspected official renders, original references and actual measurements](history/iteration16-character.md).

Space now holds a bomb, J places/pumps and Shift enters precision aim; controller right triggers provide the same mode. Native Switch 2 polling was found to omit trigger axes despite synthetic events passing. It now samples all six canonical SDL axes, with a regression through the same sampling/publication code. P2 prompt detection and small-stick movement with ignored Aim were also corrected. [Original control evidence](history/iteration16-controls-research.md), [authority and fairness rules](history/iteration16-aim.md).

Static throw prediction and authority now share swept terrain/cover collision, actual water height, perched landings and support-loss gravity. A native regression caught a trailing-shore collision that incorrectly stopped a bomb leaving land; it now descends into water while forward walls still block. Another earlier test assumed two render frames guaranteed two fresh authoritative updates. The recorded nudge was a valid one-degree input; the final test waits for accepted state changes instead of asserting that timing assumption. Failed runs remain in ignored artifacts rather than being relabeled as success.

Native popup readiness now waits for actual visibility/item focus without setting either. Earlier combined runs observed an initially unfocused popup or application focus interruption; focused popup/navigation checks and the final full suite pass. The Mac app remains locally ad-hoc signed; native Metal evidence here is local, with the optional hosted graphical lane still disabled. No external server deployment or notarization is claimed.

The installed v0.16.0 app matches the tested export byte-for-byte, passes strict recursive signature verification, and completed a windowed Launch Services gameplay smoke. The project-owned localhost server was rebuilt/restarted with the matching aim protocol. Remote servers were not modified.

## Iteration fifteen baseline — 2026-10-21

| Check | Result |
|---|---|
| Gameplay / client / AI / audio | **113 / 95 / 36 / 19** checks passed |
| AI long-match matrix | **36 scenarios**, positive activity and bounded idle validated |
| Portable Release server | Real HTTP/WebSocket smoke against the exact staged delivery passed; ZIP and file manifest verified |
| Full exported Mac regression | **1,787 assertions, 142 captures**, zero runtime errors; complete controller attempt passed after two logged focus interruptions |
| Headless core | **746 assertions**, no graphical claim |
| Final softly oval model | **13 assertions, five actual captures**, zero runtime errors |
| Final exported package smoke | **178 assertions**, bundled assets, movement and carry/throw checked headlessly |
| Tooling contracts | **40 tests** across runner, QA, CI and release validation; both workflows lint clean |

The final full exported run is `artifacts/iteration15-trot-final-all/playtest/20261021T163253.260940Z-all` (121.502 seconds), including the cartoon trot and the user's slightly shorter, softly oval helmet. Model screenshots in the README were refreshed from this final app. Headless core evidence is `artifacts/iteration15-trot-headless`; package evidence is `artifacts/iteration15-trot-package2`; managed delivery evidence is `artifacts/iteration15-managed-rewritten-pin`. Focused final exported checks also passed: kick physics 79 assertions/11 captures, charge/aim 105/seven and presentation 39/11.

The user rejected the earlier careful walk as robotic. The final cartoon trot uses short planted pushes, gathered boot arcs, brief flight, coordinated body spring and glove follow-through. Geometry and motion retain separate controls. [Original-video observations, tuning and actual movement witness](history/iteration15-walk.md).

Two carry failures were reproduced: low neutral launch speed dropped a thrown charged bomb onto its owner, and mismatched launch height made the rendered bomb dip toward the helmet immediately after release. Shared authority/preview math now gives a decisive neutral throw, charge-dependent reach and a hand-height launch. No self-hit immunity was added. Static local aiming distinguishes safe landings from water/void removal; dynamic actors can interrupt the prediction. Final focused native evidence has **105 assertions and seven captures**. [Red/green evidence and boundaries](history/iteration15-charge.md).

The harness now shares a catalog between Python and C#, requires exact completed scenario coverage and catalog hashes, validates real captures, records periodic progress, and emits JSON/JUnit failure receipts. [Asset audit](asset-audit.md) covers fonts, original model/material geometry and visible UI bounds. The canonical [QA/CI profiles](ci.md) own isolated server processes and publish separate tested client/server artifacts; public PR checks never receive kernel access. Native Metal CI remains disabled pending an isolated graphical runner; the local Metal run above is the graphical evidence.

Earlier failed runs remain retained. One roster assertion sampled two near-identical points in an active stride; it now measures a complete pose excursion. Other runs lost native focus to foreground applications while measuring held controller input. The harness now restarts only an explicitly interrupted controller scenario, with a three-attempt cap, fresh inputs/session, and logged discarded attempts. Functional failures are not retried; production focus safety and its intentional focus-loss tests remain intact. The final full run recovered from **two logged focus interruptions**, then completed an entire valid controller attempt. Invalid partial attempts do not count toward the passing assertion receipt. [Controller diagnosis](history/iteration15-controller-focus.md).

The final v0.15.0 app is installed at `~/Applications/Blast Circuit.app`, matches the tested export byte-for-byte, and passes strict recursive signature verification. Launch Services gameplay smoke passed. This remains an ad-hoc signed development app; no notarization, fresh physical-controller session, external server deployment or measured Game Mode gain is claimed.

## Prior interface style pass — 2026-10-21


This pass replaces the 2D interface layer: the Godot fallback font, glyph arrows and ad hoc panels give way to bundled Dela Gothic One and M PLUS Rounded 1c (OFL, Latin subsets) and a shared stamped-key style. It also adds drawn icons, keycap input prompts, a fuse-clock round timer and participant tokens. Simulation, networking protocol and input routing are unchanged; the HUD additionally reads the existing `roundSeconds` and `winsTarget` fields from stage snapshots.

| Check | Result |
|---|---|
| Game build | Zero warnings/errors |
| Gameplay integration | 104 checks passed |
| Client/session/input | 95 checks passed |
| AI behavior | 36 checks passed |
| Audio | 19 checks passed |
| Full windowed source regression, `--start-server --scenario all --timeout 600` | **1,575 assertions, 131 captures**, zero runtime errors (112.9 seconds) |

The passing run is `artifacts/playtest/20261021T143630.905825Z-all`. Harness label checks were updated for the new copy (Title Case buttons, "Start Battle", "Battle begins in", "Medium"); they still locate the same native controls and assert the same behavior. Two earlier full runs did not pass. One missed a single synthetic mouse release on the roster Back button at 1280×800 immediately after a fresh build; the same menu scenario then passed five consecutive standalone runs and the later full run. The other hit the runner's default 120-second wall clock while the network step was still passing; the suite now takes about 113 seconds, so a longer `--timeout` is advisable. README gallery images for menus, roster, setup, room settings, controls, results, difficulty selection, AI matches, flooding and the eight-player HUD were refreshed from the passing run.

## Iteration thirteen baseline — 2026-10-21

| Check | Result |
|---|---|
| Targeted AI behavior, recovery and fairness policy | **36 checks passed**, including five navigation regressions, tactical difficulty choices, all-level open-arena pressure, and moving-remote safety |
| Long-match AI matrix | **36 scenarios + four starting-state/alias fairness checks passed** across three maps, three levels, two bot counts and two seeds |
| Gameplay integration | 104 checks passed |
| Client/session/input | 95 checks passed |
| Full standalone Mac regression | **1,575 assertions, 131 captures**, zero runtime errors or capture fallbacks |
| Recorded standalone AI matches | 13 assertions, nine captures, full MP4 decode passed |
| Independent HTTP/WebSocket networking | 2–8 humans and one human + seven server bots passed (43.3 seconds) |
| Installed app | v0.13.0; strict signature, export equality and Launch Services gameplay smoke passed |

The final full standalone run is `artifacts/iteration13/final/20261021T133414.618134Z-all`, 136.754 seconds including startup. It uses windowed QA, the self-contained app and the rebuilt project-owned localhost authority. A source integration run also passed. The first full run exposed a harness assumption: a popup could already hover its last item after earlier mouse tests, so Down/S could not move farther. The corrected test reaches the first item using actual W presses before checking S and W, preserving native routing rather than setting focus state directly.

The initial AI matrix reproduced long standstills in 30 of 36 scenarios. The final same matrix had none of its 12-second safe-exit liveness violations: longest eligible standstill with a safe exit was 1.87 seconds, compared with 85.03 seconds in the initial measurement; longest continuously blocked movement command was 0.10 seconds. It covers 3,172 simulated seconds, 54 completed rounds, 1,953 bombs, 734 visible opponent-pressure opportunities and 436 pickups. These are bounded seeded observations, not a guarantee for every layout or a human fun score. [Measurement definitions and test commands](../tests/Bomber.Ai.Tests/README.md).

All three difficulties now produce actual opponent-threatening bombs and explosions in a 30-second open-arena fixture. This initially failed for Easy, whose wide preferred spacing could otherwise persist forever. Same-fixture tests separately distinguish cautious spacing, contested dead-end avoidance and Medium-versus-Hard route choices; changing reaction timing alone would not satisfy those checks. Starting terrain, spawns, inventory and physics remain equal. The legacy `normal` setting is deterministic-equivalent to Medium.

The final recording is `artifacts/iteration13/video-final/20261021T133736.826927Z-ai-play`: 2,037 frames / 67.9 seconds, 1280×800, 30 FPS with game audio. It runs three real matches with a stationary human observer and captures ordinary CPU movement, bombing, blasts and outcomes. The public [AI difficulty comparison](videos/ai-difficulties.mp4) cuts six seconds from each match at 1× speed (source starts 7.567, 29.667 and 51.767 seconds), adds explicitly labeled QA difficulty captions, and includes three chapters. It is about 18 seconds long. Every clip was decoded and inspected across its opening, action and ending frames; no actor states were edited or gameplay frames fabricated. Fixed-step recording is not a real-time GPU performance claim.

A separate nine-run Release CPU benchmark observed per-run p95 active-tick times of 0.102–0.378 ms and a largest single tick of 4.666 ms on Apple M5 Pro. These simulation-only local measurements exclude networking and rendering and do not establish fleet capacity. The warmed-search regression retains zero allocations over 1,000 decisions.

WASD testing covers main-menu focus, setup navigation, difficulty selection, roster popups, Results actions and ordinary text entry. Arrow keys remain usable. No new physical-controller session is claimed. The installed app matches the tested export byte-for-byte, passes strict recursive signature validation and reached 118 gameplay snapshots through Launch Services with zero stderr. Local ad-hoc signing, production-deployment and Game Mode boundaries remain unchanged.

[AI architecture and navigation diagnosis](history/iteration13-ai.md), [harness recording](../tools/playtest/README.md).

## Iteration twelve baseline — 2026-10-20


| Check | Result |
|---|---|
| Gameplay integration | **104 checks passed**, including seven placement/departure and four exclusive-mode regressions |
| Client/session/input | 93 checks passed |
| AI | 21 checks passed, including six stock-map combat outcomes and near-foot placement proximity |
| Full standalone Mac regression | **1,545 assertions, 120 captures**, zero runtime errors or capture fallbacks |
| Final standalone placement recording | 19 assertions, four captures, full MP4 decode passed |
| Independent HTTP/WebSocket networking | 2–8 humans and one human + seven server bots passed (43.5 seconds) |
| Installed app | v0.12.0; strict signature verification, export comparison and Launch Services gameplay smoke passed |

The final full run is `artifacts/iteration12-final/20261021T043748.523851Z-all`, 62.230 seconds including startup, windowed, using the self-contained app and rebuilt localhost authority. It preserves all earlier gameplay, controller, menus, camera, blast, flood, ghost and network coverage. The test durations are local observations, not performance guarantees.

Two separate placement failures were reproduced and fixed. A valid fractional position on empty flat ground was rejected by the old far-forward footprint/connectivity check. Separately, the full controller suite exposed a moving A hold retrieving the bomb from behind; a regression then reproduced that behavior before movement was made to cancel the fresh-bomb auto-lift candidate. Stationary hold/lift, deliberate second-A kick, normal leave-and-return contact kicks, fuse timing and finite capacity remain verified. Genuine capacity/space rejection now has a visible cue.

The camera's measured temple width at 1280×800 grows from 55.94% in the final v0.11.0 run to 63.51%, while the new framing checks cover full 2.1-unit player headroom and actual pillar crowns at two window aspects on all three maps. Default bombs are 22% larger and pickups 20% larger. Following the user's oversized-maximum feedback, pump growth is reduced: measured target scales 1.5398, 1.8598, and 2.1798 for three stages at base fire, with a 2.3 target cap. Blast strength is unchanged. Real captures confirm the blue remote shell and green indicators after walking clear, exclusive modes, and the smaller fully pumped silhouette.

The final placement movie is `artifacts/iteration12-video-final/20261021T043939.632698Z-placement`: 298 frames / 9.933 seconds, 1280×800 at 30 FPS with original game audio. The public [near-foot placement clip](videos/near-foot-placement.mp4) starts at 4.933 seconds and lasts 1.567 seconds at 1× speed. It is actual rendered gameplay with a temporary inspection camera and ordinary positioning inputs, followed by real engine keyboard and synthetic Switch bridge events. No actor state was rewritten and no frames were generated. The first drop, departure and stationary trail were inspected across extracted frames; the complete MP4 and short clip decoded successfully. Original reference footage remains ignored. Fixed-step recording is not a real-time frame-rate or physical-controller test.

The installed app matches the export byte-for-byte. Launch Services smoke reached 117 gameplay snapshots with zero stderr output.

An additional final-app scripted run, `20261021T044207.082914Z-script`, passed four checks and captured an unobscured blue remote after the player walked away. The source visual runs verified all maps/aspects, item collection and capped pumping before final export. The earlier full-run controller failure and red test artifacts are retained locally rather than overwritten as success.

[Original-game placement, remote color and the unresolved equal-power red-radius question](history/iteration12-bombs-research.md). Mode exclusivity is the user's requested rule. No extra red radius multiplier was inferred from uncontrolled footage. No new physical-controller session, external deployment, notarization or Game Mode gain is claimed.

## Iteration eleven baseline — 2026-10-20


| Check | Result |
|---|---|
| Gameplay integration | **93 checks passed**: 11 new terrain-travel, 5 kick timing/short-impact and 5 shoreline cases |
| Client/session/input | 93 checks passed |
| AI | 21 checks passed, including actual combat outcomes |
| Full standalone Mac regression | **1,524 assertions, 115 captures**, zero runtime errors or capture fallbacks |
| Recorded standalone kick/impact/terrain scenario | 79 assertions, 11 captures, zero runtime errors; complete MP4 decode passed |
| Independent HTTP/WebSocket networking | 2–8 humans and one human + seven server bots passed (43.4 seconds) |
| Installed app | v0.11.0; strict signature check, export equality and Launch Services gameplay smoke passed |

The final full run is `artifacts/iteration11-final/20261021T001659.140575Z-all`, 97.855 seconds including startup. The app runs independently of the source project, windowed, against the rebuilt project-owned localhost server. The earlier run failed when the old grapple witness started its carrier too far from the now-nearby victim to reach them before recovery. The final test starts the carrier closer and still requires ordinary movement, body clearance, accepted grab, escape and throw. No actor state is teleported or rewritten.

The final recorded run is `artifacts/iteration11-video-final/20261021T001910.741104Z-kick-physics`: 754 frames, 25.133 seconds, 1280×800, 30 FPS, original game audio. It uses a temporary inspection camera on the same actual stock-temple actors for the first hit and restores the battle camera afterward. The 1× [four-second kick/stumble clip](videos/kick-and-stumble.mp4) is cut from 10.633 seconds, with no timing changes, generated frames or reference-game assets. Its H.264/AAC output was fully decoded and its beginning, wind-up, strike, low hop, nearby landing and recovery inspected across extracted frames. Fixed-step Movie Maker capture verifies simulation/presentation, not real-time rendering throughput or input latency.

The actual hit measures a 0.301-unit rise and 1.10-unit horizontal displacement. The old impulse fails the bounded-stumble regression at 0.995 units of rise. A sustained kick now crosses the actual lower courtyard lip and resumes rolling on landing; unit-level ordinary-input cases also cover more than two seconds of unobstructed travel, repeated drops and full-radius corner collision. [Original-video observations versus project tuning](history/iteration11-kick-research.md).

The water regression reproduced death at height 0 while the visible plane was −1. The final stock-temple traversal checks dry radius grazing, a live falling actor between floor and water, and a death event exactly at the water plane. The full suite retains flooding, ordinary ledge descent, ghost interactions, normal/remote fuse semantics and controller mappings. This iteration did not require another physical-controller input session; existing physical observations remain distinct from synthetic input coverage.

The installed `~/Applications/Blast Circuit.app` matches the tested export byte-for-byte and passes strict recursive signature verification. Launch Services smoke reached 117 gameplay snapshots with zero stderr. The app remains locally ad-hoc signed; no notarization, external deployment or Game Mode performance claim is made. Menus and approved head geometry are unchanged.

## Iteration ten baseline — 2026-10-20


| Check | Result |
|---|---|
| Server and self-contained Mac export | Successful; server build zero warnings/errors |
| Gameplay integration | 72 checks passed, including eight bomb-impact/fuse and seven body-contact cases |
| Client/session/input | 93 checks passed |
| AI | 21 checks passed, including combat outcomes across all stages |
| Original synthesized audio | 19 cues validated for energy, bounded peaks, clean edges and caching |
| Full exported-app regression | **1,470 assertions, 109 captures**, zero runtime errors, zero capture fallbacks |
| Independent HTTP/WebSocket networking | 2–8 humans and one human + seven server bots passed (42.9 seconds) |
| Installed app | Version 0.10.0; strict signature check, byte-for-byte export comparison and macOS Launch Services gameplay smoke passed |

The final windowed standalone run is `artifacts/iteration10-final/20261020T225239.321415Z-all`, 65.325 seconds including startup. It runs the bundled executable without a source-project path against the rebuilt project-owned localhost server. Kick launch/impact/landing, normal corner fuse, remote command, body contact/yield/side escape, grabs, all earlier menu/controller/presentation flows and actual network gameplay passed. Selected real screenshots refresh the README gallery. Local test durations are not performance benchmarks.

The normal and pumped finite-fuse checks already passed before the fix. The reproduced indefinite-bomb defect was an orphaned remote after owner departure in a three-player match. New coverage separates that lifecycle from active remote command behavior, moving remote detonation, billiard transfer and full-radius wall sweeps. [Primary manual and inspected footage, diagnosis and tuning](history/iteration10-kick-research.md).

Controlled uneven snapshot arrival tests exercise the production interpolation helper at 30/60/120 FPS, plus stale arrival, starvation and discontinuity handling. Actual scene running/stop behavior also passes. The 100 ms visual buffer trades roughly 33 ms more delay than the earlier one-snapshot interpolation for smoother cadence. It is not client prediction and does not establish internet latency/loss tolerance.

Height-aware body tests cover head-on fairness, glancing contact, idle yielding, wall pressure/escape, eight-body crowds, separate heights and overlap repair. The visible scene checks also require real model separation. Grapple tests now wait for landing and walk to the displaced victim using ordinary input; they do not teleport it back to the previous fixture location.

The installed `~/Applications/Blast Circuit.app` matches the tested export. A separate macOS Launch Services smoke reached 118 gameplay snapshots with no stderr output, using Metal on Apple M5 Pro. The local ad-hoc signature is verified; no notarization, OS Game Mode boost, new physical-controller observation or production deployment is claimed. The approved head geometry and menus are unchanged in this iteration.

## Iteration nine baseline — 2026-10-20


| Check | Result |
|---|---|
| Game and exported app builds | Zero warnings/errors |
| Gameplay integration tests | 57 passed |
| Client/session tests | 93 passed |
| AI tests | 21 passed, including six real production matches requiring explosions, destroyed cover and drops |
| Full exported-app regression | **1,303 assertions, 95 captures**, zero runtime errors; one bounded redraw fallback |
| Final spherical-head export | 13 profile checks / 5 captures and 10 Results checks / 1 capture, zero runtime errors |
| Independent networking | 2–8 humans and one human + seven server bots passed (42.7 seconds) |

The full app run is `20261020T191040.273345Z-all`, 66.656 seconds locally. It covers all earlier flows plus primary-only charging, normal/remote detonation, continuous kick directions, rendered movement cadence, directed ledge falls, ghost riding/control/expiry, new Nintendo mapping, and the 3D Results theatre. Timing is a local test duration, not a performance guarantee.

After that full run, the user requested a more spherical head. Only model geometry was further refined: the final self-contained export passed `20261020T192454.987991Z-model-profile` and `20261020T192458.903369Z-results`. All five head views were visually inspected. Actual shell vertices satisfy the continuous ellipsoid shape, normals are finite/unit/outward, and the faceplate has real volume with nondegenerate outward triangles. The screenshot gallery uses the full gameplay run, with final head/Results closeups and the two main-menu views updated afterward. The final menu gallery run `20261020T193259.542675Z-script` passed three checks with two captures.

The movement regression demonstrated alternating .102/.198-cell rendered steps before interpolation (1.95 ratio), versus approximately .150/.150 afterward (1.000003 ratio) at the same authoritative speed and fixed 30-FPS sampling. Native bridge tests already preserved 360-degree axes; no unsupported native SDK diagnosis is claimed.

Physical Switch 2 USB capture `20261020T184756.285569Z-controller-observe` contains 20,737 reports, full-axis range and all 36 ten-degree direction bins, all four face buttons and both shoulders. The first capture contained only idle drift and is not claimed as physical movement coverage. A three-second held diagonal was not established by the physical trace; unchanged held-state coverage is synthetic. Printed Nintendo A/B/X actions and menu confirm/back are tested through the production per-device path.

Front placement uncovered a real bot regression: 265 placements but no explosions/destruction/drops in the fixed-seed temple witness. Front-aware placement and retreat now produce 31 placements, 30 explosions, 15 destroyed cover objects and seven drops. All three stock stages with three and seven bots pass outcome checks. The full combat harness also requires actual pickups and round completion; its assertion was retained.

The new role-popup default focus was verified in the full suite. Failed exploratory/early runs remain in ignored artifacts, including a later native mouse-resize interruption during a cosmetic screenshot pass. Final head-only validation does not claim a second full gameplay run. Normal windowed QA, transparent battle HUD, private kernel exclusion and local ad-hoc signing remain. Production deployment, adverse-network latency, physical DualSense and Game Mode performance gains remain unverified.

[Movement, bomb, ghost and AI implementation](history/iteration9-gameplay.md) · [Harness](../tools/playtest/README.md) · [Mac app](macos-app.md)

## Iteration eight baseline — 2026-10-20


| Check | Result |
|---|---|
| Game and server builds/export | Zero warnings/errors |
| Gameplay integration tests | 43 passed, including outgoing-kick, recovery, hold, throw and cleanup regressions |
| Client/input/session tests | 93 passed |
| AI behavior/determinism/allocation checks | 15 passed |
| Real independent server smoke | 2–8 humans and one human + seven bots passed (42.8 seconds) |
| Final exported-app full suite | **623 assertions, 81 captures**, zero runtime errors and zero capture fallbacks |
| Physical Switch 2 Pro USB | Both left-stick axes reached −1/+1, gradual intermediate values observed, then centered below deadzone |
| Installed app | Strict signature check; Launch Services gameplay smoke passed with 223 snapshots and zero stderr |

Final app run: `20261020T165457.490551Z-all`, completed in 43.72 seconds on this Mac. It launches the self-contained ARM64 app without the source-project path. This includes actual menu navigation, gradual/held/reversed controller input, retained-session Lobby/Results navigation, configured role popups, the new setup dials, five character profile views, terrain traversal, powerups, recovery/grabs/throws, rendering/audio, flooding, results and real network sessions.

The new gameplay regression reproduced a player catching the back of their outgoing bomb and stunning themselves. Other regressions verify visible hit causes, victim-owned recovery, no repeated effort from held input, finite passive holds, no latent bomb, paired carry following/escape, continuous throw flight and safe carrier disconnect/departure. The graphical grapple sequence uses ordinary inputs and the real temple training items, not state mutation.

Physical evidence is `20261020T161913.603699Z-controller-observe`: 8,998 timestamped USB axis events, left X/Y full-range movement, and final centered values approximately −.0048/−.0289. No physical button press was observed in that capture. Synthetic Switch tests use the production native-publication helper; Xbox/DualSense canonical coverage remains synthetic in this iteration. Earlier physical-button evidence is retained below.

The face mesh is checked for real depth, outward clockwise triangles and nondegeneracy, then captured front/back/both sides/three-quarter. The final model keeps the separate plate at moderate convexity, with a rounded return, slightly reduced forehead and rounder lower helmet. The setup preview renders actual authority terrain. The courtyard shader is preserved; upper stone, lower lighting, foundation and water were inspected at normal and flood levels. [Rendering sources and boundaries](history/iteration8-rendering.md).

A separate 15-second installed-app smoke, capped at 60 FPS, reported 59–61 FPS intervals on Apple M5 Pro with native Metal and normal gameplay. This is a short local observation, not a benchmark, improvement claim, worst-case guarantee or Game Mode measurement. The app remains locally ad-hoc signed, not notarized. Production hardware deployment, internet latency/loss, Bluetooth Switch support and physical eight-controller play remain outside this verification.

The README screenshots come from the final exported-app run. [Gameplay/input design](history/iteration8-gameplay-input.md), [harness](../tools/playtest/README.md), [Mac app packaging](macos-app.md).

## Iteration seven baseline — 2026-10-20


| Check | Result |
|---|---|
| Managed build/export | Zero warnings/errors; self-contained ARM64 app |
| Exported app, windowed full suite | **330 assertions, 66 captures**, zero runtime errors; 3 capture fallbacks |
| Exported app, fullscreen controls | 7 assertions, 2 captures; normal fullscreen launch and F11/Alt+Enter verified |
| Client contracts/session checks | 86 passed |
| Independent real network smoke | All 2–8 human matches and one human + seven server bots passed (42.8 seconds) |
| Bundle validation | Strict recursive signature check and plist validation passed |

The final full run is `20261020T153937.985698Z-all`, 37.031 seconds locally. Fullscreen is `20261020T152500.279221Z-fullscreen`, 4.989 seconds. These are local run durations, not frame-rate or performance guarantees. Both launch the exported executable without a source-project path, from an independent evidence directory. Graphical output identifies native Metal on Apple M5 Pro.

The full suite exercises the live 3D menu, actual shared-stage roster models, mouse/controller navigation, multiple window aspects, appearance transfer, traversal, powerups, bomb actions, blast/audio effects, flooding, combat, results and real networking. The new profile scenario captures the actual in-game character from four directions using authoritative movement inputs, with a temporary close-up camera. Mesh checks guard against a flattened helmet/torso; visual inspection checked the curved crown/chin and preserved front face.

Early packaged runs exposed export and automation issues that are fixed: Godot returned success while reporting missing C# solution errors, and fast harness frames could race native window resize/focus. Packaging now rejects logged export errors and requires the game assembly. The harness waits for stable native window size/input transforms, re-requests actual OS activation when needed, and rechecks real focus before input trials. Synthetic mouse events do not move the OS pointer; it now warps the real pointer onto the control before clicking, preventing pending native motion from cancelling the test press. It does not bypass production focus gates or weaken gameplay assertions. Earlier failing evidence remains in ignored artifacts.

The bundle includes its .NET runtime and optional SDL/libusb controller libraries with notices. The controller tester detected the Switch 2 adapter from the bundle; this is not a new claim of observed physical buttons. The existing physical USB evidence remains in the iteration-five section. Native Bluetooth support is unchanged.

The README gallery was refreshed from that full app run. Exported quick-smoke screenshots go to writable `user://captures`, and capture errors fail the smoke run. A separate macOS Launch Services smoke verified gameplay (115 snapshots) and a saved screenshot with zero stderr output. The installed bundle is checked against the final export. Source and documentation are public; app/template binaries, private kernel source, downloaded references and raw test traces remain ignored. The app uses a local ad-hoc signature and is not notarized. Game Mode's plist opt-in is present, but OS activation and performance benefits remain unmeasured. [Packaging and reproduction](macos-app.md), [design research](history/iteration7-design.md).

## Iteration six baseline — 2026-10-20


| Check | Result |
|---|---|
| Godot and independent server builds | Zero warnings/errors |
| Gameplay integration tests | 37 passed, including the newly reproduced kick-contact regression |
| Client/session/presentation tests | 86 passed |
| AI behavior, timing and allocation tests | 15 passed |
| Synthesized audio | 19 distinct clips validated for energy, bounded peaks, clean endpoints, decay and caching |
| Real network smoke | All 2–8 human matches and one human + seven server bots passed (42.8 seconds) |
| Final windowed graphical suite | 302 assertions, 62 captures, zero runtime errors or capture fallbacks |

Final run: `20261020T142843.186715Z-all` (32.432 seconds locally; not a performance guarantee). It plays through the actual menus, roster, controller paths, map navigation, pickups, bomb actions, explosions, water, combat, results and network sessions. The results screen additionally verifies that the celebrating 3D model uses the winning player's appearance. The refreshed README gallery comes from this run and contains only this project's original game visuals.

The focused presentation sequence compares small, medium and large real bombs in the same temple camera. It checks rendered radius against authority, distinct billow counts, once-only accepted pump/throw/blast cues, nonhazardous vapor, cleanup, ground-bomb lifting, a contact kick, practice elimination/respawn, falling into water, and the eight-player HUD. Networking verifies event metadata and one bomb cue across repeated snapshots.

Actual output-bus capture recorded 160,768 stereo frames, peak amplitude 0.2292 and RMS 0.0249, with no discarded frames. The mix was non-silent and below clipping. The public WAV demo is that generated game mix; no microphone or reference-game audio is included. These objective checks do not claim that the sounds were auditioned against the original game. The [reference study](history/iteration6-research.md) explicitly records the original-audio perception limitation.

The presentation test exposed a gameplay defect: a player could be blocked just beyond the old kick threshold. A real-input regression reproduced it; the fix tests contact along the intended movement segment while preserving direction checks and continuous-contact deduplication. Other event tests cover bounded history, repeated/older snapshots, coalesced updates, reconnect baselines and water/fall/explosion causes.

Native controller support, windowed debug defaults, external kernel ownership and macOS Game Mode/export limitations are unchanged. Production hosting, adverse-network latency, physical eight-controller play and subjective audio balance remain outside these local checks.

## Iteration five baseline — 2026-10-20

Environment: Macintosh, macOS ARM64, Godot 4.7.2 .NET / native Metal, .NET 10.0.401. The authoritative server remained a separate local .NET process.

| Check | Result |
|---|---|
| Client/server builds | Zero warnings/errors |
| Gameplay tests | 32 passed |
| Client/input policy tests | 67 passed |
| AI behavior/determinism/allocation tests | 15 passed |
| Real networking | All 2–8 human matches and one human + seven server bots passed (42.9 s) |
| Final windowed `--scenario all` | 261 assertions, 51 captures, zero runtime errors |
| Earlier fullscreen combined suite | 272 assertions, 54 captures, zero runtime errors |
| Native Switch 2 backend | Checksum-pinned source build, local signing/load, real USB enumeration and physical input observed |

The final windowed run is `20261020T132406.932535Z-all`, completed in 54.586 seconds. It includes production keyboard/canonical-controller input events, menus, roster, camera aspects, actual stair movement, powerups, carried bomb growth, flooding, combat, results/replay and real network movement. Six README gallery images were refreshed from that run. The default is now windowed, matching the user's latest preference; fullscreen requires an explicit option. Controller event trials wait for stable real window/application focus rather than assuming a few fast engine frames are enough.

## Physical versus simulated controller evidence

- **Xbox Series controller:** actual left/right stick and face-button input was observed through Godot in `20261020T044301.802650Z-controller-observe`. Godot calls this device “Xbox One”; the product does not infer an exact model solely from that name.
- **Switch 2 Pro over USB:** actual left X/Y movement, all four canonical face buttons and both shoulders were observed in `20261020T130215.347536Z-controller-observe`. That successful capture followed the USB initialization plus nonexclusive HID-reader fixes. Earlier detection-only runs and the user's report of no movement were genuine failures, not evidence of working input.
- **PS5 DualSense:** canonical mapping, prompts and gameplay are covered with synthetic Godot events. No physical DualSense was connected for this session, so physical-device compatibility is not claimed as observed.

Synthetic controller tests replace only device discovery; movement and buttons travel through Godot's input event system, `PlayerControls`, the normal session and real authority. They cover keyboard/cardinal/diagonal/partial-stick travel equality, 20% radial drift rejection, independent keyboard seats, compact and legacy aliases, D-pad navigation, shoulder actions, sub-frame button taps, no held-bomb auto-repeat, neutral arming, focus loss/restoration, stable hotplug reservations and native-range device IDs. They do not use the game-root input-injection shortcut.

The live tester records no serial numbers and checkpoints newly observed input categories. An observation session completing without input is explicitly **unverified**, not a passing physical-button test. Raw observations, native build logs and failed witnesses stay in ignored artifacts.

## macOS and packaging boundaries

Native Metal is active in the tested renderer. The macOS export preset declares Games category and Apple's `LSSupportsGameMode` opt-in, with ARM64 ASTC import enabled. Godot parsed the preset; standalone export preflight is blocked by the missing matching .NET macOS export template. No exported bundle, actual OS Game Mode activation, performance improvement or notarized release was established. See [Game Mode research](macos-game-mode.md).

The optional native adapter currently handles one uniquely identified Switch 2 Pro USB controller. Switch 2 Bluetooth was researched but not implemented or installed. Xbox/DualSense remain on the engine backend. Upstream native libraries, copied licenses, kernel source, private logs and downloaded media are excluded from Git. Physical eight-controller coverage, adverse internet latency and production hosting remain unverified.

## Iteration four baseline — 2026-10-19

Environment: macOS ARM64, Godot 4.7.2 .NET / Forward+ Metal, .NET 10.0.401. The kernel-backed server runs as an independent local .NET process. Deployment to the user's server hardware remains separate work.

| Check | Result |
|---|---|
| Godot client and server builds | Zero warnings/errors |
| Gameplay executable tests | 32 checks passed |
| Client executable tests | 37 checks passed |
| AI behavior/determinism/allocation tests | 15 checks passed |
| Real HTTP/WebSocket network smoke | All 2–8 human matches, seven server bots, round reset and reconnect passed |
| Pre-match appearance catch-up | Late join and reconnect received existing choices before the match began |
| Fullscreen graphical `--scenario all` | 171 assertions, 42 viewport captures, zero runtime errors |
| Dedicated `--scenario fullscreen` | 7 assertions, 2 captures, F11 and Alt+Enter both ways |

The full suite launched fullscreen and entered actual matches. It exercised real role and suit controls, verified changing leg poses in the shared 3D previews, packed gapped human/CPU selections correctly, walked all temple stairs up and down, collected powerups, carried/pumped/threw bombs, observed flooding and bot combat, reached results, replayed, and verified remote movement and selected colors against the real server.

Camera projection checks covered all three stages in native fullscreen plus 1280×720 and 1280×800. Only explicit resize checks temporarily used a window; the harness restored fullscreen before gameplay. Window-mode assertions require 500 ms of stability. Native roster popup key events target the popup's own window ID; routing every key to the main window had produced an automation failure that is now fixed.

The passing complete run was `20261020T032443.975972Z-all` (49.765 s); dedicated display verification was `20261020T032539.382344Z-fullscreen` (4.609 s). The full run needed no capture fallback. These are local measurements, not performance guarantees. Logs and traces remain in ignored artifacts. The [README gallery](../README.md#screenshots) contains five unmodified captures from this final full run, showing the new models, roster, camera, materials, bomb growth and water.

Read-only mesh review checked all 1,728 rounded-cuboid triangles for representative helmet, face and sole dimensions: no degenerate triangles or incorrect winding. Actual screenshots were inspected as well as state assertions. Publication checks found no credentials, private kernel origin, local user paths or ignored source/media in the publishable file set.

Physical eight-controller coverage, internet latency/loss, production hosting and multi-node capacity remain unverified. The current work does not change that boundary. See [harness instructions](../tools/playtest/README.md) and [reference research](history/iteration4-research.md).

## Iteration three baseline — 2026-10-19

Environment: macOS ARM64, Godot 4.7.2 .NET / Forward+ Metal, .NET 10.0.401. The authoritative kernel-backed server was a separate local .NET process. This verifies the client/server separation; no deployment to the user's server hardware was performed.

| Check | Result |
|---|---|
| Game and server builds | Zero warnings/errors |
| `dotnet run --project tests/Bomber.Game.Tests` | 27 checks passed |
| `dotnet run --project tests/Bomber.Client.Tests` | 28 checks passed |
| `dotnet run --project tests/Bomber.Smoke -- http://127.0.0.1:18496` | Passed 2–8 human lobbies, mixed seven-bot match, actual movement/bombs, quick play/cancellation, acknowledgements and reconnect |
| Graphical `tools/playtest/run.py --scenario all` | 103 assertions, 29 actual viewport captures, zero runtime errors |
| `dotnet run -c Release --project tests/Bomber.Ai.Tests` | 15 behavior, determinism and allocation checks passed |

The gameplay checks include actual stair ascent/descent, continuous height, forbidden cliff crossings, altitude-aware blast/cover, reachable bot paths, own-bomb escape, trapped-bot refusal, practice respawn after self-explosion/water falls, and retained final bot-win scores. Client checks include real input-edge preservation, roster schemas, controller seat assignment and connection cleanup.

The graphical scenarios activate actual UI controls with keyboard and mouse at 1280×800 and 1024×640; place, lift, pump and throw bombs; walk the temple stair flights; sustain combat until items and a round outcome; reach CPU-victory results and replay; and connect two real kernel clients. The lobby capture verifies visible connected-player names and countdown in addition to authoritative state.

Selected local-game captures are included in [the screenshot gallery](../README.md#screenshots). Full traces, runtime logs, and machine-readable reports are generated by the harness under ignored `artifacts/playtest/` directories; they are deliberately not published.

The harness caught a named-pickup rendering exception that a startup-only smoke missed. It also caught window-coordinate errors in synthetic mouse input. Captures wait for rendering completion; earlier stale-image artifacts remain separate from passing evidence. Runtime errors fail the wrapper even if Godot itself exits 0.

Physical eight-controller coverage, internet latency/loss, multi-node capacity and production hosting were not established by these local checks. See [playtest instructions](../tools/playtest/README.md) for repeatable runs and JSON scenario authoring.


Iteration-three checks additionally cover weighted destruction drops and all five upgrade types, capacity/fire limits, round resets, red/remote chain behavior, one-hit hearts, held creation and fuse pausing, per-press pumping, real model growth and body poses, local training reset, Pyramid water timing and altitude-based drowning. New AI checks cover useful pickup pursuit, timed chain danger, flood refuge, repeated opponent pressure, fair response profiles and reusable search storage.

The full graphical run executed nine scenarios and inspected actual model scale, active pump pose, inventory, flood height and connected lobby UI. It completed in 41.388 seconds on this machine with zero runtime errors. Captures use a bounded post-draw fence with a main-thread redraw fallback, rather than waiting forever if background drawing pauses. The final passing run required no fallback. These timings are a record of this run, not performance guarantees.

The [AI benchmark report](../tests/Bomber.Ai.Tests/README.md) records approximately 58–62% lower allocations per active tick across the sampled maps, improved movement/pickup counters, and increased CPU cost on some maps. It explicitly distinguishes the combined iteration comparison from isolated AI causality and does not claim that numerical counters prove fun.
