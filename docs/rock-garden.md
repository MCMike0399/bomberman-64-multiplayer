# Rock Garden reconstruction

The arena follows the original Bomberman 64 Rock Garden composition in the two
user-supplied screenshots: a square lawn enclosed by pale stone, five isolated
round columns, a small cross/diamond of paving around the center and scattered
destructible boulders. All meshes and materials are original procedural work.
See the [source research](rock-garden-research.md) for evidence and uncertainty.

## Rendered reference

Actual rebuilt macOS export, Medium graphics / Midday lighting, captured in the
isolated Metal QA desktop on 2026-10-24. The first image is the ordinary battle
camera with four local seats. The second shows an authoritative fireball impact
and a pending target warning.

![Rebuilt Rock Garden opening](media/rock-garden-opening.png)

![Rock Garden fireball impact and warning](media/rock-garden-fireballs.png)

## Playable contract

- A 19×19 authority grid contains a one-cell solid boundary and a 17×17 flat
  interior. Walking into a wall stops the player; it does not cause a fall.
- Five solid columns occupy `(9,3)`, `(3,9)`, `(9,9)`, `(15,9)` and `(9,15)`.
  The center has an authored 1.35-unit crown versus .9 for the outer columns,
  using the approximately 1.5:1 silhouette in the original imagery. This is image-informed
  project tuning; both support/occlusion and rendering use the same height. They block movement
  and explosions using the shared terrain rules.
- The first four seats start in separate quadrants: `(5,5)`, `(13,5)`, `(5,13)`
  and `(13,13)`. Four additional seats start at the interior corners. All starts
  are distinct and have a clear opening cross.
- A default normal battle has 64 destructible boulders in four seeded groves
  around a smaller central cluster. Opening cover supplies one nearby target
  per spawn. Rows/columns 2 and 16 form a clear perimeter loop, inner spawn
  avenues join rows/columns 8 and 10 for travel around the center. Advanced block percentage scales that
  budget; practice has no boulders. Item rolls retain the existing independent
  configured chance and pool.
- The central paving is cosmetic and flat. Column and boulder meshes use the
  shared throw-support heights; terrain collision stays authoritative.
- Sudden death uses falling fireballs in the final minute, as shown in the
  original footage. Each impact has a fixed orange target ring. Fall time
  decreases from 1.2 toward 0.85 seconds and warning gaps tighten from 0.9 toward
  0.25 seconds as Hurry runs down. An announced impact keeps its original
  target and timing. A new warning is skipped if it would outlast the timer.
  Every third warning targets a living player's observed position. The others
  use seeded floor positions. Moving after warning escapes the target. Impacts
  use an ordinary level-two spherical blast (2.2-cell radius, enlarged from
  level one on 2026-10-26 at the user's request) with existing shielding,
  hearts, chains and loot rules. `BlastStages.MeteorBlastRadius` sizes the
  warning ring and CPU danger so all three agree. Bots plan around those same published warnings. Practice and
  disabled sudden death spawn none; new rounds clear all warnings. Local pause
  also freezes rendered descent; online snapshots keep updating under the menu.
  Peer-hosted snapshots validate the warning list, coordinates and countdown
  before creating presentation nodes.

The exact dimensions, additional four seats, seeded boulder positions, continuous
movement, item probabilities, fireball cadence, targeting and damage are Blast Circuit
tuning. This is a reconstruction of the reference composition, not a claim of
recovered original numerical physics or a copied original asset.

## Source and checks

`BlastStages.BuildRockGarden` owns topology for local and online authority.
`TempleStageView.RockGarden` owns its meshes; `ArtMaterials.Garden` owns grass
and limestone shading. `StagePreview` draws the actual authority layout.

```sh
dotnet run --project tests/Bomber.Game.Tests -- --rock-garden
python3 tools/playtest/run.py --scenario rock-garden --headless --build
python3 tools/playtest/run.py --scenario rock-garden
```

The managed checks cover the enclosure, column placement, center traversal,
wall contacts, blast shielding, custom block percentages and real fireball
warning/escape/damage. `rock-garden` drives actual four/eight-player starts, center exploration, wall collision,
plant/retreat/destruction/reward collection, fireball warnings/impacts and
eight-player CPU combat. Its
graphical run captures normal battle and a labeled closer inspection view.
`framing` checks both supported aspect ratios; `stage-lighting` and
`graphics-settings` retain all-stage coverage.

The old wide stone platform, thirteen columns and 110-block budget are superseded.

[Verification results and remaining integration limitation](verification.md#rock-garden-reconstruction-verification--pr-4).

## Roundstone Orchard — 2026-11-16 source candidate

The second creative review refines Rock Garden as one walled orchard, keeping
its original five columns, flat court, 64 cover cells, starts, meteors and
camera. [The reference review](stage-fidelity-research.md) owns original-stage
fidelity; the orchard, mill and branch are authored setting, not recovered
Nintendo scenery. [Konami's round Medieval masonry](https://www.konami.com/games/bomberman/r/s/img/ss_battle05_l.jpg)
informs the scale and carved-stone vocabulary.

The cream coping is roughly 15% quieter and narrower. Five warm carved stones
have moss shoulders while retaining each physical footprint and crown height.
Cover has two shoulder profiles and two warm/mossy palettes, with occasional
lichen caps; its cell and maximum height remain unchanged. The new orchard
profiles are explicitly separate from the shared background-rock helper, so
other maps' scenery rocks keep the preceding shape.

The existing windmill is a smaller core landmark, joined by one bowed fruit
branch outside the north standing volume. Both survive Low and share one
pausable breeze clock; sails rotate on Low. The mill's existing window glows
warmly at Night without adding lights. Flower-bed discs and butterflies are
removed, shrubs are thinned, and no bees or petals are added. The brook,
bridge, lanterns and quieter outer lawn remain.

The supplied High frame did not establish a footer-clipping defect. Actual
front-wall/coping projection with the unchanged camera ends at normalized
Y=.883604 (1280×800) and .889842 (1280×720), leaving 33.1 and25.3 pixels before
the .925 footer band. The new branch was composed under the existing HUD
margin rather than changing that camera. Primitive AABB corners overestimate
round/conical landmarks, so the hero probe consumes their actual captured
vertices. Final landmark minimum Y is .157324/.151539 for the two aspects.

`rock-orchard` captures High/Medium/Low Midday, High Afternoon and Night combat,
and an oblique inspection. It checks actual carved-stone/branch winding, original cover and
column bounds, full front-wall framing, core landmark visibility and Low
rotation/pause. The ordinary `rock-garden` traversal/combat/meteor journey and
`stage-scenery` placement checks remain. Source build is clean; focused
headless runs pass103 orchard,78 gameplay and115 scenery assertions with zero
runtime errors (exit ObjectDB warnings retained where reported). Native
material/shape acceptance remains root's gate; this is not a release receipt.
