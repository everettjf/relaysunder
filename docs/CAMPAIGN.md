# Campaign and missions

Open **Campaign** on the main menu. The shipped campaign has six short missions; each one you win opens the next.
Missions you export from the map editor are listed below them under *Your missions*.

| # | Mission | Map | Goal |
|---|---|---|---|
| 1 | Operation Beachhead | Iron Corridor | Destroy the outpost at the relay (barracks and two turrets). Optional: build a radar station. Rocket teams arrive at 1:00; nearing the relay brings enemy armour. |
| 2 | Hold the Line | Canyon Pass | Hold out for 5 minutes against four waves and keep the radar station standing. $1500 supply drop at 2:30. |
| 3 | Decapitation | Frontier Expanse | Destroy the enemy command core (the opponent builds and attacks). Optional: capture two oil derricks; a hidden objective to break the turret ring appears near the enemy base. |
| 4 | Long Haul | Mesa Shelf | Escort one Atlas missile carrier to the relay and do not lose it. Nearing the relay springs an ambush; drones raid at 4:00. Optional: destroy the two picket turrets. |
| 5 | Blackout | Bitumen Flats | Destroy four fusion plants behind the enemy base, then the command core (the opponent builds and attacks). Optional: capture an oil derrick for $800. |
| 6 | Last Stand | Frost Summit | Hold out for 8 minutes against five waves: infantry, armour, aircraft, siege guns and a final combined assault. Optional: build two anti-air batteries. |

During a mission the objectives sit in the top-left corner (■ done, □ open, × failed, with what is left), and trigger
messages appear as a banner over the battlefield. Saving and loading work as in a skirmish; the save carries the whole
mission. The debrief shows how each objective ended and, after a won campaign mission, **Next mission**.

## How a mission runs

A mission is a classic two-side match — you are team 0, the opposition team 1 — with every modern rule on (radar,
engineers, crates, walls, bridges) and a script on top (`Scripts/Simulation/Missions.cs`). Conditions are checked every
fifteenth tick from world state only, never from the screen or the clock, so missions replay and reload exactly. Relay
overtime is off: a mission ends on its objectives, or when a command core falls. A mission on a custom map runs as a
two-seat participant match, because that is the only kind custom maps support; the mission still decides the result.

Winning records the mission id in `user://campaign.cfg`. Exported missions live in `user://missions/` (a `.json` file
and, for a custom map, the `.orbmap` beside it). Both stay inside the app's own data folder.

## Mission files

Shipped missions are `Campaign/*.json`, played in file-name order. `MissionDefinition.Validate` refuses a file with
an unknown map, kind or faction, a missing primary objective, or a trigger that names an objective that does not
exist; the campaign page counts files it could not read and lists the reasons in its tooltip.

```json
{
  "formatVersion": 1, "id": "beachhead", "title": "…", "briefing": "…",
  "mapName": "Iron Corridor", "customMapId": null,
  "playerFaction": "Bastion", "enemyFaction": "Veil", "startingCredits": 1500,
  "enemyComputer": false, "difficulty": 1,
  "spawns": [{"team": 1, "kind": "Turret", "at": {"anchor": "relay", "x": -2, "y": 2}, "tag": "outpost"}],
  "objectives": [{"id": "outpost", "text": "…", "type": "destroy-tag", "tag": "outpost"}],
  "triggers": [{"id": "rockets", "when": {"type": "time", "seconds": 60},
                "actions": [{"type": "reinforce", "team": 0, "kind": "Rocket", "count": 3, "at": {"anchor": "player", "x": 2, "y": 4}}]}]
}
```

- **Points** have an `anchor` — `map` (absolute cells), `player` or `enemy` (that side's command core) or `relay` —
  plus an `x`/`y` offset in cells. Spawns move to the nearest open cell.
- **Spawns** place units or structures for either team; `tag` names a group for objectives and triggers, `hold` keeps
  a unit at its post.
- **Objectives** (`primary` defaults to true; `hidden` ones wait for a `show-objective` action):
  `destroy-tag`, `protect-tag` (fails when the group is gone), `destroy-core` (`team`), `survive` (`seconds`),
  `reach` (`at`, `radius`, optional `kind`), `capture-tech` (`count` tech sites held), `build` (`count` of `kind`).
  All primary objectives complete → victory; any primary failed → defeat. A primary `protect-tag` never completes on
  its own, so a mission that has one ends through a `victory` action (as *Hold the Line* and *Long Haul* do).
- **Trigger conditions** fire once: `time` (`seconds` since the start), `objective` (completed), `tag-destroyed`,
  `area` (`team` has a ground unit within `radius` of `at`).
- **Actions**, in order: `message` (`text`), `reinforce` (`team`, `kind`, `count`, `at`, optional `tag`), `attack`
  (the team's armed units attack-move to `at`), `reveal` (`at`, `radius` for the player), `credits` (`team`,
  `amount`), `show-objective` (`objective`), `victory`, `defeat`.
- `enemyComputer: false` keeps the opposition to what the triggers tell it; `true` lets the ordinary computer build and
  attack. `difficulty` is 0 Standard, 1 Relaxed, 2 Veteran, 3 Brutal.

Mission text is translated at run time: add each title, briefing, objective and message to
`localization/zh_Hans.json`. `tools/verify_locale.py` treats the strings in `Campaign/*.json` as sources, so a
translation for a reworded line is reported as stale.

## Making a mission in the map editor

In the map editor's **Campaign mission** tab, choose whether to destroy the enemy core, hold out or escort a
cargo vehicle. The canvas can pick the cargo start, delivery area, trigger areas and reinforcement positions.
An escort uses a tagged `reach` goal. Only the tagged cargo can complete it, and losing the cargo fails the mission.
The trigger editor offers elapsed time and area entry conditions and supports a message and reinforcements on
the same trigger. [Map editor steps](MAP_EDITOR.md#可视化战役任务)

**Test mission** runs the draft and leaves the player's campaign progress unchanged. **Export mission** accepts a
validated two-player map and adds the mission to **Campaign → Your missions**. See the exported
[Supply Run at Elm Crossing](../tests/fixtures/campaign-editor/elm-crossing/README.md) example.

## Verification

`--self-test` covers loading and validation, every objective and trigger kind, hidden objectives, victory and defeat,
save and load, a replayed mission, the editor template on a custom map and the unlock order. `--campaign-capture`
plays the flow in a native window — menu, mission HUD, debrief, next mission — and writes progress to a scratch file
that it deletes.

`--campaign-editor-audit` authors an escort in the native editor, exports and reloads its design, and completes
the playable mission across a save and restore. It also independently verifies the serialized replay.
