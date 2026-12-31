# RelaySunder — playable release design

Status: design target, not a list of shipped features. See [TODO.md](../TODO.md) and [RELEASE.md](RELEASE.md) for current acceptance gates, and [PLAYTEST.md](PLAYTEST.md) for verified behavior. [EVIDENCE_INDEX.md](EVIDENCE_INDEX.md) is the unified docs evidence entry point. Game-facing text is English. Godot .NET and C# remain the implementation stack. Single-player local skirmish is the release focus.

## Player promise

Build an industrial outpost, scout an uncertain battlefield and command a small army whose units can carry out useful individual decisions. The player's contribution is choosing priorities: where to expand, which threats to counter, when to preserve veterans, and when to commit. Autonomous decisions should reduce repetitive orders while preserving explicit player control.

## A complete match

**Aim for 15–22 minutes of game time in an ordinary Standard quick skirmish.** The 15-minute expectation comes from the December 9 player review. The upper end is a working target for spotting slow games. Early decisive attacks and surrender can still end a match. Record the first fight, first relay capture, first damage to the player's core and time to victory separately. A long stretch without a decision is a pacing problem even when the final time falls in range.

The local opponent opens by contesting the relay. From minute seven it can probe the approach to the player's starting sector with rifle squads and send troops against visible outlying mining operations. Once it owns the relay, up to two additional rocket or armored front-liners can probe the known approach from minute eight while the rest hold the midfield. From minute fourteen it commits infantry, then armored units and strike aircraft. Players can take the initiative throughout. The UI announces the scheduled main assault two minutes ahead and warns of visible attackers before they reach the core; neither warning reveals hidden units. Relaxed gives the main push two additional minutes. Veteran retains its early offensive personalities.

Run `--opening-pacing-replay=<path>` to compare both opponent policies with the same recorded Standard opening.

The [recorded and scripted results](playtests/2026-12-09-player-review/pacing.md) cover two prior defeats and six active games.

The September 7–13 minute target and the 420–780 second check in `--playtest-suite` group F describe the historical scripted-player fixture. The December quick-match baseline uses the lobby economy, default movement and normal production. Measure active midfield play as well as players who spend their first minutes learning construction.

Start with a core, workers, guards and enough credits for initial infrastructure. The first phase establishes income and explores approaches. The second contests expansion ore and a neutral relay. The final phase uses combined arms and a telegraphed support weapon to break defenses and destroy the opposing core.

Measured gap (2026-09-09): six Standard scripted skirmishes ended in 3:41–5:54, with no computer frigates produced. See [baseline and limitations](playtests/skirmish-baseline.md). The full-match pacing and combined-arms progression targets remain unmet; these results must not be represented as a balanced or release-ready game.

Follow-up: reactive computer base defense and completed-ground-recovery handling now prevent repaired retreating units from permanently occupying army slots. The same six scenarios finish in 3:33–11:51; all reach victory, but pacing is still not established. See [comparison and regression evidence](playtests/base-defense-recovery.md).

Latest progression pass: protected technology savings and three-minute computer naval readiness bring one frigate into the coastal benchmark, and completed exploration no longer strands it at home. Six matches now finish in 3:33–6:36; naval investment changes outcomes but does not yet establish balance or the target duration. See [naval progression results](playtests/naval-progression.md).

The starting ore deposit should finance recovery but should not fund a full match of passive turtling. Expansion must remain accessible with a modest escort. At least two navigable approaches should connect each base; no single permanent turret placement should seal all routes. The computer must rebuild an affordable refinery after losing its economy and avoid spending its last repair or recovery funds on unnecessary troops.

Victory remains destruction of the enemy core. A destroyed army can be rebuilt. A resource-exhausted stalemate needs an explicit, understandable resolution rule; evaluate a capturable relay that gradually exposes and damages an unpowered core only after a clearly announced overtime threshold. Do not introduce an invisible defeat timer.

## Unit roster

| English name | Job | Counterplay | Useful autonomous behavior |
|---|---|---|---|
| Rifle Squad | Cheap screen, scout and capture unit | Vulnerable to armor and area damage | Hold assigned sector; engage exposed infantry |
| Rocket Team | Anti-armor specialist | Slow firing and weak against rifle squads | Prefer visible armor; avoid wasting volleys |
| Battle Tank | Durable frontline and breakthrough | Vulnerable to rockets and flanking | Advance within mission area; retreat when permitted |
| Siege Crawler | Long-range building pressure | Poor minimum-range defense; needs spotting | Deploy behind escorts; use observed targets |
| Repair Rover | Sustain damaged vehicles | Unarmed, resource-limited and vulnerable | Prioritize repairable allies without crossing enemy lines |
| Harvester | Extract and deliver finite ore | Raids disrupt income | Stay within assigned work area; return cargo; report danger |

Start by establishing these roles on one faction. Avoid a larger roster until each role changes a real decision. Attack type and armor multipliers must be visible in tooltips and tested. Artillery needs deployment time, warning and a minimum range; range alone should not make it universally superior.

## Two factions

**Bastion Union:** robust industrial vehicles, efficient field repair and defensive staying power. A Siege Pulse support weapon creates an announced localized bombardment. Slow preparation and a vulnerable support structure allow interruption.

**Veil Directorate:** lighter mobile forces, reconnaissance and disruption. A Blackout Field temporarily reduces powered defenses in a small announced area. It does not erase player orders, disable the UI or silently take ownership of enemy units.

Both share a readable economic foundation. Differences should begin with two signature units, one faction passive and one support weapon per faction. Avoid producing two complete independent tech trees before the common rules are stable. These names and traits are provisional original content.

## Individual AI contract

Each mobile unit has a mission, AI capability level and stance. Missions persist until completed, replaced or made impossible. Levels unlock behaviors rather than adding hidden health or damage. BASIC executes a limited action set; TACTICAL may retreat, select better targets and respond to local threats. Stances tune risk tolerance independently of difficulty.

Player orders have priority. Hold and attack-move remain active until released or replaced; finite movement finishes on arrival. The selected-unit panel must show its current task, source of authority, last decision and reason. Invalid or stale model responses cannot change the simulation.

Only same-team units may share an inference request. Enemy observations come from current visibility; remembered resources use last observed quantities. A missing or slow model keeps existing orders active, displays status and supports reconnect. The user approved hybrid AI: local rules handle immediate survival and standing mission continuity, with Rules shown as the order source; the model chooses higher-level tactics independently per unit. Manual commands take priority. Pathfinding, targeting legality, damage and economic execution remain deterministic C# rules.

The existing global 150-second staging constraint is a temporary pacing measure. Replace it with explicit defend, escort and attack missions driven by readiness and observed threats. Measure full-army decision age, not only one request latency. Prioritize units whose mission became invalid, then threatened units, then idle units. Cap prompt size and avoid requesting a new decision for an unchanged task.

## Maps and neutral objective

**Crossroads:** two side routes, a contested middle relay and safe starting ore. Teaches screening, flanking and reinforcement.

**Split Basin:** exposed expansion deposits separated by walls and two wide crossings. Teaches escorting miners and scouting siege positions.

A relay is captured by infantry standing uncontested nearby for a visible duration. Its first implementation grants localized vision, creating tactical value without an unstoppable passive-income snowball. Ownership, capture progress and contested state are shown on the map and minimap.

## Complete player flow

Launch → detect local model → guided setup or resume → select faction, map and difficulty → optional interactive tutorial → match → victory/defeat statistics → rematch or menu.

The tutorial teaches selecting, moving, building power and a refinery, recruiting, scouting and returning control to AI. Each step advances from actual simulation events and can be skipped or replayed. Tooltips explain price, power, prerequisites, unit role and disabled-state reasons.

Pause provides resume, save, load, settings, restart and return to menu. Saves need a version, atomic replacement, validation and a clear incompatibility message. Restore economy, construction, production queues, missions, exploration and time; discard in-flight model responses. Returning to a paused loaded game must not accidentally apply old requests.

Settings include master/music/effects volume, camera speed, UI scale and reduced screen shake. Persist chosen model and AI preferences. All errors must be readable English with an actionable next step.

## Visual and audio direction

Readable isometric industrial science fiction: muted terrain, distinct silhouettes, cyan and coral team accents, clear build progress and brighter weapon feedback. Prioritize unit scale, selection contrast, facing, movement, impacts and destruction before elaborate superweapon effects. Team identity also uses shape and symbols so color alone is not required.

Use original generated or code-produced assets with recorded provenance. Generated unit sheets need inspection for consistent directions, scale and transparency before import. Sound cues distinguish order acceptance, insufficient funds, construction completion, attack alerts and defeat. Do not rely on text logs alone for urgent events.

## Delivery sequence and acceptance

1. **Fair battlefield:** independent visibility, remembered intelligence and walls blocking shots; verify hidden information never reaches enemy targeting or model snapshots. Implemented foundations need continued gameplay validation.
2. **Tactical choices:** rocket and siege roles, counter damage, relay and expansion; demonstrate that at least two army compositions win by different approaches on the same map.
3. **Reliable command:** persistent missions, stance controls, reconnect and congestion fixes; play a full-cap army without lost commands or invalid model overrides.
4. **Complete session:** tutorial, settings, save/load and statistics; a new player can finish the tutorial and resume a saved battle without developer intervention.
5. **Content identity:** two factions and two maps, cohesive art, sound and counterable support weapons; play both sides of each matchup.
6. **Release candidate:** standalone Mac package, dependency guidance, asset/license inventory and release notes; test from a clean user environment and record unresolved distribution requirements honestly.

Do not estimate calendar completion from feature count alone. Each slice must build, pass its relevant checks and be manually played in Godot. A release candidate requires complete matches, restart/resume testing and measured performance at the declared unit cap. Steam and Windows remain later platform work.

## Modern air and conventional missile expansion

The requested drones, conventional long-range missiles and advanced aircraft are planned in [MODERN_WARFARE.md](MODERN_WARFARE.md), including dated public references, original unit concepts, counterplay, individual-AI constraints and incremental acceptance gates. These features are not yet implemented.
