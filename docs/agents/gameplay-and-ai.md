# Gameplay and AI maintenance

Read this guide before changing authoritative actions, terrain collision, rewards,
bot navigation or difficulty. Use the source links for current constants; iteration
documents explain why a rule exists and may describe superseded behavior.
For keys, prompts and device input, read [input and UI](input-and-ui.md).

## Arena size and lineup

The December 2026 roster sizing decision applies to built-in battle arenas.
[BlastSession](../../src/Bomber.Game/Simulation/BlastSession.cs) resolves
[BlastStages.Get(id, players)](../../src/Bomber.Game/Simulation/Stages/BlastStages.cs)
once when the confirmed lineup includes its CPU seats. A seat held for
reconnection counts toward size until the room releases it, even in peer
free-for-all where the absent player has no active body. Practice counts its solo
player. Local, dedicated and player-hosted matches keep this terrain through
deaths, disconnects, new arrivals and round resets. A new match resolves again.
The stage packet carries the chosen grid and eight possible starts, including
reserves for late seats. Its spawn array length is not the participant count.
Forge and tutorial layouts retain their own geometry.

| Arena | 1–4 seats | 5–8 seats | Design |
| --- | --- | --- | --- |
| Sunken Temple | 25×23 | 25×27 | The dry base contracts from 23×23 to 21×19. Both sizes keep the summit and practice pickups on the same axis. |
| Rock Garden | 19×19 | 23×23 | The five columns spread out with the four groves. |
| Top Rules | 19×17 | 23×21 | Wider bridge spacing and longer lower passages retain four corner flights. |
| Blizzard Battle | 19×19 | 23×23 | Four ice banks frame a clear cross and perimeter. |
| Greedy Trap | 19×19 | 23×23 | A larger pit and rim make room for four additional mid-side starts. |
| Field of Grass | 21×15 | 25×19 | Both slopes remain continuous as the meadow grows from 11 to 15 columns. |
| Sea Sick | 19×15 | 19×19 | A narrower hull brings the stairs and barrel pockets together. |

Dimensions include the water or wall border. Up & Down already separates the
upper and lower starts. In the Gutter adds channel seats around the four caps,
and Lost at Sea places the extra seats between the four beacon sectors. These
three layouts keep their existing routes, current and wave footprints.
Earlier single-size stage notes describe the original variant of each arena.

## Forge creations

[ForgeCompiler](../../src/Bomber.Game/Forge/ForgeCompiler.cs) validates a versioned
map and rules document and compiles it to a fresh `StageLayout`. The authored
terrain, ordered spawns, fixed crates and opening items use ordinary battle
rules. Painted pickups stay available until collected or destroyed instead of
expiring like crate drops. Ramp validation and opening paths use the same edge
crossings as the simulation. Invalid drafts can be saved but never started.

New canvases use the same version 1 document as existing creations. Empty starts
with two spawns. Crossroads and Courtyard include four seats and start with one
CPU. Crossroads provides breakable cover between pillars. Courtyard has four
ramps leading to a raised heart pickup. Each starter becomes ordinary editable
cells when created. Mirror painting reflects ramp directions and keeps each
floor's elevation under pickups. A mirrored stroke is rejected if its reflected
cell holds a spawn or either pickup position lacks flat floor. A spawn brush moves one seat at a time.

`LocalMatch.StartForge` is the only product entry point for a compiled creation.
It starts one local human and one to seven CPUs. Forge IDs never enter room
settings, arena discovery or the peer protocol. Survival shares the existing
elimination, ghost and closing-wall rules. [TallyRound](../../src/Bomber.Game/Simulation/Rules/TallyRound.cs)
owns points and respawn deadlines for Tally. Credited rival eliminations score.
Self and environmental deaths do not. The first to the target wins, or a
unique leader wins at time. If both reach the target on the same tick, the
first credited elimination processed wins. A timed tie ends in a draw. Tally
has no ghosts or Hurry and respawns through the normal protected local spawn
recovery.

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
From the fifth surge, every other wave is a swell set that floods two opposite
sectors. Rubber treads brace players against ordinary waves. During Hurry the
marked sectors explode and eliminate any player still inside at impact, even
with a heart. Both impacts launch free glass bombs inward. CPUs evacuate the
marked footprint rather than brace.
Ground acceleration and glass/rim bomb braking belong to shared authority;
throw aiming, recovery and reset keep their normal safeguards. Use focused
`--lost-at-sea` checks and the `lost-at-sea` / `lost-at-sea-network` journeys
(`tour-25`). Native image review is required for the original marine diorama.

## Expanded-roster AI validation (2026-11-15)

The historical agency policy comparison keeps its original six arenas, 72 runs,
three-bomb reference loadout, permanent cover destruction and original thresholds. CLI diagnostics and the
full gameplay soak keep all ten arenas/120 cases at current resources. The
24 new-stage engagement fixtures walk the human from the real spawn into a
reachable court: an actual Gutter cap drop and actual Lost glass inertia are
required. They preserve mortal bot deaths and observation durations. The policy
does not target isolated elevated caps with lift/throw/pump attacks; do not claim
cap engagement from the court check. See the [test contract](../../tests/Bomber.Ai.Tests/README.md#expanded-roster-engagement-2026-11-15).

## Establish the failing behavior first

1. Identify the session: local normal battle, practice or network; record stage,
   seed, human/CPU slots, difficulty and the ordinary input sequence.
2. Observe accepted player/bomb state and the actual symptom in the same run.
   A bomb overhead, an accepted `aiming` flag and a visible target are separate facts.
3. Build a bounded assertion that fails on the symptom before editing its rules.
   Use a managed fixture for authority logic and a native journey for input/rendering.
4. Minimize while keeping the failing path. Practice clears conditions that can
   matter in a normal match; an empty courtyard does not reproduce cover collision.
5. Change the owning layer; repeat the original journey and the focused regression.
   Finish when the original failure is absent and related invariants still hold.

## Input silence safety (v0.45.1)

[Delivered qualification and limitations](../verification.md#v0451-delivered).

The common authority neutralizes only held movement after 350 ms without a
fresh human input. World ticks, gravity, environmental motion and action-edge
ordering continue. Dedicated and peer hosts use the same deadline. The local
adapter refreshes its in-process input heartbeat without replaying old payloads;
respawn-cleared controls must stay cleared. Fresh input resumes immediately.
`StaleInputChecks` covers silence, fresh resumption and local/peer parity.

## Block respawn

In normal battles, broken cover returns in its original cell 30 seconds after
destruction by default. The host can select Off or 5–60 seconds in five-second
steps. The final three seconds publish a white particle warning. The block
becomes solid at the end of the cooldown and eliminates living occupants whose
bodies intersect its volume, including players with a heart. A held player
above the block survives and lands on top if their carrier is crushed. If a
living player becomes a ghost from the crush, they return to nearby safe land
measured in three dimensions. Existing ghosts are unaffected by the returning
block and can walk out. The block clears embedded pickups and bombs, releasing bomb
capacity for their owners. Closed or submerged cells cancel pending returns.
Round end clears cooldowns. Practice and lessons have no cover respawns.
CPU navigation responds to the same three-second warning players see.
Blast ignition can break the restored block and starts a new cooldown with a
fresh item roll. Lingering flames from earlier ignitions leave the new block solid.

In the 1997 Rock Garden footage, the rocks north-west of the cross, east of
the center pillar and by the south end disappear during the round. White puffs
pulse at these positions from approximately 2:14 and the rocks return around
2:18, as the round clock moves from 1:14 to 1:12. Nearby bomb blasts make the
cause of individual eliminations ambiguous. Blast Circuit's per-block timing,
lethal overlap and handling of embedded entities are project rules.
[Earlier destruction](https://www.youtube.com/watch?v=TM25Xa0DgCI&t=89s) · [Warning and return](https://www.youtube.com/watch?v=TM25Xa0DgCI&t=133s)

## Team Battle

[Team Battle research and rules](../team-battle-research.md) describes the player
flow. `TeamRules` resolves authority seats once per match. A lobby can save
team settings before it has two occupied sides, but Start requires opponents
among connected humans and available CPUs. The simulation retains shared points
per team, and snapshots carry team identity separately from the player's suit.
The same validation applies to a dedicated room and a player-hosted room.
Do not turn temporary disconnects into forfeits. A permanent departure that
leaves one side resolves the match without waiting for more rounds.

## Authority, transport and presentation

Tutorial setup and progress belong to the local authority, with ordinary bomb, collision and recovery rules. [The tutorial contract](../tutorial.md) explains lesson fixtures, online exclusion, failure/retry and concurrent map integration.

- [BlastSession](../../src/Bomber.Game/Simulation/BlastSession.cs) owns game state;
  its partial files under [`BlastSession/`](../../src/Bomber.Game/Simulation/BlastSession/)
  share that authority, grouped as Players, Bombs, Bots, Items, Rounds and Snapshots.
  [State](../../src/Bomber.Game/Simulation/State/) holds the mutable entities;
  [StageLayout](../../src/Bomber.Game/Simulation/Stages/StageLayout.cs) and
  [CellDef](../../src/Bomber.Game/Simulation/Stages/CellDef.cs) define terrain semantics;
  [BlastStages](../../src/Bomber.Game/Simulation/Stages/BlastStages.cs) builds the actual
  arenas, one `BlastStages.<Arena>.cs` partial per stage.
- [LocalMatch](../../src/Bomber.Game/Matches/LocalMatch.cs) adapts the kernel session context
  to deterministic local time/randomness. [LocalSession](../../src/Bomber.Client/Sessions/LocalSession.cs)
  advances that same simulation through the engine-facing `ISession` interface.
- [NetworkSession](../../src/Bomber.Client/Sessions/NetworkSession.cs) uses HTTP and WebSocket
  messages. The independent [Bomber.Server](../../src/Bomber.Server/Program.cs) registers
  `blast-room` and `blast-online` on Burbuja.Hosting. Online play uses the same product rules.
- Online admission requires the exact release token from `Release.props`, not
  just the peer schema number. [Release identity and delivery](../releases.md)
  owns invalidation, matching-server checks and rollout boundaries.
- Local play needs neither an HTTP server nor Docker. Network verification requires
  an actual available server; local success cannot certify server delivery.
- The generic kernel owns transport/lobby infrastructure, not bomb or bot policy.
  Keep game fixes in this repository's product simulation; preserve its MIT provenance.
- Authority is 30 Hz; complete snapshots arrive at 15 Hz. Await accepted state rather
  than assuming two rendered frames equal two new snapshots.
- [GameRoot](../../scripts/app/GameRoot.cs) composes sessions and input;
  [ArenaView](../../scripts/arena/ArenaView.cs) renders accepted state.
  [SnapshotMotion](../../scripts/arena/SnapshotMotion.cs) smooths presentation.
  Render interpolation, animation and camera work cannot fix authoritative collision.
- Inputs express intent, never positions/hits. Maintain local/network input queues,
  snapshot fields and validation together when extending a gameplay action.
- A separately running server must be rebuilt/restarted when authority changes are
  delivered. Inspect its ownership/version first; external deployment is separate work.
  [Architecture and network boundaries](../architecture.md).

## Network action transitions

`BlastPlayer.ReceiveInput` retains bounded button transitions independently of
latest movement axes. `AdvanceReceivedInput` consumes one transition per authority
tick, so TCP batching cannot erase a press immediately followed by release.
The queue is capped at 16 and is cleared on disconnect, round reset and practice
respawn. Bots retain their per-tick decision path. The kernel acknowledgement is
still the received high-water mark, not a guarantee that every queued action has
already executed. Preserve this distinction if adding prediction later.
Dedicated clients may send one change ahead of the 30 Hz schedule. Treat
sequence numbers as an ordering signal, never as elapsed simulation ticks.
[Input and relay timing](../smart-multiplayer.md#input-and-relay-timing)
covers the sender budget and the measurement probe.

## Snapshot and performance budget

Presentation snapshots retain at most 128 accepted effects from the latest four
seconds. IDs continue across rounds; repeated snapshots share an immutable cached
array until an event arrives or expires. Preserve the 96-tick coalesced-client
recovery contract. Long-running tests must observe effects as snapshots arrive,
not assume old effects remain in the latest packet forever. `serverTime` is a
diagnostic generation timestamp; it is not an authority input or prediction clock.

`stageLighting` is cosmetic server-owned snapshot state: morning, midday,
afternoon or night. The lobby seed picks the first variant; rounds cycle all four
without consuming gameplay RNG. Include it in complete snapshots for late joiners
and reconnects. Local clients use their saved preference instead. See the
[lighting contract](visuals-and-animation.md#four-stage-lighting-variants-2026-10-23).

Use [the server performance guide](../server-performance.md) for the three-human,
three-CPU probe and fixed-seed encoding benchmark. Compare state hashes as well as
bytes/timing when optimizing. The server's five-second `game_perf` log reports the
kernel's most recent one-second tick window and cumulative drops/overruns; process
GC/CPU counters cover the separately labeled sampling interval. Delivery gaps can
remain even with fast simulation, so do not infer server CPU trouble from a client
freeze alone or promise that a bandwidth reduction eliminates all network jitter.

`SoftBlockGrid` stores the same row-major bitset that snapshots transmit. Queries
outside the grid remain false; writes outside it still fail rather than aliasing
another row. Base64 encoding is cached until an actual cell change, and old
snapshot strings remain immutable. Bot placement reuses the exact 32 direction
vectors instead of recomputing their sine/cosine on each decision.

Local presentation subscribes to `LocalMatch.StructuredMessage`: an owned immutable
JSON element with the same envelope and payload as the legacy string event.
`StageJson`/`StateJson` remain available and lazily cached for tools. This removes
the local encode-to-string/parse round trip; network framing, authority cadence,
input edges and wire fields are unchanged. Retain ordered-message and snapshot
lifetime checks when changing this boundary. For an eight-participant comparison
across all ten battle arenas, use `--snapshot-performance --eight-player` in the game
suite and `--local-performance` in the client suite, each with `--output=PATH`.
Hash comparisons establish unchanged outcomes; the local benchmark includes
input, delivery and retained state, while the legacy benchmark includes text
inspection and must not be substituted for actual local-session costs.

## Room chat

`AdaptiveRoomSession` advertises chat in party status and broadcasts live
`room.chat` messages from connected members across both authority modes.
The coordinator assigns the seat and name, validates one line of up to 120
Unicode code points and limits each sender to one message per 750 ms.
The client spaces sends by one second. Player text stays out of the server
alert history, match snapshots and lobby traces. Late joiners receive only new
messages. See [input and UI](input-and-ui.md) for controls.

## Adaptive rooms (v0.29)

[Adaptive multiplayer](../smart-multiplayer.md) owns the current online flow.
Keep social ownership distinct from simulation hosting; reserve simulation or
relay capacity before starting, and retain ordinary guest departure/reconnect
without resetting a healthy peer match. The cluster pool excludes legacy IDs
so they cannot bypass active-execution budgets.

Quick Play runs on the dedicated server in source as of 2026-12-01. Its
service-owned 60-second countdown waits for a dedicated slot after the deadline.
Joins, departures and reconnects restart the countdown while at least two
humans remain connected. It cancels below two. Anonymous leaders have no
start/rule-edit privileges, including before a second player arrives.
Public matches exclude new strangers during gameplay/results while retained
seats can reconnect. Preserve the fresh countdown after results and cancellation
of expired capacity retries on roster changes. `PublicMatchmakingChecks` retains
the original eight-second-start regression and the related lifecycle checks.

## Historical v0.27 random lobbies and player-hosted rooms

[Peer hosting](../peer-hosting.md) owns the connection and failure contract.
The original separate public and peer registrations retired. `PeerRoomSession`
still owns signalling, relay and epochs inside an adaptive room.
Kernel disconnect and
reconnect-grace expiry are two notifications for the same seat loss: only the
first connection transition affects a live match. Final removal still clears
membership and publishes the roster, but cannot reset a new match already
started by the survivors. Duplicate callbacks are idempotent; direct active
guest departure preserves play and peer authority departure returns the room
to its lobby. The deterministic
`OnlineRoomChecks` grace-expiry regression retains old-fails/new-passes evidence;
Windows native confirmation is still required for a shipping candidate.

`PeerMatch` runs the unchanged `BlastSession` on the elected client. Do not
confuse the cluster lobby host with the peer simulation host. When adding an
arena, update `PeerFrameRules` stage IDs/dimension bounds alongside
`SessionSettings` and `MatchOptions`; otherwise peer clients reject its stage.
Review protocol-version/capability compatibility when changing the supported
state or stage set, so older peer clients cannot start an unsupported room.

## Persistent private parties

`PartySession` wraps fresh `BlastSession` matches inside one kernel lobby. It
owns authenticated leader election, an explicit `party.start` command, saved
suits and the five-second results-to-lobby transition. Its context intercepts
`EndMatch` so a finished game does not close the party's transport. New matches
reset simulation state and scores; neither bots nor a full room authorize start.
Kernel connection lifecycle and its six-hour room limit remain separate from
the product's lobby/playing/results phases. The kernel may tick a waiting party
without starting its simulation. `party.status` carries that product state.
The leader may send `party.settings` only while waiting in the lobby; edits are
validated atomically, broadcast in `party.status.settings`, and used for the next
match. The existing HostSetup editor stays in the same room when opened from its
Room settings button. Guests and mid-match edits cannot change rules.
`AdaptiveRoomSession` selects match authority without changing the room or seat.
The shared lobby registrations are `blast-room` for code-only private rooms and
`blast-online` for Quick Play. Quick Play uses the `QuickPlayLobby` roster
clock and starts only on a dedicated server. The old standalone registrations
are retired. See [the lobby contract](../smart-multiplayer.md).

`PartySessionChecks` and `PartyNetworkChecks` cover waiting, leader authorization,
results, repeated matches, identity retention and leadership transfer. The
latter must run against the exact staged server before remote deployment.

## Bomb actions: preserve both input paths

`A`, `B`, `R` below mean semantic primary, carry and remote actions, not physical keys.
Current bindings belong to [PlayerControls](../../scripts/input_devices/PlayerControls.cs), the README
and the input guide; older iteration tables are historical.

- [BombActions](../../src/Bomber.Game/Simulation/BlastSession/Bombs/BlastSession.BombActions.cs) owns
  primary edges, hold candidates, placement validation and deliberate contextual kicks.
- A primary tap places near the feet, with a small forward bias and supported-center
  fallback. Exclude the placing owner when validating its initial overlap.
- `OwnerMayLeave` grants one geometric departure from that overlap. Clear it on
  separation, height change, pickup/launch or owner loss; it is not blast immunity.
- Walking away leaves the fresh bomb stationary. Returning into it after separation,
  or making a fresh primary press beside it, can deliberately initiate the kick.
- In the new controls, a fresh Carry press takes priority over contact if the
  same resting bomb is in reach. It can interrupt the walk-in wind-up before
  launch. A primary-button kick still commits. Footage of the original Rock
  Garden shows the floor-level kick and subsequent overhead pickup as separate
  actions. The arbitration window uses Blast Circuit’s existing wind-up.
  [Multiplayer footage at 0:03–0:05](https://www.youtube.com/watch?v=SPjnYY_Gomo&t=3s)
  · [Nintendo’s manual, pp. 4–5](https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_Bomberman64_EN.pdf#page=4).
- Holding the original primary placement while stationary lifts that same bomb after
  the hold threshold. Movement intent cancels the candidate so a departing player
  does not retrieve a bomb from behind and accidentally pump instead of planting.
- Carry readies a bomb overhead or picks up a nearby bomb. A later Carry press
  pumps it at .55 seconds per level (.20 with Focus). Primary throws it and
  cancels incomplete charge. Releasing either button or clearing inputs leaves
  the bomb overhead, with the fuse running. Nearby downed-player lifts keep
  their carry-release throw.
- Current authorities advertise the latched bomb controls in the stage message.
  Updated clients opt in with `lc` on the input packet. Authority records how each
  bomb was picked up so a neutral packet or a pause cannot throw it. Existing
  clients and bots keep their hold/release controls.
- Placement rejection publishes `bomb-blocked` for capacity/space feedback. Diagnose
  input acceptance, inventory, support and overlap before changing offsets or radii.
  [Placement regression](../history/iteration12-bombs-research.md),
  [action checks](../../tests/Bomber.Game.Tests/Bombs/BombActionsChecks.cs),
  [placement checks](../../tests/Bomber.Game.Tests/Bombs/BombPlacementChecks.cs).

## Throws, precision aim and fuse ownership

- [BombThrowRules](../../src/Bomber.Game/Simulation/Rules/BombThrowRules.cs)
  supplies shared launch, flight and static projection math.
  [ThrowAim](../../src/Bomber.Game/Simulation/BlastSession/Bombs/BlastSession.ThrowAim.cs)
  owns selected direction, range and when it resets.
- Current desktop controls point directly as the carrier moves. The optional
  `InputState.AimTarget` (wire `tx` and `tz`) is absolute for the mouse and
  carrier-relative (`AimRelative`, wire `tr`) for the right stick.
  Authority resolves the point after movement and before throw. It uses
  `BombThrowRules.RangeToTarget` to account for landing height, including cover,
  pillar tops and the arc's apex. The chosen direction and range persist when
  the pointer stops reporting. New carries and ending a carry clear them.
- Protocol 8 still accepts the legacy `aim` flag for shipped clients and
  existing authority fixtures. With that flag, the legacy cursor plants the
  carrier and maps movement to bounded cursor adjustments with a fine-start ramp.
  The current desktop input adapter sends pointer targets and ordinary movement.
- Diagonal release grace (2026-10-26): when exactly one axis of a human's held
  diagonal drops to zero, `TurnToward` keeps the diagonal heading for ~3 ticks.
  A full release or throw in that window faces the diagonal; a held cardinal still
  turns. Movement is immediate and unaffected; bots are excluded so AI/soak metrics
  do not change. Facing feeds ordinary throws, placement and contextual kicks.
- Pumps increase blast power; they do not change deliberately selected range.
  Ordinary non-aim throws retain their separate movement/pump-dependent launch rule.
- Project the full bomb footprint against terrain, cover and pillar tops. Keep launch,
  gravity and landing-height equations aligned between authority and preview.
- The projection is advisory: moving players/bombs and future terrain/water changes
  can interrupt it. A visible marker is not a guaranteed hit or automatic targeting.
- The endpoint renders shapes only: safe landing ring, warning X, offscreen arrow.
  `EndpointLabel` is diagnostic metadata, not visible text. Match/phase gating and
  explicit hide-before-QueueFree prevent a carrier's overlay surviving into Results.
  [Reticle diagnosis](../history/iteration17-reticle.md), [aim rules](../history/iteration16-aim.md).
- Normal, Red and Bouncing bombs share a 2.5-second base fuse (2026-12-05
  balance pass). Grabbing or creating one overhead restarts the fuse, which then
  runs while held. An incomplete charge holds it and each completed level restarts
  it. After the third level it runs out unless the bomb is thrown soon enough.
- A timed throw keeps its remaining fuse, with a minimum of 0.70 seconds once it
  settles. A Bouncing throw gets that window after its last rebound so the timer
  cannot end on a hop. The throw advisory ignores the carried fuse for this reason.
  Chain reactions can still ignite a bomb early. Kicked bombs keep their usual
  countdown, even against a wall. `--carried-fuse` checks planted, carried and
  thrown timing, including the same late throw against a stationary or fleeing player.
- Blue remotes wait while their owner can command them. Losing owner/connection,
  living status or remote capability resumes the remaining ordinary fuse.
- Remote command selects the oldest eligible owned remote, including moving bombs.
  AI opportunity evaluation must inspect the exact bomb authority would detonate.
- Black bombs are the starting type. One bomb slot holds red, remote or bouncing equipment; one independent
  ability slot holds heart protection or Focus. Capacity/fire still stack. A
  replacement drops the old equipment for anyone else to collect immediately;
  the former holder has a 1.5-second pickup lock. All items expire after the configured lifetime (20 seconds by default), including
  practice caches. Duplicate equipment and capped stacks remain for others until expiry.
- Existing bombs keep their mode, subject to orphaned-remote fallback. Red blasts
  pierce soft cover and have 25% more physical radius; their flame is blue.
  Fast bomb equipment was removed on 2026-10-25. Haste speeds the player by 50%
  in the existing temporary-effect slot; it preserves bomb/ability equipment,
  existing remote ownership, bomb travel and fuse timing. Its former drop weight
  now belongs to Haste. The `motionRate` snapshot field remains a constant 1 for
  peer-frame compatibility.
  Bouncing bombs reflect from walls, roll normally when kicked, and rebound up
  to three times when thrown with charge. Each ground rebound sheds 9–12%
  of horizontal speed across one to three pumps. Keep the throw guide and
  authority on `BombThrowRules.GroundRebound`. Uncharged throws settle on first
  landing. Stop cancels kicked travel while gravity can still settle a bomb over
  a drop. Do not restore automatic hopping during ordinary rolls.
- Each charge level increases gravity by 20%. Head contacts cap upward rebound
  and dissipate horizontal speed; large bombs must not relaunch like balloons.
  Authority, preview and deliberate aimed launch share the same weight/flight math.
- Focus speeds charging. Its neutral cursor assist remains available to legacy
  aim commands.
  [PowerUpRules](../../src/Bomber.Game/Simulation/Rules/PowerUpRules.cs),
  [mode checks](../../tests/Bomber.Game.Tests/Items/PowerUpModeChecks.cs).

## Contact, terrain and recovery

- Explosion damage tests the player's upright collision cylinder (0.4-unit
  radius, 1.2-unit height). A sphere can reach the side or upper body while the
  player's centerline or feet remain outside. CPU danger prediction includes
  those contacts and measures its existing clearance from the player's
  centerline. CPU attack aiming favors a reliable centerline hit.
- A blast can break cover by reaching any face, edge or top of its gameplay
  volume, which uses the tile footprint and stage-authored cover height.
  The visibility ray approaches a contact from inside the target footprint.
  Intervening cover shields against a normal blast, even when the shield breaks.
  A clear path around the shield can reach an exposed corner. Bomb chains use a
  separate proximity check.
- Player damage expands with the main fireball from 35% of the maximum radius
  at ignition to full size about 0.10 seconds later. The reached volume remains
  dangerous through the 0.4-second window, including to players entering after
  ignition. Cover breakage and bomb chains still use full reach at ignition.
  A last-standing result waits if an unfinished bloom could still hit an
  exposed survivor. The same collision cylinder and heart/respawn
  protection apply on every tick; the original owner retains kill credit. Each
  hazard retains cover at ignition so destroying a shield cannot expose players
  to that same blast later in its bloom. Red blasts still pierce soft cover.
  Decorative sparks, the power ring and the post-hazard vapor are cosmetic;
  they do not enlarge the authoritative sphere or extend its lifetime.
- Ordinary ledge falls use heavier gravity, 45% of status-adjusted ground speed
  and bounded air acceleration. Departure uses collision-resolved velocity;
  release/reversal preserve a short coast. Full ground-speed air steering is
  superseded. Thrown/knocked players and bombs retain their own trajectories;
  ordinary landing restores controls without stun. [References, tuning comparisons
  and regression entrypoints](../falling-physics.md).
- [Kicks](../../src/Bomber.Game/Simulation/BlastSession/Bombs/BlastSession.Kicks.cs) commits direction
  during a planted wind-up and revalidates the bomb at strike time. Fuses continue;
  stun/fall/death/disconnect/reset cancel pending strikes; consumed edges stay consumed.
- [BombTravel](../../src/Bomber.Game/Simulation/BlastSession/Bombs/BlastSession.BombTravel.cs) sweeps the
  full radius. A visible launch hop does not let a rolling shot pass through a wall.
  Billiard transfer preserves fuse/mode; impact knockdown uses capped impulses.
- A kicked bomb can leave a downward lip, fall and resume rolling on landing.
  `ResumeRollingAfterFall` distinguishes that behavior from ordinary carried throws.
  The short launch hop continues over a lip and contributes to the displayed
  and detonation height. Keep it out of the falling terrain sweep so a kick
  cannot skip a shallow stair corner. Gravity advances independently of the
  number of horizontal collision steps, even when Stop removes all drift.
  Ignore only the existing trailing ledge overlap; preserve uphill and pillar collision.
  Shallow diagonal ramp entries need the same escaping-overlap check while still rolling:
  the center may descend less than the falling threshold before its rear clears the upper
  floor. `PyramidLedgeChecks` reproduces the four courtyard stair corners and sweeps all
  downhill cardinal/diagonal edges at three alignments with stock geometry and no cover.
- Stop is a separate edge-triggered intent. Only the last kicker can stop a rolling shot;
  its original owner keeps remote/fuse ownership. Stopping a falling kick removes horizontal
  velocity while retaining gravity; it never pauses a fuse or stops an ordinary carried throw.
- A shallow scrape can round the edge of a solid terrain cell when grounded
  movement mostly along one axis runs into a corner. The sideways correction spends
  part of the movement budget and requires clear footing at the current height.
  Face-on contact still blocks, including when another obstacle closes the
  space beside the corner. Forced movement and slippery glass keep their
  existing collision response. Resting bombs use their normal contact and kick
  rules. The Up & Down and player traversal checks exercise held cardinal
  input against real cover and light analog input against pillars.
- [BodyContacts](../../src/Bomber.Game/Simulation/BlastSession/Players/BlastSession.BodyContacts.cs) resolves
  height-aware player circles with terrain-aware shared corrections. Preserve tangent
  travel and bounded yielding; ghosts/carried players are not solid blocking bodies.
- [Grapple](../../src/Bomber.Game/Simulation/BlastSession/Players/BlastSession.Grapple.cs) owns finite stumble,
  held victims, effort cooldowns and thrown-player flight. Direction changes/fresh action
  edges accelerate recovery; holding a single direction/button does not repeat effort.
- Bomb contact grants only 0.35 seconds of impact protection, independent of
  `InvincibleTimer` (heart/respawn damage protection). Grounded downed players
  can be hit again after that cooldown. Knockdown, throw and hold escape must
  never grant blast immunity; genuine blast geometry still determines hits.
  `BombImpactChecks` covers remote hit → immediate detonation and heart consumption;
  the `grapple` native journey includes a remote snipe.
- Head hits (2026-11-29): one thrown bomb's flight knocks each head down at most once
  (`BlastBomb.HeadImpactPlayerId`), then glances off far enough to touch down clear of
  that body, computed from the hop's own flight time and the bomb's weight. Before,
  the hop stayed over the head and re-hit it whenever the 0.35-second cooldown lapsed:
  the bomb juggled, kept resetting the knockdown and, with no sideways speed (a lob onto
  one's own head), never landed. Against a wall or ledge it glances to the open side. With the carried-fuse rule of PR #152 a thrown fuse
  cannot run out before touchdown, so the juggle also held the fuse. Successive
  contacts from another bomb, a kick or a new throw still chain knockdowns.
  `HeadImpactChecks` (`Bomber.Game.Tests -- --head-impact`) owns both rules.
- A carrier may lift a downed opponent, move, then throw. Hold relationships are paired;
  escape, expiry, death, disconnect and reset must detach both sides safely.
  Recovery consumes its action edges even on the get-up tick.
- Ghosts grab the nearest available living player in reach after movement resolves.
  Their input adds up to 25% stick strength to the host's movement, so a host
  pushing directly against a full tug keeps 75% of normal movement. The host
  keeps their action buttons. A grip ends after 2.5 seconds, six quick host
  reversals, or a fresh ghost primary press. The ghost must separate before
  grabbing the same host again. Ghosts neither collect nor destroy pickups by
  touching them.
  Unlatched ghosts use ordinary gravity, air correction and unstunned landings
  when leaving dry ledges and cannot latch during the fall. They pass through
  breakable cover (including boulders and ice cones), freestanding interior
  pillars and bombs without damaging them. Arena walls, water/void, cliffs
  and suspended slabs keep their normal movement rules. A latched ghost rides
  its host, which still collides with obstacles.
- Breakable cover blocks only bodies intersecting its actual vertical span.
  A lower crate must not become an infinite wall at an upper ledge. Players and
  ghosts can fall onto its physical top, walk across it and fall off again;
  same-height/taller crate sides remain solid for living players. Use accepted foot height and the
  stage's cover height, never rounded player tiers, for this collision. Cover
  on a suspended upper deck does not block the lower passage.
- `StageLayout.AtHeight`/`SurfaceAt(x,z,y)` select bridge versus underpass from
  the entity's actual elevation. Navigation uses separate nodes for overlapping
  floors. `CellDef.Below` is stage-owned geometry, serialized in complete stage
  messages. Suspended slabs have ceiling, side and blast collision; treating them
  as solid walls down to the sea removes the confirmed underpasses.
- `StageLayout.SurfaceAt` and `CanCross`/`CanWalk` in `StageLayout` are distinct: ramps
  support connected walking; directed downward exits may initiate falling.
- Water/void tier metadata is not the landing plane. Use actual water/void heights;
  a player's center leaving support starts falling, while radius-only shoreline grazing
  remains safe. Keep accepted water-death presentation from rewinding a practice respawn.
- Water/void casualties return to the nearest unblocked dry land cell as interactive ghosts
  during Fight when ghosts are enabled. Keep the death event at the actual contact plane,
  emit a separate ghost respawn, and prevent held outward input from immediately re-killing
  the ghost. Sudden death still removes ghosts and disables new comebacks.
- The user's latest correction supersedes the v0.22 rear barrier: the temple's
  rear edge is an open water pitfall, with no hidden walkway or invisible wall.
  The 25x27 arena has five raised tiers, broader upper platforms, and a larger
  courtyard. Rock Garden is a 19x19 enclosed grassy court with five columns. Up & Down is a 24x26 suspended arena with
  three elevations, six long flights and real underpasses; see the
  [stage contract](../up-and-down.md). Its ring, crown links and six flights
  are two cells wide. The ring widens outward to keep the inward drop routes.
  The rear and front links join the crown at its west and east edges. The rear
  descending flights meet the low deck beneath the suspended crown. The deck
  keeps its clear through-route and twelve-block reserve. CPU navigation resolves
  a ramp-to-deck edge using the ramp lip's height. The midpoint can select the
  underpass and prevent a CPU from returning to the upper ring.
  The filled terrace layout and 88-block budget are historical. The 2026-10-25
  correction widens each pier to the inward side-rail lip for ordinary drops
  without changing fall physics. Cover uses twelve randomly sampled low sites and twelve per
  pier; Advanced density selects subsets. The summit uses a flat mosaic rather
  than a blocking prop.
- Ghosts pass through bombs and cannot place, carry, kick, stop, pump, throw or
  detonate them. Movement, finite latching and water/void comeback remain.
- Default battle rules are first to two wins, 120 total seconds including 60 seconds of
  sudden death. Water begins rising immediately at Hurry; the former 15-second delay is
  superseded. Custom round lengths and sudden-death/ghost toggles remain available.
- Top Rules, Greedy Trap, In the Gutter and Blizzard Battle spread paired wall closures
  across the full Hurry window of the configured round. The final pair closes at zero
  if the round lasts that long, leaving the center lane on odd-width arenas.
  [HurryRules](../../src/Bomber.Game/Simulation/Rules/HurryRules.cs) supplies the
  start and window for Hurry and the progress of continuous hazards and fireball pacing.
- [FloodRules](../../src/Bomber.Game/Simulation/Rules/FloodRules.cs) derives the
  battle flood speed from the Hurry window and each stage's rise distance.
  Pyramid (Sunken Temple) rises from −0.75 to tier 4.25, leaving the tier-five
  crown dry. Up & Down stops at tier 3.75 so the tier-four ring stays dry.
  Authority publishes the accepted height and active rate. CPU forecasts use
  the same schedule. The untimed flood tutorial keeps its own training rate.
- Rock Garden, Field of Grass and Sea Sick speed up each new fireball's descent
  and shorten the gap between warnings as Hurry runs down. Once announced, the
  target and warning duration are fixed for the renderer, impact and CPU
  avoidance. Lost at Sea keeps its fixed warning duration and spaces beacon
  washes by time remaining. Neither hazard starts a warning that would outlast
  the timer. See the [fireball](../rock-garden.md) and
  [beacon](../lost-at-sea.md) contracts.
- Layout `RisingWater` selects flooding for Temple and Up & Down.
  [TempleStageView](../../scripts/arena/stages/TempleStageView.cs) applies render height scale
  (currently 1.35) to authority Y. Decorative bedrock, foam, icons and camera fitting
  cannot add walkable floor, ramps or collision height.
  [Travel/water diagnosis](../history/iteration11-kick-research.md).

## Sea Sick (2026-11-15 source work)

[Sea Sick](../sea-sick.md) adds a dry pirate deck, three shielding posts, 48
regional barrels and accessible raised side galleries for eight starts. Shared
movement/projectile rules own all physical behavior. Rocking belongs entirely
to presentation; never infer current, sliding or changed gravity from it.
Falling fireballs reuse Rock Garden Hurry; impacts and AI danger query actual
support elevation so gallery targets agree with deck targets. Managed
`--sea-sick`, focused AI soak and the ordinary `sea-sick`/network journeys
retain the authority, transport and projection witnesses.

## Blizzard Battle (2026-10-25)

[Stage contract](../blizzard-battle.md) owns the flat enclosed snowfield, 64 randomly sampled ice cones (1.3-unit stage-owned cover height), eight seats, shared seeded weather and bilateral avalanche closure. Wind affects free bombs and living players through collision, with weaker player response, and the advisory arc uses the same future schedule. Preserve fuse clocks and carried attachment. CPU closure avoidance uses the three-second avalanche interval. Protocol revision 5 gates the expanded stage/weather contract.

## Top Rules castle (2026-10-24)

`top-rules` adds the two-story castle researched in [the original manual and footage](../top-rules-research.md).
Three one-cell raised lanes intersect a central crosswalk; four corner stairs
join the red court and raised perimeter. Their four-cell flights use fractional
ramps at three quarters of a tier per cell, with continuous support and rendered treads. `StageLayout.Underpasses` marks thin
upper slabs with a second tier-zero floor beneath. `SurfaceAt`/`CanCross`/`CanWalk`
accept a support ceiling; use the actor's preceding accepted height for movement
and flight. The default remains the topmost support for map authoring/spawns.
Do not replace bridge cells with full-height cliffs or snap lower actors upward.
Keep crate side collision and top support during ledge departure: filtering
crates only by the player's rounded height let a falling temple CPU enter a
crate. The focused `Bomber.Ai.Tests -- --soak --terrain-regression` retains
Hard/seven CPUs/seed 64.

Castle wall cells publish an optional `ObstacleHeight`; their visible crowns,
throw collision and blast blocking agree. Null preserves existing pillar rules.
Bombs, dropped items, body contacts, blast occlusion, throw authority and advisory
projection retain the occupied story. Slabs block blasts and upward throws;
lower horizontal travel remains open. The CPU graph has separate lower nodes
only on maps with underpasses. Use its `X`/`Z` helpers and height-aware `Cell`
lookup; dividing a layered node by arena width invents an out-of-bounds Z.

The 19×17 footprint, tier-three decks, extra four starts and 48 seeded lower
court blocks are Blast Circuit tuning, not recovered original constants. The
first four starts follow the reference's outer lane ends; upper lanes, stairs
and lower crossing routes stay clear. Optional sudden death uses shared column
closure with visible castle walls on both sides. The original glowing edge
strip's damage behavior remains unknown; our amber edging is decorative.

Peer-frame validation accepts the fractional ramps and bounds the underpass
indices and optional wall crowns before allocating presentation geometry. The
three-peer direct/relay journey uses this castle; the eight-peer burst retains
the temple. Relay smoke also observes a host traversing the lower passages.

Focused checks: `Bomber.Game.Tests -- --top-rules`,
`Bomber.Ai.Tests -- --top-rules`, the `top-rules` native journey and the real
network castle room/traversal in `PartyNetworkChecks`. The standard AI soak
now covers five stages (60 combinations), including Blizzard Battle.

## Inventory, cover and pickup rendering

Greedy Trap uses three solid stories, six flights, 64 regional masonry blocks
and ordinary closing-column Hurry. Its turquoise basin is safe floor; it must
not inherit ordinary water elimination or an unverified sliding rule. The
[stage contract](../greedy-trap.md) owns topology, eight-seat adaptations and
focused authority/AI checks. Online revision 5 gates the newly supported arena.

- [Loot placement](../../src/Bomber.Game/Simulation/BlastSession/Items/BlastSession.Loot.cs) uses map-owned
  `CoverAreas`: regional budget shares and cluster centers, with seeded weighted
  sampling. Temple seeds two nearby crates per spawn; Rock Garden seeds one plus a central paving cluster. Top Rules has 48 lower-court blocks, preserving its upper network and ground through-routes. Up & Down places twelve blocks on the low deck and twelve on each middle pier; its ring, crown, bridges and flights remain clear. Blizzard Battle has four independently sampled 16-cone regions with clear cross/perimeter corridors; Greedy Trap has 52 random upper stockpile blocks and twelve random bottom blocks around a clear cross. All policies preserve spawn clearance, ramps and reserved lanes.
  Every destroyed crate uses the same independent configured drop chance; there are
  no guaranteed opening rewards.
- Pyramid targets 60% of 90 blocks in the lower court, 15% along the lower wings,
  and a lighter remainder on upper side terraces/base approaches. Its top two tiers
  and ascent stay clear; thin court lanes replace the old broad empty strips.
  Rock Garden has 64 boulders with clear center routes, a perimeter loop and
  connecting spawn avenues. Up & Down has 36 lower/middle blocks, keeping its
  ring, summit, bridges and flights clear.
- Advanced match settings default to a uniform independent 40% chance per
  destroyed block. Fire and Bomb each account for 38% of drops (15.2% per
  destroyed block, up from 12%). Big and Slow each account for 1% of drops
  (0.4% per destroyed block, down from 2%). The pool remains ordered by
  category (76% upgrades, 15% buffs/debuffs, 9% bomb types).
  Disabled types are removed before drawing and remaining weights are
  renormalized. An empty pool yields nothing. Death/swap/training items also
  respect the enabled pool.
- `AdvancedRules` owns drop chance (0–100%), block amount (0–100% of the authored
  regional budget), item lifetime (5–60s), blast cap (1–5), bomb cap (1–8), effect
  duration (5–30s) and per-item exclusions. Defaults: 40%, 100%, 20s, 5, 5, 10s.
  Starting bomb capacity is min(2, configured cap) and blast strength is one
  (zero collected upgrades).
  The HUD shows upgrade counts above that base; three
  pumps can raise a maximum five-stack blast to effective level eight.
- Tiny uniformly scales the model to .65 and movement to 1.5; Big uses 1.4/.65.
  Haste/Slow affect movement only at 1.5/.65. One temporary effect replaces the
  previous one; expiry/death/respawn/round reset clears it. Collision dimensions
  remain unchanged so growth cannot trap a player. AI uses the same speed and
  cap rules. See [original manual research](../status-items-research.md); separate
  Haste/Slow are project extensions rather than claimed original pickups.
- Local and online rules share serialization and validation. Waiting-room edits
  remain leader-only and atomic; the advanced subpage must retain the live room,
  its code, practice mode and unsaved basic settings when navigating back.
- Richer farming areas intentionally permit collection detours. CPU goals use
  marginal upgrade value and an engagement clock that crate farming cannot reset.
  After their difficulty-specific engagement interval without threatening a rival,
  CPUs favor a reachable attack and do not stop to bomb incidental cover while an
  open terrain route toward that rival exists. Easy allows six seconds between
  engagements, Medium four and Hard 2.5; real pressure resets this clock.
  Recheck this priority after orienting, immediately before the actual bomb
  press. A plan selected just before the deadline must not execute overdue
  incidental farming and force another escape. Refresh pursuit state for the
  current bot before this recheck; sealed routes still permit demolition.
  The stock pressure contract now requires five threatening bombs in 30 seconds
  (previous layout: six), while retaining eight-second first/gap bounds and zero
  self-deaths. Preserve the measured tradeoff instead of claiming unchanged pressure.
- Low-magnitude bot steering must still probe collision and track failed progress.
  A .1 threshold in recovery allowed a .075 command to stall for 16 seconds in
  Rock Garden Easy / seven bots / seed 64 with the new loot. The focused
  `--soak --idle-regression` retains that real case; full soak remains required.
- Inventory caps, exclusive modes and pickup counters belong to PowerUpRules and
  authority item processing. New cover rewards survive their revealing explosion;
  test through the full fuse/hazard lifetime before collecting.
- [PowerupModel](../../scripts/arena/models/PowerupModel.cs) separates icon geometry from
  its base plate. Icon scale/lift is visual; changing its size must not alter pickup
  collision, inventory or plate dimensions accidentally.
- `loot-opening` verifies normal battle plant → retreat → surviving reward → collection,
  matching real inventory/counters and item-model removal. Its focused inspection camera
  is identified separately from normal battle-camera evidence.
  [Loot checks](../../tests/Bomber.Game.Tests/Items/LootAvailabilityChecks.cs).

### Expanded battle cover (2026-10-27)

The user requested richer cover on the other battle maps using Pyramid as the
reference, with explicit care for areas that must stay empty. This supersedes
the former 8–16-block budgets; geometry, spawns, drops and physics retain their
existing rules. [Layouts, protected routes and screenshots](../denser-cover.md).
`Bomber.Game.Tests -- --cover-layout` checks all six arenas over 32 seeds,
five block percentages, empty practice, full-density variation on every map
and protected route connectivity from every spawn. Ordinary local starts and
replays use fresh seeds; QA pins its seed in the playtest driver, with explicit
alternate-seed and unpinned-start checks. Use the `cover-layout` graphical journey for High-preset battle
screenshots, plus the existing stage journeys for real movement/bomb/loot checks.

### Item density tuning (2026-10-25)

The 2026-12-05 balance pass revises the weights and keeps the 40% default.
The authored practice cache is unchanged.

The requested priority means relative appearance frequency: capacity/blast upgrades,
then buffs/debuffs (including Heart and Focus), then bomb equipment. Every crate
still rolls independently, including opening crates. There is no guaranteed first
reward or forced chronological unlock. Local, peer-hosted and server matches share
these rules; explicitly configured drop percentages still override the new default.

A deterministic sweep compared 30%, 35%, 40%, 45% and the former 55% across all four
battle maps and seeds 0–127 (2,560 matches per sweep). It shuffles the actual cover,
then destroys every block through `DestroyBlocksInBlast`. Collection and expiry are
excluded: these are upper bounds on simultaneous clutter, not observed average
on-screen counts or a human fun rating. The same sweep was run before and after
the weight change; probability totals match because the pool still totals 100.

With the new weights, Temple's average total drops / probability of any upgrade
within the first eight opened crates were:

- 30%: 26.64 / 79.7%; sparse-map early-upgrade rates fell as low as 75.0%.
- 35%: 31.02 / 85.2%; all three smaller maps reached only 83.6%.
- 40%: 35.10 / 89.8%; smaller maps reached 85.9–86.7%.
- 45%: 39.57 / 94.5%; more clutter for roughly four extra early-upgrade points.
- 55%: 49.16 / 96.1%; the former density leaves substantially more items.

The October pass selected 40%: roughly 27% fewer expected drops than 55%, with
24 upgrade, 12 effect and four bomb-type drops expected per 100 destroyed blocks.
Measured all-block totals at 40% versus the former 55% were Temple 35.10/49.16,
Rock Garden 6.49/8.82, Up & Down 4.66/6.58 and Top Rules 4.80/6.48. Their 40%
95th-percentile totals were 42, 10, 8 and 7. This preserves the honest possibility
of dry openings: 10.9–18.0% of sampled matches had no item in their first four
opened crates. Raising the rate to hide that would restore clutter.

Default Temple and Circuit Garden practice caches now sample six authored
pickups: three upgrades (two Fire, one Bomb), two effects and one bomb type.
Six is the smallest cache with all three categories present in strictly
decreasing counts; smaller caches force a tie or omit a category.
The seed chooses which effects/mode appear. The Godot session entrypoints choose
a fresh seed for each normal/free practice start or reset, so the same fixed
cache is not repeated forever; explicitly seeded managed sessions remain fully
repeatable. Normal battle and authored lessons retain their existing seed policy.
Circuit Garden has a second authored Fire candidate to support that mix.
Candidates are filtered before sampling. Explicitly restricted pools of six or
fewer are kept intact for targeted practice; larger pools use category budgets
and may yield fewer than six if a category is disabled. Authored lesson fixtures
and initial map items remain independent of the cache selection. All ordinary
items retain the configured lifetime (20 seconds by default), without automatic
refill; equipment exchanged or dropped during play may temporarily add pickups.

Raw local receipts are ignored under `artifacts/item-density/`: baseline/tuned
sweeps and the retained failing priority witness. Reproduce with
`dotnet run --project tests/Bomber.Game.Tests -- --loot-density-sweep`; use
`--loot-density` for seeded category/cache/filtering/expiry regressions.
The separate Fast-bomb-removal work owns the equipment roster; recheck the weights
and full-type assertions when integrating that change.

## AI policy and known failure mechanisms

- [Bots](../../src/Bomber.Game/Simulation/BlastSession/Bots/BlastSession.Bots.cs) selects ordinary intent;
  [BotNavigation](../../src/Bomber.Game/Simulation/BlastSession/Bots/BlastSession.BotNavigation.cs) observes
  displacement and steers around visible bodies/collision.
- [NavigationGraph](../../src/Bomber.Game/Simulation/Ai/NavigationGraph.cs) caches directed
  stage walk edges. An open graph edge does not prove an off-center body can turn.
- [TimedDangerField](../../src/Bomber.Game/Simulation/Ai/TimedDangerField.cs) predicts
  visible fuse/chain/hazard intervals conservatively. Merged intervals may reject a
  real safe gap; they must not invent a safe passage through an active threat.
- Difficulty profiles change reaction, depth, spacing, cadence and tactical utilities;
  keep equal speed, collisions, resources, damage and visible information.
  `medium` and legacy wire `normal` select the same Medium profile.
  Exact policy values live in [BotDifficultyProfile](../../src/Bomber.Game/Simulation/Ai/BotDifficultyProfile.cs).
- [BotObjectives](../../src/Bomber.Game/Simulation/BlastSession/Bots/BlastSession.BotObjectives.cs)
  computes reverse distances along actual directed walk edges once engagement is
  due. This rewards a necessary detour away from a rival. If cover seals every
  route, a second field ignoring cover guides demolition; it grants no movement
  permission. Tactical search still enforces bodies, bombs, cover and timed safety.
  Reverse edges must preserve drops and separate bridge/underpass nodes.
- Eliminated CPUs switch to ghost pursuit. They use directed terrain and can
  take the same shortcuts through cover and interior pillars as human ghosts. While
  gripping, they push along their approach or toward a nearby visible lit bomb.
- Remote opportunity checks force the oldest eligible remote to time zero in a
  separate danger field before approving its trigger, including visible chains
  back to the owner. This strengthens the opportunity boundary independently of
  the main planner's urgent escape branch. Candidate detonation forecasts cannot
  rely on current soft cover: authority destroys cover before recursively
  detonating chained bombs, and lingering hazards see the resulting terrain.
  Permanent walls still shield. `ProactiveTacticsChecks` executes the actual
  candidate command in paired soft-cover/permanent-wall fixtures, proving both
  the rejected lethal chain and the retained safe attack.
- Preserve escape validation and timed route safety when increasing pressure.
  Easy has occasional attack intent so cautious spacing cannot suppress every attack.
- A body backed against stone needs body-aware route checks. Off-center diagonal
  contact needs ordinary axis-separated motion probes and brief alternate steering.
  Repeated sidestep reversals toward the same blocked waypoint cause a brief route
  replan when the current cell is safe. The Up & Down Medium four-CPU seed 9876
  fixture retains the in-cell loop that periodic displacement missed.
- Measure zero-input idle as well as blocked requested movement. Neutral score optima
  can freeze without issuing movement. Bounded safe exploration and expiring failed
  waypoints recover without teleporting, increasing speed or bypassing collision.
- Exclude legitimate stun/held/airborne/kick pauses from stall diagnosis.
- Goal commitment stabilizes travel; expire it on reaching the committed cell so the
  reward cannot keep a bot in its post-blast refuge indefinitely.
- Agency (2026-10-26): escapes outlast the whole threat at their start cell (a
  3.5-second Bouncing fuse outlived Easy's horizon and froze placement); steering
  leans into visible Blizzard wind; drifting, rolling and human-kickable bombs
  are forecast; goals have hysteresis, started steps finish, and repeated
  reversals between two cells make both unattractive for two seconds. Rivals are
  led by their visible velocity. An overdue CPU may fence a rival walking straight
  at it or take an off-center shot in reach. Only visible state is used: observed
  displacement, never another player's input. [Diagnosis, rejected attempts and
  matched results](../cpu-agency.md); `Bomber.Ai.Tests -- --agency-checks`.
- Decisive play (2026-11-29): one rest horizon (`RestHorizon`, 4.05 s) decides where a
  CPU may stop: the danger check, tactical goals, escapes, roaming and finished steps.
  Ordinary travel never enters a cell it would have to flee on arrival; escapes may
  cross threatened cells on a timed route and take the fewest steps (ranking equal
  escapes by attack goals raised self-kills by a third and was withdrawn). Steering
  trusts the planner's timed transit for the planned waypoint and never vetoes a
  planned step to a cell that burns no sooner than the current one. A tight-margin
  escape precedes the one-step least-risk fallback. These remove the step-forward,
  step-back pattern that three disagreeing horizons produced in CPU-versus-CPU fights.
- When the only live bomb is the CPU's own timed bomb, an escape step the body
  has already started wins ties between equally short safe routes. The search
  still checks current terrain and danger. In the Rock Garden Hard seed 64
  regression, re-centering for alternating turns spent the remaining fuse before
  the bot cleared its own blast.
- Steering checks the projected hurtbox on each tick before the next reaction.
  It uses the remaining lifetime of active blasts and the fuse of resting bombs.
  A CPU can enter a blast while its center stays in a graph cell marked safe.
  A CPU already in a blast can steer out. It rejects a move that ends deeper
  inside an active blast or the reach of a resting fuse due within two reactions.
- Remotes: `TimedDangerField` keeps waiting remotes in an owner-aware layer, so an owner
  does not flee its own uncommitted remote. A remote any visible fuse, warned meteor or
  rival remote can ignite stays an ordinary timed threat for everyone (two-pass chain
  forecast); the field must never invent a safe zone for the owner. A remote that has waited one fuse's time is fired once
  safe, and an owner whose oldest remote is worth firing prefers standing outside it.
- Throws: [BotThrows](../../src/Bomber.Game/Simulation/BlastSession/Bots/BlastSession.BotThrows.cs)
  creates a bomb overhead, charges it and releases it at a rival through the same
  `AimTarget` pointer input a mouse player uses, for rivals 2.5–8.5 cells away who are
  down, on another level, behind cover or at the end of a long walk once engagement is
  overdue, and who have no lob already inbound. It starts only where nothing is due for
  the whole setup and aborts when a threat is 1.5 s away. It observes whether a held fuse
  burns (PR #152) and cooks it to burst soon after touchdown; with a paused fuse it throws
  once charged. Releases re-aim away from the thrower (1.5 cells beyond its own blast for
  a burning fuse) and wait while a blast crosses the launch path. Bouncing bombs are not
  thrown. The danger field forecasts each lobbed bomb's touchdown, so CPUs step out from
  under throws. Profile values `Throw*` set cooldown, charge, cook, aim error, lead and a
  per-opportunity chance per level.
- A waiting remote that straddles a cell boundary can still block the owner's
  path even when it poses no timed danger. Check clearance at the adjacent
  waypoint after the owner's first departure. Otherwise the CPU can keep
  sidestepping and re-centering without ever completing the turn.
- A runner can pass through reach while a CPU stops to center and turn. On its
  ordinary reaction, a CPU can tap immediately if the rival's observed speed
  covers at least a quarter cell before the next reaction and the current facing
  already offers a direct hit. The tap still needs a legal placement, cooldown,
  capacity and a timed escape. Skip the shortcut if the press would kick, or
  if glass momentum or a latched ghost could shift the drop before placement.
  Easy tries with one open neighbor, Medium needs two and Hard needs
  three. Only Hard tries a second immediate drop with one live bomb, and then
  only with four open neighbors and a sustained heading. These counts screen
  opportunities. Check that the candidate chain leaves time to depart before
  searching for a timed escape. Emergency escapes can leave a burning cell,
  which would let a voluntary drop ignite at the CPU's feet. If a sidestep
  leaves the CPU's own bomb behind in a different direction from the planned
  step, use the actual cell once the owner loses departure permission.
  Re-centering through the bomb can cause an endless back-and-forth turn.
  Keep ordinary boundary tolerance for the intended step, including on glass.
- Throws target opponents even with Team Attack enabled. Once the CPU winds
  up, it adjusts for sustained visible movement using the previous flight
  projection. Easy aims at the current position, Medium leads partway and
  Hard uses the full time. A reversal after release can dodge a predicted hit.
- Stock Pyramid exposed a second optimum: geometric distance favored the lower court
  over the ramp detour into real blast range. Attack-intent scoring now rewards actual
  visible blast positions. Changing reaction delay alone does not fix that route choice.
  [AI fixture definitions and measured limits](../../tests/Bomber.Ai.Tests/README.md).

## Choose the test that owns the symptom

| Symptom | Read first | Focused regression/journey |
| --- | --- | --- |
| Tap ignored, depart/pickup wrong | BombActions, placement validation | BombPlacementChecks; `placement`, `bomb-handling` |
| Kick stops at a ledge, fuse stalls | Kicks, BombTravel, UpdateBombs | KickTimingChecks, BombTravelChecks; `kick-physics` |
| Stuck crowd, recovery or victim hold | BodyContacts, Grapple | BodyContactChecks, GrappleChecks; `body-contacts`, `grapple` |
| Shore death or ramp mismatch | StageLayout/CellDef, landing heights, FloodRules | TraversalAndGhostChecks; `traversal`, `hurry-water` |
| Aim misses or guide disappears | BombThrowRules, ThrowAim, ArenaView | AimedThrowChecks; `precision-aim`, `aim-inputs`, `reticle` |
| Missing upgrade/icon | Loot, PowerUpRules, PowerupModel | LootAvailabilityChecks; `loot-opening`, `asset-audit` |
| Bot freeze | BotNavigation, body collision, timed search | NavigationLivenessChecks; `--liveness`, `--soak` |
| Ghost CPU stalls or fails to pull a host | BotObjectives, Ghosts, Input | `Bomber.Ai.Tests -- --ghost-checks`; `TraversalAndGhostChecks` |
| Bot retreats forever or never threatens | BotGoalScore, commitment, blast geometry | `--pressure`, `--stock-human-pressure`, `--tactics`; `ai-play` |
| CPU trails a runner or throws behind a walker | BotCanIntercept, BotThrowPoint | `--agency --sweep --sprint`, `--agency-checks`, `--tactics` |
| Bot shuffles one cell back and forth, mirrors a rival, or stalls in wind | Goal hysteresis, BotNavigation reversals/steering | `--agency-checks`; `--agency --trace=stage,level,seed` |
| CPUs dither in CPU-versus-CPU fights, kill themselves, or never finish rounds | RestHorizon, escapes, remote layer | `--play-quality-checks`; `--play-quality [--compare=old.json]`; `--play-quality --deep-trace=stage,level,seed,bots\|idle,cpu-N,from,to[,x:z...]` |
| Difficulty levels feel equal or inverted | BotDifficultyProfile | `--tournament [--per-level=2]` (mixed levels, rotated seats) |
| CPU never throws, or throws itself into danger | BotThrows, launch clearance | `--play-quality-checks` (lob fixture), `--tactics` (wall detour) |

Managed entrypoints: `dotnet run --project tests/Bomber.Game.Tests` and
`dotnet run --project tests/Bomber.Ai.Tests -- --stock-human-pressure`.
Native journey: `python3 tools/playtest/run.py --scenario reticle`.
See [testing and delivery](testing-and-delivery.md) for safe execution and evidence gates.

## Interpret evidence and original references correctly

- Pressure is visible opponent-threatening blast opportunity, not raw bomb count,
  confirmed damage, wins or fun. Track first pressure, maximum gap, safe exits, pickups,
  deaths and completed rounds; preserve active/eligible time denominators.
- Compare policies with identical stage/loot/seed/slots. Normalized rates are descriptive
  when routes, survival, resources and round counts diverge; report mixed results.
- Sustaining an invulnerable human target is an isolated fixture, not an ordinary match.
  State fixture edits explicitly; recorded gameplay must use ordinary inputs.
- Use [primary-source research](../history/research.md), [manual controls](../history/iteration16-controls-research.md)
  and [recorded observations](../history/gameplay-research.md) before claiming original behavior.
  Footage can show a kick/throw without revealing which button caused it; pump growth
  alone does not establish exact timing/radius/distance formulas.
- Store reference media outside distributed game assets. Distinguish publisher claims,
  direct frame observations, inference and project tuning. Read the latest correction
  before reusing older controls, gait or numerical choices from an iteration note.

Iteration23 AI regressions: match authority's extra .5-cell bomb chain margin;
allow safe timed transit through threatened cells during an escape instead of
requiring those cells to remain safe for the whole planning horizon. Bots ignore
utility from their own swapped equipment. If orienting invalidates a planned
bomb placement, they navigate before retrying, avoiding endless tiny turns. The enlarged stock Pyramid pressure
check allows eight seconds to first pressure (previous smaller map: six), retains
five threatening bombs in 30 seconds, an eight-second maximum gap and zero deaths.

## Integrated stage contract (v0.28)

`CellDef.Below` is the single lower-surface representation for Top Rules and Up & Down; `Underpasses` is derived metadata, not independent terrain. Preserve height-aware support, fractional stairs, authored wall crowns, full held-body clearance and swept projectile ceilings. Meteor warning times seed bomb-chain prediction before propagation. See [review findings and regressions](../stage-integration-review.md).

Top Rules caps blast height below the tier-three deck for a lower-court bomb at
ground level. The 3D blast volume retains its horizontal radius. Elevated bombs
can reach the upper walkway, and bombs above the court can hit players below.
The same volume drives bomb chains, damage and CPU danger. Solid masonry
shields, and actors and throws still collide with the thin decks. Up & Down uses
slab shielding. [Original guide evidence](../stage-fidelity-research.md#newly-recovered-top-rules-mechanics-evidence).

Protocol 2 introduced the stage contract; protocol 3 added adaptive rooms and protocol 4 removed Fast bomb semantics. Greedy Trap advances admission to protocol 6 at HTTP, the actual WebSocket worker and matching peer hello so loadout-compatible older clients cannot receive an unsupported arena. A coordinated client/server release is required; this map PR does not deploy it. Preserve readiness/operator/leave/cancel paths and test protocol-3/4/5 update feedback before accepting game state. Lower cells and authored wall crowns must pass bounded schema validation before rendering. [Online protocol](../peer-hosting.md#online-stage-protocol-2-v028).

### CPU recovery on narrow stairs (2026-10-25)

Recovery-direction collision and dry-support probes cover the full steering
reaction interval. A one-tick probe allowed a held sidestep to leave Up & Down's
narrow flights before the next decision, ending a stock match with water deaths.
`UpAndDownAiChecks` retains the dry-now/unsafe-before-next-reaction witness, and
`Bomber.Ai.Tests -- --front-placement` retains ordinary seeded combat on all
three covered arenas. This changes CPU decision safety, not movement physics.

## In the Gutter (2026-11-15 source work)

[Stage contract](../in-the-gutter.md) owns the safe shallow-water court, four
elevated starting posts, center marker, eight-seat adaptation and changing
lateral current. Grounded players and free bombs receive collision-safe drift;
held/airborne objects and dry caps do not. Bots countersteer and forecast
ground-bomb advection. The lit side is direction of travel, opposite the
current. The bird locks a point on an occupied spawn cap. Players who stay
within the marked radius at impact take a small inward bump without damage
or stun. The rest of the cap can be used to dodge, and court shots are cosmetic.
Closing grates reuse columns/crush, with continuous closed-column checks after
current movement. Current speeds, intervals and
cover counts are project tuning, not recovered original constants.
