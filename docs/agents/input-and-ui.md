# Input, menus, aiming and UI

Read this guide before changing bindings, device sampling, menu navigation,
controller prompts, throw previews or shared UI primitives. It records decisions
that source alone cannot explain. Source and the current README remain the
lookup for exact values; older iteration documents retain historical evidence.

## Field of Grass (2026-11-15 source work)

[Stage contract and inspected references](../field-of-grass.md) own the grassy valley,
continuous side slopes, eight bank starts, random meadow rocks and meteor Hurry.
Opaque foliage conceals normal bombs and lower bodies without changing physics;
all presets retain it. Use the focused `--field-of-grass` authority checks and
`field-of-grass` / `field-of-grass-network` journeys. Graphical images require
separate review; headless checks do not approve the art or establish delivery.

## Lost at Sea

[Stage contract and inspected references](../lost-at-sea.md) own the violet slippery
glass, rubber salvage runways, eight rim starts and four beacon-triggered waves.
Ground acceleration and glass/rim bomb braking belong to shared authority;
throw aiming, recovery and reset keep their normal safeguards. Use focused
`--lost-at-sea` checks and the `lost-at-sea` / `lost-at-sea-network` journeys
(`tour-25`). Native image review is required for the original marine diorama.

## Round and match announcements (2026-10-28 source work)

The arena stays visible during the authority's three-second Over phase, including
the match-winning round. The HUD shows **Game!** and the accepted winner's name,
distinguishing a round win from a match win; simultaneous elimination shows
**Draw!**, and clock expiry shows **Time's Up!** with the draw/no-point detail.
Draws use an original descending cue instead of the victory fanfare. Winner poses,
the frozen battlefield and updated score remain visible before Results or the
next Ready phase. Final results are captured at elimination and emitted after
the interval by the shared local/server/peer authority.

The HUD bomb's remaining cord is the accepted time left divided by the
configured round duration, including during Hurry. The spark follows the tip
to the cap. Only an accepted clock timeout bursts the icon, once per round,
with no effect on the arena. An early finish freezes the remaining cord
unlit, the next Ready restores it, and untimed Practice stays unlit at ∞.

The [original-game research](../round-ending-research.md) separates the verified
announcer wording/arena hold from our visible Game banner, names, timing and
synthesized sound. `round-ending` covers actual bombs, simultaneous deaths,
timeout, input freeze, next-round cleanup and final Results. `post-match`
additionally checks the on-arena announcement on a real network guest before
the same-room map-selection flow. See the [verification](../round-ending.md).

## Current controls and compatibility

The main menu now includes Tutorial. [Tutorial navigation](../tutorial.md) owns device-aware lesson copy, saved stars, explicit retry/next, pause actions and returning to lessons. Keep Practice available for battle arenas.

The current right shoulder stops kicked bombs; it no longer aliases remote detonation.
Keyboard R remains a remote alias. The iteration19 controller mapping supersedes printed-B carry and promotes the
left shoulder; keyboard remains v0.18. The v0.18 keyboard mapping supersedes the Space-carry/K-aim/L-remote mapping in v0.17
and earlier positional Nintendo mappings. The user requested keyboard-only play
with both hands on keys and restored K carry because Space felt awkward.

| Action | Keyboard 1 | Keyboard 2 | Xbox | Switch printed labels | PlayStation |
|---|---|---|---|---|---|
| Move | WASD | Arrows | Stick / D-pad | Stick / D-pad | Stick / D-pad |
| Bomb, contextual kick, throw | J / left click | N / Enter / Num 0 | A | A / B | Cross |
| Ready bomb, pick up, pump | K / right click | M / Num 1 | LB / X | L / Y | L1 / Square |
| Point throw while carrying | Mouse / trackpad | — | Right stick | Right stick | Right stick |
| Remote detonation | I / R | Comma / Backspace / Num 2 | B | X | Circle |
| Stop kicked bombs | O | Period / Num 3 | RB | R | R1 |
| Menu confirm / back | Enter / Esc | Enter / Esc | A / B | A / B | Cross / Circle |

Printed Switch A and B both plant, kick or throw. Printed Y and the left
shoulder ready or pump. B remains menu Back and X remains remote.

Space has no gameplay action. F11 or Alt+Enter toggles fullscreen and saves the selected mode.
While latched to a living player, a ghost uses movement to pull and taps the
bound Bomb action to let go. The battle hint uses the current bindings.
The Windows launcher owns a focus-scoped accessibility shortcut guard. Only HOTKEYACTIVE/CONFIRMHOTKEY
are cleared, only when the corresponding feature is off, without profile
writes. Focus loss and engine exit restore the saved flags. Already enabled
Sticky/Filter/Toggle Keys and unrelated flags/timings are preserved.
F3 toggles the device-local performance bar and saves the same choice as
Settings → Performance metrics. Repeated key-down events do not toggle it again.
The table above is the default mapping; players can change it (next section).
Held-state sampling and short-press detection both read the same
[ControlBindings](../../src/Bomber.Client/Controls/ControlBindings.cs) table:
[PlayerControls](../../scripts/input_devices/PlayerControls.cs) samples keyboard
seats and `ControllerHub` samples pads and records tap edges. Defaults and reserved
inputs live in [ControlDefaults](../../scripts/input_devices/ControlDefaults.cs);
[ControllerProfile](../../scripts/input_devices/ControllerProfile.cs) keeps family
semantics, menu confirm/back and button names. Prompts must come from
[ControlPrompts](../../scripts/input_devices/ControlPrompts.cs), never fixed key
text, so the HUD, tutorial, roster labels and Controls cards follow a remap.
When changing a default, update the table above, the README and native tests together.

## Button mapping (2026-11-29 source work)

Controls → **Change bindings**, or Settings → **Button mapping** (also from the
in-game menu), opens a page in the dusk menu style. A dial picks the profile:
Keyboard 1, Keyboard 2, Xbox, Switch, PlayStation or Other gamepad. Each action
has three slots; confirming a slot captures the next input. The page opens on
Keyboard 1 after keyboard use and on the active pad family after pad use.

- Keyboards remap movement and all four actions; Keyboard 1 also accepts mouse
  buttons. Pads remap their four actions to buttons or triggers. The left
  stick and D-pad move. The right stick aims carried bombs and orbits in Free
  camera.
- Both keyboard seats share one keyboard, so taking a key moves it from whichever
  action held it, on either seat. Each pad family is its own group. The status line
  names what moved, including an action left with no input.
- Esc/Start cancels a capture, Delete/pad Back clears the slot, and six seconds
  without input cancels. Reserved inputs are refused: Esc, F3, F11, Delete, Cmd/Win,
  pad Start/Back/Guide and the D-pad. Menu navigation (WASD/arrows, Enter, Esc and
  the per-family confirm/back buttons) and pause never change, so no mapping can
  lock a player out of this page.
- Changes apply immediately, including in a running match, and save to the
  `[controls]` section of `user://preferences.cfg`. Only actions that differ from
  the defaults are written; an empty value records a deliberately unbound action.
  Unknown, reserved or wrong-device tokens and saved Aim modifier rows are
  ignored. Reset restores one profile and takes its default keys back from the
  other keyboard seat.

Checks: `ControlBindingChecks` (assignment, conflicts, reserved inputs, storage) and
the native `button-mapping` journey (keyboard key, pad button and
trigger capture, Esc/Start/Delete/Back, persistence, prompts, the in-game route and
remapped keys and buttons planting bombs in a running match). Synthetic events are
not physical-device certification.

Movement axes sample the current physical-key state. A movement tap whose
press and release both occur between render polls can disappear during a long
frame hitch. This is existing shared behavior on all platforms, distinct from
queued button-edge handling. The pinned-engine synthetic down/up control
confirms the next state poll is released; it is not physical-keyboard QA.

The positional action table in early controller research is historical; use
the current table above and `ControllerProfile` for product actions.
Godot `JoyButton` identifiers are canonical physical positions, not printed
Nintendo letters: `A` is south/printed B; `B` is east/printed A; `Y` is
north/printed X. Translate actions through `ControllerProfile`, preserving the
backend's canonical IDs. Nintendo confirms with printed A and backs with B.

## Network interruption feedback (v0.45.1)

[Delivered qualification and limitations](../verification.md#v0451-delivered).

The existing battle footer shows “Connection interrupted” after more than one
second without authoritative state or input acknowledgment progress. Incoming
snapshots alone do not prove the outgoing input path is healthy. Only an actual
transport retry says “Reconnecting (n/5)”. Sustained RTT/jitter shows “Connection
unstable”; recovery has hysteresis so one fresh frame does not flicker the hint.
Long dead paths end with “Connection lost” and the ordinary keyboard/controller
Back path. The native `network-interruption` journey captures the minimum window;
synthetic controller events do not claim a physical-controller playtest.

## Input path and fairness

Roster role menus are embedded popups on every OS (decision reversed 2026-11-01).
From 2026-10-27 Linux/X11 used `PopupMenu.ForceNative` to avoid the 4.7.2
release template's embedded-popup disconnect errors. Each native open created and
destroyed an X11 window with its own Vulkan surface and swapchain. NVIDIA's driver
then segfaulted while a role popup opened: `libnvidia-glcore.so.595.112.07`, a NULL+0x160
read, in GPU runs 41285894565 and 41304300722, about 2 in 10 T4 `tour-09` runs. llvmpipe,
Windows and Mac never crashed with embedded popups.

Godot 4.7.2's embedded teardown on Linux logs the two root-Window disconnect lines described
under Display settings. It also leaves one stale root-Window connection per signal on the
persistent role popup; its next open then logs "already connected". After each close,
RosterSelection disconnects the exact stored callables that target that popup. A small GDScript
helper does this, because C# cannot pass `callable_mp` callables back. Mac and Windows have
nothing to remove; the playtest trace records the count. `tools/playtest/contracts.py` allowlists them on Linux in role-popup
scenarios, at most one of each per traced role-popup close. `controller-popups` and
`roster-popup-stress` assert that closing pickers restores the root Window's signal
connections and leaves no popup alive. The native-only input guard (`OwnsPopupInput`)
and the screen-pixel popup capture were removed with it.

- [ControllerHub](../../scripts/input_devices/ControllerHub.cs) discovers devices,
  publishes native input, tracks active prompt family/keyboard seat, guards focus,
  and combines held state with bomb/remote/stop press edges through `Read`.
- [MatchControllerBindings](../../src/Bomber.Client/Controls/MatchControllerBindings.cs)
  fixes device seats during a match; [LocalControllerLayout](../../src/Bomber.Client/Controls/LocalControllerLayout.cs)
  handles the keyboard/gamepad layout. Consult these before changing hotplug.
- [InputPolicy](../../src/Bomber.Client/Controls/InputPolicy.cs) resolves D-pad, stick and
  keyboard directions without summing device speed. Ordinary movement normalizes
  nonzero direction after radial stick drift rejection; diagonals gain no speed.
- [GameRoot](../../scripts/app/GameRoot.cs) sends local commands to
  [LocalSession](../../src/Bomber.Client/Sessions/LocalSession.cs) or
  [NetworkSession](../../src/Bomber.Client/Sessions/NetworkSession.cs).
  Both adapters retain action edges for authority consumption.

## Carry and aim

Press Carry near a ground bomb to lift it, or press it on open ground to
ready one overhead. Release the button and aim. Press Carry again to pump,
or press Bomb to throw. Keyboard 1 uses right click to ready or pump and
left click to plant or throw.
Aim with the mouse, trackpad or right stick while keeping movement available.
A keyboard-only player can move to face a direction and use the ordinary
facing throw. Keyboard 2 shares the keys with Keyboard 1 and uses facing throws
unless a pad is assigned to that seat.

For the one-button pickup, hold Bomb while stationary until the planted bomb
lifts, then release Bomb. The bomb stays overhead. Press Carry to pump it
or press Bomb again to throw it. Walking into a resting bomb or deliberately
pressing Bomb again near it supports contextual kicking. A Carry press while
approaching a reachable floor bomb lifts that bomb, even during the brief
wind-up from walking into it. Walking into a bomb without Carry kicks it.
A deliberate primary kick commits through its wind-up.

- **Mouse and trackpad** (Keyboard 1). The battle camera ray picks the drawn
  terrain, including raised tiers. The target is absolute, so the landing ring
  stays at a still cursor as the carrier moves. To leave keyboard-only throws
  predictable, pointing activates on a click or after 6 pixels of continuous
  motion during the carry or up to 1.5 seconds before it starts. The crosshair
  hides after two seconds of inactivity. A deliberate right-stick aim takes over
  for that carry. Click to take aim back with the mouse.
- **Right stick** (all pads). Stick direction sets the aim direction. Tilt
  chooses 1–9 cells with a .2 radial deadzone and full reach at .92. The range
  grows slowly for light tilts, giving short throws more stick travel. Small
  changes in range and direction ease over time, and the first tilt and sharp
  reversals respond immediately. A fast inward spring-back keeps the last
  target. Slow pull-backs and new deliberate motion can still adjust it.
  The filter starts fresh on each carry. Movement stays on the left stick or
  D-pad. Center the aim stick after returning from a menu or after focus loss
  before its input acquires a new target.
- **Free camera** is available in the in-match menu. The right stick orbits
  with finer control near center. The left stick pans and the triggers zoom.
  Local sessions start frozen and can run with P or the confirm button. Online authority keeps running.
- **Keyboard diagonals** use a short authority-side heading grace when a
  diagonal loses one axis. Movement responds immediately.

The client uses absolute or carrier-relative `AimTarget` values. Authority owns
height compensation, safe range and the selected throw. Throw, drop and new
carry clear it. The `aim` command remains accepted for already shipped
clients. See [throw rules](gameplay-and-ai.md#throws-precision-aim-and-fuse-ownership)
and [the native aiming checks](../../tools/playtest/README.md#throw-aiming-scenarios).

## Switch 2 USB: preserve the real sampling path

Read [controller research](../history/controller-research.md) before touching
[SdlGamepadBackend](../../scripts/input_devices/SdlGamepadBackend.cs) or
[controller bootstrap/patches](../../tools/controllers/). Godot's bundled backend
at the time of implementation did not expose Switch 2 Pro USB reliably.
The optional adapter uses pinned SDL/libusb and a narrowly patched hybrid reader:
USB bulk interface 1 initializes the pad; a separate nonexclusive macOS HID reader
receives live reports from interface 0. Successful enumeration alone proves
neither motion nor button delivery. Preserve both patches and their cleanup.
The reader requires one uniquely identified USB controller and rejects ambiguous
same-model devices rather than borrowing the wrong stream.

`ControllerHub.PollNative` must sample all six canonical axes, including both
triggers, through `PublishNativeAxes`. An earlier implementation sampled only
axes 0/1: synthetic injected right-trigger tests passed while real ZR aiming
would fail. `NativeAxesForPlaytest` shares the production sampler, including
right-stick aiming and both triggers for camera zoom and custom bindings.

The installed adapter implements USB, not Switch 2 Bluetooth. Third-party BLE
bridges exist; their claims are not this project's hardware evidence. Preserve
that boundary in docs and do not infer wireless support from USB detection.
Physical Xbox/Switch stick and button observations exist in controller research;
DualSense and newer trigger paths have synthetic coverage unless a separate
physical observation explicitly records them. Label synthetic results as such.

## Menus, focus and hotplug

WASD and arrows belong in native Godot `ui_*` actions. Keep ordinary text entry
working; global key interception can steal W/A/S/D from text fields. Install
per-device face-button confirm/cancel actions for embedded popup menus as well.
[MenuStickNavigation](../../src/Bomber.Client/Controls/MenuStickNavigation.cs)
samples the left stick for menus only. A tilt reaching 0.45 moves one item. A firm
hold repeats 400 ms after reaching 0.55 and then about every 120 ms, even
without more reports. Repeating stops below 0.50. The stick retains a direction only
while its signed axis is at least 0.30. It favors that axis near diagonals but
accepts a deliberate turn or reversal. It emits at most one step per poll,
so a delayed frame does not queue a burst. After a hotplug, focus loss, disabled
menu period or D-pad override, a held stick is ignored until it settles below
0.45 on both axes. This leaves room for drift while at rest. D-pad taps still go
to Godot immediately and D-pad holds keep the same repeat timing.

The managed client suite replays biased drift, quantized and noisy diagonals,
sparse reports and frame stalls. The windowed `controllers` journey checks
actual menu focus through injected Godot events and the Switch USB publication
bridge. Neither enters through the Windows controller driver. A missing release
still looks like a hold, and a single sample over the engage threshold in the
opposite direction can still look like an intentional reversal.
For a Windows report, record the controller model, wired/wireless connection,
whether a remapper is active, and whether Controls lists one device or two for
a single physical pad. Separate menu steps from in-match movement in the report.

Menu navigation (2026-10-25 source): each page declares focus columns in
`ArcadeMenu.Navigation`. Up/down stays in a column and reaches its Back/primary
row at the ends; left/right between grid columns preserves the row. Dials and
text fields retain horizontal value/caret editing. L/R, LB/RB or L1/R1 switches
columns and restores the last focused control there. Tab/Shift+Tab traverses all
visible enabled controls in reading order, including sliders and text fields.
Never route through the hidden setup state controls. Native role popups own
navigation/Back until dismissed.

On Mode Select, Down from Forge returns to the last focused shortcut in
the bottom row, defaulting to Practice. The menu footer shows how to
adjust focused dials and sliders. Dials keep their Confirm prompt because
the arena selector can launch a match. The `ui-layout` journey covers the
shortcut return through Updates.

Lobby rows follow player IDs and render in slot order. Keep each player's
3D portrait alive across roster and party updates. Rebuilding all eight
viewports for every status can stall the same thread that polls peer links.
`ui-layout` checks animation continuity, appearance, seat order and departures.

The lobby's Start game / Room settings / Settings controls form a horizontal
action row. Up reaches Copy code, then Leave room; if Copy code is unavailable,
Up reaches Leave directly. The real `network` journey verifies left/right/up
navigation, and `menu-navigation` covers the empty-column fallback.

Navigation QA must account for focus history left by earlier journeys. The
scenario seeds known column selections through real controls and verifies that
shoulders restore a non-first rule. Assuming a fresh page after other setup or
settings journeys incorrectly rejects the intended remembered selection.

Esc/controller Back returns one menu and restores its opener, even while a text
field is editing. Setup keeps its actual origin (roster, Practice or Online),
and Continue/Save must not create a Back loop. Esc from a waiting lobby leaves
for Online; room rules and personal settings return to the same connected room.
During play Esc still opens Pause, and Esc from Pause resumes the same session.
If an online match ends with Pause open, Esc or Resume reveals the results or
next-arena picker in the same connected room.

Menu routing (2026-11-29 source, stacked on the menu rework): one
[MenuRouter](../../src/Bomber.Client/Navigation/MenuRouter.cs) in `GameRoot`
owns every destination as a layered trail, `Page+ Session? Overlay*`. Pages are
the menu path from Mode Select; a session (lobby, match, results, rematch
picker) sits on the page that launched it; Pause, Settings, Advanced, the
in-room rule editor and the quit prompt are overlays. Back pops one frame. Pause →
Leave game (Leave room online, Back to lessons in a lesson) ends the session
and returns to its origin: Match Setup, Practice setup, Online or the lesson
browser; a session started directly (QA, smoke) returns to Mode Select. Opening
a page already in the trail truncates to it, which is what prevents Continue/Save
loops. Add new screens to the router instead of new return fields.

Quitting: Back at Mode Select opens a **Quit Blast Circuit?** card instead of
doing nothing, and Mode Select has a quiet Quit key top right. Pause has a quiet
Quit to desktop that opens the same card above pause. The card starts on Keep
playing so a stray Back then confirm never closes the game; Quit to desktop runs
the ordinary `ApplicationShutdown` save/drain path. Esc from the card returns to
its opener with focus restored.

Start/Menu/+/Options **focuses**, without activating: Continue on player select,
Start/Save on setup, Back on Advanced/Settings, Try it on lessons, Resume on Pause,
Keep playing on the quit prompt, and Map Select on Results. Online uses Create in the hosting column,
Join from the room-code controls, Play online otherwise, or Cancel while busy.
A room leader gets Start game when enabled; guests get Copy code or Settings.
Controls keeps diagnostic face buttons until Start focuses Back and arms confirm.
A completed/failed tutorial uses Next/Retry; Esc returns to the current lesson
in the browser, with matching on-screen hints. Free practice
continues to use the ordinary pause menu.

`ScreenName` controls menu-navigation enablement independently of match binding
lifetime; Lobby and Results can retain bindings while requiring menu behavior.
Actual window/application focus gates gameplay. Focus loss releases commands;
restoration requires a fresh neutral/rearm interval before held actions resume.
Hotplug must preserve unaffected seats and clear disconnected-device state.
P2 Ctrl/Enter/Backspace presses must select P2 prompts, not P1 labels.

Native harnesses require real foreground focus in their test desktop. The
default macOS VM provides that desktop independently of the user's active apps;
see [isolated QA](../../tools/playtest/README.md#isolated-macos-desktop).
Their bounded focus retries
restart the whole interrupted scenario from released controls and a fresh
session; functional failures remain failures. Keep invalid-attempt evidence.
For popup tests, reach a known endpoint with real keys before testing the next
movement: prior mouse hover can leave the last item selected. See the
[native focus guidance](../../tools/playtest/README.md#native-focus-interruptions).

## Forge editor

Mode Select → Forge opens the local creation library. Choose Empty, Crossroads
or Courtyard and set the canvas width and height before selecting New creation.
The Brush control can mirror across the left/right or top/bottom halves. The
board outlines the reflected cell before painting. Drag across the board, or
hold confirm while moving, to group a stroke into one undo step. The palette
and board share tool pictograms. The selected tool has a name and only its
applicable settings are shown. Open the question-mark button or press F1 for
the control guide and icon legend. The header names the focused icon and shows saved state. Hover over the saved
state to see the undo and redo counts. On a mapped controller the top face button
undoes and the left face button redoes.
Paint from the left
palette with a click or focus the board and use WASD or arrows and Enter/Space.
A mapped controller uses its menu directions and confirm to paint, and its
shoulders to switch between the board, palette, rules and action bar. Left and
right change a focused Forge choice in place. Forge does not open embedded
dropdown windows, which caused root Window signal errors in the Linux export.
The right pane edits the arena name and rules. Use Undo and Redo on the action bar
or Ctrl/Cmd+Z and Ctrl/Cmd+Y from the board. Save is explicit and works on drafts
that are not ready to play. Returning to the library prompts before discarding
unsaved edits and initially focuses Keep editing.

Playtest does not overwrite a saved creation. The editor stays in memory below
the normal local battle route, so Back to Forge from Pause or Results preserves
the draft and its history. Quitting through the pause menu or closing the
window warns when the draft has unsaved changes. The playtest uses ordinary
local battle controls.

## Free Camera

Open **Free camera** from the in-match menu once the arena and players are
visible. The camera opens on the arena. Tab or D-pad left/right cycles through
living players and back to the arena. Shift+Tab cycles in reverse. Drag with
the left mouse button, use the arrow keys, or move the right stick to orbit.
WASD or the left stick pans and releases player follow. Scroll, Q/E, or the
triggers zoom. R or D-pad down resets to the arena. H or D-pad up hides or
restores the controls. Esc or Start returns to Pause with Free Camera focused.

Use **− / +** (also the unshifted = key) or the left / right shoulder to
halve or double orbit, pan, zoom and shot playback speed. The guide shows the
rate, from 0.125× to 2×. It starts at 1× and lasts until the app closes.

For a repeatable camera move, press **1** at the starting angle and **2** at
the ending angle. On a controller use the left and top face buttons. Press
**Space** or click the right stick to play from the start or stop in place.
Hide the guide before playback for a clean take. The move takes four seconds
at 1×, eight at 0.5× and two at 2×. Manual movement, subject changes and reset
stop playback. Save either angle again to replace it. Leaving Free camera
or changing arenas clears both angles.

**G** or the controller's View / Create / − button cycles through a thirds grid,
a centered 9:16 preview and no marks. The preview shades the sides without
changing the recording resolution. H or D-pad up hides the marks with the
guide and restores the last selection. With the controls hidden, use G to
cycle the marks alone and select Off before recording. On touchscreens a tap
brings back the guide and Back button.

Local matches open frozen. **P** or the controller's confirm button (Xbox A,
Switch A, PlayStation Cross) runs or freezes the simulation independently
of shot playback, even with the guide hidden. Human seats stay neutral while
bots, timers and bombs advance. Freezing stops match time. Idle poses,
bomb pulses and cosmetic effects can still animate. Back returns to Pause and ends live viewing.
Online play always continues while the viewer's bomber receives neutral input.
Results or a room transition return the client to its standard view and
navigation.

## Team Battle setup

The Team Battle link on Match Setup and private Room settings opens format,
Team Attack and seat choices. Back/Done returns to the same setup and restores
focus. Private rules remain leader-editable only, while lobby labels reflect
accepted state. Team marks and colors identify allies independently of suits,
and the arena announcement and Results use the authoritative winning team.
[Rules and research](../team-battle-research.md).

## Post-match map selection (2026-10-27 source work)

Local Results → Map Select opens Match Setup with the same roster, suits and
rules, focused on the arena selector. Space confirms Map Select from Results,
and confirming the focused arena starts that battle. Left/right and the mouse
arrows change the highlighted arena. Esc from local Results also opens the
arena selector.
Online results keep their standings interval, then open the same map/rule picker
inside the existing room and code. Only the room owner can edit rules or start;
guests see accepted settings and wait there. Ownership changes update these
permissions. Public rooms keep their authoritative automatic countdown.
Online Back leaves the room. Mode Select remains available on Results.

[Room chat](../../scripts/app/GameRoot.Chat.cs) uses the first available
physical key among T, Y and Delete on Keyboard 1. Plain Enter sends and Esc
cancels. Alt+Enter stays with the display controller. Keep the entry
focused through automatic match, results and map transitions. Release gameplay
input on open and rearm it on close. A single-line preview appears for five
seconds. Opening the field shows the last three messages received in this
session. Leaving clears them. The windowed `network` journey checks lobby
focus, match controls, room changes and Quick Play.

The lower-left room message box shows server notices in the lobby and
through play, pause, Results and map selection. During maintenance it
counts down to server-controlled room closure. The box leaves controls
available. It shows a cancellation on activation and clears when the
player leaves the room.
Tutorial retry/next and Practice reset retain their existing behavior.

Bomb and flame HUD counters show collected upgrades, starting at 0/0. Base play
still permits two active bombs and ordinary level-one blasts. Pickups raise each
counter by one; round and respawn resets clear the collected upgrades.

## Current online flow (v0.29)

Online offers Play online, Create private room and Join with code. Private hosting
can be Automatic, Server only or Player hosted. Quick Play source policy
(2026-10-27) shows a one-minute countdown with at least two connected humans.
Roster changes restart it; below two, it disappears. Public Start game and Room
settings controls are hidden, and the authority rejects their commands. Shared
rules replace anonymous owner controls. Personal Settings stays available.
Quick Play waits for dedicated server capacity when the countdown expires.
Private owners start manually and retain their controls when the simulation
host changes. Reconnects rearm physical input. See
[adaptive rooms](../smart-multiplayer.md) for privacy and recovery boundaries.

## Historical party menus and player settings (v0.21)

Private rooms created by the current client opt into product-owned `PartySession`.
Only the authenticated leader can start. A completed match produces results,
then returns everyone to the same room/code after five seconds; no auto-rematch.
Disconnect transfers leadership to a connected member. Random lobby now enters
a persistent cluster room with a two-human minimum and explicit host start.
Host peer room runs authority on a player device and displays the actual direct
or relay transport. See [peer hosting](../peer-hosting.md). Both client and server must be updated for this flow.

Esc/Start during gameplay opens the game menu. Leave is an explicit button.
Start in menus focuses the primary action (the leader's Start game in a room);
confirm activates it. Settings is reachable from Modes, Lobby and the game menu.
Local authority pauses in the menu; online authority continues. Clear queued
inputs and rearm controller actions when opening/resuming so held confirmation
buttons do not plant bombs. Tests may call `Back()` to explicitly exit a match;
that helper does not model the new Esc key path.

`PlayerPreferences` stores volume, vibration, update choice, online name and server URL
in `user://preferences.cfg`. Name/server edits save immediately through native TextChanged;
startup restores both without connecting automatically. Programmatic LineEdit.Text assignments
do not emit TextChanged, so persistence tests must type through the real input path.
The online screen labels the name field explicitly; blank/legacy generic guest names
resolve to P1, P2, etc. Authority names feed character labels, HUD and results.
Long world labels scale to a bounded width; HUD names ellipsize. Copy code uses the
actual current join code and disables itself for matchmaking/no-code lobbies.
Vibration defaults OFF. QA uses a temporary per-process file and must not alter
personal preferences. Feedback follows already-deduplicated accepted arena
presentation events for each local seat. Godot owns ordinary pad rumble; the
Switch 2 adapter uses SDL_RumbleGamepad. Stop on disable, focus loss, leaving and
menu entry; pulses are bounded. Test requests on synthetic pads prove routing,
not physical motor behavior. `player-settings` and `network` cover native menus,
persistence, pause behavior and manual room start.

Settings also contains **Local lighting**: Morning, Midday (default), Afternoon
and Night. It saves `video/stageLighting`, applies immediately to local arenas,
and is retained while online rounds use the server's snapshot choice. The dial
uses the existing arrow/A-D/controller navigation. See the
[rendering guide](visuals-and-animation.md#four-stage-lighting-variants-2026-10-23)
for the palettes, older-server fallback and `stage-lighting` graphical witness.

On iPhone and iPad, menu taps use Godot mouse emulation. Touch gameplay
ignores those mouse bindings so the left stick cannot plant a bomb. The first local
seat shares touch and controller input. Press Bomb, Carry, Remote or Stop
with a second finger. Lifting ends the hold and focus loss clears all fingers.
The HUD anchors the player groups to the outer safe edges, leaving the timer
centered. The same inset governs the touch stick and buttons on both devices.
An attached hardware keyboard uses the desktop mappings for both seats.
Godot 4.7.2 delivers trackpad clicks as touches, so keyboard attachment
owns the input mode. Clicks use the primary mouse binding and keep the
touch pad hidden. Removing the keyboard clears held keys and restores touch.
[BattlePointer.m](../../native/ios/BattlePointer.m) samples UIKit hover in the
Godot view and supplies the battle crosshair. The game maps normalized hover
to the viewport before the existing arena ray cast. The landing marker still
uses the shared throw projection and can stop short of the cursor at cover.
Touch reserves one local seat. In a multiplayer roster, each additional
human needs a gamepad unless a keyboard is attached at setup. Tap a point
outside the stick and buttons while carrying to aim. Guided lessons have
their own touch layer and Free Camera provides Back and a local Play / Freeze button for touch input.
The system controls window size. Use Settings to change quality or the 60 FPS cap.

**Graphics** selects Low, Medium (desktop default) or High (iOS default) and saves `video/graphicsPreset`.
Changes apply in place without restarting the session. A brief “Applying graphics…”
screen prepares effect pipelines and restores the previous focus; changing only
audio, vibration or lighting does not trigger that preparation. Missing values use the platform default. Unknown preset names fall back to Medium. The choice is
device-local in online games too; it never overrides server lighting or room rules.
Use the existing arrow/A-D/controller dial navigation. `graphics-settings` checks
native selection, persistence and paused local continuity; `network` checks online
continuity. [Rendering budgets and rationale](../graphics-research.md).

On Windows, **Renderer** (Auto, Vulkan, DirectX 12) applies at the next launch.
The dial reads the saved selection when Settings opens, while visible and
before each adjustment. A successful update can commit renderer recovery
after the menu is constructed. Its
saved/error status replaces the dial caption ("Renderer · on restart" / "not saved",
details in the tooltip) instead of adding a line, so Settings keeps one height and
"Check now" stays inside the minimum 1024 x 640 window under every preset
(Windows GPU run 41214884627 found the old extra line pushed it out).
`graphics-settings` audits that window for each preset. Run it with
`tools/playtest/run.py --qa-windows-settings-rows` to show the Windows rows on
macOS/Linux; the flag only works with `--playtest=` and writes renderer changes to a
scratch launcher folder. It also checks that Tab and controller focus scroll
"Check now" into view. Esc acts in one press while a tooltip is showing: the GUI
spends that press dismissing the tooltip through its own path, and GameRoot then
acts on the next frame. Navigating under a live tooltip tore it down twice and
logged disconnect errors (Linux GPU run 41240998617). `display-settings` covers this.
On Linux X11, Godot 4.7.2's tooltip teardown still logs two "Attempt to disconnect a
nonexistent connection" messages for the root Window (`focus_entered`/`tree_exited`,
object.cpp:1644) after a real tooltip. `tools/playtest/contracts.py` allowlists exactly
those, only on Linux `tour-02`, at most once each per real tooltip cycle (reviewer-approved,
2026-11-01). `display-settings` asserts the root Window connection counts return to
baseline and no tooltip panel survives. An upstream report is drafted, not filed.

**Display mode** selects Windowed or Fullscreen. **Resolution** offers Native
(shown with the screen's pixel size; saved as Automatic) and the common 16:9/16:10
sizes from 1280 x 720 through 3840 x 2400 that fit the current screen. Larger sizes
rendered exactly like Native, so the user reported that resolution "did nothing"
(v0.39.1 hotfix, 2026-10-26); they are no longer offered, though a saved larger
size is kept for a bigger monitor. The hint under the dial states the live 3D
output ("3D renders at W x H"), which changes instantly. Resolution needs no
"Applying graphics" preparation: unlike a preset it compiles no shaders. Changes save
immediately to `video/fullscreen` and `video/resolution` and restore on the next
launch, including shortcut changes. Existing installations default to fullscreen
and Automatic. Missing/malformed values safely retain those defaults.

Windowed resolution sets the native window size, fitting oversized choices to
the current display's usable area. Automatic opens a 1280 x 800 window.
Fullscreen retains the monitor's native mode and aspect ratio; the selected size
caps the arena's 3D resolution while menus stay at output density. Low and Medium
multiply the selected 3D size by 75% and 90% respectively. High applies no preset
reduction. Automatic uses the native fullscreen size before preset scaling. Moving/resizing the window recomputes rendering without restarting
local/online sessions or effect preparation. `--display-windowed` overrides only
initial presentation for QA and never overwrites a saved fullscreen preference.

**Frame rate cap** is a slider with stops at 30, 45, 60, 75, 90, 120, 144, 165,
240 and Unlimited (default). It saves `video/frameCap` (0 = unlimited; unknown
values fall back to unlimited) and sets `Engine.MaxFps` immediately. Display sync
still applies on top of it. A launch-time `--max-fps` (QA's 30 FPS timing, the
uncapped benchmark) outranks the saved cap. `player-settings` checks the slider,
persistence and that override.

`display-settings` exercises the real controls, both shortcuts, resolution
persistence, fullscreen 3D scaling, oversized-window fitting and paused-match
continuity. It also starts a fresh copy of the executable against an isolated
copy of the saved preferences and retains that process's own rendered restoration
receipt. QA never reads or writes the user's preferences file.

## Performance metrics

The saved `video/performanceMetrics` preference defaults off; malformed values
also fall back to off. `PerformanceBar` is a pointer-transparent, nonfocusable
CanvasLayer overlay shared by menus, local play and online play. Battle and
tutorial HUDs move below the 32-unit strip while it is enabled. Hidden telemetry
starts no reads. Visible engine counters update twice per second; Godot's FPS monitor
itself updates once per second.

FPS is Godot's actual rendered rate. FRAME averages engine frame deltas over the
sample interval; PROCESS and PHYSICS use Godot's process monitors in milliseconds,
not system CPU utilization. VRAM uses Godot's video-memory counter in MiB and
shows N/A when the renderer reports zero/unsupported. DRAWS covers all rendered
viewports. [Godot monitor definitions](https://docs.godotengine.org/en/4.7/classes/class_performance.html).

CPU TEMP and GPU TEMP show whole °C or independent N/A values. The existing
metrics toggle opts into local, read-only sampling. No elevation, downloads,
helper processes or network calls. `TemperatureSampler` starts at most one
background read every two seconds while visible. Hiding clears the display
and discards an outstanding result. A stalled read expires after six seconds.
The hottest valid reading within each selected source wins, which may be a
different adapter from the renderer on multi-GPU systems.

- Linux uses package/die and GPU hwmon inputs, then driver-provided NVML
  for missing GPU data. AMD Tctl is a fallback when Tdie is absent.
- Windows uses D3DKMT adapter performance data and can read already-published
  local LibreHardwareMonitor/OpenHardwareMonitor WMI sensors. Generic ACPI
  thermal zones cannot identify a CPU package.
- macOS uses read-only AppleSMC metadata and data requests for selected keys.
  The interface is undocumented and availability varies by hardware and OS.

`performance-metrics` verifies real Settings and F3 inputs, persistence, live
samples, key-repeat suppression, disabled sampling, multiple window sizes,
paused-session continuity, ordinary bomb input, HUD clearance and rendered
before/after pixels. It belongs to `all` and `menu-ux`. Review its actual captures;
fixed-step VM readings establish functionality, not native hardware throughput.

## Arena selection

Player Select determines the [arena size](gameplay-and-ai.md#arena-size-and-lineup).
Changing a seat and returning to Setup refreshes the current miniature even
when the selected arena stays the same. The room editor uses current membership
and its CPU setting. The server or player host confirms the layout at start.

The native arena dial cycles Sunken Temple, Rock Garden, Up & Down, Top Rules,
Blizzard Battle, Greedy Trap, Field of Grass, In the Gutter, Sea Sick and Lost at
Sea. Circuit Garden remains the additional tutorial arena. The real miniatures are built and rendered
during startup preparation, then retained so cycling the dial only changes
visibility. A software rasterizer defers that preparation to the first page
showing the dial, behind “Getting ready…”, before the page accepts input. Graphics-preset preparation redraws every retained miniature and
restores the selection before returning focus. See the
[rendering guide](visuals-and-animation.md#first-use-effects).
Use `StageIds.Length` for wraparound. Local battle, Practice and waiting-room
settings use the same validated ids; the menu miniature includes thin castle
bridges and their lower passages. `setup` checks both wrap directions;
`top-rules` launches the castle through the normal Practice menu.

## Reticle rendering and lifecycle

The user explicitly requested shape-only endpoints with no extra labels.
[ThrowEndpointReticle](../../scripts/arena/effects/ThrowEndpointReticle.cs) draws an
outlined ring/crosshair, an unsafe gold cross or an offscreen edge arrow.
`EndpointLabel` is diagnostic metadata, never visible copy.

The stock Temple can produce `Obstructed` even on a short ordinary throw.
Rendering only `Landing` previously made the carried-bomb reticle disappear.
[BombThrowPreview](../../scripts/arena/effects/BombThrowPreview.cs) uses a screen-space
CanvasLayer at layer 2 so terrain cannot hide the marker. Keep its world arc and
shared static projection, semantic endpoint colors and local-player ownership.
Moving actors, bombs and future water changes can interrupt the forecast.

[ArenaView](../../scripts/arena/ArenaView.cs) gates previews to active Match Fight/Hurry
and valid local carriers. Call `HidePreview` before deferred `QueueFree`:
CanvasLayer descendants can otherwise survive visibly above Results even when
an ancestor's 3D visibility changes. The normal-duel lifecycle regression reaches
actual victory with a survivor carrying; it does not forge a Results snapshot.

## UI identity and verification lookup

The 2026-12-11 menu polish builds on the 0.59.0 layout. Menu pages use
[StudioTheme](../../scripts/ui/StudioTheme.cs) for warm charcoal cards, cream
type, beveled paper keys, clay primary actions and a butter focus ring.
The four mode plaques pair each title with a distinct badge. The focused
plaque has a raised arrow. Hovering a second plaque or dial keeps the
keyboard or controller selection visible, following the
[Xbox focus guidance](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/113).
Page titles print with a clay offset. Only the wordmark and victory titles use the `Sticker` style. The user rejected an
all-light version of this pass: keep menu surfaces and the backdrop dark, and
carry personality with warm accents and lit props, not brightness.
[ArcadeBackdrop](../../scripts/ui/menu/ArcadeBackdrop.cs) and its `Landscape`
partial draw a dusk paper countryside: layered cut-paper ridges, a crescent moon,
stars, lit cottages, a windmill, bomb balloons and fireflies, with a clay turntable
and follow spot for Mode Select and a footlit bench for Player Select. Roster model
positions, the camera and the results board geometry are unchanged because the
seat columns and `ResultsBoardFace` depend on them. New backdrop shapes scale
existing captured primitive templates (`Disc`, `Cone`, `Tower`) instead of adding
new primitive requests; update `tools/ci/mesh_producers.json` with
`python3 tools/ci/mesh_producers.py --write` after reviewing new call sites.

The battle HUD keeps [ArcadeTheme](../../scripts/ui/ArcadeTheme.cs), its outlined
cream type and `PromptBar` keycaps, and [BattleHud](../../scripts/ui/hud/BattleHud.cs)
primitives, because that type must read over the arena. Its dark tones (plates, ink,
muted text) were warmed to the menu charcoal at the user's request, so no navy or
purple panel remains; gold, red, aqua ghosts and the remote/bouncing bomb icon
colours keep their gameplay meanings. The tutorial HUD, performance bar and the
startup/graphics preparation overlay use `StudioTheme` directly. `PromptBar.Studio` and
`PromptBar.Keycap(..., paper: true)` give menus the light keycap look. Dela Gothic One
carries headings/buttons/values; M PLUS Rounded 1c carries body labels. Retain their OFL
notices. The fuse clock and player tokens are the HUD's visual identity. Favor readable mixed-case copy,
drawn icons and clear control focus over decorative uppercase labels or glyph
arrows. Copy changes can also require exact native harness lookup updates.

Settings toggles use `ArcadeToggle`, a native CheckButton with one key height
in both states, a check or dash on the knob and a vector switch centered on the
label line (the stock icon centered on the whole key and
the pressed style dropped the text). Secondary copy uses muted `Hint` text.
Results standings are positioned every frame from the 3D board's projected face
(`ArcadeBackdrop.ResultsBoardFace`), with rows sized to the player count, because
the backdrop camera has mouse parallax. Screens whose first tree button is Back
or Leave declare a `DefaultFocus` instead. The bundled Japanese fonts draw U+2026
as centered dots, so visible copy uses three periods. `ui-layout` captures the
online, advanced, settings, eight-seat lobby and four/eight-player results pages
and fails when a control leaves its card, a field cannot show its text, or
standings leave the visible board (the stage floor hides its lower edge, so the
face is clipped there and large fields cap the board height). Its lobby and
results data are presentation fixtures; `network` and `results` cover the real paths.

Find scenario membership/headless support in the single
[catalog](../../assets/testing/scenarios.json), dispatched by
[ScenarioCatalog](../../scripts/testing/ScenarioCatalog.cs). Use `controllers`
for mappings, seats, focus/hotplug and menus; `aim-inputs` for native K/J/L and
canonical pad parity; `precision-aim` for authority range/turn/landing;
`reticle` for actual marker pixels and Results cleanup; `aim-inputs` also covers mouse and right-stick pointing; `wasd-menu` for native
menu/text-field behavior. `menu-navigation` covers focus routes, Start, nested
Back, grid rows and complete Tab cycles; `menu-ux` combines it with existing
graphical menu, popup, controller, settings, tutorial and real-network journeys. Native scenarios are synthetic production-path tests,
not physical certification. Read [runner usage](../../tools/playtest/README.md)
for commands, recording and timeout behavior before running them.

## Iteration23 equipment and lobby editing

Room settings is available to the waiting lobby's leader and reuses HostSetup
without disconnecting or changing the room code. General Settings remains each
player's own audio, vibration and update preferences. Start still requires the
leader's explicit action.

Each primary tap queues one charge level; the progress hint shows the active
level and percent. Normal charge is .55 seconds/level; Focus is .20, with gentle
assist only while the aimed cursor is neutral. The bomb slot and ability slot
have separate HUD symbols. Ghosts have no bomb controls or bomb collision.

## Advanced match page (v0.25)

Match/Practice/Room settings → Advanced settings provides independent item drop
chance, authored block budget percentage, item lifetime, blast/bomb stack caps,
temporary effect duration and eleven per-item toggles. Escape/Back restores the
originating setup without disconnecting the room or losing edits. Restore defaults
updates both values and toggles. Local battle setup and private room hosts also
get a Block respawn dial (Off or 5–60 seconds in five-second steps, default 30).
Status text and remaining seconds appear in the
player HUD; pickups blink for their final three seconds. `advanced-settings`
exercises native navigation, toggles, ordinary pickups, size restoration and
authoritative/rendered expiration.

## Local battle seats and CPU level (2026-12-11)

Player Select assigns each seat a role and suit. Match Setup owns the shared CPU
level and shows it when the match has CPU rivals. Returning to Player Select to change the lineup preserves that level.
The `roster` journey exercises that round trip and launches the mixed roster.
`setup` and `wasd-navigation` exercise the CPU dial, and `network` checks
that the server and peer receive the private-room owner's difficulty choice.

Setup, Advanced Rules, Teams, Pause and Results show help for the focused or
hovered action. Online Pause keeps the live-match warning visible while the
player browses actions.
