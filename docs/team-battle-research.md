# Team Battle references and design

This is simultaneous Team Battle in regular Smash, not Squad Strike.

- **Super Smash Bros. for Wii U.** Nintendo's electronic manual puts the
  free-for-all / Team Battle switch and team picks on fighter select. The
  separate 8-Player Smash guide names red, blue, green and yellow. The manual
  also documents historical online Team Smash as either solo matchmaking with
  an online teammate or a pair playing together from one Wii U.
  [Electronic manual, §§14 and 18](https://www.nintendo.com/eu/media/downloads/games_8/emanuals/wii_u_6/super_smash_bros__for_wii_u/ElectronicManual_WiiU_SuperSmashBrosForWiiU_EN.pdf#page=28) ·
  [8-Player Smash](https://www.smashbros.com/wiiu-3ds/sp/us/howto/entry10.html)
- **Super Smash Bros. Ultimate.** Nintendo UK's doubles footage shows two
  red and two blue fighter panels before all four play in the same arena.
  Nintendo Live 2022 specifies Team Attack Off for 2v2, while Ultimate's
  v2.0.0 notes confirm teammate knockouts with Team Attack On. These are
  evidence for a separate rule, not a claim about the retail default.
  Nintendo also documents custom Battle Arenas and two players on one Switch
  teaming up online. Those are separate online flows.
  [Nintendo UK doubles footage](https://www.youtube.com/watch?v=Spat15SISfI&t=20s) ·
  [Nintendo Live rules](https://www.nintendo.com/jp/live/2022/tournament/smb-jr/index.html) ·
  [Update history](https://en-americas-support.nintendo.com/app/answers/detail/a_id/45074/) ·
  [Nintendo multiplayer overview](https://www.smashbros.com/en_US/howtoplay/communication.html)

## Blast Circuit adaptation

Open **Team Battle** from **Match Setup** (local) or **Room settings**
(private online), change **Format** to **Teams**, and pick sides for occupied
seats or leave them on Auto. Auto balances into the smallest configured side
and defaults to Red versus Blue. Manual picks can use all four colors.
Room owners edit online choices. The room shows accepted teams to guests,
and seats can be human or CPU. Picks are attached to authority seats, so the
room can use them again next battle. When creation includes team rules, the
client waits for the room's accepted edit before displaying its join code. This does not add same-device guests to
an online session. Quick Play remains free-for-all.

Team Attack defaults to Off. Ally blasts, bomb impacts, grapples and ghost
latches are blocked with it off. The blast uses the planter's side even after
the bomb changes hands or its owner leaves. Impacts instead use the kicker
or thrower. Self damage and neutral hazards remain active. CPUs target
opponents even with Team Attack On. Team colors appear on nameplates, and the
lobby, HUD and Results pair those colors with symbols. Selected suits stay unchanged.

The last team with a living, non-ghost bomber earns one shared round win,
including for teammates already knocked out. Timeouts and no survivors
remain draws. The normal wins target and the finish announcement apply to
teams. A permanent departure that leaves just one side in the match ends
it by forfeit. The roster locks during online Team Battle, with reconnects
retaining reserved seats. Direct legacy battles without a waiting room remain
free-for-all because they cannot validate the team roster before starting.
The same authority rules apply offline, on the dedicated server and when a
player hosts.

## Verify

Run the focused authority checks with
`dotnet run --project tests/Bomber.Game.Tests -- --team-battle`.
The windowed `team-battle` journey exercises local setup, an invalid team
layout, a dedicated private lobby, real bomb input, team announcements and
both rematches. Use `python3 tools/playtest/run.py --scenario team-battle --build --start-server`
with the project's Godot and desktop prerequisites. Inspect the scenario
summary and captures rather than inferring presentation from managed tests.
The live socket smoke takes the disposable server origin followed by
`--team-battle-only` (add `--peer` to exercise client authority through the relay).
