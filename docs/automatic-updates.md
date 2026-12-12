# Automatic updates

Blast Circuit v0.21 adds the install-once update path. Earlier builds need this
one manual upgrade because they do not contain an updater. Settings includes
**Check automatically** (on by default). The **Updates** icon beside **Settings** on the main menu
opens the version, status, **Check now**, and **Restart to update** controls,
which are also available in Settings. A **NEW** badge appears on **Updates**
once the download has been verified and is ready to install. A current room
must be left before installation. Checking and downloading never quit a match.

The updater reads the latest stable, published GitHub release from
`MCMike0399/bomberman-64-multiplayer`. Drafts, prereleases, equal versions and
older versions are ignored. Checks need Internet access; local multiplayer can
still run when the update service is unavailable. The initial check runs from
an idle menu after launch. Automatic checking can be disabled in Settings.

## Trust and installation

This follows IslandBar's signed-release and rollback approach, with an independent
Blast Circuit signing key. The client contains only the P-256 public key in
`src/Bomber.Client/Updates/UpdatePublicKey.txt`. The private key stays outside the
repository and is supplied as the `BLAST_UPDATE_SIGNING_KEY` release secret.
Never substitute IslandBar's key or check a private key into this repository.

Each release attaches these three updater-compatible assets:

- `Blast-Circuit-macos-arm64.zip`
- `Blast-Circuit-update.json` — version, archive size and SHA-256
- `Blast-Circuit-update.json.sig` — base64 ECDSA/SHA-256 signature over the exact manifest bytes

A separate signed `Blast-Circuit-release.json` inventory also binds both client
and server delivery archives and their metadata. Existing clients continue using
the unchanged updater manifest format and public key.

Only official HTTPS release/CDN URLs are accepted. The manifest signature,
archive length/hash, safe extraction paths, app identity/version and recursive
code signature are checked before installation. The app must be in a writable
Applications location, outside App Translocation. No credentials are needed on
players' Macs. Ad-hoc code signing remains distinct from the update signature;
this does not claim Apple notarization.

The Mac app waits for the helper to confirm it holds the installation lock
before quitting. A busy helper leaves the game open. The game allows ten
seconds for acknowledgment and sends the install command only after it
arrives. A lock bearing a dead helper’s PID and transaction token can be
reclaimed. Older locks without ownership evidence stay in place. A failed backup or file
move can be retried on the same version. The helper waits for the running
app to quit, parks its bundle beside the staged
update, swaps in the new app and relaunches through Launch Services. The new app
must finish graphics preparation, draw frames and report its exact version
after at least three seconds. The helper allows 45 seconds for the new app
to identify its process and up to 180 seconds total for a live app to finish
startup. A failed launch restores and reopens the previous app. That failed
version is skipped on later checks. Successful
updates and completed rollbacks remove the staging folder. The helper keeps a
backup if restoration is interrupted. Logs and the last result are retained
under `user://updates`; an uninstalled staging copy is removed when the app exits.

Older installed Mac helpers have a single 45-second deadline. On the first
upgrade from a helper without a preparation receipt, the candidate renders
Mode Select before preparing arena miniatures and battle effects. The arena
dial and first battle use deferred preparation for that session. A Forge
playtest prepares effects without loading a built-in arena. The same
three-second and rendered-frame checks still apply. Keep this path while
pre-receipt Mac installations can upgrade from the public feed.

## Publishing

The existing Verification workflow builds the Mac and portable server artifacts.
`tools/ci/promote_release.py` verifies the successful main run, required jobs,
source revision, bundle identity and archive inventories before release creation.
For v0.21 onward it also requires the update signing key. The signing helper
checks that the private key matches the public key in the verified source tree.

The **Release verified game** workflow accepts a successful run ID and version.
It creates a signed draft by default; its explicit `publish` input deploys and
verifies the matching server fleet before publishing it.
The **Publish verified update** workflow can publish a new version automatically
when a trusted main Verification run succeeds. It is opt-in through repository
variable `AUTO_RELEASE_ENABLED=true`, requires `BLAST_UPDATE_SIGNING_KEY`, and
preserves existing version tags/releases. Fork/PR runs cannot publish. Changes
to version/build numbers belong in `Release.props`; synchronize exports with
`python3 tools/ci/release_identity.py --sync`. An unchanged version does not
produce another release. Both publication paths use the same protected deploy
gate. See [release identity, setup and failure recovery](releases.md).

Do not rotate the signing key without a migration that existing clients can
verify. A failed release can be removed from the latest channel by marking it
prerelease; do not reuse its version. Ship a new version with the correction.

## Verification

Client checks cover valid and tampered manifests, wrong keys, semantic versions,
size/hash verification, official URLs and archive traversal. The Mac integration
suite runs the production feed/downloader/installer with an isolated signed
fixture feed and real old/new app bundles. It proves both a successful launch
and rollback of an ad-hoc signed app whose executable immediately exits:

```sh
dotnet run --project tests/Bomber.Client.Tests
dotnet run --project tests/Bomber.Update.Tests -- \
  "artifacts/exports/Blast Circuit.app" \
  "$HOME/Applications/Blast Circuit.app" \
  artifacts/update-integration-fresh
```

The optional fourth argument `--high-fullscreen` adds an actual update whose new
process loads saved High graphics and fullscreen before menu layout. This mode
refuses a physical Mac because it temporarily changes the isolated guest's
preferences. The ordinary successful-install and deliberate failed-launch
rollback cases remain included. Run it in the owned macOS QA VM with local guest
bundles; do not mount personal preferences into the guest.

The integration suite requires a newer export than the installed baseline and
owns the graphical desktop during its windowed trials. It installs only into
its fresh output directory, validates the resulting live process, closes only
its own apps and removes temporary launchable copies. It never updates the
canonical installed app. Retain its receipts; do not call a local fixture test
an observation of a published GitHub release.

Trusted CI runs these transactions on every candidate through
`tools/ci/update_from_published.py`: the previous app is the latest published
release, authenticated by its signed manifest, and `--high-fullscreen` is always
on. Deployment and publication require that receipt ([release gates](releases.md#release-gates)).


## Windows and Linux delivery work

The desktop ports extend this same public key and stable-feed policy to Windows
installed/portable folders and Linux AppImages. This remains source work until
the target-OS gates pass and a release is published. Windows signs an update
manifest for its portable ZIP; Linux signs one for the AppImage. The separate
player-facing Windows Setup EXE and Mac DMG are bound into the delivery inventory.

A copied self-contained helper waits for the old game to exit, replaces the
payload and requires version-matched health from the actual target renderer.
Loading frames alone cannot confirm an update. The desktop cold-rendering
deadline is 180 seconds. Failed launch restores and
reopens the previous payload. Windows retains installer-owned uninstall data
and updates its per-user Apps & Features version. The Windows ZIP and Linux
inspection copy are discarded during preparation. A completed rollback
discards the rejected payload. The next ordinary launch removes completed
transaction folders for that installation, including those left by older
versions. Cleanup takes the same installation lock before inspecting stages.
On Linux both cleanup and installation can reuse an empty lock file left by
a killed helper while excluding another active installer.

On all three platforms a new download records the target, transaction token
and game PID before writing the archive. An ordinary launch can remove that
download once its owner has exited. The installer holds the lock through
handoff. Windows and Linux retain the receipt until a successful install
or a confirmed restart of the restored game. On macOS it remains with the
stage until cleanup. Unidentified partial downloads
from older versions, active preparations and recovery copies stay in place.

Windows update restarts retain a shortcut's explicit Vulkan or DirectX 12
choice across both replacement and rollback. The launcher carries this choice
for the current session. An ordinary launch still reads the saved preference.
Candidate crash markers stay in the update folder. An automatic renderer
change is saved only after a healthy installation has discarded its backup.
Rollback keeps the previous game’s renderer choice. A player selection
made during startup takes precedence over automatic recovery, even when
the player switches back to Auto.
The update uses the launcher and helper shipped with the installed version.
If an older release closes without installing, or starts from its recovery
copy, close any running game and run the official Windows Setup in the original
installation folder. Shortcuts to that folder can then open `BlastCircuit.exe`
again.

The game publishes its version marker only after closing the file. If a Windows
sharing or lock violation briefly prevents a read, the helper keeps polling
within the same health deadline. The process fixture holds the marker open and
requires installation to succeed once the complete, matching version is readable.

Native jobs require the complete headless and graphical game suites, all nine
saved preset/display startup cases, and an actual signed fixture update from the
candidate to deliberately newer game code with the same logic. They verify
healthy relaunch, deliberate failure before health, complete rollback hashes,
restored gameplay, removal of completed staging on ordinary relaunch and
Windows uninstall after updating. Fixture versions are
never published. Raw diagnostics remain separate from the compact signed
receipts. Physical device and hardware coverage remains distinct from hosted
functional rendering. See [desktop verification](desktop-clients.md).

The Windows fixture installs the exact Setup EXE and opens a player-style
DirectX 12 shortcut. The helper must relaunch the candidate with DirectX 12
explicitly requested, including with saved High/fullscreen settings. After the
update or rollback, the same shortcut must still launch a playable game.
The Windows job also runs the detached-child launcher regression. The archive
fixture schedules through the updater API. This leaves the in-game Settings
action and the updater code shipped in earlier Windows releases outside that
transaction's coverage.
