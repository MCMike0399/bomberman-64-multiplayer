# Lost at Sea

Lost at Sea is a flat salvage observatory where a stingray circles a submerged
wreck. Violet glass rewards long slides, while the rubber treads and pale rim let players
stop sharply. Four corner-sector beacons announce incoming waves and Hurry blasts. The same
authority governs local, dedicated-server and player-hosted matches.

## Inspected source and explicit adaptations

The primary source inspected on 2026-11-15 is printed page 107, right page of
`guide-53.JPG`, in *Baku Bomberman Official Guidebook*, Shogakukan with Hudson
supervision/cooperation, ISBN 4-09-102598-6. The scanned fifth printing is dated
1998-03-10; the first printing is dated 1997-11-10. The
[reference archive](https://www.randomhoohaas.net/bomb/book/baku1/bakuguide.zip)
has SHA-256
`e2c31cd2c669a57b08298406b7b7858f97fb3840353fa34e12b3f0e691ccc38d`.

The guide names slippery glass and depicts its purple-blue floor with diagonal
highlights, silver riveted rim, four tall orange towers in a diamond, central
X-braced crates and four corner starts. It describes slow acceleration/direction
changes, recommends anticipating turns, says kicked bombs also slide, recommends
throwing, and identifies the outer rim as nonslip. The 0:58 inset shows meteor
Hurry. The [all-stage recording around 8:13–8:42](https://www.youtube.com/watch?v=88xIYg29HlA&t=493s)
is supplementary footage for the composition.

The 21×21 footprint, eight starts, sector beacons, cargo and traction constants
are Blast Circuit tuning. The salvage pontoon, submerged forms and layout
are independently authored. The deck stays flat, so its routing decisions
come from traction and the beacon signals.
The user's stingray reference is the original stage archive, which lists the
ray separately from the map. Blast Circuit uses a procedural spotted disc,
tapered tail and an authored swim route for its observatory.
[The Models Resource archive](https://models.spriters-resource.com/nintendo_64/bomberman64/asset/328939/)

Konami's *Super Bomberman R* update describes Desert Fort and Classic Conveyor
Belt as stages where terrain movement creates a positioning decision. For
Lost at Sea, four rubber runs give players a predictable place to brake inside
the glass, and kicked bombs still have long unobstructed glass routes.
[Konami's stage announcement](https://www.konami.com/games/us/en/topics/831/)

Nintendo's *Splatoon 3* Salmon Run guide explains that the size of the water
during the countdown announces the incoming tide and footing changes. Lost
at Sea uses a related warning principle. A bright tower and the actual water
footprint cue the same event. The warning stays fixed even as players move.
[Nintendo's tide guide](https://www.nintendo.com/jp/games/feature/splatoonqa/salmonrun/water/index.html)

The Opus 5.5 design consultation at baseline `ee8ec1da` compared fixed beacon
flares with a rotating searchlight. The grip islands and clear fixed warning
carry forward from its recommendation. A sector wash covers the outer rim as
well as the glass and forces a route change from any part of the board across
four activations. Narrow flares would give shorter dodges and more bomb chain
opportunities. They also leave rim corners outside every firing line.

## Authority contract

`BlastStages.LostAtSea` owns the closed court, terrain, supported rim starts and
four regional cargo pools. Block density scales the budget and seeds reproduce
it. Practice clears the cargo. The rim, grippy treads and protected crossing
lanes stay clear.

`SlipperyGlassRules` applies ground inertia only inside this stage's glass region.
The rim and the four rubber runways provide direct traction. The same movement function handles
humans, CPUs and carriers. Release coasts to a bounded stop; countersteering changes
velocity gradually. Solid contact removes momentum on the blocked axis. Planted
aim and kick anticipation stop movement, and input/reset/recovery/respawn paths
clear inertial state. Ghosts use their ordinary movement. Standing on a crate
uses its grippy wooden support. Other arenas retain their original movement
arithmetic and physics.

Only kicked rolling bombs receive stage-specific drag: mild braking on glass and
strong braking on the rim and rubber treads. Resting placements and carried bombs stay stable;
ordinary throws land normally. Collision, finite fuses, remote ownership, bounce,
Stop and blast shielding retain the shared authority paths. CPU steering brakes
before turns and compensates its own observed lateral momentum; timed searches
budget extra traversal time. Every difficulty uses the same physical traction.

The first beacon is seeded by match and round. The warning rotates clockwise
through all four sectors. The lit lens, audible cue and marked footprint stay
committed for 3.2 seconds. In ordinary fights the wave knocks players down once
at impact, followed by a 0.62-second wash. In Hurry the red-marked sector
explodes once at impact and eliminates every living player inside its footprint.
Hearts, brief invulnerability, treads and being lifted above the deck do not
protect against the blast. A warning already under way changes to a blast
warning without restarting its countdown when Hurry begins. An ordinary impact
that has already happened remains a wash while it fades. The idle gap after
a wash depends on the remaining Hurry time, bounded to 3.6–6.5 seconds.
The 3.2-second warning is unchanged. A new Hurry warning is skipped if its
impact would not fit. Practice has no surges. CPU planning reads the same
footprint and impact timing as players.

The opening lap floods one sector at a time. From the fifth surge of a round,
every other surge is a **swell set**: the announced sector and its diagonally
opposite sector flood together. The rotation continues from the announced
sector. Where the two footprints overlap in the middle, the nearer beacon owns
the point.

The rubber tread inside each sector is a **brace point** during ordinary
fights. A player standing on any tread at impact is untouched, so the flooding
sector's tread becomes a contested safe spot. Hurry's blast covers the treads
too. CPUs evacuate the whole marked footprint, including its tread. A CPU
caught on a tread still braces against an ordinary wave. Letting CPUs
route onto brace points led them into crowded dead ends and inverted the
Hard/Medium tournament order (`Bomber.Ai.Tests`, 2026-12-04). A wave or blast
launches free resting bombs on glass inside the marked sector toward the middle at
6 cells per second. They then use the ordinary rolling path: glass carries them
about ten cells, the rim and rubber stop them, and collisions, players and
fuses behave as for a kicked bomb. Bombs on the rim or a tread, carried bombs
and crates stay put, so placements beside the rim seats keep their planned
blast. Ordinary knockdown or elimination handles
anything held by the victim.

The authoritative snapshot carries the active beacon index, its elapsed time,
a `twin` flag for a swell set and a `brace` flag that is false for a blast.
Accepted blasts publish `sea-surge-blast` once per struck sector. Brace and
launched bombs publish `sea-surge-brace` and `sea-surge-bomb` events, and a swell set's
warnings carry the reason `swell-set`. The client bounds these snapshot
values and uses the shared sector geometry to draw the warning; a surge without
`twin` reads as a single sector and one without `brace` shows neither brace nor blast cues. Published clients and servers need a
coordinated release so both show and resolve the same floor hazard.

The swell set, brace points and wash-carried bombs were added on 2026-12-04 at
the owner's request to make the wave more varied while keeping its clear fixed
warning.

## Presentation and checks

The violet glass is translucent and writes depth before transparent combat effects,
exposing marine geometry beneath the playable plane without a new water hazard.
Its depth gradient, broad sheen and soft authored beacon reflections survive Low.
The shared water material surrounds the sealed viewing window, retaining preset
refraction, reflection and foam policies. The pale enamel body and four rounded
floats remain visible on Low; black rubber treads show the grippy route. Coamings
stay inside the authored wall cells, dry footing stays at authority elevation and
new outboard mass sits below it. The deck carries four dark ribbed runways
with hazard-striped edges, orange rescue beacons and a submerged winch hatch.
The orange warning footprint turns into a cyan wash at the accepted impact.
Three lanterns on the rim around each sector's corner count in the warning,
lighting one by one and flashing cyan at impact. In Hurry the warning and
lanterns turn red, then the sector flashes white-hot, with a square shock
front, fireballs and the usual burn-out for eliminated players. The HUD calls
these beacon blasts. In ordinary fights the flooding
sector's rubber tread pulses cyan to show where players can brace, and a rolling ocean swell
approaches from that side of the pontoon, breaking at impact. Floating props
ride the swell as it passes. A swell set shows two footprints, two lantern
sets and two swells, and labels both beacons SWELL SET!. Braced players show
BRACED!. These cues appear on Low. The decorative deck light goes dark during the surge
so the active beacon stays distinct at Night. A pausable clock drives the glass
finish and the stingray's motion. The ray crosses the glass, dives under the
east pontoon, swims around every side of the observatory and comes back under
the south pontoon. Every preset reveals the real mesh through the panes and
the open water. The ray is collision-free set dressing in local and
online arenas. The west water holds a castaway raft with a patched sail, gull
and hanging lantern, tied to the bell buoy by a line of lantern floats. During
a west-side warning the raft lantern pulses and the float lamps run from the raft
toward the observatory; at Night they glow softly between surges. A sea turtle
surfaces near the south-west float, two bottles drift, and a giant clam and
coral beds sit on the seabed. The raft, floats and bell buoy remain on Low; the
turtle, bottles and seabed garden are optional scenery. Because the stingray
sweeps the west water at about y -1.1 to -2.0, west props either float at
the surface or stay below y -2.2. Menu miniatures show the traction routes and omit marine scenery.

Focused `Bomber.Game.Tests -- --lost-at-sea` checks terrain, eight rim seats,
ordinary-input coasting/countersteering, immediate rim stops, unchanged ordinary
arenas, planted carried aim, finite settling/reset, real kicked-bomb glass/rim
contrast with unchanged fuses, seeded scalable cargo, all four warnings,
an ordinary knockdown, Hurry escape and lethal impact through a heart, a warning
that upgrades mid-countdown, both sectors of a swell set in ordinary play and
Hurry, treads bracing against a wave but not a blast, and wash-carried glass
bombs beside unmoved tread and dry bombs.
The `lost-at-sea` journey adds actual menu/scene construction, presets/lighting,
the swimming stingray, rim/glass input comparison, a real kicked-bomb slide, eight-player CPU
combat and the rendered Hurry countdown, fireballs and elimination. Graphical
runs also wait for the first swell set of an ordinary four-seat round, about
90 seconds, and capture its two footprints, bracing treads and ocean swells.
`lost-at-sea-network` drives real dedicated and peer rooms, with a second
client witnessing the stage, post-release inertia, ordinary warning and
Hurry blast warning and impact.
Both are in `tour-25`, included in `all`; the local case is also in core headless
and stage fidelity. The graphical `lost-at-sea-depth-witness` checks the ray
against hidden controls across presets, pause and a full swim. Use the rendered
captures to judge the glass, stingray visibility and gameplay readability.

## Historical verification

The 2026-12-01 authority run passes ten focused checks, including all four
beacons, warning before impact, ordinary knockdown and an input-driven escape
from Hurry. Its Release-mode CPU soak passes all 12 stage cases. The exported
Mac client passes 44 assertions across dedicated and peer rooms with zero
runtime errors. The remote observer sees an active beacon and actual glass
inertia. The shared source headless profile also passes.

Source verification on 2026-11-15: all 4,052 game and 494 client checks passed;
the eight focused authority checks and twelve 2,700-tick CPU soaks passed (longest
eligible open idle 1.33 s). The local headless journey passed 32 assertions and
the real dedicated/peer journey passed 41, with zero runtime errors. Public QA,
source layout, mesh inventory and documentation checks passed. The first local
journey retained a failing tower-identity assertion: Godot renamed duplicate
scene names; the four towers now have unique stable names. Source headless exit
logs retain five local/two network ObjectDB cleanup warnings. Exported/native
classification, actual glass/fish/contrast image review and release delivery
remain separate; no user approval of this art is claimed.

The independent art-direction review rejected the initial presentation and calls
for a Glass Buoy shape study before decorative finishing; art acceptance remains
withdrawn. Native review also exposed a technical defect: both violet floor
triangles were back-facing, so default culling removed the intended material
entirely. The correction reverses their emitted order and keeps culling enabled.
An actual-scene mesh audit was retained red (two glass faces, alignment -1), then
green (36 meshes / 282 triangles, minimum alignment 0.9999999). It also checks
that floor faces point upward independently of supplied normals. The original
native missing-glass capture and source-derived red/green checks remain in the
private evidence directory. The corrected headless journey passes 33 assertions;
corrected native material appearance and the full art brief still require review.

The Glass Buoy massing candidate is an explicitly unapproved shape study, not a
finished art pass. `lost-at-sea-shape-study` retains real eight-player glass-blast
captures on High Midday, High Night and Low, plus a labelled oblique inspection.
The camera leaves room for the four outboard floats and their water contact line.
No new authority surface, collision or traction value is introduced. The old
matte ground, yellow outer band, radial coral pads and bathysphere were removed.
A source run accidentally loaded the previous DLL after an earlier failed build;
its receipt is retained with a NOT_QUALIFIED note and is excluded from evidence.
New study qualification uses `--build` and requires the rebuilt-float/ocean witness.

The first rebuilt Glass Buoy shape study passes 30 headless assertions across
three ordinary eight-player combat runs, including actual-glass blasts, geometry
facing and standing-volume checks. The ordinary slippery-glass journey is also
repeated against the new body. These are technical checks; the massing, colour,
water and depth cues remain pending root GPU and independent art review.

A focused paired authority regression exposed kick-hop height selecting rim
friction while the bomb remained over glass: after seven ticks the hopped shot
had speed 9.560003 versus 11.580004 without the hop. Friction now samples the
support surface, retaining the launch hop, constants, layout and fuse. The red
paired result is retained separately from material verification. This is a
technical authority correction, not an art tuning change.

After independent approval of the buoy's major forms, the bounded material
candidate uses a dark gunmetal 3×3 pane grid, one 0.15-cell bevel and target
ultramarine/violet centre/edge colours. Broad slow sheen survives Low. Medium and
High compose actual submerged opaque-scene depth/colour and use a bounded real
scene-reflection march, rather than painted beacon silhouettes. Transparent
combat effects draw after the glass. Exposed cap lenses and unshadowed warm
lamps provide Night pools; the distant buoy has its own lamp.

`lost-at-sea-depth-witness` is graphical-only. It waits for a natural later motion
phase, captures the world, then performs labelled presentation-only hidden-subject
controls against real rendered pixels. The controls never edit authority state.
Even a passing pixel-contrast check does not establish recognisability or art
approval: the restored normal images and motion require independent review.
`lost-at-sea-material-witness` moves the actual blue and purple suits onto the
physical glass using ordinary inputs, covering High, Night, Medium/Afternoon and
Low. `lost-at-sea-slide-witness` retains actual player rim traction and a real
kicked shot reaching the outer rim/boundary, suitable for native recording.
The first two motion-fixture attempts are retained red: the first stepped back
onto glass before placement and coasted away; the second used a shot longer than
its fuse budget. The final fixture uses a normal, settled mid-court placement.

The final material candidate's ordinary headless journey passes 36 assertions;
the real-input slide witness passes 14 and the blue/purple placement witness 9.
The four-to-eight-player opening exposed Godot replacing authored cover names
while the previous models awaited deletion. Cover insertion now requests readable
names, preserving diagnostic identity without changing rules or model visibility.
The graphical depth witness has not yet run: wreck/manta visibility, material
colour and Night warmth are explicitly unverified until root GPU review.
