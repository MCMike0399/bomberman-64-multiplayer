# Performance improvements without visual or gameplay changes

Investigated on 2026-10-26 against the v0.34 source integration. The target was
3024×1964, High, stable 120 FPS on an M5 Pro. **That FPS target is not achieved.**
The retained changes substantially reduce allocations and duplicate geometry,
with small or mixed frame-rate differences in the matched Release samples.
Godot remains 4.7.2. Presets, shaders, lighting, geometry, particle counts,
animation timing, physics, AI policy, tick rates and wire fields are unchanged.

## Retained changes and equivalence evidence

| Change | Evidence |
| --- | --- |
| Index complete procedural vertices after generating normals | Summed mesh vertex entries per character fall from 83,288 to 21,172. All 18 specimen hashes match after expanding indices into ordered positions, normals and UVs. This is not a measurement of unique GPU memory across shared mesh instances. |
| Cache unchanged HUD draw commands | A graphical regression fails before the fix and passes afterward. It covers names, equipment, suit, status, ghost/elimination/respawn, wins, animation settling and native resize. |
| Upload snow transforms in one reusable buffer | All 480 sampled updates through Low→High→Medium→High have identical transform hashes. Mean update time in the same QA VM was 0.00844 ms before and 0.00633 ms after; this microbenchmark is not native FPS evidence. |
| Pack cover state and reuse exact bot direction vectors | All 36 eight-player, three-seed/two-repeat snapshot hashes match across six arenas. Mean simulation/legacy-encoding tick cost fell roughly 2–18%, varying by map; Top Rules p95 did not improve. These paired measurements preceded the local-message change. |
| Retain immutable structured local messages | All 36 actual-local-session snapshot hashes match. Allocations/tick fell 29–32%; mean CPU timing improved slightly. Legacy text events/properties remain available and are checked for order and snapshot lifetime. |
| Reuse arena reconciliation buffers and frame factors | Cover cache invalidates on reset/stage changes; entity scratch collections clear per snapshot/reset. Interpolation uses the same calculations and accepted motion without repeated native position reads. |

Indexing preserves primitive order, including transparent ghosts. It follows
Godot's [SurfaceTool index contract](https://docs.godotengine.org/en/4.7/classes/class_surfacetool.html#class-surfacetool-method-index)
and [exact attribute comparison implementation](https://github.com/godotengine/godot/blob/4.7.2-stable/scene/resources/surface_tool.cpp).
Do not replace it with triangle-reordering cache optimization without separate
transparency validation. Face checks now traverse indices when present.

Snow retains all 72/152/240 particles and their existing integration. Its buffer
uses Godot's [three-row 3D transform layout](https://docs.godotengine.org/en/4.7/classes/class_multimesh.html#class-multimesh-property-buffer).
HUD invalidation uses the engine's [cached CanvasItem drawing commands](https://docs.godotengine.org/en/4.7/tutorials/2d/custom_drawing_in_2d.html).

Local messages use `JsonSerializer.SerializeToElement` rather than a string
serialization followed by parsing. The existing message buffer retains owned
immutable elements through `Clone`, consistent with Microsoft's
[lifetime/allocation contract](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.clone?view=net-10.0)
and [serialization API](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonserializer.serializetoelement?view=net-10.0).
The server transport continues to use the kernel's existing serialization.

## Matched native Release comparison

Both apps use Godot 4.7.2 and the same self-contained .NET 10.0.12 runtime.
Measurements use 3024×1964, High, 1.0 3D scale, seed 64, one human plus seven
normal bots, three-second warmup and ten-second battle windows. Both retain
foreground focus, real bombs/explosions and all six arenas. The QA VM was stopped,
and the runner held its GPU ownership locks. No shader or engine experiment is
included in the candidate.

| Arena | FPS before → after | Frame p95 before → after | Allocations/frame before → after |
| --- | ---: | ---: | ---: |
| Sunken Temple | 56.7 → 57.1 | 18.23 → 18.14 ms | 59.8 → 32.2 KiB |
| Rock Garden | 78.7 → 79.3 | 13.41 → 13.23 ms | 36.9 → 18.7 KiB |
| Up & Down | 57.4 → 56.7 | 18.04 → 18.12 ms | 49.4 → 24.5 KiB |
| Top Rules | 82.8 → 82.9 | 12.69 → 12.52 ms | 39.5 → 21.2 KiB |
| Blizzard Battle | 78.6 → 78.7 | 13.69 → 13.41 ms | 35.1 → 17.3 KiB |
| Greedy Trap | 67.0 → 67.9 | 15.60 → 15.36 ms | 45.8 → 23.3 KiB |

Allocations/frame fell approximately 46–51% in these battle samples, including
benchmark instrumentation. FPS differences are small and mixed; this single pair
does not establish a broad frame-rate improvement. Every battle remains above
the 8.33 ms budget. These are windowed native process-frame timings, not thermal
endurance, displayed-frame counts, other-device certification or input-to-photon
latency. Godot 4.7.2's unavailable Metal GPU counters are reported as unavailable.

Receipts remain under ignored `artifacts/performance/release-baseline/` and
`release-candidate/`. Earlier focus-interrupted and VM-contended samples are not
accepted comparisons. An earlier all-map Metal-HUD parsing conflict invalidated
its aggregate GPU receipt; the final matched Release pair omits that logger.
See [native timing guidance](agents/testing-and-delivery.md).

## Pi stress and latency

The existing public production route was tested using the exact deployed
v0.33.0/build39 probe: 120 seconds with eight real clients, then 120 seconds with
one client and seven Hard bots. Both passed and cleaned up their owned rooms.
The protected-host guard passed, swap growth was zero, sampled game CPU peaked
at 14.17% of one core, and peak temperature was 61.7°C. Game logs showed no dropped
ticks or overruns; sampled one-second-window tick maxima reached 5.56 and 7.49 ms.
Those maxima are not a complete per-tick distribution.

| Public workload | Worst-client ping median / p95 / p99 | Generation-gap p99 | Arrival-gap p99 |
| --- | --- | --- | --- |
| Eight clients, initial run | 73 / 122 / 423 ms | 99 ms | 188 ms |
| One client + seven Hard bots | 53 / 912 / 2016 ms | 99 ms | 212 ms |
| Eight clients, quiet repeat | 75 / 82 / 109 ms | 100 ms | 124 ms |

The quiet repeat ran while our VM, builds and GPU tests were idle. It passed
120 seconds, with no cleanup errors or swap growth, 59.5°C peak temperature and
29.43% peak sampled game CPU. A preceding attempt stopped during baseline because
the game container was starting; it launched no load. The confirmed live release
remained v0.33.0. This task did not deploy or restart a worker.

The multi-second latency spikes did not reproduce in the quiet repeat; that
neither proves their unique cause nor guarantees Internet latency. RTT includes
processing/transport queues. Snapshot gaps are not input latency. These are
production baseline measurements, not evidence of a deployed improvement from
this branch. Raw host inventories, traces and logs remain outside Git.

## Investigated alternatives kept out of the change

- Equivalent shader arithmetic changes produced no repeatable gain, so the
  original shaders remain intact.
- Godot 4.8 beta 1 has [Metal synchronization changes](https://github.com/godotengine/godot/pull/121392).
  An isolated same-resolution six-map sample measured about 58/78/52/83/77/67 FPS,
  including a 980 ms Up & Down outlier. This does not establish a smoothness win.
  The candidate remains available for future matched testing; the production pin
  is unchanged. See the [earlier engine evaluation](engine-upgrade-research.md).
- The water samples only LOD zero, but changing its sampler hint alone does not
  eliminate Godot 4.7.2's [unconditional screen-copy mip loop](https://github.com/godotengine/godot/blob/4.7.2-stable/servers/rendering/renderer_rd/renderer_scene_render_rd.cpp).
  A camera-local one-mip compute-copy prototype rendered successfully. Adjacent
  samples were 57.65 versus 57.00 FPS, with about 45.3 MiB additional GPU storage.
  One pair is insufficient to establish that small gain. Its code and captures
  are archived under `artifacts/performance/prototypes/`, not enabled here.
- Moving the distant seabed out of the depth prepass cannot guarantee identical
  SSAO/SSIL inputs and does not eliminate their sky-pixel sampling loops. The
  [SSAO](https://github.com/godotengine/godot/blob/4.7.2-stable/servers/rendering/renderer_rd/shaders/effects/ssao.glsl)
  and [SSIL](https://github.com/godotengine/godot/blob/4.7.2-stable/servers/rendering/renderer_rd/shaders/effects/ssil.glsl)
  kernels have screen-space sampling, weighting, filtering and history effects.
  Greedy Trap's reservoir bed is deliberately visible through refraction.

A diagnostic beta GPU profile attributed approximately 3.7 ms to opaque shading,
3.4 ms to transparency, 2.6 ms to SSAO, 2.1 ms to SSIL and 0.25 ms to screen copying
in the temple. Its initial menu exceeded the timestamp-query limit, so that
receipt fails and its pass breakdown is diagnostic only. Reducing those effects'
quality would violate this task's visual constraint.

## Reproduce and validate

```sh
DOTNET_TieredCompilation=0 dotnet run -c Release --project tests/Bomber.Game.Tests -- \
  --snapshot-performance --eight-player --output=artifacts/perf/legacy.json
DOTNET_TieredCompilation=0 dotnet run -c Release --project tests/Bomber.Client.Tests -- \
  --local-performance --output=artifacts/perf/local.json
python3 tools/playtest/run.py --scenario graphics-benchmark --desktop shared \
  --app /path/to/BlastCircuit.app --benchmark-resolution 3024x1964 \
  --benchmark-preset high --benchmark-stage all
```

The legacy benchmark forces text materialization inside its timed `Tick()`.
The local benchmark measures input, authority, delivery and retained state,
with hashing excluded. Do not compare those different scopes as if they were
interchangeable. Preserve both failing and passing evidence and use matching
build/runtime/power conditions.

## v0.36 integration re-check (2026-10-26)

PR #25 was merged with main through v0.35.1, which added arena scenery and the
saved-High startup fix, then given the v0.36.0/build 43 identity. All gates
were rerun on that exact tree:

- Public, managed and headless profiles passed (2,880 game, 354 client, 81 AI
  and 72 soak checks plus release admission, network, relay and fleet steps).
  Package passed, and so did hosted PR Verification.
- The rebuilt export passed the complete **57-journey Metal Forward+ suite in
  the isolated VM: 5,002 assertions, 496 captures, zero runtime errors**. The
  only warning was the known SCTP stream reset during peer teardown.
- Every capture was pixel-compared with the same-named v0.35.0 suite capture.
  113 are identical; the character model profiles and the eight-player Blizzard
  match are identical apart from randomized pickups and explosion particles.
  Other differences come from time-animated water/scenery, network timing and
  server-chosen online lighting. Agent review is not user approval of the art.

The first two graphical attempts failed in `display-settings`: the process had
loaded a stale `qa-preferences-<pid>.cfg` (75% volume, windowed) left by a
killed earlier run, because a rebooted guest reuses PIDs. The guest contained 23
such files. Default QA processes now use a random GUID path. The rerun passed
with that stale file still present; this was a harness defect, not a PR change.

A matched native pair used the same tree with only the PR's product files
reverted (both .NET 10.0.12, 3024×1964 High, all six arenas, AC power, VM stopped).
Runs were ordered baseline, candidate, candidate, baseline:

| Arena | Baseline FPS (run 1 / 4) | Candidate FPS (run 2 / 3) | Allocations/frame baseline → candidate |
| --- | ---: | ---: | ---: |
| Sunken Temple | 56.5 / 56.3 | 50.8 / 54.7 | 60 → 34–36 KiB |
| Rock Garden | 75.9 / 70.0 | 70.0 / 75.9 | 38–41 → 20–21 KiB |
| Up & Down | 56.9 / 50.8 | 49.9 / 56.7 | 50–55 → 25–28 KiB |
| Top Rules | 79.7 / 72.1 | 73.9 / 81.6 | 41–45 → 22–24 KiB |
| Blizzard Battle | 75.2 / 66.7 | 70.1 / 74.7 | 37–41 → 19–20 KiB |
| Greedy Trap | 67.1 / 54.2 | 61.6 / 68.0 | 46–56 → 24–26 KiB |

The second consecutive run is slower for either build, so the order effect
(sustained load) is larger than any code difference. At matching positions,
frame rate is equivalent within that noise; allocations are consistently
40–50% lower. Menu FPS was bimodal (about 123 or 150) for both builds in four
further alternating runs. Stable 120 FPS remains unachieved. Spotlight indexing
was active during the first pair. Receipts are under ignored `artifacts/release-036/`.

## GPU pass costs and exact shader early-outs (2026-10-26)

This follow-up targeted GPU time on v0.36 (including arena scenery). It used a
diagnostic-only Godot 4.8 beta source run with `--gpu-profile` at 3024×1964 High
on the M5 Pro; the product remains on 4.7.2. Sunken Temple battle GPU time was
about 17–19 ms per frame:

| Pass | ms | Pass | ms |
| --- | ---: | --- | ---: |
| Opaque | 3.8–4.0 | Depth of field | 0.9 |
| Transparent (water) | 3.0–3.1 | Depth pre-pass | 0.8–0.9 |
| SSAO | 2.5–2.7 | Tonemap | 0.7 |
| SSIL | 2.1 | MSAA resolves (four) | 1.6 |
| Sky / fog-only sky | 0.4–0.5 | Screen + depth copies | 0.4 |
| Directional shadows | 0.13 | Glow | 0.25 |

Arena totals were Temple 17.2, Up & Down 17.3, Greedy Trap 14.9, Rock Garden 13.1,
Blizzard 13.1 and Top Rules 12.3 ms. Every arena is GPU-bound above the 8.33 ms
120 FPS budget. Shadows are not a target. With fog enabled, Godot draws a
fog-only sky pass even with a color background, so changing the background saves
nothing. Valid ceilings came from disabling a shader body inside `if(false)`
(Godot rejects `return` in `fragment()`, which silently drops the material):
water fragment math costs about 1.36 ms and stone about 1.0 ms. The remainder is
lighting, MSAA, SSAO/SSIL, DOF and engine passes that define the look.

Shipped edits skip work whose contribution is exactly zero: water shore bands
outside 0.16 < thickness < 0.5, glints in unlit cells or dark twinkle phases,
stone pits until the octave is at least 43% resolved, garden crack noise outside
a crack, garden moss from height .25 upward, and ice sparkle outside sparkle cells.
Derivatives stay outside the new branches.

Byte identity was proven on native Metal with a one-off journey. It paused real
eight-player battles on all six arenas (High and Low, two pinned shader times and
a flooded configuration). It rewrote each live `Shader` resource's code in place,
original versus optimized, and compared captured frames. **All 36 shipped
configurations were byte-identical**, with reproducible frozen frames. Two lessons
for future shader work:

- Replace shader *code*, not shader objects. New `Shader` instances change draw
  sorting and flip z-fighting seams; that alone produced 7,800-byte differences
  with identical code.
- Sine hashes (`fract(sin(x)*43758.5)`) amplify single-bit rounding. Under Apple's
  fast-math compiler, mathematically exact restructuring can still change speckle.
  Two candidates failed and were rejected: skipping the refraction read where
  transmission is zero (3–50 bytes in five of nine configurations; it also saved
  about nothing) and skipping stone wet/algae noise above the waterline (8 bytes
  in flooded Up & Down).

Measured gain with matched clocks (normalized by untouched passes): Sunken Temple
−1.9% and Greedy Trap −1.7% GPU time; other arenas fell within ±1% thermal noise.
Sustained load visibly throttled the GPU (Up & Down rose from 17 to 23 ms between
runs), which dominates any such saving. This is the practical ceiling for
visually exact shader work. Further FPS needs lower effect cost (a visual change)
or engine changes. Harness sources, edit lists and profiles are under ignored
`artifacts/equivalence-harness/` and `artifacts/equivalence-*` in the work tree.

## Cooler GPU at the 60 FPS cap (2026-10-27)

The user plays High at the native 3024×1964 panel with a 60 FPS cap, so GPU
heat follows milliseconds per frame: Sunken Temple and Up & Down sit at or
above the 16.7 ms budget and keep the GPU at full clock. Pixel-exact savings
were exhausted by PR #30, so the user accepted renderer changes that are
indistinguishable by eye on this panel while rejecting any visible change to
the High look. Each candidate was measured twice on the M5 Pro with the
diagnostic Godot 4.8 beta `--gpu-profile` run (product stays 4.7.2): once for
per-pass GPU time during a real eight-player battle, and once in a paused,
time-frozen frame compared byte-for-byte against the untouched renderer
(control frames reproduced exactly; every candidate returned to the control
frame afterwards).

| Candidate on High | GPU saving per frame | Pixel change (max channel / 255, share of bytes) | Decision |
| --- | ---: | --- | --- |
| SSAO half resolution, same high quality | −1.65 to −1.77 ms SSAO plus −0.12 ms depth preparation on every arena (Night totals: Temple 17.8→15.9, Up & Down 17.2→15.3, Greedy Trap 15.4→13.7, Rock Garden 13.8→11.6, Blizzard 14.2→12.1, Top Rules 12.6→11.5) | 8–26 max, 3.0–5.4% of bytes, mean 0.03–0.06 | **Shipped**: contact edges only, invisible in native crops on all six arenas |
| SSAO medium quality at full resolution | −1.0 ms | 5–9 max, 0.8–0.9% | Not taken; half resolution saves more for the same visibility |
| Depth of field low quality | −0.36 ms | 46–178 max, 0.8–5.2%, confined to blurred scenery | **Shipped** after the user's eye test on all six arenas |
| 2× MSAA | −1.6 ms | 170–218 max on silhouettes, 2.9–5.5% | **Shipped** after the user's eye test; silhouettes differ only under magnification |
| SSIL off, glow off, shadow filter/atlas/PCSS changes | 0.25–2.1 ms | Clearly visible (16–28% of bytes, up to 186 max) | Rejected: part of the High identity |
| DOF without jitter, near DOF off, roughness limiter off | ≈0 | 0 / 0 / 34 max | No saving, left unchanged |

Pass costs were stable to about ±3% between the control and candidate runs
of the same arena; sustained back-to-back runs still drift with thermal
throttling, so each pair was taken with cool-down gaps and compared on the
untouched passes. Receipts remain under the ignored profiling worktree's
`artifacts/exp2/` (Midday and Night runs, control/candidate PNGs and
amplified difference images for every arena).

### Preset ladder after the change

Native uncapped benchmark on the final tree (3024×1964, Night, eight-player
battles, same 4.8 diagnostic engine, VSync off). Each tier is faster than the
one above it on both arenas, and High itself gained roughly a quarter over
v0.38 (Temple was 56.7 FPS Midday in the matched v0.36 pair):

| Arena | High | Medium | Low |
| --- | ---: | ---: | ---: |
| Sunken Temple | 72.0 FPS (13.8 ms median, 14.7 p95) | 97.5 FPS (10.2 ms, 10.6 p95) | 120 FPS (8.3 ms, 9.1 p95) |
| Rock Garden | 94.2 FPS (10.4 ms, 11.2 p95) | 151.7 FPS (6.5 ms, 7.2 p95) | 245 FPS (4.0 ms, 4.4 p95) |

High keeps SSIL, depth of field, contact-hardening sun shadows and 4096
shadows; Medium drops those four; Low additionally hides `StageScenery`,
runs at 85% scale with spatial FSR and opaque water. Draw calls fall from
267 to 189 on Temple and 224 to 141 on Rock Garden when the decorations go.
Name tags and floating arena labels now rasterize at three times the glyph
resolution at the same world size, which removed the soft edges visible in
native captures. Receipts: ignored `artifacts/exp2/L-*` in the profiling
worktree.

## Battle-stage loading and preloading (2026-11-27)

Startup draws and retains the ten map-picker miniatures. They use the stage's
authored cells with scenery disabled, a fitted camera composition and trimmed
exteriors. The effects warmup also draws bombs, explosions and other combat
variants in a 128×128 viewport. Changing the graphics preset repeats the
render preparation with its current settings. [Menu miniature builder](../scripts/ui/menu/ArcadeBackdrop.cs) · [Warmup](../scripts/arena/effects/EffectWarmup.cs) · [Preset preparation](../scripts/app/GameRoot.Preferences.cs)

Entering a different arena builds full battle terrain and scenery synchronously
after the authority sends its stage. Going straight back into the same arena
already retains the terrain view. Both routes receive fresh match snapshots.
Shared primitive meshes, some procedural scenery meshes and constant shaders
survive rebuilds. Each new terrain view still decodes the cells, creates scene
nodes and material instances, and generates builder-specific meshes outside
those caches. [Authority stage message](../src/Bomber.Game/Simulation/BlastSession/Snapshots/BlastSession.Snapshots.cs) · [Battle view](../scripts/arena/ArenaView.cs) · [Terrain builder](../scripts/arena/stages/TempleStageView.cs) · [Geometry helpers](../scripts/rendering/ArtGeometry.cs)

- If revisiting another arena repeatedly spends time in terrain construction,
  profile the procedural builders and cache only costly immutable mesh outputs
  with stable inputs. Preserve the authority's received geometry and create
  fresh mutable presentation state for a new arena view. A cache of whole
  battle scenes would retain extra memory and need reset coverage for water,
  weather, closure animation and lighting across matches. [Stage scenery](../scripts/arena/stages/TempleStageView.Scenery.cs) · [Rock Garden mesh builders](../scripts/arena/stages/TempleStageView.RockGarden.cs)
- If first-entry spikes coincide with synchronous Mesh, Surface or Draw
  compilation, try warming the specific production geometry and material
  combination at the active graphics settings. Background Specialization has
  its own counter. The engine's export-time shader baker targets initial shader
  translation and leaves final pipelines to the player's driver. [Godot 4.7 pipeline monitors and shader baking](https://docs.godotengine.org/en/4.7/tutorials/performance/pipeline_compilations.html)
- Godot's threaded loader takes a resource path. These arenas are constructed
  in code, so loading a resource earlier would leave node and
  mesh construction on the launch path. Keep scene-tree and rendering
  operations on the main thread under the current renderer configuration.
  [Godot 4.7 background loading](https://docs.godotengine.org/en/4.7/tutorials/io/background_loading.html) · [Godot 4.7 thread-safe APIs](https://docs.godotengine.org/en/4.7/tutorials/performance/thread_safe_apis.html)

### Native stage-entry test

`stage-entry-benchmark` launches real eight-player local matches through Setup.
It records the interval from confirm release to the first drawn battle frame,
synchronous terrain and scenery construction time, frame intervals in the next
750 ms and pipeline counters. The same-process control immediately starts the
same arena again. The revisit pass switches arenas before returning to each
one. Each new process reruns the game's normal graphics preparation with OS
shader caches intact. [Command and output](../tools/playtest/README.md#native-gpu-performance)

On the M5 Pro with Godot 4.7.2 Metal Forward+, a 3024×1964 window, High,
Midday, VSync and a 60 FPS cap, three source Debug baseline processes yielded
30 first entries and 30 cross-stage revisits. First entry had a median of
116 ms and ranged from 80 to 244 ms. Revisits had a median of 98 ms and ranged
from 66 to 161 ms, with synchronous pipeline creation in only 3 of 30.
Immediate Lost at Sea repeats took 18–27 ms with zero terrain build time.
The baseline's slowest first entry was Sunken Temple at 232 ms median
(232–244 ms), including 73–82 ms in terrain and scenery construction.

Blizzard Battle reuses the procedural grotto and crown meshes from the
startup miniature when the arena footprint matches. The
cache retains one footprint. Scene nodes and the materials that carry light
and quality uniforms are created per view. Three matched candidate processes
covered the same first entries and revisits. The table shows medians with the
minimum and maximum across those processes. [Grotto mesh reuse](../scripts/arena/stages/blizzard_battle/TempleStageView.GlacierBowl.cs)

| Blizzard Battle measurement | Baseline | Cached |
| --- | ---: | ---: |
| First drawn frame, first entry | 165 ms (160–166) | 111 ms (108–112) |
| First drawn frame, cross-stage revisit | 149 ms (144–161) | 86 ms (86–87) |
| Terrain and scenery build, first entry | 104 ms (99–107) | 33 ms (32–37) |
| Terrain and scenery build, cross-stage revisit | 89 ms (87–101) | 9 ms (8–10) |

Managed allocations in the sampled first entry fell from a median of 24.7 MB
to 1.8 MB. The synchronous pipeline counts held at four Surface compilations
on first entry and zero on revisit. Blizzard's revisit p95 frame interval
was about 18 ms in both builds. Seven rendered before/after PNGs, including
three Midday presets and High Night, were byte-identical. The default
startup preparation medians were 1.98 s and 2.00 s. That difference is smaller
than the sample spread. Focus-interrupted processes were excluded.

The cache result is specific to battle entry in the source build on this Mac.
The largest remaining first entry was still Sunken Temple, with a median near
231 ms. Its launch still includes CPU construction and synchronous Surface
compilation. That remaining stall merits its own attribution before expanding
startup work to other battle scenes.

A separate High Night pass completed all 21 entries. It sampled the
device-wide `AGXAccelerator` utilization roughly every quarter second
alongside the benchmark. One of 113 samples hit 100%. This captures a brief
device peak during the run. The counter has whole-device scope, and this
short run cannot attribute the peak to an individual arena or establish
sustained GPU saturation.

### Camera fitting across all ten arenas (2026-11-28)

The native stage-entry benchmark now times stage camera setup separately from
terrain and scenery construction. The camera fit uses the same playable
support points and screen limits. It removes exact duplicate points and
reuses the projection matrix across the fit. Each pass captures the current
camera transform after the previous pass adjusted its offsets. The Rock
Garden projection keeps its existing portable arithmetic. [Camera fit](../scripts/arena/BattleCameraRig.cs) · [Projection code](../scripts/arena/BattleCameraRig.Projection.cs) · [Godot 4.7.2 native unprojection](https://github.com/godotengine/godot/blob/4.7.2-stable/scene/3d/camera_3d.cpp#L450-L470)

Three complete before and after runs used native Metal on Macintosh's
M5 Pro with source Debug builds, High Night, 3024×1964, 60 FPS and VSync.
Each process launched eight-player local battles on all ten maps and then
revisited them in the same order, with Sunken Temple as the first battle
after startup. The results start at confirmation and stop after the first
battle frame draws. The table gives medians in milliseconds and the
minimum–maximum within each group.

| Arena | First visit before → after | Revisit before → after |
| --- | ---: | ---: |
| Sunken Temple | 239 (238–241) → 195 (189–197) | 123 (109–125) → 81 (77–82) |
| Rock Garden | 105 (104–110) → 81 (80–83) | 96 (85–97) → 67 (66–68) |
| Up & Down | 103 (102–108) → 76 (69–79) | 77 (75–85) → 61 (56–61) |
| Top Rules | 134 (132–137) → 105 (94–106) | 98 (94–103) → 75 (67–79) |
| Blizzard Battle | 109 (96–110) → 70 (65–71) | 84 (83–89) → 54 (54–57) |
| Greedy Trap | 94 (89–101) → 60 (54–70) | 87 (87–89) → 60 (54–62) |
| Field of Grass | 113 (105–116) → 82 (81–87) | 103 (102–103) → 72 (70–73) |
| In the Gutter | 97 (82–101) → 63 (63–65) | 88 (87–91) → 64 (62–64) |
| Sea Sick | 120 (114–125) → 110 (102–111) | 107 (93–115) → 101 (91–101) |
| Lost at Sea | 133 (113–135) → 100 (99–103) | 113 (110–120) → 83 (82–86) |

The camera setup itself improved on every map. First-visit medians fell
23–38 ms on nine maps and 13 ms on Sea Sick. Sea Sick's total entry difference
is comparable to the run spread, especially on revisit. Sunken Temple
still has the longest first entry, with about 77 ms spent building terrain
and scenery and about 17 ms setting up the camera. Most frame times in the
subsequent 750 ms were near a 60 Hz frame, with the largest candidate interval
after the first draw at 39 ms. No run measured long-session GPU load.

The native `framing` journey passed 89 checks per build. All ten battle arenas'
projected bounds matched exactly at both 1280×720 and 1280×800. The headless
`tutorial` journey also passed 112 checks, exercising the shared camera in
Circuit Garden. Benchmark runs that failed focus or fixture checks were
excluded.

Eight before/after framing captures were byte-identical. The same twelve
water-scene captures varied between two runs of the candidate as well. The
Sea Sick deck and HUD framing matched in the visual comparison.

## Software-renderer startup (2026-11-29)

Hosted graphical tests and players without a GPU run on a software rasterizer
(Mesa llvmpipe, or Windows WARP). Startup “Getting ready…” took 100–200 s
there. Startup receipts and the playtest `begin` event now record per-phase and
per-arena milliseconds and pipeline-compilation counts.

**Where the time went.** Two cold hosted llvmpipe runs (PR #159, network
interruption journey): 166.8 s and 130.1 s of preparation. Effects took 33–34%
of that and the ten map miniatures 55–56% (93.6 s and 71.9 s). In the
miniature phase, procedural building took 1.0–1.7 s and each map's first draw
took 57.6–72.4 s in total. The first draw waits for its pipelines. Native M5
Metal counts show 55 surface (ubershader) compilations and 58 background
specializations for the miniatures alone, and 25 + 30 for effects. On llvmpipe
each compilation is an LLVM JIT, so compilation, not raster or geometry,
dominates. The first screen (Modes) shows no miniature.

**Rejected options (local llvmpipe container, 4 CPUs, cold Godot and Mesa
caches, Low, 1280×800).** Baseline miniatures 48.9–52.6 s (4 runs).
Rendering preparation into a 360×225 target: 45.9–50.1 s (3 runs). Building
all ten miniatures before drawing any: 45.6–47.2 s (3 runs), same pipeline
totals. Both savings are close to the run-to-run spread, because pipeline
compilation dominates. A small target would also stop `render-surface-startup`
from exercising the real target sizes. Godot 4.7.2 has no project setting to
disable background specialization.

**Change.** On a verified software rasterizer, startup skips the miniatures.
The first page with the arena dial prepares all ten behind the same overlay
before it accepts input. GPU startup is unchanged, and on every renderer
choosing a map still needs no synchronous pipeline creation.

| Measurement (cold) | Before | After |
| --- | --- | --- |
| Local llvmpipe container, startup preparation | 91.1–95.1 s (4 runs) | 41.0–50.4 s (3 runs) |
| Local llvmpipe container, process launch to exit (`--smoke-menu`) | 100.7–103.6 s (4) | 51.4–62.4 s (3) |
| M5 Metal, startup preparation (cold Godot cache, High) | 2.19–2.35 s (3) | unchanged path |

Hosted, one CI run each: WARP startup preparation 103.7–117.4 s → 23.7–25.1 s
and llvmpipe 28.4–81.2 s → 8.1–22.5 s across nine startup cases. The
interruption journey's driver attach went from 134.9/173.4 s to 78.3 s.
That first version regressed Cross-platform Quick Play. The miniatures had also
been warming gameplay pipelines, so a WARP client compiled Sunken Temple inside
the live round. Its post-input frame stall rose from 1396 ms to 2305 ms and the
held move left its corridor. Software rasterizers now warm the arena itself
before play (see the [rendering guide](agents/visuals-and-animation.md#first-use-effects)).
On local llvmpipe, Rock Garden warms in 7.2 s cold and 1.7 s after a preset
change. The live practice round then compiles zero synchronous pipelines at
every preset.

The slowest local “after” run overlapped native Metal journeys on the same host.
On llvmpipe, the deferred preparation on the first Setup entry took 47.9 s
(10/10 readbacks). `map-preview-loading` then passed on llvmpipe with zero
synchronous pipeline creations on every page and preset (580 checks).
