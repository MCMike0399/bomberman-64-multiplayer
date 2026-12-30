# Character, animation and rendering guide

Read this before changing procedural models, gait, materials, stage presentation,
camera, explosions or sound. This guide preserves the user's corrections and
failed approaches; exact live values remain in source. Use the
[testing guide](testing-and-delivery.md) for build/recording ownership and commands.

## Roster-sized terrain

[Match sizing](gameplay-and-ai.md#arena-size-and-lineup) keeps one arena ID per
theme. Both the miniature cache and battle terrain reuse check its dimensions.
The camera fits the accepted cells. The ship’s planks, rails and posts use the
actual deck grid. The carved shell fits between the rails and its inverse
transform keeps the wake and painted seams aligned as the ship rolls.

## High-first stage identity (2026-11-16 user direction)

High is the complete visual design. Medium and Low retain each stage's defining
landforms, landmark, palette and inexpensive life cues; simplify reflections,
lighting, particles and fine surface detail instead of removing its identity.
Optional dressing can remain under the scenery budget, while essential forms
belong to the core. Preserve playable support, collision, concealment and actual
hazards. Decorative life must not resemble a bomb, pickup or target in combat.

Use the [renewed primary references](../history/stage-second-creative-research-20261116.md)
and [reconciled creative briefs](../history/stage-second-art-reference-addendum-20261116.md).
The latter withdraws several earlier prop proposals. These are design inputs,
not visual acceptance: inspect real High battle views first, then matched
Medium/Low, Night, joins from behind/below, motion and menu miniatures. A mesh
census or passing geometry test cannot establish that a landmark is visible,
well seated or free of distracting intersections.

## Arena surroundings and materials

The [reference study](../stage-expansion-research.md) pairs original gameplay
footage with publisher guides and later games. The new scenery is original
to Blast Circuit. Use the normal eight-seat camera at Midday and Night when
judging how much of it survives play.

| Arena | Current design |
| --- | --- |
| Rock Garden | Dry mineral mottling, broken pale veins and patchy lichen on the boulders. Apricots move with the crowns of the orchard trees. |
| Blizzard Battle | An igloo, scarfed snow ranger and pond frame the glacier bowl. A level snow shelf holds the red sled by the igloo's step and footprints, with the drift behind the shelter. One penguin skates out and waddles back. The scarf uses accepted wind and the snowfield reaches the frame edges. |
| Sunken Temple | A closer battle camera gives the pyramid more screen width. The lagoon landmarks sit farther out, including the broken processional lintel in the west shallows. Two clusters of lotus pads rise with the flood. |
| Up & Down | Both end rails have inward landings on the middle piers. Open water separates the piers and low deck between flights. All four outer rails are open to the sea. A puffin looks out from the east stack. |
| Greedy Trap | A blue-violet canal with long broken reflections surrounds the dry terracotta chamber. A garden quay and a masonry watergate frame the treasury crane, waterwheel and a bobbing cargo barge with a striped awning. |
| Top Rules | A spiral galaxy sits behind the observatory. A striped airship sails below the prism relay and its spectral wake. A courier pauses briefly at the relay before turning away. |
| Sea Sick | Directional wash streams aft of the rolling cutter. Brass portholes follow the hull and glow at night. A mail steamer, dispatch sloop and lighthouse shoal take turns passing astern in separate outboard lanes. |
| In the Gutter | The water shows the push. Only the engine on the side the water is moving toward spins and lights its rail. The songbird marks a point on an occupied cap, draws back, and fires a water dart from its bill. A moored cargo lighter and timber piles balance the lockkeeper's bank across the outer water. A duck leads two ducklings in the outer basin. |
| Lost at Sea | Four amber sector beacons and dark rubber runways sit on violet glass above the submerged winch hatch. Rim lanterns count in each warning. Ordinary waves light the brace tread and wash across the sector in cyan. Hurry warns in red and finishes with a sector explosion. A spotted stingray crosses the viewing panes and circles beneath the pontoon. A castaway raft, lantern floats, turtle and seabed garden fill the west water. The tender flies a red and white diving flag. |
| Field of Grass | A wider authority layout carries the opaque grass across fifteen meadow columns. Mixed woodland frames the reserve around the outboard farm track and wind pump. Staggered broadleaf crowns and teal firs keep the uphill views open. Sheep graze on the west verge. |

## Field of Grass (2026-11-15 source work)

[Stage contract and inspected references](../field-of-grass.md) own the grassy valley,
continuous side slopes, eight bank starts, random meadow rocks and meteor Hurry.
Opaque foliage conceals normal bombs and lower bodies without changing physics;
all presets retain it. Use the focused `--field-of-grass` authority checks and
`field-of-grass` / `field-of-grass-network` journeys. Graphical images require
separate review; headless checks do not approve the art or establish delivery.

Fresh-advisor B1 refinement keeps every support endpoint and the concealing
canopy. Exposed layered loam and thin ragged turf continue around both sides;
the far meadow keeps a calm mid-green surface with the canopy's shared gust.
Exact per-cell support sheets receive shadows; recessed closed bank masses
cast them, avoiding support-sheet self-shadow seams under grazing Night light.
Standing stones retain their peak and footprint with broader mossy caps.
The High-first Root-Hollow pass unifies ledges/slopes as warm loam, removes the
continuous road-colour stripes, rounds the front turf roll and adds a sparse
seed-head layer on that same pausable gust. All three presets keep the body and
concealment; no separate decorative knolls or wind tree are added.
Review all three Night presets in `field-of-grass-shape-study` and both actual
mid-slope support witnesses. Source checks alone do not qualify the art.

## Lost at Sea

[Stage contract and inspected references](../lost-at-sea.md) own the violet slippery
glass, rubber salvage runways, eight rim starts and four beacon-triggered waves.
Ground acceleration and glass/rim bomb braking belong to shared authority;
throw aiming, recovery and reset keep their normal safeguards. Use focused
`--lost-at-sea` checks and the `lost-at-sea` / `lost-at-sea-network` journeys
(`tour-25`). Native image review is required for the original marine diorama.

The spotted stingray is the observatory's main landmark. It opens beneath the
near panes, crosses the court, dives under the east pontoon and swims through
the open water on all four sides. It returns under the south pontoon. Its
continuous fins ripple, the tail follows, and the body banks into turns. The ray and its animation live in core arena presentation across
all presets. Pause freezes the swim. Menu miniatures omit marine scenery.

High and Medium show the real submerged meshes through the depth pass. Low
blends the glass over the same animated ray without a screen copy and keeps the
wreck as a painted cue. Low water also blends over shallow geometry so the ray
can be seen outside the pontoon. The broad glass sheen, amber beacon signal
and rounded pontoon remain on every preset. The `lost-at-sea-depth-witness` compares the ray
visible and hidden at the ordinary camera, then follows one full swim. Review
the images at Midday and Night for silhouette and combat readability.

Surge cues stay readable on Low: three rim lanterns per sector count in the
warning. In ordinary fights the sector's tread pulses cyan and an ocean swell
rolls in from that side and breaks at impact. Floating props ride it. In Hurry
the footprint and lanterns turn red, then the marked sector flashes and erupts
with fireballs instead of a cyan wash. West-side warnings
also run the castaway raft's lantern floats toward the observatory. The west
water props float at the surface or stay below y -2.2 so the ray's sweep stays
clear. See [the stage contract](../lost-at-sea.md#presentation-and-checks).

## Start with the actual actor

1. Record whether the complaint appears in a menu, practice, ordinary local
   battle or online. Capture the real actor from the reported camera and direction.
2. Compare accepted position/facing/action state with the visible model. Root
   movement, leg pose, torso motion, camera projection and mesh proportions are
   different variables. A smooth leg curve cannot fix pulsing root movement.
3. Build the narrow check or visual witness before changing the model. Keep the
   baseline capture, seed, camera, speed and input sequence for comparison.
4. Change one meaningful dimension or motion relationship at a time; review
   front, side, three-quarter and ordinary battle views before accepting it.
5. Verify carry, pump, throw, kick, knockdown, ghost and victory poses if shared
   transforms changed. Finish with the correct exported app and inspected footage,
   not only a render-free geometry test.

## Source ownership

| Concern | Source / focused witness |
| --- | --- |
| Character mesh, rig, face and poses | [BomberModel](../../scripts/arena/models/BomberModel.cs); `model-profile`, `movement`, `walk-feel` |
| Root interpolation and facing | [SnapshotMotion](../../scripts/arena/SnapshotMotion.cs), [ArenaView](../../scripts/arena/ArenaView.cs); `movement` |
| Reusable mesh helpers | [ArtGeometry](../../scripts/rendering/ArtGeometry.cs); `asset-audit` |
| Bomb shell/growth and pickup symbol | [BombModel](../../scripts/arena/models/BombModel.cs), [PowerupModel](../../scripts/arena/models/PowerupModel.cs); `pump-growth`, `loot-opening`, `pickup-showcase` |
| Terrain visuals and height conversion | [TempleStageView](../../scripts/arena/stages/TempleStageView.cs); `traversal`, `framing`, `hurry-water` |
| Stone/water shaders and lighting | [ArtMaterials](../../scripts/rendering/ArtMaterials.cs), ArenaView; graphical `asset-audit`, `presentation` |
| Perspective framing/shake | [BattleCameraRig](../../scripts/arena/BattleCameraRig.cs); `framing` at supported aspect ratios |
| Blast/action/exit visuals | [ExplosionView](../../scripts/arena/effects/ExplosionView.cs), [KickBurst](../../scripts/arena/effects/KickBurst.cs), [ExitEffect](../../scripts/arena/effects/ExitEffect.cs), [BurnoutEffect](../../scripts/arena/effects/BurnoutEffect.cs); `presentation`, `kick-physics`, `mishap-feel` |
| Knockdown, held and death poses | [BomberModel.Mishaps](../../scripts/arena/models/BomberModel.Mishaps.cs), [BomberModel.Burnout](../../scripts/arena/models/BomberModel.Burnout.cs); `mishap-feel`, `grapple` |
| Event/audio playback | [BattleAudio](../../scripts/audio/BattleAudio.cs), [SoundSynth](../../scripts/audio/SoundSynth.cs); audio executable tests plus `presentation` |

These are original code-generated meshes/materials/audio, not imported original
Bomberman assets. Menus and matches reuse the same character. Locate the actual
node/viewport being inspected: a hidden preview instance can make a geometry or
animation assertion pass while the visible player remains wrong.

During Fight and Hurry, an explosion animates up to one snapshot interval
ahead of its accepted age. Keep the danger shell visible until the hazard
disappears, even across a local pause or delayed snapshot. The first safe
snapshot starts cosmetic vapor. When a round ends or a tutorial succeeds
or fails, the deciding blast can fade while the final snapshot is frozen.
The arena remembers its hazard ID while snapshots still advertise it.
The `round-ending` journey checks that a deciding bomb plays once and fades
during both round and match announcements.

Victory uses the shared bomber rig. The accepted winner loops a planted crouch,
hop and landing with no separate salute. The arena clears the loop for the next
round. The Results winner keeps hopping from the same dais with no idle hover.
The loop leaves the gameplay root and leg geometry unchanged. A carrying winner
keeps both hands on the grip. Use `round-ending` for the battle and dais poses,
`reticle` for a carried bomb, and `results` for the CPU winner's suit and Results
navigation.

## Free Camera

The [free camera](../../scripts/arena/ArenaView.FreeCamera.cs) uses a second
viewport camera. The battle rig still fits the ordinary view for the current
window size. Subject follow reads the rendered player position, including
Sea Sick's rocking deck. If the player disappears, the camera holds its
last composition until the viewer chooses another subject. The free view
excludes the battle HUD, throw previews, performance metrics, and floating
player and pickup labels. Hide its control guide to frame a clean shot. The right stick orbits with
slower movement near center. The left stick pans and the triggers zoom.

Saved shots ease between orbit angles by the shorter arc, interpolating the
pivot, pitch and distance before applying the terrain floor limit. Two marks
on the same living player track that player throughout the move. Other pairs
use the world positions saved at each mark. Losing a followed player stops
playback at the last frame. [Controls](input-and-ui.md#free-camera).

Pause-menu entry, orbit, zoom, and selection draw on
[Nintendo's Photo and Spectator modes](../history/mario-kart-world-camera-research.md).

## Preserve the compact silhouette

The user's requested direction is a large softly rounded helmet, separate curved
cream face, small blue/colored pear suit, short white limbs, broad pink boots and
round gloves. They repeatedly requested small proportion corrections, not a
new mascot design. Current authored dimensions, before runtime transforms:

| Part | Baseline to preserve unless explicitly changed |
| --- | --- |
| Helmet | Width .854, height .750, depth .810; half-height .375, half-depth .405 |
| Helmet balance | Shell center biased .045 forward; face stays separate and curved |
| Torso | Approximately .395 wide × .380 high × .370 deep |
| Legs | Fixed .190-high white stems; boots share limb transform. Hips may tuck up (≤ .055) and slide fore/aft (≤ .065) only inside the belt, never down or apart |
| Extremities | Preserve broad pink boot/glove mesh dimensions when tuning gait |

Local face-forward is +Z. Inspect actual mesh bounds and composed transforms,
not just constructor constants: the living model's root scale and hierarchy
also affect appearance. The helmet, face and torso use cached procedural meshes;
rebuild/restart the game after mesh-code edits instead of judging a stale app or
an already-created static cache. Ship Godot-generated resource UIDs when new
script assets require them.

The flat-side-face problem was not solved by indefinitely inflating the back of
the helmet or extruding a thick rectangular mask. The final shell is a continuous
ellipsoid, with a curved face patch and returning rim. Adjust shell/face together
and preserve neck transition, front-to-back balance and readable eye placement.
The user preferred a middle point: a separate plate without a paper-thin side
profile, a slightly shorter oval head, and no massive rear/forehead volume.

[ModelProfilePlaytest](../../scripts/testing/journeys/rendering/ModelProfilePlaytest.cs) checks actual
shell ellipsoid vertices, outward unit normals, torso depth, nonzero face depth
and nondegenerate clockwise face triangles. Godot mesh winding matters: apparently
missing faces may be backface culling, not a request to add thickness. Keep normals,
UVs, vertex bounds and winding coherent; use `asset-audit` to catch invalid data.
A menu close-up alone cannot validate side views under the battle camera/light.

## Separate travel, gait and action

`ArenaView` supplies `BomberModel.Animate(dt, rendered_planar_distance)` after
advancing the accepted root position. `SnapshotMotion` buffers tick-stamped player
samples around a .1-second playback delay. It interpolates continuously, rejects
stale/nonfinite samples, holds on starvation and snaps discontinuities. Preserve
that separation; resetting a lerp on each 15 Hz snapshot caused visible pulsing.
There is no client movement prediction or rollback replay.

Gait phase advances from actual travel, not raw stick values or wall-clock time.
The v0.20 complete left/right cycle spans **1.5 world units** (about six steps per
second at full speed). Do not lengthen it for "readability": a rigid stubby leg can
only sweep about .14 units each way, so longer strides make the planted boot skate.
That skating (95% of body speed in v0.18) was the main reason earlier walks read as
cheap toys. `movement` now measures world-space boot slip while down.
A blocked player should not keep running in place; after release the current pose
settles without taking another step. Test equal travel at 30/60/120 FPS and inspect
starts, reversals and stops, not only a steady loop.

The current hierarchy separates the upper body from the hips:

```text
BomberModel root (accepted position/facing)
  body (weight transfer, small spring, action pose)
    legs -> fixed stems and boots
    upperBody (waist pivot at y=.37)
      upperParts (offset y=-.37; preserves authored geometry positions)
        torso/belt, arms/gloves, head/face
```

Each boot heel-strikes toe-up, grips while sweeping back, rolls off the toe,
follows through, tucks while passing and whips forward already matching the floor.
The body has a short airborne beat, squashes toward the planted boots and leans
into the run with the legs compensated. Damped springs (fixed 240 Hz substeps)
give gloves, lean, turn bank, head and the crown antenna momentum, lag and
overshoot; avoid replacing them with phase-locked sines. The antenna pivots inside
the crown and is soft-limited. Since 2026-10-26 the hop weight is ballistic: the contact
weight is squared, so the body hangs near its apex for most of each beat and
lands briefly (same .04 hop and .055 squash amplitudes; the boot-lift ceiling in
`movement`/`walk-feel` is .14 because a passing boot is sampled up to .003
higher). The user accepted it from before/after frames at the recorded 30 FPS.
Known trade: at the opt-in 30 FPS cap the landing takes one of five frames
(worst alignment .89 of the bounce, the symmetric cosine reached .75); at the
default 60 FPS it spreads over two frames (.44). `movement` sweeps start
offsets at both rates, so do not judge the hop from one alignment. See [iteration twenty](../history/iteration20-walking.md). The carry socket follows `upperParts` with
the hands; a new pivot without updating the socket can separate bomb and hands.
Keep local/world conversions explicit (`ToGlobal`, arena-local attachment and
`TempleStageView.HeightScale`). `BombThrowRules` owns authority launch height;
changing a cosmetic socket cannot repair a low physical throw launch.

The 2026-12-11 character review keeps the original .190 white arms
and separate round gloves. The arms float with the hands. Keep that gap
to the suit and the spring-driven swing. The dark rose sole inherits the
existing boot roll and squash.

A ground pickup starts at the bomb's last rendered position. The hands
scoop it forward at foot level before raising it past the visor and over
the antenna. A second lerp would cut through the helmet. A quick throw
can arrive in the same snapshot as the pickup, so the throw event also
provides the forward clearance for a release below the crown.
`BombModel` blends back into the flight path as the bomb rises.
The simulation and landing preview keep their shared launch height.
Inspect `model-profile` for the side-on lift and
release, `charge-aim` for launch continuity and `mishap-feel` for player lifts.

## Ghost grip

[BomberModel.Ghost](../../scripts/arena/models/BomberModel.Ghost.cs) gives the free
ghost a forward hover with trailing boots. When the snapshot names a host,
the ghost blends behind the host's rendered helmet. Its gloves reach opposite
sides of the shell and its tucked boots wriggle clear of the crown. Apply this
after movement interpolation, host animation and held-player placement so the
hands follow the same helmet the player sees. The grip scales with Tiny and
Big hosts. During knockdown the grip frame levels out around the rendered
helmet to keep the ghost above the floor. On release the pose blends back to
the ghost's own size and interpolated position. `model-profile` checks glove
contact at all three sizes and the knockdown clearance. `traversal` captures
the battle camera plus two inspection angles.

Ghost bodies rise from 10% to 52% opacity over 1.6 seconds. Godot
[ignores instance transparency on Mobile and Compatibility](https://docs.godotengine.org/en/stable/classes/class_geometryinstance3d.html#class-geometryinstance3d-property-transparency).
[MeshFade](../../scripts/rendering/MeshFade.cs) uses private copies of standard
materials on those renderers so living players keep their original paint.
Run `model-profile` with `--rendering-method mobile` and inspect
`ghost-grip-knocked-down-inspection.png` for scenery visible through the
ghost and an opaque host. The journey also checks revival, disabled roster
colors, kick flashes, ripples, crush dust and burnout fades.

## Knockdown, held and blast-death poses (2026-10-27 source work)

Original Bomberman 64 battle footage (inspected frame by frame, not shipped):
a blasted player becomes a burning, flailing heap that is briefly flung up,
thrashes for roughly 1.5 seconds and vanishes in a white smoke puff; stunned
players show spinning sparkles. The user remembered that death as funny, so the
gag is timing and exaggeration, not gore or copied assets.
[BomberModel.Mishaps](../../scripts/arena/models/BomberModel.Mishaps.cs) layers
three convex sub-poses over `_downBlend`; the weights freeze while recovering,
so leaving any of them never pops:

- **Dazed** (grounded stun): flat on the back about a belly pivot, rocking, boots
  paddling the air, head lolling, swirl eyes (12 cached conforming spiral meshes,
  swapped rather than rotated so they stay on the curved face) and the existing
  stars orbiting the actual head. Impact squash on `knockdown`/`player-land`;
  `recover`/`player-release` add a hop and a head shake.
- **Tumbling** (impact or thrown flight): a starfish backflip that finishes on the
  nearest whole turn and unwinds it (antenna spring shifted with it) before recovery.
- **Held**: face-up across the carrier's raised gloves, wriggling, bicycling and
  windmilling, squeezed `> <` eyes. `ArenaView` turns the victim with the carrier and
  pins its X/Z to the carrier's rendered root; the carrier teeters and spreads its arms.

Blast deaths (not water/fall) spawn [BurnoutEffect](../../scripts/arena/effects/BurnoutEffect.cs)
with the player's last suit color/facing; [BomberModel.Burnout](../../scripts/arena/models/BomberModel.Burnout.cs)
poses a separate stand-in: white zap, soot with white eyes and a sizzling antenna
fuse, a fling and panicked hops while running in place and windmilling inside
licking flames, a stiff beat, then a crumble hidden by the smoke puff (2.4 seconds
total). Authority is unchanged; a fresh ghost fades in over 1.6 seconds instead of
popping on top of the gag. `EffectWarmup` renders the zap, flame and smoke stages.
The `mishap-feel` journey uses the real grapple setup (kicked-bomb knockdown, grab,
remote snipe) and a fixed pose/burnout sheet for screenshots. Its numeric checks
are mechanics; whether the gag is funny is the user's call. Matched before/after
captures and hashes: [knockout-grab-death](../images/knockout-grab-death/manifest.json).

## Closing-wall death (2026-10-28 source work)

A `columns` or `avalanche` elimination now uses [CrushEffect](../../scripts/arena/effects/CrushEffect.cs)
and [BomberModel.Crush](../../scripts/arena/models/BomberModel.Crush.cs): the held
mishap's squeezed eyes, splayed fixed limbs and antenna wobble, a paper-flat
squash that turns toward the camera, and a dust puff. The suit keeps its color.
Only the cosmetic stand-in follows the rendered wall face so the solid Greedy
Trap/Top Rules wall cannot swallow the entire gag. Authority, collision, blast
burnout and water exits remain unchanged. Blizzard avalanches use the same crush
stand-in as closing stone walls, following their rendered snow front.

[Footage research](../closing-wall-death-research.md) distinguishes inspected
boundary exits from our authored flatten pose and timing. `wall-death` drives
real idle players into closing walls in Blizzard Battle, Greedy Trap and Top Rules, checks
cause routing and cleanup, and captures battle views, inspection beats and an
explicitly staged pose strip. `wall-death-regression` combines effect warmup,
wall deaths, Greedy Trap gameplay and the existing mishap showcase.
[Avalanche routing fix and three-map captures](../images/avalanche-crush-fix/README.md).
Agent inspection is not user approval of the art.

## Rejected experiments: do not repeat them blindly

| Failure | Why it passed superficial checks | Better check / retained lesson |
| --- | --- | --- |
| Careful robot/prototype walk | Legs moved and curves were continuous | Judge the whole body at ordinary speed; character needs coordinated weight, shoulders, arms and head |
| Stretching/IK-like white legs | Foot-contact/clearance metrics improved | Actual stems reached 2.49× rest length and hips separated; keep fixed short limbs, accept stylized glide |
| Large foot return overshoot | Smooth endpoints hid excess reach | Measure actual composed reach, not only continuity; the old curve overshot intended amplitude by 40% |
| Almost entire bounce dropped in one frame | Animation looked active in stills | Sample per-frame body displacement and high-frequency derivatives |
| Tiny restrained v0.17 upper-body motion | Leg/boot tests passed | Add actual body/shoulder/head measurements and inspect at battle scale; v0.18 doubles lateral weight travel |
| Side-only inspection | Side view hid torso twist and head balance | Include front/three-quarter and normal camera views |
| Three-quarter camera behind court wall | Actor/state checks and screenshot capture passed | Inspect image content; move the inspection camera so the entire body is unobstructed |
| Longer, slower strides for readability (v0.15–v0.18) | Continuity and whole-body bounds passed | Planted boots skated at ~95% of body speed; measure grip, keep cadence matched to leg reach |
| Phase-locked upper body, welded antenna | Lateral/roll/shoulder spans passed | No momentum on starts/stops; use springs for follow-through and settle |
| “Passing tests means charming” | Numeric bounds describe mechanics | State measured facts; user approval and perceived feel remain separate |

[MovementPlaytest](../../scripts/testing/journeys/combat/MovementPlaytest.cs) measures actual rig
transforms, fixed stem length/hip attachment, bounded reach, boot grip while down,
body/head/shoulder/antenna motion and composed boot continuity. The 1200 Hz diagnostic catches curve-boundary
velocity corners; it is not a rendering-performance claim. Foot-center height
and support/flight fractions are diagnostics, not proof of a planted sole or
terrain IK. Avoid tightening those metrics until they force the rejected stretch.

[WalkingShowcasePlaytest](../../scripts/testing/journeys/rendering/WalkingShowcasePlaytest.cs) walks
ordinary inputs across the real clear courtyard, reverses, settles and repeats
through side, three-quarter and normal battle views. It logs authority/render
positions and rig poses, so a future agent can tell travel stutter from gait issues.
Inspection cameras must remain visible over terrain and restore the original
camera afterward. v0.18's corrected three-quarter offset is evidence of that
specific composition, not a universal camera constant.

## Materials, stage depth and effects

Returning cover uses small rising white particles for the last three seconds.
The [warning effect](../../scripts/arena/effects/CoverRespawnWarning.cs) follows
the remaining time in accepted snapshots and uses the same arena transform as
the restored block. First-use warmup draws its shared sphere material.
Only a cell that showed that warning animates when its cover returns:
[CoverRiseEffect](../../scripts/arena/effects/CoverRiseEffect.cs) grows it from
the floor past full height and settles it in 0.5 s while the motes scatter.
Initial and round-start cover still appears at once. Authority makes the cell
solid on the first frame; the rise is presentation only.
For a `block-respawn` death, [CoverPopEffect](../../scripts/arena/effects/CoverPopEffect.cs)
presses the stand-in face up against the rising block in 0.16 seconds. The
splayed toy recoils, stays flat and disappears in white dust. The upper face
keeps the pose visible from the battle camera. Only the surface height uses
the existing rise clock so a delayed death still shows the full squash.
This original pose follows the December 12 crush request. The
[Rock Garden observations](gameplay-and-ai.md#block-respawn) leave the original
death animation uncertain. `cover-layout` captures impact, hold and dust.

Circuit Garden has its own grass, range marks, banners and low-terrace composition; its camera leaves room for tutorial instructions. [Tutorial visuals and ownership](../tutorial.md) keep this local training arena separate from the battle-map rebuilds.

The user's direction combines the original pyramid's terrace/courtyard composition
with restrained modern stylization inspired by Tunic and Pokémon BDSP. Preserve
the recessed cobbled court, warm readable sandstone, grounded bedrock/foundation
and contrasting water. Avoid solving depth with oversized UI panels, excessive
brightness, decorative geometry over walkable cells or a large empty-water frame.

`BlastStages` owns terrain; `TempleStageView` builds from it. Authoritative tiers
convert to render height through one `HeightScale` (currently 1.35). Keep floors,
ramps, shoreline, actors, bombs and previews consistent. Foundation/water art may
suggest the pyramid grows from the ground without inventing a safe floor. A prettier
waterline cannot change where authority actually kills or supports a player.
During Hurry, the water mesh eases between the accepted clock-derived heights.
The renderer does not run a separate flood timer. The highest refuge stays dry
on both flood arenas.

Fireball descent uses the duration accepted with each warning. Faster late
meteors start at the same height and cover that same distance in less time.

Pyramid (Sunken Temple) uses a roughly 26-degree battle-camera elevation so the tall
terraces fit closer without filling the sides with sea. Keep the complete
playable terrain and standing-character headroom inside the existing HUD-safe
band; do not crop the outer walkways to zoom. Other arenas retain their own
camera directions. The graphical `framing` journey checks 16:9 and 16:10 and
requires Pyramid to occupy at least 67% of the view width. Recheck
`graphics-settings` after camera edits because blur/haze bounds follow the fit.
[Earlier framing comparison](../images/pyramid-framing/README.md).

Pyramid's battle lagoon extends its existing mesh outward without resampling
the shoreline grid. The battle camera uses a farther clip for that stage only.
The `presentation` journey checks the water underneath all four view corners
at every fixed resolution plus portrait and ultrawide ratios. This geometry
check runs headlessly and does not replace day and night image review. The
menu miniature still trims the original water mesh to its stand.

Temple stair backing must end below the pale .036-unit tread, whose top retains
its authored step height. Full-height backing shares the tread's top plane and
causes dark depth-fighting patches as the camera moves. The `visual-glitches`
journey counts the actual rendered top faces at stair interiors across all presets;
its headless mode establishes geometry only. Graphical captures remain necessary.

Stone detail uses shader variation/relief and wetness. Water uses several bent,
nonparallel wave components with matching analytic slopes, depth-derived contact
foam, sky reflections and flood-dependent motion. Its fragment `NORMAL` is in
view space; depth reconstruction handles renderer conventions. The transparent
pass with full alpha is deliberate: sampled depth must contain opaque shore
geometry rather than the water itself. Water renders at priority -16, before
transparent combat effects, and writes depth in that pass with `depth_draw_always`.
Default center-distance sorting let the large sea plane paint over rear-lane
fireballs; omitting depth writes also let submerged fire show over the sea.
Keep both ordering and depth occlusion while preserving the opaque scene copy.
The `visual-glitches` journey checks actual rear-ring fire pixels on every preset,
stair top separation, and a real charged shoreline blast above/below the water.
Godot documents [transparent depth drawing](https://docs.godotengine.org/en/stable/tutorials/shaders/shader_reference/spatial_shader.html#render-modes).
Preserve that rationale when refactoring.

Sunken Temple, Up & Down, Sea Sick, Greedy Trap and In the Gutter use
`TempleStageView.HiddenSeabed` for the deep floor masked by open water. Keep its
geometry, color, roughness and lighting for depth of field, shoreline depth,
indirect light and antialiased edges. Only that floor skips receiving shadows
in battle. Free Camera can drop below a flood, so it restores floor shadows
until the battle camera takes over.
The water, islands, decks and shallows still receive them. Lost at Sea exposes
its floor through the glass and keeps the regular shadowed material. When
changing this boundary, compare both lineups in High, including Night, flood
and free camera views. Inspect the shore and the edges of reflections.

High's water reflection march must validate the **refined** depth hit, not just
its coarse crossing. At an opaque silhouette, bisection can converge on a screen
pixel boundary even when the ray never meets that surface. Sampling its bright
stone color created isolated white particles across Up & Down's open water,
especially at Night. Fade hits whose final view-depth residual exceeds .04–.16
world units. A crossing can still land on a silhouette with a small residual.
Refine it to five steps and fade it when the scene depths on either side differ
by .20–.55 world units. Misses retain the existing sky reflection. Keep the march
jitter to avoid reflected-deck banding.
The graphical `water-surface` journey pins the water clock at three wave phases
and samples clear water across all lighting profiles and presets. High samples
above the speckle limit use a matched reflection-off frame to measure added
contrast. The widened crown link narrows the east sample, so that patch runs
along the water channel. Paired samples below the lighthouse and east sea stack
require visible scene reflections in open sea. These 1600×1000 pixel probes
use the ordinary battle camera. Inspect the captures as well. `visual-glitches`
separately protects foam/fire depth ordering.
Godot's [screen-reading contract](https://docs.godotengine.org/en/stable/tutorials/shaders/screen-reading_shaders.html)
explains why the opaque depth/color copy includes foreground occluders; it cannot
supply hidden surfaces for a reflected ray.
Read [the rendering investigation](../history/iteration8-rendering.md) before replacing
this shader; its fixed daytime Fresnel tint was superseded by the four lighting
profiles below. Verify normal and hurry/flood states from more than one camera.

### Diorama polish (2026-10-25)

The user asked to raise the established chibi look without changing its identity,
citing Pokémon BDSP's water, Tunic's lighting, and Link's Awakening (Switch) /
Echoes of Wisdom. Nintendo describes the latter as a diorama "you're peeking
into" with Link as a ~10 cm figurine, while keeping detail restrained to that
scale ([Haruhana interview](https://nintendoeverything.com/graphic-refining-director-yoshiki-haruhana-on-reimagining-the-visuals-of-zelda-links-awakening/));
reviews describe its tilt-shift edge blur and lacquered, board-game-piece gloss.
Echoes of Wisdom reuses that engine and look ([Digital Foundry summary](https://gonintendo.com/contents/40826-digital-foundry-offers-a-tech-analysis-of-zelda-echoes-of-wisdom)).
The implementation is original shader/material work; nothing is copied.

- **Clear shallows (Medium/High).** `ArtMaterials.WaterShaderFor` compiles the same
  source with `CLEAR_WATER`: refraction of the opaque scene copy, depth absorption
  toward the profile's deep color, drifting caustic webs projected on the actual
  submerged floor, and sparse twinkling glints along the key light's reflection path
  (`StageLighting.ApplyWater` uploads its direction and color). Low keeps the opaque
  variant and pays no screen copy; `TempleStageView` swaps shaders live and re-applies
  uniforms. Flooded courts now show their cobbles; authority water is unchanged.
- **Open sea and seabed.** Nothing lies under the open sea, so its reconstructed
  depth is the degenerate sky/far plane. The shader now detects that explicitly and
  keeps the authored lagoon tone, mottled by real wave height and deepening gently
  away from the island. An unseen opaque `Seabed` box at `TempleStageView.SeabedHeight`
  (matching `seabed_height`) gives depth of field a real surface: Godot's DOF reads
  opaque depth, so without it the whole transparent sea blurred as distant sky.
  Anything at seabed depth counts as open sea and is never revealed. The menu
  miniature hides its seabed.
- **Shoreline foam.** A crisp contact line plus one soft band travelling outward,
  still masked by shore slope and vertical depth so flooded paving shows no foam grid.
- **Diorama depth cues.** `BattleCameraRig.PlayableDepth` records the nearest/farthest
  axial view depth for depth of field; `PlayableDistance` separately measures the
  farthest radial distance for Godot's depth-mode fog. Both use the effective camera
  transform, including projection offsets. `ArenaView.ApplyDepthCues` keeps blur and
  haze outside their respective bounds. `graphics-settings` checks every battle arena
  and Circuit Garden and oblique inspection views, against actual terrain and
  standing-character extents. Camera changes remeasure the bounds.
  Aerial perspective stays off: a camera
  looking down would sample the dark lower sky and grey the sea. Blur is off on Low.
- **Player nameplates.** The ordinary battle camera projects the rendered player
  anchors onto a native-resolution canvas below the HUD. High's diorama blur
  reads the background behind a tag, so drawing names after the 3D pass keeps
  them sharp even over distant water. The canvas retains the model's anchors
  and matches the former on-screen team palette and dark outline. A floor for ordinary tag sizes improves
  distant readability without removing the existing long-name width limit.
  Free Camera hides player names.
- **Lacquered toys.** `ArtMaterials.Toy` adds a thin clear coat and a soft light rim to
  characters, bombs and pickups. Geometry, proportions and animation are untouched.
  The shared finish uses gentler specular highlights (.35) and coat (.35 strength,
  .24 roughness) so small white reflections are less distracting on characters,
  bombs, pickups and painted scenery in menus and matches. Bomb shells use .32
  roughness to spread their highlights; suit/bomb recoloring keeps this finish.
- **Painterly terrain.** Stone gains per-block warmth, broad warm/cool weathering,
  risers that deepen toward their submerged roots and an algae fringe at the waterline
  (the castle sets `water_height` far below so it stays dry). Garden turf gains tufts,
  sun-warmed patches, sparse tiny flowers on Medium/High, and grounded wall gradients.
- **Light and bloom.** Cooler, slightly more saturated ambient in Morning/Midday/
  Afternoon gives Tunic-like colored shadows against the warm key (Midday key 1.07).
  A small glow bloom softens highlights; High adds half-resolution SSIL bounce.

Lessons: compare against the baseline capture at full resolution before tuning.
A dropped `vertex()` once zeroed the world-position varying and looked like a fog,
DOF or palette problem; one diagnostic frame writing the suspect values as
emission found it. Close-up concentric banding on the helmet predates this work.

### Blizzard Battle frozen snowfield

The surrounding snowfield and sculpted grotto banks share the same world-space
snow material so the field reads as one surface to the frame edges. The
playable court, interior wall bands and lee pond are ice.

[Stage contract](../blizzard-battle.md), [reference research](../blizzard-battle-research.md). `TempleStageView.Blizzard` builds opaque cyan ice, original violet faceted cones and snow-capped glacier walls. `ArtMaterials.Blizzard` owns world-space frost/fracture/strata textures; `BlizzardWeather` animates a bounded MultiMesh from accepted wind. Preserve shared graphics/lighting, depth-writing ice, local pause and camera-safe near walls. The user rejected the initial small spires: their tops now reach 1.755 render units and their bases span .94. Stage `coverHeight` drives both meshes and projectile collision/landing, including the miniature and aim preview. The miniature crops its exterior independently. New artwork is procedural; reference archives never ship. Keep the foundation below the ice slab to prevent coplanar flicker. Godot 4.7 shaders use `CLEARCOAT_ROUGHNESS`; the former `CLEARCOAT_GLOSS` name is rejected by the live compiler.
### Stage scenery and ambient life (2026-10-26)

Every arena now has original surroundings under one `StageScenery` node:
lagoon ruins and palm islets (Sunken Temple), a meadow with a windmill and brook
(Rock Garden), a lighthouse coast (Up & Down), a Black Fortress-style sky citadel
with crag, turrets, banners, clouds and stars (Top Rules), a pine/igloo/penguin
snowfield (Blizzard Battle), boats on Greedy Trap's reservoir and a training
harbor (Circuit Garden). Small animations (boats riding the real water, gulls,
flags, flames, sails, beams, butterflies, penguins) run from
`TempleStageView._Process`. Scenery has no collision and never enters a passable
cell's standing volume. Menu miniatures skip it. Top Rules keeps its dark
backdrop; its emissive stars and flames disable fog. [References, composition
and rules](../stage-scenery.md).

### Greedy Trap presentation

The exterior uses a Blue Resort-informed fortified reservoir. The canal runs cobalt
by day and indigo at Night, with stretched ripples and a pale wheel race. The
watergate's low deck and shore buildings stay in the side margins of the battle view.
Blue Resort's masonry and water gates informed the composition, and Super Bomberman
R's Lagoon illustrates how to keep the waterside values quieter than the play area.
[Nintendo's Blue Resort illustration](https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_Bomberman64_EN.pdf#page=9) ·
[Konami's Lagoon screenshot](https://www.konami.com/games/bomberman/r/s/img/ss_battle10_l.jpg)
The waterwheel rotates alongside the west quay in the canal, on a fixed
axle and bank-mounted pedestal. Keep the rotating timber clear of the bank
and fortress throughout its turn; `greedy-canal` retains the geometry regression
and labelled inspection views at every graphics preset.
All scenery stays outside/below play, remains separate from compression and is
hidden in the menu miniature. [Background sources](../greedy-trap-background-research.md).

Greedy Trap has independently authored cobbles, burgundy brick, teal floor tiles,
pale ring paving and gray-green destructible masonry, plus compression flywheels
and pulsing amber inlays. It uses the enclosed-arena camera, ordinary lighting
profiles and all graphics presets. The basin is safe opaque paving, with no
lethal-water plane. [Stage and visual contract](../greedy-trap.md),
[inspected original references](../greedy-trap-research.md).

### Sea Sick ship presentation (2026-11-15 source work)

[Sea Sick](../sea-sick.md) uses one rendered ship parent for terrain, actors,
cover, effects and throw guides. Its gentle roll/pitch leaves the ocean plane,
sky, camera and HUD fixed. Preserve the local/global conversions in `ArenaPoint`,
`ScreenPoint` and the throw reticle. Motion is cosmetic and pauses locally;
there is no ship-specific drift or gravity. Warm timber, green gunwales, the
central mast/two forward posts and barrel cover define the stage. The masthead
may extend beyond the combat frame; playable floors and standing actors remain
HUD-safe. The surface scrolls astern and the bow, side wash and stern wake
follow the cutter. The lighthouse shoal moves on all presets. Medium and High
keep passing vessels in the same staggered world-space loop, including their
wakes. Keep the wrap beyond the camera for the full geometry and shoal surf. The sailing motion follows the same pausable
clock as the pennant, and the menu miniature omits the ocean and traffic.

### Top Rules castle presentation

[TempleStageView.TopRules](../../scripts/arena/stages/TempleStageView.TopRules.cs)
builds original gray masonry, brass-framed slate bridges, pale junctions,
teal stair treads and a patterned wine-red court from the authority layout.
Bridge undersides are thin, with visible space below. Roofs, stairs and window
sills follow the received upper-deck height so guest clients can draw either
revision of the castle. Keep the red court above
the foundation and deck paving above its structural slab; coplanar tops caused
large gray patches on Low even when the High capture looked correct. Keep decorative banners,
columns and warm edging outside the actual passage volume. No original textures
or models ship. The castle has its own steeper battle-camera fit and a low near
wall. A camera-space cutaway reveals lower-court players through the near wall
and the raised walkway in front of them. The opening follows each living
player's rendered position, and the masonry still casts shadows and uses the
authority's supported height. Retain HUD-safe framing at 16:9 and 16:10.
Local lighting and graphics presets continue to apply. The `top-rules` journey
captures the real menu miniature, four-player opening, lower traversal/aiming,
upper crosswalk, four stairs, night, eight-player combat, real dropped loot below
a bridge and inward wall closure. Pickup meshes must use the snapshot's accepted
`y`; querying the topmost terrain surface moves lower drops onto a bridge.

The 2026-11-15 [orbital surroundings pass](../top-rules-orbital-polish.md) keeps
this castle and playable geometry. Soft painted planetary bands and broad opaque
annuli replace the bright regular stripes and thin luminous rings; a smaller
blue world and restrained nebula keep attention on the court. Inspect ordinary
battle captures as well as the full ring in an establishing view.

The 2026-11-28 observatory pass mounts a brass-and-enamel crescent and engraved
moon phases below the near coping, with round supports meeting the existing
meridian. Three arched windows across the rear wall include a leaded star
chart. Teal stair treads, warm bridges and the wine-red court distinguish
the two stories. The crescent and windows belong to the core castle and appear
in the menu miniature. A domed telescope station on the west island stays
visible on Low. Its tracking and the moth in the east sky use pausable scene motion. Inspect
`orrery-keep` and `top-rules` for the rail joins, the composed battle view,
and Midday/Night contrast at both stories.

Reference cues were the mechanical setting in [Bomberman 64's Black Fortress](https://www.gamesdatabase.org/Media/SYSTEM/Nintendo_N64/Manual/formated/Bomberman_64_-_1997_-_Nintendo.pdf),
the dense but legible battle grids in [Konami's Super Bomberman 2 gallery](https://www.konami.com/games/bomberman/collection/us/en/),
the single-theme arenas in [Super Bomberman R](https://www.konami.com/games/bomberman/r/asia/en/about/),
and the use of perimeter architecture in [Super Bomberman R 2's Castle mode](https://www.konami.com/games/bomberman/r2/us/en/castle/).
The setting as a place with a specific purpose draws on [Bomberman '94's Kura Kura Castle](https://dds.konami.com/games/manual/pcemini/jp_Bomber94.pdf)
and [Saturn Bomberman's MeanieLand amusement park](https://manualzz.com/doc/23194932/sega-saturn-bomberman-video-game-instruction-manual).

### Up & Down suspended arena (2026-10-24)

Up & Down uses the Top Rules dithered cutaway to keep living players readable
below the raised routes. The ring, crown, bridges and flights only open in
front of the rendered player and above their feet, so the lower floor and
background routes remain intact. Paving and decorative inlays use the same
opening. The effect follows the current camera, keeps full shadows, and does
not run in the menu miniature or change collision.

[Stage contract](../up-and-down.md), [original references](../up-and-down-research.md).
`TempleStageView.UpAndDown.cs` builds pale stone piers, recessed square friezes,
purple perimeter panels and six sloping flights with yellow landing arrows,
a green summit mosaic, thin suspended links and the low four-panel deck.
All geometry/materials are original procedural work. The crown keeps its shallow
frieze without a pillar. Its underside must reveal the lower stair landing and
the crossed ramp silhouettes. Bridge tiles render their `below` surfaces
separately; no foundation may fill an underpass. Both camera
fitting and framing checks include lower surfaces and standing headroom.
The 2026-10-25 correction separates paving from structural tops (including the
crown) to prevent depth fighting. Up & Down has its own gray stone destructible
cubes with square insets and pale rims. The menu instance uses an opaque circular
sea inside its round stand and trims deep supports at the stand; gameplay keeps
its full foundations and quality-dependent water.
The authority's fractional ramp endpoints drive the render slope; visual treads
sit just above it. The ordinary battle camera remains distinct from oblique
inspection captures. All four existing lighting profiles and graphics presets
apply to the new arena. Older packets without bridge surfaces retain generic
terrain rendering. The shared menu plate builder uses clockwise faces with
outward normals; `asset-audit` retains the winding regression. `menu-preview`
exercises preparation, preset changes, asset inspection and real setup navigation;
setup checks the rendered green summit as well as settings state. Agent image
inspection is still required.

### Living stage worlds (2026-10-27 source work)

The accepted lacquered figures, painterly surfaces, High premium tier, water
reflections, lighting profiles and battle camera remain the visual baseline.
The living-worlds pass enriches the three dry battle arenas around that baseline:
Rock Garden gets rooted wind-driven grass and leaf clusters; Top Rules gains
painted planets, rings, a moon and slow orbital debris around its sky castle;
Blizzard mixes glacier shelves/icicles and bare frosted trees with smaller pine
groves, plus wind-driven snowfall across the surrounding snowfield.
[Inspected Nintendo/Konami references](../living-stage-worlds-research.md)
distinguish franchise evidence from these original adaptations.

`ArtMaterials.Ambient` owns opaque foliage/planet/nebula shaders. Their
`ambient_clock` comes from the stage's scenery clock, freezes with local pause
and stops advancing while Low hides scenery. Foliage roots remain fixed; vertex
bending affects decorations outside the stone enclosure. Existing High lawn
gust shading remains on the playable grass. Blizzard retains its existing court
snow budget and adds one bounded exterior MultiMesh, sharing accepted wind and
pause state; Low hides the exterior layer.

The `stage-scenery` journey retains Midday/Night and labelled establishing
captures, adds High/motion captures and pause checks, and audits every individual
MultiMesh instance against standing space. Only the tiny weather flakes may
cross play space. Miniatures still omit scenery. These checks establish geometry,
motion and visibility contracts; inspect actual captures to judge the artwork.

### Four stage lighting variants (2026-10-23)

The user requested **Morning, Midday, Afternoon and Night**, selected personally
for local play and by the server online. Settings → Local lighting persists in
`PlayerPreferences` as `video/stageLighting`; Midday is the default. Changing it
while locally paused updates the current arena without restarting the match.
Online preference edits save the local choice but never override server lighting.

[StageLighting](../../scripts/arena/StageLighting.cs) owns the four coordinated
key/fill/ambient, sky, fog and water profiles. Morning uses soft warm lateral light;
Midday has a higher sun and turquoise water; Afternoon uses amber light, longer
shadows and mauve reflections; Night uses blue moonlight, indigo water and enough
fill to retain silhouettes, stairs and aiming markers. All arenas reuse
these profiles. Menu theatre lighting remains separately authored.

On 2026-12-06 the user confirmed that Morning, Midday and Afternoon read correctly.
The user asked for a darker Night that lets the small map lights shine. Night
keeps the pearl moon hue but uses a much dimmer key, less ambient light, a navy
sky and darker water. Its total light is now clearly below every daytime profile,
so each map's night-only lamps, windows, lanterns and beacons stand out. Bomb
lacquer rims, explosions and characters must remain readable against it.

The 2026-12-11 exterior lighting pass keeps those four profiles. Use
[TempleStageView.NightLamps](../../scripts/arena/stages/TempleStageView.NightLamps.cs)
for local accents. `NightGlass` gives visible surfaces a daytime finish and
night emission. `NightPool` casts a short, unshadowed pool on Medium and High
and switches off on Low. Parent the light to its carrier so the light follows
the rising lotus pads, the cargo barge, the work lighter and the salvage boats.
Keep steady lamps clear of the lock's current indicators and the salvage
platform's wave signals.

Up & Down pairs the lighthouse windows with cool light inside the sea arch.
The Top Rules telescope and moth use luminous surfaces without extra lights.
Rock Garden and Field of Grass share one firefly batch per stage on the outer
banks. Its drift and glow follow the pausable scenery clock. The batch stays
hidden by day and follows the optional scenery budget on Low. Blizzard Battle
keeps the existing contrast between the grotto, camp and blue snow.

`ArenaView` supplies a procedural sky radiance map for specular reflections.
The fill is `LightOnly` so it cannot invent a second sun. Explicit ambient color
keeps shadow readability independent of the reflected sky. This follows Godot's
[sky radiance contract](https://docs.godotengine.org/en/4.7/tutorials/shaders/shader_reference/sky_shader.html)
and [spatial normal/material outputs](https://docs.godotengine.org/en/4.7/tutorials/shaders/shader_reference/spatial_shader.html).
These are sky reflections, not reflections of characters or terrain; SSR remains
off. Medium/High refract the opaque scene beneath clear shallows (see diorama polish). Fine water ripples fade with pixel footprint, and normal
variance softens distant specular highlights. Stone grain is similarly filtered;
cobble now receives relief and the same irregular, shinier wet band as masonry.
Authority water height, flood damping and the opaque-depth sampling pass remain.

`BlastSession` publishes `stageLighting` on every state snapshot. The lobby seed
selects the first profile, then successive rounds cycle all four; selection never
consumes gameplay RNG. Late join/reconnect uses the same complete snapshot.
Missing/unknown lighting from older servers falls back to Midday. An updated
server is required for online variation; a client update alone cannot provide it.

`stage-lighting` exercises the native settings dial, persistence and paused
session continuity, all forty battle stage/time combinations, nighttime bomb aiming,
and actual flooding from battle and shoreline inspection cameras. It belongs
to graphical `all`. `network` checks both clients' shared lighting and rejects a
personal override; managed game checks cover round cycling, seeds and reconnect.

Source verification is retained in `artifacts/iteration24/`: managed passed
1,475 game / 143 client / 53 AI / 19 audio checks, 36 soaks and a real staged
server smoke; headless passed 868 checks. The final graphical receipt and
captures are in `graphical/playtest/20261023T232734.727626Z-all/`. The four looks
were inspected on every stage and from flooded-shore cameras. The same complete
graphical suite passed on the rebuilt v0.24.0 export (2,426 checks / 225 captures).
The signed release and existing shared server are delivered; see
[verification](../verification.md). Agent inspection does not imply user approval
of the art direction.

## Graphics settings and preset policy

Production uses Forward+ and Metal on macOS. Settings also exposes saved display
mode and resolution controls; [display behavior](input-and-ui.md) owns their
window sizing, fullscreen 3D cap and restart persistence. `DisplayModeController`
combines that cap with the graphics preset's scale, retaining native menu density.
Settings → Graphics selects Low,
Medium (desktop default) or High (iOS default).
On iOS and iPadOS the Metal Mobile renderer keeps High material detail,
2× MSAA, glow and a 2048 sun shadow atlas. High uses native 3D resolution.
Low and Medium apply preset scaling after a 1.6 megapixel budget. The UI stays
native. Wide iOS battle windows ease to a shallower angle above 16:9 so the
existing camera fit brings the stage closer. The tablet and lesson viewpoints
stay unchanged. Desktop screen-space
occlusion, indirect lighting and camera blur require Forward+.
The 60 FPS target applies to iPhone 16 Pro Max and 11-inch iPad Air M2. See the [historical rendering research](../graphics-research.md)
for earlier preset budgets and native Metal measurements.
`GraphicsQuality` owns the live viewport/postprocess/shadow policy, while
`RenderSurface` sizes decorative menu worlds in output pixels. Root antialiasing
alone does not affect those separate worlds. Keep native Buttons for focus/input
and redraw cached plaques when their state, size, visibility or preset changes.
Opaque menus disable the hidden arena's root 3D pass; paused-match overlays retain it.
Animated menu worlds (backdrop theatre, lobby/online/winner `CharacterPreview`)
render every display frame on Medium/High and at 30 Hz on Low
(`GraphicsQuality.MenuFrameInterval`). The local roster, Online Battle suit
preview and Results podium share [the dusk lighting rig](../../scripts/ui/menu/MenuTheatreLighting.cs),
with a shadowed warm key, cool fill, violet ambient light and High-only SSAO.
The small online room roster previews use their studio rig with sky-fed
reflections and SSAO on Medium/High.

The preset details below describe Forward+. Mobile uses bilinear scaling
at reduced resolutions and skips SSAO in the arena and menus, SSIL and
camera depth of field. iOS also caps High shadows at 2048.

Low uses 75% arena resolution with spatial FSR and FXAA in place of multisampling.
It omits arena sun shadows, SSAO and glow. The playable geometry, toy silhouettes,
lighting palettes, glossy color, hazard telegraphs, shoreline and terrain landmarks
remain. It hides the `StageScenery` decorations and Sea Sick's passing traffic.
The cutter, moving sea and lighthouse shoal remain recognizable.
Medium uses 90% arena resolution with spatial FSR, 2× MSAA, half-resolution
low-quality SSAO and the authored glow. The 2048 sun map uses two splits, without
`StageScenery` meshes in its caster list. Exterior scenery and characters
keep the authored per-frame motion.
High stays at native resolution with 2× MSAA, 4096 shadows and restrained
menu contact shading. All menus remain at
output pixel density with preset AA and no temporal AA.
Low skips fine shader noise/ripples and keeps opaque water. Medium keeps clear refracting shallows,
and High alone adds caustic webs and sun glints (`WATER_SPARKLE`), diorama
depth of field, contact-hardening sun shadows outside Rock Garden,
half-resolution SSIL bounce, screen-space scene reflections in the
water (`SCENE_REFLECTIONS` variant) and
the `quality_premium` surface tier on every stage shader (layered ice, carved snow
and glitter, lawn wind and lichen, joints with depth, mica flecks, glazed pool
tiles; upload it with `GraphicsQuality.ApplyShaderDetail`). Opaque SSR stays
off: it showed no mirror on the ice for about 2 ms. The 2026-10-27
passes record these choices, and the subsurface-figure and wider-shadow-kernel
ideas the user rejected on sight, in [graphics research](../graphics-research.md#high-premium-and-medium-balance-2026-10-27).
Arena shadow depth bias doubles for Morning/Afternoon. Medium's smaller atlas
needs more bias to avoid diagonal self-shadow marks under grazing light.
A switch back to High restores the authored scenery caster modes.

High gameplay uses half-resolution Low SSAO, half-resolution Very Low
SSIL and bilinear glow upscaling across all stages and times of day. Lamps,
shadow filtering, reflections, glow strength and render scale stay the same.
Godot applies these filters globally. `GameRoot` selects them on entry to
Match and restores the preset defaults for Pause, Free Camera and menus.
Stage and lighting changes keep the same filters. The controlled full High
capture explicitly selects the gameplay settings while it owns rendering.

Stone/water share immutable Shader resources but have independent ShaderMaterial
uniforms. Stone seams and fine noise use pixel-footprint filtering; wet highlights
use normal variance. Do not share mutable water height or palette across scenes.
Stable water uniforms are uploaded only when changed; the shader TIME still animates.
`graphics-settings` checks native selection, persistence, malformed saved values,
live scene changes, sampling at supported sizes, idle redraws and all stage/preset
pairs. `network` also changes quality while retaining the same connection and
server lighting. Renderer timings in a VM are not native M-series benchmarks;
zero GPU timing is unavailable evidence, never zero cost.

### Menu startup render targets

Keep the authored or last valid `RenderSurface` target while Control layout is
pending or below 32 output pixels in either dimension. High's contact shading
requires a depth mip pyramid; shrinking a newly created menu to 2×2 can produce
`Too many mipmaps requested` and a native renderer crash before startup finishes.
Changing to High after layout does not cover saved-High startup. The graphical
`render-surface-startup` regression draws actual High preview geometry before
layout, at the minimum target size and after normal sizing resumes.

### First-use effects

Arena selection retains one real miniature per battle map. On a GPU, startup
builds and draws them sequentially behind “Getting ready…” before enabling menu
input. On a verified software rasterizer (`RendererBackend.SoftwareRasterizer`:
llvmpipe/lavapipe or WARP), the first screen shows no miniature and their
pipeline compilation dominated startup, so startup skips them. The first page
with the arena dial then prepares all ten behind “Getting ready…” before it
accepts input (measured 2026-11-29: miniatures were about 55% of hosted
llvmpipe startup; [details](../performance-research.md#software-renderer-startup-2026-11-29)).
In both cases, choosing a map never compiles pipelines. Those miniatures also
warmed gameplay pipelines, so a software rasterizer warms an arena's real
terrain, scenery, covers, sky and lights (`ArenaView.PrepareStage`) before play.
It does this once per arena and format: behind “Getting ready…” before a local
match takes input, in the background while an online lobby shows its arena, or
at the match intro if the arena changed too late. Never mid-round. The carried-bomb
arc owns its material, so freeing the last arc releases its shader and pipelines.
During the intro, a software client draws one small arc in the lit arena, then
hides it without freeing it. Preset changes redraw the retained scenes behind “Applying graphics…”, using
the new MSAA/environment policy and restoring the selected map. Hidden arena
preparation renders every preview and checks pixel readback with the longest
viewport edge capped at 512 pixels. It restores the display-size viewport before
showing the menu. Only the
selected miniature is visible and processing. Keep these resources alive so
revisiting a map does not rebuild geometry or recreate its shader pipelines.
Headless QA builds miniatures on demand without claiming render preparation.
Blizzard Battle's miniature primes the immutable battle grotto and crown mesh
cache. The menu renders the court, cones, and cropped snow rim on the stand.
The native `stage-entry-benchmark` measures
full battle entry and cross-stage revisits separately from the preview journey.
Battle camera fitting uses unique support points and reuses the projection
matrix throughout a fit. A native `framing` comparison checked all ten maps at
two aspects. [Load timings and framing evidence](../performance-research.md#camera-fitting-across-all-ten-arenas-2026-11-28)

`map-preview-loading` cycles every map in both directions through Setup,
Practice and room settings at every preset. It checks that every preview is
prepared before the dial accepts input (at startup on a GPU, deferred on a
software rasterizer), actual scene reuse and
inactive processing, and rejects synchronous Mesh/Surface/Draw compilations.
Frame intervals in its fixed-step receipt are stall diagnostics, not a native
GPU throughput benchmark. `setup` retains the miniature bounds and subsequent
gameplay-scene checks.

`EffectWarmup` renders the real bomb/explosion, kick, exit and ghost/fading
variants in a temporary 128×128 world with the current MSAA and arena environment.
Startup shows “Getting ready…”; a changed preset shows “Applying graphics…”
before restoring control. Local matches remain paused and online sessions keep
their normal ongoing authority. No simulation, audio or haptics run in the scratch
world. A bounded draw fallback handles background/new native windows, and actual
readback confirms rendering before the temporary world is removed.

Warm the current format after MSAA changes. Trying to prewarm several MSAA levels
once at startup left Low's first effects creating new pipelines. Keep immutable
shader/material resources alive: the bomb trail material is shared so freeing
scratch instances cannot discard its warmed variant. Do not reset OS shader caches.

`first-use-rendering` runs before other visual tests in `all`, creates ordinary
bombs, waits for actual explosions and checks Mesh/Surface/Draw pipeline deltas
at every preset, including after garbage collection. Background specialization
is recorded separately. `--cold-effects` is a deliberately failing diagnostic
that disables preparation only during that scenario; it retains a red witness.
See [measurements and sources](../graphics-research.md#first-use-rendering-evidence).

A headless shader-source assertion cannot prove GPU compilation, balanced
lighting or quality. Test the real renderer; profile real-time play separately
from fixed-step Movie Maker captures before claiming performance improvements.
Ordinary launch restores saved display settings; QA starts windowed. Neither proves OS Game Mode.

### Performance work that preserves presentation

Procedural rounded/beveled boxes, helmets and face patches index identical
complete vertices after normals are generated. Triangle order, winding, normals,
UVs and geometry remain unchanged, including transparent ghost drawing. Mesh
checks must traverse the index array rather than assuming consecutive vertices
form a triangle. `asset-audit` records ordered expanded-stream hashes for matched
comparisons; indexing reduces summed character mesh vertex entries from 83,288 to 21,172.

Snow keeps its authored positions, wind integration and 72/152/240 preset counts.
It uploads one reusable MultiMesh transform buffer, in Godot's 3×4 row layout,
instead of crossing the C# boundary for every flake. The audit samples motion
through quality changes and records a transform-stream hash. Identical hashes
establish motion equivalence; update microbenchmarks are separate from FPS.

HUD tokens retain cached drawing commands while their displayed fields are
unchanged. Status, equipment, names, suit, wins and native resizing still redraw;
the win-star animation runs until it settles. Arena presentation reuses unchanged
cover data and frame-invariant interpolation factors without changing motion.
See [performance research and measurements](../performance-research.md) for scope
and candidate experiments. Preset values remain unchanged.

Cache the Godot `StringName` for uniforms written every frame. Keep the values
local to the scene. `TempleStageView` packs the cutaway arrays and ship inverse
once per update for all materials that consume them. `ExplosionView` derives
each particle pose from its initial data and current age, so hidden layers can
skip transform uploads. Preserve that property when handling a late snapshot
that first shows an explosion during its smoke phase.

Shader early-outs are allowed only for terms that are exactly zero, and must be
proven byte-identical on native Metal at High and Low. Rewrite the live shader
resource's code in place for A/B frames: new shader objects reorder draws.
Sine-hash noise is sensitive to compiler fusion, so moving it into a branch can
change speckle. See [exact early-outs](../performance-research.md#gpu-pass-costs-and-exact-shader-early-outs-2026-10-26).

Pickup **symbols** were enlarged independently of their baseplates: `PowerupModel`
scales only its icon subtree and lifts it clear of the plate through its bob cycle.
Preserve the requested distinction. Bomb mesh size is also separate from collision
and blast radius; changing visuals must not silently enlarge damage or block paths.

Explosions evolve with pump tier through their actual ignition/bloom/decay shapes,
not merely a uniformly scaled sphere. `presentation` witnesses tier variants and
hand/kick/water/death cues through accepted events. Follow event sequence handling
so repeated snapshots neither replay every sound nor lose short actions. Audio
is original synthesized PCM: keep bounded peaks, clean edges, caching and voice
limits; listen to captured output as well as checking sample statistics.

### Sound cues

The menu confirm, start signal and victory fanfare share a D–A motif. A planted
bomb has a hollow knock, and each accepted pump raises the pitch. The three blast
sizes share a quick attack but build progressively deeper, longer tails. The
knockout slides down after the flash so the impact gets the first beat.

The five [pickup badges](#pickup-personality-2026-10-27-source-work) share a
coin strike. Upgrades ring high, abilities play a two-note answer, bomb types
play a short arpeggio, boosts sweep up and hindrances bend down.
[BattleAudio](../../scripts/audio/BattleAudio.cs) counts all five as `pickup`.
Select the sound from `lastPickup` when the accepted serial advances. Knockdown
and recovery have their own sounds, and escaping a grab uses recovery.

## References and finish criteria

Use [character references](../history/iteration16-character.md), [current rig decisions](../history/iteration18-walking.md)
and [asset audit boundaries](../asset-audit.md). Official 2D action art, official 3D
renders, original-game footage and user screenshots answer different questions.
Long-limbed modern artwork is not permission to undo the compact original-game
silhouette. Record source URLs and what was observed; keep downloaded references
out of distributed assets and retain original procedural work/licenses.

Finish a visual change when the reported view/action has an inspected before/after,
required numeric invariants pass, shared poses remain sound, the ordinary battle
camera is checked, and published screenshots/clips match delivered code. Record
what remains subjective instead of claiming that all tests prove artistic success.

## Iteration23 sandbox visuals

Remote blue bombs hide the complete combustion fuse assembly, retaining their
command indicators. Red bombs keep a red shell but use blue blast cores, rings,
shells and billows. Purple bouncing bombs match their pickup color. Fast bomb
equipment and its mint shell/icon were removed on 2026-10-25; the existing gold
boot pickup represents the temporary Haste player buff;
Focus uses a cyan target symbol. Charge progress drives tension before the accepted
pump animation. The fifth-tier Pyramid summit is a low mosaic, keeping playable
space and rear water falls visible. Recheck camera fit on all enlarged arenas.

## Pickup personality (2026-10-27 source work)

The user asked for pickups with more personality that follow the existing toy
style. `PowerupModel` keeps its root scale, unchanged gold plate, enlarged icon
subtree and bob, and changes only what sits on and above the plate:

- **Stamped coin.** An ink lip under the plate echoes the menu's stamped keys;
  an inset badge names the family: coral upgrades (Blast/Bomb up), aqua
  abilities (Heart/Focus), indigo bomb types (Remote/Power/Bounce), mint helpful
  effects (Tiny/Haste) and violet hindering effects (Big/Slow). At battle
  distance the badge and silhouette carry recognition; faces read up close.
- **Faces.** Flame, bombs, heart, bounce ball, Tiny/Big heads and the snail use
  the bomber's simple tall eyes (cream on dark shells) and blink. The Power bomb
  frowns; the bounce ball's eyes are closed ^ ^ strokes. No white glint dots:
  the user found small bright highlights distracting.
- **Symbols.** Flame with tongues; bombs with fuse and spark (Power bomb's spark is
  the blue of its blast); a blue remote with the remote bomb's green lamp; a
  bomber head small or swollen with inward/outward chevrons for Tiny/Big; a
  winged sneaker for Haste and a snail for Slow.
- **Motion.** Icons sway toward the battle camera and twirl once every 4.2 s at a
  position-derived phase instead of spinning continuously. A short ease-out-back
  pop plays when a reward appears. Each kind has its own idle: flicker, lub-dub
  beat, hop with squash, closing reticle brackets, breathing head, running boot
  and flapping wings, creeping snail with wobbling stalks, blinking lamp.
- **Budget.** Faces, trim and the stand skip the shadow pass. Icons stay within
  the asset audit's bob clearance above the plate.

`pickup-showcase` captures a labelled studio lineup of all eleven kinds at the
battle-camera angle (two animation instants) plus both restricted Sunken Temple
practice caches from the battle camera and a closer inspection camera.
[Before/after captures and receipts](../images/pickup-personality/manifest.json). Agent review is not
user approval of the art.

## Rock Garden reconstruction (2026-10-24)

Rock Garden has its own procedural turf, weathered gray limestone, five round
columns, pale central paving and faceted destructible boulders. It renders dry
land beyond the authority-owned enclosure instead of the temple sea. Scenery
outside the walls is visual only. The column and cover crowns use shared throw
support heights; the paving is a shallow cosmetic layer. The stage selector
uses the real square layout. See the [stage contract](../rock-garden.md).

The menu miniature trims `GardenExterior` to the display footprint, matching the
bounded ocean on other arenas. Duplicate its cached box mesh before resizing so
the gameplay exterior stays full-size. `setup` checks the visible miniature's
bounds and launches Rock Garden afterward to verify gameplay scenery is intact.

2026-11-15 fresh advisor refinement candidate: the enclosure keeps its exact
wall crown and cells, with four continuous cream half-round coping courses.
Three broad lichen sections soften the stone. Four owned smooth boulder
variants retain the .5-cell radial envelope and authored cover height, with
warm two-tone paint rather than grey faceted shoulders. A darker, quieter
outer lawn and four mown border strips remain in core presentation on Low;
flower beds/butterflies are thinned and the windmill/bridge is the single
vignette. Other GardenSurface consumers keep their existing shader defaults.
`rock-garden` now audits actual indexed winding, boulder bounds, coping crowns
and the below-floor core border before its ordinary traversal/combat/meteor
journey. Green geometry checks do not replace matched Low/Medium/High native
review, including Night and a labelled oblique view.

2026-11-16: [Roundstone Orchard](../rock-garden.md) supersedes that candidate's
uniform cover/bright coping with two stone profiles/palettes, carved moss
shoulders and a core mill/fruit branch. The camera is retained after measured
footer clearance; no bees, petals or new physics are introduced.

2026-11-28. Rock Garden's exterior orchard trees each use one smooth crown
with a broad asymmetric shoulder and a tapered trunk. Native shadow controls
isolated fine bands on the turf, crowns and masonry to the High sun's
contact-hardening pass. Rock Garden uses a wider directional shadow filter on
High and retains its premium turf shader and animated meadow.
The `rock-orchard` journey captures Afternoon to expose grazing-light artifacts.

## v0.28 reference fidelity

[Stage comparison](../stage-fidelity-research.md) and [explosion sequences](../explosion-fidelity-research.md) record inspected original imagery and limits. The integrated castle has taller authored walls and side banners; Up & Down uses rounded/fluted supports inside its solid footprint; Rock Garden's center crown is 1.35 units versus .9 for its outer columns. Original reference assets remain outside Git and exports.

Explosions use one round world-space fireball, brief sharp charged flares, an expanding cyan power wave and transparent fade. This supersedes the earlier offset billow spheres, ordinary ground torus and brown cloud. Only the cosmetic group compensates the 1.35 tier-height scale; the faint danger shell retains mapped authority extent. Damage radius and fuse stay in the simulation. Castle thin-deck blast permeability is an explicitly researched rules change, separate from the effect geometry.

**Explosion v2 (2026-10-25).** The user asked for more style, identity and a
more modern look. Re-inspection found the original's signature: a white/yellow
**star** inside the fireball (and inside the teal power body), plus white rim
puffs and a thin double ring for power bombs. See the
[research](../explosion-fidelity-research.md#2026-10-25-star-core-and-v2-layers).
The one body is now a lumpy, noise-boiled toon sphere with crisp bands. Its bands
run from an ember rim through orange and yellow to a white-hot center. The layer
order follows:

1. the outward part of the damped spring, from 35% to full size in about
   0.10 seconds. The main body and faint danger shell use the same growth
   as player damage, with no overshoot while active;
2. a short white flash;
3. a spinning camera-facing star, pulled toward the camera so terrain cannot clip it;
4. a fresnel shock rim;
5. directional spark jets with drag;
6. a brief Medium/High light pulse;
7. a burning-edge dissolve after the hazard window, revealing small dark smoke
   puffs (white rim puffs for power).

Flares remain charged-only and the cyan ground ring remains power-only. Keep
every fade in shader uniforms. `GeometryInstance3D.Transparency` would add a
second pipeline that warmup's two ages do not cover. Flares, sparks and puffs
are each one MultiMesh draw. Low quality and the 16-active-blast reduced-detail
path drop the light and thin the particles. `presentation` now also detonates
a real red-pickup bomb and captures its sequence. Remaining choices are
subjective tuning: how much smoke to show, how long the flash lasts, and the
light's strength.

Castle stone and garden surfaces use bounded terrain-owned materials. Repeated rounds and new closing walls must retain the selected quality preset.
Hurry walls advance continuously (`ArenaView.Closure`). The client uses the
accepted round countdown and the same wall schedule as authority. It can move the
leading face through the next column, but only authority seals that column.
Translucent walls are one slab per side. Stone, snow, crushers and grates slide in.
Do not reintroduce per-column pops. Inspect actual captures alongside shape,
aspect and lifetime checks.

## Shared platform presentation inputs

Packaged Bomber geometry uses Mac-authored packed resources while Mac SDK
authoring retains the procedural builders. Regenerate explicitly after builder
edits; public QA checks staleness. The antenna correction remains presentation
only. See [authoring and verification](../bomber-shared-geometry.md).

### Portable primitive surfaces (seven-stage input qualification)

`PrimitiveTemplates` replaces engine-generated primitive meshes with hash-pinned
Mac-authored packed `ArrayMesh` resources. Calls preserve the original property
setter order. Unknown finite-domain parameter sets fail explicitly; they never
fall back to platform-native geometry. Variable box dimensions use the portable
C# packed-unit-box generator, checked against every original Mac box reference. Menu resizing requests another immutable resource
instead of changing shared primitive parameters. The original shape parameters
remain accessible for gameplay-independent visual checks.

To author new parameter sets, use the pinned Mac SDK with
`BLAST_PRIMITIVE_CAPTURE_DIR` pointing to an ignored output directory. Exercise
the actual scene/effect/menu paths, then run
`python3 tools/dev/import-primitive-templates.py CAPTURE_DIRECTORY`.
The capture boundary is Mac/editor/4.7.2 only; exported games cannot generate
primitives. Every saved resource is reloaded and compared against the original
packed RenderingServer surfaces before it enters the capture manifest. Review
new requests and regenerate reference captures before committing assets.

The public static gate rejects primitive construction and concrete-type mutation
outside that boundary. The native consumed-input inventory also rejects live
`PrimitiveMesh` resources, including ones introduced by dynamically loaded
scenes. This is a presentation change; it does not modify authority terrain,
collision, movement, networking or the High preset. A passing inventory does not
establish output-image equality or user visual approval.

The 2026-10-30 template-only M5 proof retained all 35 original High PNGs and
all 35 loaded-template PNGs. The first comparison was exact for 33 images;
Greedy Trap's two remaining images differed by the same 51-pixel speck in a
20×20 region, maximum channel delta 29. The approved discriminator used two
fresh original-code processes and two template processes. The original code
reproduced that identical residual region in reflection-off; both template
repeats were exact in that bounded check. This is retained as pre-existing
same-device nondeterminism, without masking or changing the strict comparator.
It does not establish cross-OS equality or final exported graphics qualification.

The accompanying seven-stage presentation-math prototype targets only producing
sites identified by the native field census: cardinal relief bases; palm trunk
angles/bases; Rock Garden rock and drifting-leaf bases; pennant and fire-pickup
motion; Blizzard snow X drift; and Rock Garden camera projection/fit/depth cues.
`PresentationMath` uses a fixed managed series and direct YXZ basis columns, so
identical angles are not sent back through native sin/cos. Explicit local scales
preserve each prop's proportions. Rock Garden, Up & Down and Sunken Temple use
a fixed basis derived from each camera's viewing direction and one managed
projection order. This keeps the compact Pyramid's shallow angle stable across
platforms. Playable bounds still determine fog and depth of field distances.

2026-10-31 (v0.45.0 sign-off review): the census missed Rock Garden's
`WindGrass` MultiMesh, whose `Basis.FromEuler` yaw differed by 1–2 float steps
on 5 Windows and 36 Linux instances. Headless capture keeps an empty buffer for
per-instance `SetInstanceTransform`/`SetInstanceColor` writes, so the input gate
compared empty against empty. Static MultiMeshes now fill a managed buffer through
`MultiMeshPacking` and assign `MultiMesh.Buffer`, with yaw from
`PresentationMath.SinCos`. The inventory writer and `mesh_inputs.py` reject any
MultiMesh whose buffer does not hold every instance, and the producer census
lists the remaining per-instance writers (runtime explosion effects only).
Greedy Trap's grass banks also stop 0.9 inside the quays: their faces were
coplanar with the quay masonry, which D32F Metal and the NVIDIA T4 resolved
differently. Avoid coplanar faces between different materials; set the hidden one back.

These edits are presentation-only. The authority assemblies, terrain layout,
collision, physics, input protocol, presets and shaders are unchanged. M5
before/after captures and any raw residuals require visual review before adopting
this prototype; only the subsequent single native seven-stage re-measure can
establish cross-OS input equality.

User visual approval was granted on 2026-10-30 for this seven-stage Mac prototype
before the single native input re-measure. Six representative M5 scene frames
are exact to the original reference. Rock Garden changes 9,543 of 1,024,000
pixels (0.93%; maximum channel delta 104), with the common-fit camera origin
moving from `(9.5, 17.816912, 30.589216)` to
`(9.5, 17.816927, 30.589235)`. Full frames, heatmaps and all five trial controls
are retained. This approval adopts the Mac reference for input verification;
it does not approve publication, establish native cross-OS input equality or
qualify final GPU output. Any residual after the single native fix measurement
must be reported for a decision rather than followed by another fix loop.

The [mesh production contract](../mesh-producers.md) records every construction,
upload, duplication and geometry-helper source entry and the finite template
tuples. New entries or changed producing-source bounds fail the public gate
until reviewed. Normal headless and packaged functional lanes exercise the
actual end-of-round closure and meteor paths with templates enforced.

### In the Gutter toy waterworks (2026-11-15 source work)

[Stage and evidence contract](../in-the-gutter.md): original brick posts,
brass-edged opaque grates, shallow shared-preset water and a current marker
form the playable lock. Owned packed water grids and portable boxes avoid new
primitive-template domains. Current cues and centerpiece art follow the latest
[Copper Lock presentation](../in-the-gutter.md#copper-lock-presentation).
Ordinary battle captures, preset/Night views, an explicitly labeled oblique
inspection and actual closing grates are required for visual review.

Gutter's shallow contact exception retains High's real scene reflections,
Fresnel and existing twelve-step/three-refinement march while using coherent
samples for its upright posts and cover. Other maps keep the shared jitter
that protects suspended-deck reflections. The native controlled witness
identified per-pixel march jitter as the contact screen-door source; more
refinement did not buy enough quality. The permanent gutter-water-contact
journey checks Midday/Night contact noise against a reflection-off control and
requires meaningful actual reflection contrast. Independent art review under
the user's revised visual bar remains required.

### Copper Lock shape direction (2026-11-15)

The generic Gutter waterworks prototype is superseded by the
[Copper Lock shape study](../in-the-gutter.md#copper-lock-presentation):
burgundy bollards with cream caps/rings, core cast sluice machines, a fish vane
and an asymmetric inflow/spillway composition. Low keeps the body and machines.
Accepted current drives surface ripples, foam and machinery. Loose amber
leaves no longer appear. The songbird's anticipation, release and recoil use
accepted stage time, and the dart departs from the bill's release pose. The
52-check native shape study is a checkpoint: independent review accepts the court but requests
a bounded machinery/setting revision and quieter water. It is not final art
approval. Shared all-stage scenery checks include the quiet reed-bank exterior,
Low core visibility and paused current cues.

### Copper Lock finishing candidate

The [current contract](../in-the-gutter.md#copper-lock-presentation) keeps the
approved bollards and court, connects the channel walls beneath the machinery,
and removes the isolated bank/pointed spillway faces. The separate cargo lighter
and mooring piles live in optional scenery, stay out of the court and don't
change battle framing. Identity, outer water
and warm work lamps remain core geometry on Low. Coherent Copper Lock
reflections reduce outer-tower undersampling while retaining actual mirrors;
other arenas keep the shared shader. Water nodes must remain centered because
the shader uses NODE_POSITION_WORLD for radial coverage: localize geometry
instead of moving its world footprint. The consumed-geometry regression
protects that mapping. Final colored review and rebuilt-export qualification
remain required; do not equate the shape GO or passing counts with approval.

### Clockwise authored surfaces (2026-11-15)

Godot uses clockwise front faces: for emitted vertices `a,b,c`, the outward
normal is `(c-a).Cross(b-a)`. Supplying `NORMAL=Up` cannot make a back-facing
triangle visible. Preserve culling and correct the emitted order. The stage
journeys inspect actual mesh vertex/index/normal buffers, require upward-facing
ground surfaces and retain the first red result. A live actor standing on the
rendered surface is separate evidence from a node count or a numerical normal.
The Lost at Sea glass and Grass bank fixes retain the original missing-surface
native witness and before/after actual-mesh audits.

### Orrery Keep direction

The 2026-12-11 scenery pass keeps the 0.59.0 court and camera. Top Rules
uses an original procedural galaxy, two scales of stars and a blue to
rose cloud bank on the existing sky plane. The uneven bright edge draws on
[NASA’s Cosmic Cliffs](https://science.nasa.gov/asset/webb/cosmic-cliffs-in-the-carina-nebula-nircam-image/).
Keep the galaxy clear of the telescope in the battle view. The painted
sky remains on Low. The optional airship and star glints use the same
pausable scenery clock as the observatory.

The earlier planet-stripe pass is superseded by
[Orrery Keep](../top-rules-orbital-polish.md#current-direction-orrery-keep):
a core Low-visible rock body and painted indigo/violet backdrop, three small
lacquered globes on brass arms, four chunky stars, retained turret islets and
one restrained colored rim light. The castle/court and camera direction stay
unchanged; only the Top-specific fit includes its underside. Native planet
bounds must remain fully framed outside the HUD/footer and below twelve
percent of width. Dummy headless projection is not that qualification.
Actual owned-face winding, Low core retention and real eight-player combat
checks support the required native captures and independent art review.

The current Orrery pass also gives the hero a small open ring and soft broad
bands, the blue globe broad patches and the moon a few large crater variations.
Brass supports must enter the rock shoulders, not end in empty space. The
dedicated journey combines actual indexed winding, native frame limits and
visible-hemisphere rays against the consumed castle/crag triangles. It runs
inside the common stage-fidelity/scenery/all suites. Native 99/7 evidence
precedes the last small attachment/tilt correction; fresh integrated
all-preset review still qualifies the final view.

### Up & Down coastal refinement (2026-11-15 source work)

The exterior sea stacks use original irregular packed rock meshes with broad
tide-worn bases, restrained strata ledges and fitted turf crowns. Keep their
positions/heights, the single tree, lighthouse and suspended playable structure.
Static angles use PresentationMath and all new surfaces are owned managed
geometry; no engine-primitive fallback is introduced. See the
[stage contract](../up-and-down.md#coastal-scenery-refinement-2026-11-15-source-work).
The existing stage-scenery journey retains ordinary Midday/Night/High and
labeled establishing captures for the required visual comparison.


### Returning Tide core landmark finishing (2026-11-16)

The Sunken Temple gateway now carries a small gold/pale/teal sun disc; one lotus
ruin replaces the second palm/obelisk setting. `SunkenGateCore` and the single
copper `TempleTideFloat` remain on Low, outside the court. The float follows the
accepted rendered water plane with a pausable core clock; the normal miniature
omits both outboard landmarks. That finishing pass kept the pyramid/frieze
layout and camera in place.
[Composition and current evidence](../stage-scenery.md#returning-tide-finishing-2026-11-16).

### Preparation callback fallback (2026-11-16)

One explicit disposable draw batch spans startup/preset overlay, production
warmup and all real miniatures. After its first missing normal draw callback,
remaining fences use the next process update and force a draw only if the
callback is still missing. A callback arriving during that update completes its
fence without another draw. The next batch starts normal. Preserve every
draw/readback and cancellation. Physical GPU tests keep their 20-second bound.
Hosted Apple Paravirtual Metal can take longer to compile cold pipelines even
while draw fences complete. Its preset test allows up to 45 seconds overall
and still fails after 20 seconds without a completed fence.
[Retained red/green and standalone roster contract](../history/preparation-draw-batch-20261116.md).
