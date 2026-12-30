# README screenshot gallery

## Current map and character views

The README's seven High-preset arena views come from the 2026-10-27 living
stage worlds `scenery-regression` capture: real local sessions in a macOS VM
using Metal Forward+, at 1280×800 with the ordinary battle camera. The four
images in `images/release-042/` are the `scenery-<stage>-high.png` captures
from that run; the other three are recorded in the [living scenery manifest](media/living-stage-worlds/manifest.json).
The shipped v0.42.0 includes this scenery pass; see its [delivery receipt](verification.md#v0420-delivered).

The two character views in `images/release-042/` were captured on 2026-10-27
from the installed v0.42.0 app using `model-profile` in the isolated macOS VM
with Metal Forward+. The journey passed 13 assertions with five captures and
zero runtime errors or warnings. It uses an inspection camera in practice;
these are unedited game viewport images, not the ordinary battle camera.

The README’s remaining `docs/images/current/` gallery was refreshed on 2026-10-25 from
v0.31.0/build 37 game content, with a documentation-only capture journey added
to the source build. These are unedited PNGs from a freshly built game’s real
Metal Forward+ viewport, rendered directly on an Apple M5 Pro.

## Capture settings

- **High**, the highest built-in graphics preset, selected through the actual
  Settings UI and checked against the saved preference.
- **3840×2400** output, 100% 3D resolution and 4× MSAA; Midday lighting.
- The ordinary battle camera, without inspection-camera repositioning.
- Seed 64. Battle arenas use one human and seven real CPU players; Circuit Garden
  uses free practice. Tutorial images come from the lesson browser and actual
  movement lesson.
- Explosion images come from the existing accepted-input `presentation` journey:
  actual placement, pumping, throwing and a collected red upgrade. The results
  screen comes from a completed real duel.

The runtime banner identifies **Metal 4.0 / Forward+ / Apple M5 Pro (Apple9)**.
These fixed-step images establish rendered appearance; they do not measure
real-time GPU performance or physical gamepads.
The capture journey uses a borderless window because Cocoa constrains decorated
windows to the desktop height. The GPU renders the full 3840×2400 target even
where the window extends beyond the physical desktop; PNG readback checks the
actual output dimensions. The images are not enlarged from a smaller render.
Captures use the complete viewport, including the current HUD and prompts.
No AI-generated artwork, compositing, sharpening, upscaling or invented match
states are used. Historical screenshots remain at their original paths for
older documentation; historical videos retain their original capture settings.

## Reproduce

With the pinned dependency and Godot .NET available, run from the repository
root on the native Mac desktop:

```sh
python3 tools/playtest/run.py --scenario readme-gallery --desktop shared --build --timeout 360
```

The runner builds current C# sources and runs the windowed game on the native
Mac desktop. Announce the desktop use and stop owned QA VMs/rendering jobs first.
It leaves the installed application and its preferences alone. Read the
[testing guide](agents/testing-and-delivery.md#own-the-build-desktop-and-server)
for desktop ownership. Routine graphical regression still uses the isolated VM.

Require a passing `runner-summary.json`, zero runtime errors, and inspect each
selected image at full size before copying it into the gallery. Raw logs,
per-frame traces and app inventories stay in ignored artifacts.

## Verified capture

The native run passed **111 assertions**, saved **36 captures** and reported
**zero runtime errors**. Godot reported two ObjectDB instances at process exit;
that warning remains in the [image manifest](images/current/manifest.json).
All 19 selected PNGs match their original capture bytes. The manifest records
image dimensions, SHA-256 hashes, renderer and source revision.

## Selected captures

| Source PNG | Gallery PNG |
| --- | --- |
| `gallery-mode-select.png` | `mode-select.png` |
| `gallery-settings.png` | `settings.png` |
| `gallery-roster.png` | `roster.png` |
| `gallery-setup.png` | `setup.png` |
| `gallery-online.png` | `online.png` |
| `gallery-controls.png` | `controls.png` |
| `gallery-tutorial.png` | `tutorial.png` |
| `gallery-tutorial-lesson.png` | `tutorial-lesson.png` |
| `gallery-<stage>.png` | `<stage>.png` for the six battle arenas and Circuit Garden |
| `blast-small-bloom.png` | `blast-small.png` |
| `blast-large-bloom.png` | `blast-large.png` |
| `blast-power-bloom.png` | `blast-power.png` |
| `results-cpu-victory.png` | `results.png` |

The capture journey also retains arena action frames and additional effect
phases in its local receipt for selection and comparison.

## v0.54.0 release screenshots

The [v0.54.0 changelog](release-notes/v0.54.0.md) uses unedited windowed
Vulkan viewport captures from the R11 feature playtests. These illustrate the
merged features. They are not captures from the signed desktop installers.

| Public image | Captured journey and frame |
| --- | --- |
| [Team Battle](images/release-054/team-battle.png) | PR #190, `team-battle` / `local-team-hud.png` |
| [Lost at Sea](images/release-054/lost-at-sea.png) | PR #188, `lost-at-sea` / `lost-at-sea-swell-set-impact.png` |
| [Up & Down](images/release-054/up-and-down.png) | PR #191, `up-and-down` / `up-and-down-battle-camera.png` |
| [Returning cover](images/release-054/returning-cover.png) | PR #187, `cover-layout` / `block-respawn-pop-teeter.png` |

## v0.55.0 release screenshot

The [server message box on Results](images/release-055/server-restart-results.png)
is the unedited `maintenance-results.png` viewport from the `room-maintenance`
journey on v0.55.0 build 71 at b2aa732. The windowed R11 source build used
Vulkan Forward+. The owned server ended an active private battle when the
operator's test countdown expired with both clients still connected. The
journey passed 12 assertions with zero runtime errors.

## v0.55.1 release screenshots

The [v0.55.1 changelog](release-notes/v0.55.1.md) uses unedited 1280×800
windowed Vulkan Forward+ captures from PR #198 at `9f9a2dd`. These images
show the source playtest on R11, not the signed desktop packages.

| Public image | Captured journey and frame |
| --- | --- |
| [Enamel songbird](images/release-0551/gutter-songbird.png) | `copper-lock-current` / `copper-lock-eye-inspection.png` |
| [Current during battle](images/release-0551/gutter-current.png) | `in-the-gutter` / `in-the-gutter-eight-player-battle.png` |

## v0.56.0 release screenshots

The [v0.56.0 changelog](release-notes/v0.56.0.md) uses unedited 1280×800
windowed Vulkan Forward+ viewport captures from the R11 feature playtests.
They illustrate the changes in source rather than the signed installers.

| Public image | Captured journey and frame |
| --- | --- |
| [Up & Down](images/release-0560/up-and-down.png) | PR #203, `up-and-down` / `up-and-down-battle-camera.png` |
| [In the Gutter harbor](images/release-0560/gutter-harbor.png) | PR #202, `in-the-gutter` / `in-the-gutter-harbor-inspection.png` |
| [Sunken Temple at Night](images/release-0560/sunken-temple-night.png) | PR #204, Night on High / `sunken-temple.png` |

## v0.57.0 release notes

The [Pyramid Hurry screenshot](images/release-0570/pyramid-hurry.png) is the
unedited 1280×800 game viewport from `hurry-water-court-flooded.png` in the
`hurry-water` local battle journey. It was captured in a window on 2026-12-07
with Vulkan Forward+ on an RTX 2080 SUPER, from clean source
`094cf31c093e2f781804ad8bfa8104ab3541bd87` in PR #207. The journey passed 13
assertions and reported no runtime errors. The capture illustrates the flood
timing from that revision, not the combined export or the GPU cost of a preset.

## v0.58.0 player nameplates

The [Up & Down screenshot](images/release-058/nameplates-up-and-down.png) is the original High-preset viewport from the windowed `player-nameplates` journey reviewed for PR #213. It shows the opening eight-player roster with depth of field enabled.

## v0.59.0 Forge editor

The [Courtyard editor](images/release-0590/forge-courtyard.png) is the unedited
1280×800 viewport from the windowed Forge workshop journey on PR #221 at
`f301696`. It shows a mirrored wall stroke and all four protected spawn seats.

The [local Match Setup](images/release-0590/local-match-setup.png) viewport is
from PR #223 at `32e3d0a`. The windowed roster journey passed 53 assertions.

## v0.60.0 arena lighting

[Top Rules at Night](images/release-0600/top-rules-night.png) is the unedited
1280×800 Practice viewport from PR #225's windowed `stage-lighting` run on
December 11. The Linux Vulkan run used the lighting changes on top of
`3ad3c5b` before commit `06389e4`. The Forge and Match Setup images in the
changelog come from the [earlier candidate](#v0590-forge-editor).

## v0.63.0 arena sizes

Rock Garden with [four players](images/release-0630/size-rock-garden-4.png)
and [eight players](images/release-0630/size-rock-garden-8.png) comes from
PR #241’s windowed stage-sizes run at 2026-12-13 16:24 UTC. Both images
are unedited game viewports captured before the High lighting changes in #242.

## v0.63.1 ghost grip

[Ghost grip](images/release-0631/ghost-grip.png) is the unedited 2360×1640
viewport capture from the 2026-12-19 iPad Air 11-inch (M2) simulator run of
`traversal` on iOS 26.5. The journey used local match inputs and its rear
inspection camera. A custom Godot 4.7.2 arm64 simulator build used Metal
Mobile with emulated cube arrays and a reduced baked lightmap limit. All
148 assertions passed. The image shows the ghost's transparency and the
opaque host. It does not measure physical device performance.

## v0.64.0 Free camera

[Vertical framing](images/release-0640/free-camera-follow.png) and the
[clean shot](images/release-0640/free-camera-clean.png) are unedited 1280×800
game viewports from the windowed Linux Vulkan `free-camera` journey started
on 2026-12-30 at 01:33 UTC on commit `6a15c134`. The run followed P2 in
Sunken Temple and played the saved camera move at 2×. All 64 checks passed.
