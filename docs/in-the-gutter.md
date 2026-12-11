# In the Gutter

Source contract, 2026-11-15. An original Blast Circuit toy waterworks arena
inspired by Bomberman 64 (1997), battle stage 7. No original assets are included.

## References and adaptations

Directly inspected the Hudson-supervised Shogakukan *Baku Bomberman Official
Guide Book*, printed p.104, from the
[scan archive](https://www.randomhoohaas.net/bomb/book/baku1/bakuguide.zip),
and sampled original-game footage around
[6:00](https://www.youtube.com/watch?v=88xIYg29HlA&t=360s).
The guide shows four tall square starting posts, a shorter center marker post,
shallow water, masonry cover, red edging, side grates and a squat, rounded
figure on the center post. The
[Models Resource stage listing](https://models.spriters-resource.com/nintendo_64/bomberman64/asset/328936/)
catalogues the map and cover geometry. The round gold figure and light wings
on p.104 inform Blast Circuit's smooth enamel songbird. The large head, tiny
feet, cream wings and orange bill are original procedural artwork. The guide
describes changing horizontal flow carrying players and bombs, difficulty moving
upstream, and using posts to arrest drift. Its 0:18 inset shows the compressed
side grates.

The 21×21 dimensions, enlarged two-cell post caps, eight seats, 48 regional
cover blocks, safe open corridors, eight-second flow cycle, eased reversals,
calm state and current speeds are project tuning. The original evidence does
not recover any exact world dimension, force, interval, seed algorithm or
initial-block placement algorithm. Copper Lock's machines and ornament are
independently authored; earlier canal-village prototypes are superseded.

## Authority and transport

BlastStages.InTheGutter builds a safe tier-zero floor. Its blue appearance is
shallow water: it never uses lethal CellKind.Water. Four 2×2 tier-two caps
hold the first four starts. Additional starts occupy clear floor routes. A
short center pillar holds the tracking songbird. Descending from a cap uses normal
ledge-fall physics; post sides obstruct actors and bombs. Cover is sampled
independently in four channel regions, with normal advanced density settings.

GutterRules publishes deterministic left/right/calm flow from public seed,
round and accepted weather time. Both directions take a turn before a calm
interval. Free supported bombs move at up to 2.25 cells/s, and living
grounded players receive 75% of that displacement. Normal input remains
available upstream/downstream. Collision-safe advection respects posts, cover,
other bombs and bodies, including a fresh bomb overlapping its owner. Fuse
clocks and kick momentum are preserved. Airborne bombs/players, carried
objects, dry caps and cover tops do not receive shallow-water drift.

Bots countersteer against the visible current and conservatively forecast
ground-bomb drift. Closing left/right grates follow the shared Hurry countdown
and reuse the authoritative column hazard and existing crush effect. The current
can move actors after an earlier closure, so lethality is checked every tick as
well as on each new closure. Practice and disabled sudden death retain the normal exclusions.

Complete snapshots carry time, seed, round, current speed and an optional eye
aim in the Gutter object. At 4.5 seconds into each nine-second cycle the
songbird marks the chosen player's position, favoring occupied caps and rotating
seat priority each cycle. The mark stays fixed through the wind-up and the
0.19-second flight. At impact, a grounded player on the marked cap must be
within 0.55 cells of the mark to take a short inward bump. Moving sideways on
the cap can evade it. The bump doesn't damage or stun, though a player near the
edge can still fall normally. Shots aimed into the court remain decorative.
Peer frames keep the same validated eye fields and still accept frames without
an eye.

## Copper Lock presentation

Two core sluice machines frame a rounded burgundy lock. Each has six fat
cast bars, a deep verdigris beam, domed towers, a solid brass gear with four
round through-holes and a seated counterweight. Full-opening channel arms
continue about three cells beyond the gates; their walls support the
mechanisms, meet the upstream arch and lead to a curved spillway. The old
separate islet and sharp spillway fins are removed.

Four burgundy bollards retain their original two-cell support footprints,
rounded cream caps and recessed brass mooring rings. Half-round cream end
coping stays inside the original nonwalkable perimeter crowns. The enamel
songbird turns independently of the current. It draws back with raised wings,
holds its aim, then opens its bill and snaps forward to fire a short water dart
from the lit seam. The bird recoils while the dart crosses to the amber ring and
splashes at that same point. A service shed and an aerated spillway make the
lock read as a working waterway. Camera fitting includes
the core envelope and eight-player HUD clearance. Miniatures scale that silhouette.

Surface ripples and wakes at posts and cover show the accepted current without
arrows or loose floating leaf meshes. Westward current turns only the west drive
wheel and lights its axle, gantry rail, engine link and work lamp. Eastward current
mirrors that behavior. The painted wheel marks and emissive inlays remain
visible on Low. Calm stops both wheels and extinguishes both sets of lights
and the directional ripples. Pause freezes cue motion and the songbird.
Paired gate panels follow the authoritative closure extents.

Court and outer water retain separate palettes and shader materials. Low
keeps the full body and darker outer water; Medium adds clear jade shallows;
High retains actual opaque-scene reflections and restrained caustics. The
mosaic stays quiet. The core service bank, enamel eye and copper feed pipe
remain visible on Low. Medium and High add outfall whitewater and an outboard
vertical feed pulse whose strength follows the accepted current's magnitude.
The vertical pulse leaves the left/right drift cues to the gates and water.

The outer water has its own small work site. A blue-hulled lighter carries
strapped drums, a tarped bundle and a deck winch. It is tied to a freestanding
three-pile mooring with a level gauge and a steady lens, offset on the opposite
side from the lockkeeper's bank. The lighter rocks on the lower waterline, the
piles stay fixed, and the line follows both anchor points. The group has no
collision, doesn't affect the current or the camera, and pauses with the match.
Medium and High render it. Low and the setup miniature still omit optional
scenery.

The working silhouette and secondary cargo grouping build on
[Ricco Harbor's first episode](https://www.dailymotion.com/video/x89nk9z),
where a broad workboat, short bollards and cargo each read as a distinct shape
alongside Mario's route. The gaps between the lighter, pile cluster and gate borrow the
readability of [Floaty Fun Water Park's rotating diorama](https://www.gamereactor.eu/video/204284/Captain%2BToad%2BTreasure%2BTracker%2BMission%2B2-5%2BFloaty%2BFun%2BWater%2BPark%2BGameplay/).
The layout, meshes, colors and mooring motion are original to Blast Circuit.

Both owned water nodes are physically centered, with localized meshes and
preserved world positions/UVs. The shared shader's radial reflection reach
therefore treats opposite court corners symmetrically. The consumed-input
regression verifies 441 court vertices and 8,281 ocean vertices; maximum world
errors are 3.4e-7 and 5.4e-6 units, with equal 13.435029-unit corner radii.

The court and compact outer-tower reflections use separate cached Copper Lock
High variants with coherent march samples. Twelve coarse steps, three
bisections, refined hit validation, scene samples and Fresnel remain; no extra
per-pixel march work is added. Other maps retain their shared jitter. This
reduces reflection undersampling, not a claim of perfect or removed reflections.
Owned packed surfaces use clockwise winding against their outward normals.

## Current gameplay verification

The December 1 authority run passes 13 focused checks, including both travel
directions, fuse and attachment preservation, ordinary cap evasion and all
four idle starts reaching the court with full cover. Its Release-mode CPU
soak passes all 12 stage cases. The exported Mac client passes 34 assertions
across dedicated and peer rooms with zero runtime errors. The shared source
headless profile also passes, including the terrain standing-volume audit.

## Historical verification

- Clean client and server builds, zero warnings/errors.
- Nine focused In the Gutter integration checks pass, covering safe water,
  elevated starts, randomized cover, current schedules, grounded drift, post
  drops, held attachment, body/post obstruction, airborne exclusion and
  continuous grate lethality.
- Complete game suite: 4,053 checks pass; existing Blizzard focused suite: 13.
- Complete client suite: 497 checks pass, including 191 peer-frame checks with
  actual Gutter stage/state acceptance and malformed-current rejection.
- Refined source headless in-the-gutter: 19 assertions, zero runtime errors,
  including an audit of the detailed exterior's standing-volume clearance.
  It drives
  ordinary selection, post descent, bomb placement, pause, eight-player CPU
  combat and closing grates. This is not visual approval.
- Graphical tour-23 contains in-the-gutter; its native run must inspect the
  opening, every preset, Night, labeled oblique inspection, shallow-court play,
  eight-player battle and crush images.
- Source headless in-the-gutter-network: 100 assertions, zero runtime errors
  or warnings, with the pinned WebRTC extension. It exercises two real clients
  through both server-backed and player-hosted private rooms, including the
  accepted shallow-floor player, actual bomb, current and stage. Its owned
  loopback server is stopped by the runner.
- The complete public QA profile passes. The mesh producer inventory records
  reviewed geometry-producing calls; source layout and documentation-link
  checks pass.

## Shallow-contact diagnosis and remaining review

The initial native Gutter tour passed its functional checks but exposed noisy
reflection fringes. A fixed 1280×800 Night view at water-clock 4 retained the
actual court, cover, players and opaque scene inputs. The broad contact probe
counted 2,251 isolated bright water pixels against 441 with only scene
reflection disabled. Removing tracers, flattening waves, correcting the
open-sea cutoff, restricting hits above water, increasing bisection depth and
doubling march samples did not resolve the defect. Coherent samples reduced
the count to 541 while preserving visible block/post reflections; root and
implementation-agent inspection agreed on that technical improvement.

The permanent gutter-water-contact journey compares actual production High
against a reflection-disabled control at Midday and Night. It requires contact
noise excess at most 150 isolated pixels and at least 250 pixels of real
reflection contrast; shared High must retain its existing jitter. The earlier
red diagnostic captures remain in ignored artifacts. This regression is part
of graphical tour-23.

The refined candidate builds and passes public static checks and the 19-check
headless tour. The graphical owner's final native source regression passes
31 assertions with four captures and zero runtime errors/warnings. Midday
contact counts are 1,420 reflected versus 1,372 control (excess 48), with
30,861 changed reflection pixels; Night is 1,391 versus 1,400 (excess -9), with
27,540 changed reflection pixels. Underwater paving/caustics contribute to both
control counts; the original excess from reflected fringes is absent.

The final source captures are gutter-contact-midday-high and
gutter-contact-night-high in the ignored 20261115T211031.433422Z native receipt.
Rebuilt-export review remains with the graphical owner. The user's subsequent request for a stronger cohesive visual
identity supersedes earlier agent art acceptance: independent visual review
is pending. No user art approval, publication or deployment is claimed here.

## Copper Lock shape checkpoint

The native source copper-lock-shapes study passes 52 assertions with four
Low/High/oblique/Night captures and zero runtime errors or warnings
(20261115T213318.142138Z). Its actual ring, beam and culvert triangles are
nondegenerate and clockwise; machines remain visible when Low hides scenery.
Headless copper-lock-shapes passes 19 checks. The updated ordinary gameplay
tour passes 31, including monotonic gate pacing through accepted snapshots.
The common all-stage scenery tour now includes Copper Lock's quiet exterior
signatures and passes 132 headless assertions with zero errors/warnings; the
graphical path also verifies core machines on Low and paused current cues.

Independent shape review remains REVISE (narrow). The court is accepted for
further work, while the machine/setting and surface issues above must be
resolved before final art review, rebuilt-export qualification or release.

## Major-form GO checkpoint

The second study rebuilds the solid gears with four true circular through
holes and ten chunky teeth, doubles gantry-beam depth, widens towers outward,
raises the far towers, adds half-round nonwalkable coping and enlarges the
fish vane. Core outer water remains visible on Low; camera fitting includes
the machine envelope and eight-player HUD clearance. The left counterweight
was moved behind its gear after the actual frame revealed occlusion.

The corrected native study passes 56 assertions with four High/Low/Night/
oblique captures and no runtime errors or warnings. Owned solid-disc,
half-round coping and curved-spillway faces pass the indexed winding audit;
headless shape and common scenery checks pass 21 and 130 assertions.
The reviewed geometry matches the saved mesh-census source hashes.

Independent round-three review approves the major forms for finishing, with
one bounded correction: connect wider/longer channel arms, seat mechanisms on
wall tops, integrate the arch and delete the islet. The white spillway fins,
wake strength, Low water separation and a local outer-water reflection hatch
also remain to be resolved. This is not final visual or release approval.

## Colored finishing candidate and outer reflection control

The colored real-combat/current/reflection run before the final outer sampling
choice passes 103 assertions with ten captures and zero runtime errors/warnings
(20261115T223946.402801Z). It shows actual eight-participant CPU combat in High,
Low and Night plus an oblique view. The focused current recording passes
24 native assertions and retains a validated 27.9-second, 30 FPS, 837-frame
video with accepted fish/gear/leaf/wake reversal. The current logic also passes
eight headless checks.

A fixed-clock, same-device near-left outer-water control compares the real
production scene with legacy jitter, reflection-off and above-water-hit
rejection. The 111×36 output-pixel patch is selected in world space, with
logical camera coordinates scaled to the unmodified 1280×800 PNG. Legacy
jitter counts 266 isolated bright pixels, reflection-off zero, above-water
rejection 266 and coherent sampling 95. Coherent output differs from the
reflection-off control in 1,332 of 3,996 pixels: the reflection is retained as
tower mass, with less undersampling. Full-frame root inspection agrees on
that improvement; remaining approximation must not be described as perfect.

The permanent outer regression compares production to the same-device legacy
control and requires meaningful reflection contrast. It uses a relative noise
comparison, not an absolute GPU-specific count alone. The court regression,
consumed geometry/coverage checks, colored combat and accepted-current witness
are included in tour-23. The final public QA profile passes. Fresh native
qualification of this exact candidate, rebuilt-export checks and final
independent colored-art review still belong to the graphical/release owner.
Major-form GO is not final art or release approval.

## Fresh all-preset advisor correction (2026-11-15)

The fresh plain-Claude advisor's Medium frame read as dry paving. The court now
uses a local Medium specialization with a gentle jade absorption tint and soft
caustic lines, retaining Medium's refraction and zero scene-reflection marches.
High's coherent local reflection shaders and other maps' water remain unchanged.
Rounded soft foam traces the physical bollard and breakable-cover waterlines;
short curved wakes gain modest opacity and follow the same accepted current.
Low retains contact foam and omits wakes. Front-facing work-lamp windows are
larger and warmer, moved clear of the cream tower face; the two shadowless local
lights are hidden on Low, whose emissive windows remain visible.

These are review candidates. The source/public checks and managed build do not
establish the Medium water read or visible current direction. Matching native
Medium opening/combat, Night and six-to-eight-frame current evidence remain the
acceptance gate.

The first native Medium follow-up exposed a missing specialized helper guard:
its caustic call was enabled while the helper still compiled only on High. The
local Medium shader now widens both matching guards; shared water remains
unchanged. The failing native log is the retained regression witness; a fresh
native compile/capture is required before treating this correction as qualified.

## Retained Linux network-fixture failure (2026-11-16)

[Verification run 43759845567, failed native Linux job](https://github.com/MCMike0399/bomberman-64-multiplayer/actions/runs/43759845567/job/132955028092)
retains the original packaged failure at source `62587642`: the ordinary network
walk reached the shallow court, then the shared `MoveTo(4.5,9.5)` fixture released
input and waited three snapshots. Its destination-cell assertion saw alive floor
coordinates X=5.05, Z=9.5, Y=0 and acknowledgement 323, outside its .5-cell radius.
The flow continues after released movement. The network method, shared helper
and authoritative current were still unchanged at `9bcd509d`. One bounded local
run of that original method passed 46 assertions, preserving the timing-dependent
nature rather than claiming deterministic local reproduction.

The stage-specific network fixture now uses bounded ordinary Z-input pulses to
walk off the real elevated post into the clear shallow cross-channel. It waits
for authority acknowledgement beyond each release, then three fresh snapshots,
and checks a living body on an actual accepted tier-zero floor cell. Lateral
current remains free to move X. During the primary pulse, both clients retain
received authority snapshots before the display inbox coalesces them. In the
same round, the host must observe an acknowledgement beyond release and a fresh
drop on a tier-zero cross-channel tile. Both clients must receive the same live
ground bomb, and the observer must receive the actual stage and current.
The bounded witness saves its acknowledgements, bomb positions and round changes
in the network diagnostics. This keeps a real drop observable if it expires
before the display check without letting a new round supply missing proof.
Both hosting paths retain the same requirements. Movement and game rules are
unchanged.

The corrected source builds with zero errors (the existing nullable-material
warning remains in `GutterExterior.cs`). Focused headless network validation
passes 35 assertions, zero runtime errors and zero warnings. Both accepted
current directions were exercised: server-hosted release reached X=3.49/Z=8.93
under current -1.5 with ack 205 beyond release 196; peer-hosted release reached
X=5.4/Z=9.19 under current +1.5 with ack 111 beyond release 104. These are real
transport/authority observations, not native rendered or Linux package proof.

## Copper Lock Fishworks — second creative pass (2026-11-16)

One gantry is the active machine: a large round pressure-dial porthole sits on
its counterweight support, with chunky round axle caps. There is no hut. The
existing connected channel stubs, culvert and curved spillway remain. Drive
gears now integrate accepted current continuously; they stop in calm and reverse
without an angular jump. The dial needle eases to the accepted direction. All
these core forms and cheap cues remain on Low.

The parent viewed valid Medium native water and found its caustic web too busy.
Only that local Medium caustic gain is reduced (.42/.018 to .16/.007); tint,
refraction, foam and current cues remain. The qualified coherent High reflection
shaders are unchanged. Their remaining pylon reflection residue is not claimed
fixed by this art pass; it remains a native-review limitation.

Source/public build passes with the existing nullable warning. Headless shapes
passes 22 checks (actual owned CW faces); the accepted-current witness passes 11,
including continuous west/east rotation and one pressure dial. Each raw run has
two ObjectDB exit warnings and zero runtime errors. Actual High/Medium/Low/Night
images and current-change motion still require parent review.

The Fishworks native follow-up passed 139 checks/13 captures, but the upright
west pressure dial read as an empty ellipse from the steep battle camera. Its
hand was already in front of the face (local Z .23 versus .14); the parent had
no rotation. Only the dial's own basis now tilts toward that camera using
managed presentation math (-.60 X, .38 Y). Material, size, face/hand depths,
mount, main machinery, water and gameplay camera remain unchanged. Source
build/public and focused shape/current regressions pass; actual dial readability
remains a native image judgment.

The initial dial-tilt headless run reached all 22 shape assertions but failed its
runtime gate because sandboxed user-data logs/shutdown saving were denied; it
is retained as an infrastructure-red receipt, not a passing run. Fresh authorized
runs on `b5c791b` pass 22 shape and 11 current checks, zero runtime errors, with
four ObjectDB exit warnings each. They validate source behavior, not the face's
appearance; root still owns the actual camera review.
