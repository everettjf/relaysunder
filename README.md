# Signal Front / RA7

Local economic RTS, built with **Godot 4.7.2 .NET + C#**, played on Mac with local rules and optional Ollama or OpenAI-compatible unit tactics. The interface ships in **English and Simplified Chinese**, switchable from the F10 settings row and
remembered between launches ([`docs/LOCALIZATION.md`](docs/LOCALIZATION.md)). Art combines generated isometric
terrain/buildings with remaining procedural placeholders.

## Checkpoint status

Development has resumed toward macOS release readiness from the playable 0.1.0 checkpoint. Remaining release work and resume instructions are recorded in [TODO.md](TODO.md) and the consolidated [evidence index](docs/EVIDENCE_INDEX.md). This is not a public release. Local packages and historical diagnostic screenshots are intentionally excluded from Git.

## Play

From a terminal in the project directory, run:

```sh
./run
```

This rebuilds the current source with compiler optimization, imports assets, and starts the game. Requires the .NET SDK and Godot **4.7.2 .NET** at `/Applications/Godot_mono.app/Contents/MacOS/Godot`; set `RA7_GODOT` for a different location. Run `./run --help` for usage. You can also double-click `run-macos.command` in Finder.

Press **F1 → Unit encyclopedia** to browse each faction’s units and buildings, artwork, costs, production requirements and abilities. In a running battle, abilities follow that battle’s saved rules.

During a player-controlled match, press `/`, finish typing `/money`, and press Enter to add **10,000 credits**. Repeat as needed; the command is recorded in replays and the balance is saved. Use `/fast` to toggle instant construction and production for your own faction only; computers keep normal timing. Existing and future jobs finish on the next simulation tick (one unit per producer per tick), subject to power and available exits. Costs and prerequisites remain unchanged. The toggle is saved and recorded in replays.

Modern faction tanks now use offline-rendered hull and turret direction atlases, with independent aiming, ownership stripes and recoil. `--legacy-tank-art` restores the previous renderer for comparison. `--faction-tank-audit` captures all three factions and headings; add `--tank-atlas-benchmark` for the frozen 384-tank ABBA draw comparison. See [the tank atlas pipeline](Assets/Factions/TANK_ATLAS_PIPELINE.md). Full battle performance remains below the release target. `--faction-art-load-audit` checks runtime resource loading, including from an exported PCK.

A standalone macOS development build is available locally at `dist/Signal Front.app`, with an archive at `dist/Signal Front-macOS-local.zip`. See [local build instructions](docs/LOCAL_BUILD.md) for Ollama setup, rebuilding and distribution limitations. This is version 0.1.0 for testing; release gates remain incomplete.

New players can choose **GUIDED TRAINING / Start here**. Eleven event-driven steps teach selection, movement, power, refinery delivery, infantry and tank production, relay capture and delegating a selected unit to real local AI. Enemy mobile units and economic development are disabled in this practice session; normal player economics remain active. Model decisions are withheld during the first ten manual lessons and enabled for the final delegation lesson. Training cannot overwrite a skirmish save, and Main menu exits it.

Press **F10 → Language** to switch between English and Simplified Chinese; the change is immediate and is
saved with the other settings.

Double-click `run-macos.command` and select **Rules only (no model)** to play without installing a model. For hybrid tactics, start Ollama with `qwen2.5:7b`, refresh the model list and select it. Alternatively import `project.godot` in Godot_mono.app, build and press F5. The menu detects local models at `http://127.0.0.1:11434`; no cloud inference is used.

The home screen is one narrow vertical panel (440 px wide, two thirds of the earlier box) docked to the right edge, so the menu art stays visible, with two pages. The first page holds only the battlefield (with **Preview map**), the opponent and **START SKIRMISH**, plus guided training and Continue; the summary line under the button names the map, faction, opponent and AI mode that this button will launch, and the first three buildings to place. **Advanced settings >** in the panel corner folds away faction, unit-AI level, the optional local model (refresh, API settings, request gap) and the training drills with the AI monitor, and turns into **< Quick start** to come back. **Settings [F10]**, **Field manual [F1]** and **Quit game (Cmd+Q)** stay visible on both pages; closing the window or Cmd+Q asks for the same confirmation.

### Battlefields and camera

Six battlefields are selectable before deployment. Frontier Expanse is the default. The original maps remain available, and old saves keep their original geometry.

| Battlefield | Size | Core separation | Layout |
|---|---|---|---|
| Ashen Crossing | 48 × 36 | 33 tiles | Open center and flanking lanes |
| Split Basin | 48 × 36 | 33 tiles | Parallel ridges and sheltered sectors |
| Tidal Reach | 48 × 36 | 33 tiles | Coastal bases and northern sea |
| Frontier Expanse | 96 × 72 | 75 tiles | Vast land theater and central expansions |
| Iron Corridor | 80 × 60 | 61 tiles | Large armored battlefield and ridge passes |
| Tempest Coast | 96 × 72 | 75 tiles | Wide ocean front and deep inland flanks |
| Mesa Shelf | 80 × 60 | 63 tiles | Two mirrored mesas with ramp-only access; the high ground overlooks the middle |

The default world zoom is 0.8 instead of 1.6: tiles and units occupy half the previous screen dimensions, revealing roughly four times the area. UI size is unchanged. Wheel/pinch or +/- adjusts zoom from 0.4 to 2.5; Home returns to the home sector at the new default. Click the minimap to navigate long distances.

### Optional model providers

Rules only is the default and needs no server. For Ollama, use **Refresh Ollama** and select an installed model. For an OpenAI-compatible Chat Completions server, open **API settings**, enter the base URL (usually ending in `/v1`), exact model name and optional API key, then apply and select `API / <model>` before deploying. The configured endpoint receives battle observations only when this provider is selected. Requests use `POST <base URL>/chat/completions`; the server must return JSON decisions in `choices[0].message.content` as instructed by the prompt.

Base URL and model name are remembered locally in `user://model-provider.cfg`. API keys are session-only, never stored in that file or game saves; optionally supply `RA7_AI_API_KEY` when launching the process. Use HTTPS for remote services; HTTP is supported on localhost. API settings accept a base URL, not the full completion route. Redirects are disabled. Compatible servers need not support Ollama options or JSON-schema response formats. JSON object mode is requested by default; disable **Request JSON mode** for servers that reject `response_format`.

Local rules and ongoing orders run while requests are pending, fail, return invalid content or time out (45 seconds). Failures retry with bounded backoff. Valid replies pass the same vision, target, unit-revision and player-order checks as Ollama. These checks do not establish strategic quality for every model. Idle model holds with no engagement or threat yield back to local rules after 20 simulated seconds, while player holds and useful firing positions remain intact. This addresses stale standby ownership; broader late-game model strategy still requires match testing.

You begin with $1200, a core, two guards and a harvester. **Build Power → Refinery → Barracks → Factory**, recruit units and destroy the enemy core. Losing your army does not end the match; replace casualties through production. There is no four-minute cutoff. Surrender is available.

### Build and recruit

- BUILD: choose a structure, then left-click a free tile within the core's highlighted radius, 14 tiles of a completed friendly structure, or the captured relay's forward radius. Esc/right-click cancels placement. Construction takes time and occupies a navigation cell.
- Completed power plants provide supply. If demand exceeds supply, production and powered defenses operate at 35% rate.
- RECRUIT: enqueue units at their required producer. Clicking a unit button automatically selects the appropriate completed building, preferring the current selection.
- Select a building and right-click ground to set its rally point. Up to five items per producer; 64 mobile units per team including reserved queued units.
- Cancel last queued unit: 100% refund. Cancel unfinished construction: 75%. Destruction does not refund queues.
- Select a building and toggle repair in BUILD: $5/sec for 10 HP/sec. Repair rovers spend $3 per repair pulse: 12 HP for Bastion, 9 HP otherwise.
- Salvage a completed non-core building from BUILD: recover 50% of its cost multiplied by remaining health fraction, plus full paid queue costs. The structure disappears and its power/production stop.
- Select a harvester and right-click a known ore deposit to assign mining under player control; Q releases it. New and redirected miners only choose explored deposits within their work radius. When known deposits are depleted, scout an expansion.
- Ore is finite. Harvesters carry up to 160 credits, then return to a completed friendly refinery. The starting harvester has an explicit initial mining assignment; Ollama can change its ore target within its work radius.

| Structure | Cost | Build time | Power |
|---|---:|---:|---:|
| Power plant | 150 | 8s | +80 |
| Refinery | 300 | 12s | −25 |
| Barracks | 220 | 10s | −15 |
| Vehicle factory | 450 | 16s | −40 |
| Defense turret | 200 | 10s | −20 |

Core supplies 20 power. Factory and turret require completed barracks.

| Unit | Cost | Time | Producer |
|---|---:|---:|---|
| Rifle squad | 70 | 6s | Barracks |
| Battle tank | 220 | 13s | Factory |
| Repair rover | 150 | 10s | Factory |
| Harvester | 250 | 12s | Refinery |
| Rocket team | 120 | 9s | Barracks |
| Siege crawler | 320 | 18s | Factory |

Rifles counter rocket teams; rockets specialize against vehicles. Siege crawlers deal heavy structure damage at range 2.5–6.5, cannot fire inside their minimum range, and need allied scouting beyond their own sight. They deploy for 1.25 seconds before firing and mark a fixed impact area for 1.2 seconds. Moving resets deployment; leaving the marked area dodges damage. Shells damage enemies within 0.85 map units of impact and do not track their target after launch. Hover recruit buttons for role tips.

The menu also includes an **Artillery drill**: a clearly identified scripted training battery teaches moving out of warning circles and exploiting minimum range. It has success/failure settlement and retry; it is separate from real-model skirmish AI.

### Opponent pressure

The menu offers three computer economy profiles, independently of the per-unit Basic/Tactical AI level. The selected profile is shown in the match HUD and saved with the skirmish; older saves use Standard.

| Profile | Director interval | Military recruitment | Army target (including queued units) | Producer queue depth | Earliest computer support |
|---|---:|---|---:|---:|---:|
| Relaxed | 6s | After 60s | 12 | 1 | 240s |
| Standard | 3s | Infantry after 35s; vehicles when factory ready | 64 | 1 | 180s |
| Veteran | 1.5s | After 20s | 64 | 2 | 150s |

These are spending and production policies, not free resources or faster build times. All profiles use the same prices, income, vision, unit attributes, support validation and individual Ollama pipeline. The 150-second autonomous staging rule remains shared. Harvester recovery remains available even at the strategic army target; the global 64-unit cap includes queued production. Profile balance needs complete-match testing, especially after this capacity increase.

For a currently visible support target, an established computer army can reserve $650 ($400 cast plus $250 operating funds) against routine recruitment and expansion. Mining recovery, visible base raids and unfulfilled naval/missile technology take priority over this saving policy. Cooldown or lost vision releases the reserve. Initial infrastructure and urgent air defense can still spend first. Veil prefers visible power plants for Blackout; Bastion prefers visible command cores for Siege Pulse.

The sidebar Menu temporarily suspends combat, production and model-order application. Closing it resumes only if the battle was running before it opened; explicit pause and application focus-loss pause remain in effect. Settings opened from Menu keep the battle paused until closed. Opening Menu cancels any active selection-box or camera drag.

### Maps

Select **Ashen Crossing** (open center and broken walls) or **Split Basin** (parallel ridges separating expansion approaches) before starting. Each has different terrain and ore placements. Both are checked for clear starting cells, routes to every deposit and the relay, alternative invasion paths, computer development and save/load preservation. Layout connectivity is verified; matchup balance still needs complete-game testing.

### Factions and support

Choose **Bastion Union** or **Veil Directorate**; the computer takes the other faction. These are initial asymmetric variants of the shared ground, air and naval roster, not yet separate technology trees.

- Bastion: tanks, repair rovers and siege crawlers have 15% more maximum health. Repair rovers restore 12 HP per paid pulse. **Siege Pulse** sends three delayed shells to a fixed target area.
- Veil: combat and repair units move 15% faster; harvesters retain their standard speed. **Blackout Field** disables enemy building weapons, production, and power generation within 2.8 tiles for ten seconds. Losing generation can reduce production elsewhere to 35% speed and interrupt full-power defenses. Existing power demand remains reserved; paid building repairs continue.
- Press **R** or the support button, then click currently visible terrain. Each cast costs $400 and requires an operational factory and full power. Initial readiness is 90 seconds into the match; subsequent cooldown is 90 seconds from casting. Both abilities give a 2.5-second activation warning. Destroying or disabling the casting factory, or causing a power deficit during that warning, cancels the cast without a refund.
- The computer's rule-based director can buy support after 180 seconds when it has visible enemy buildings and sufficient funds. It uses the same cost, vision, power and cooldown validation. Mobile-unit intent uses local rules with optional Ollama decisions.
- Saves preserve faction traits, cooldowns, pending casts and active blackouts. Older saves retain neutral unit stats under the Independent faction.

### Central relay

Right-clicking the relay with rifle squads or rocket teams creates a persistent player capture order; Q releases it. Move rifle squads or rocket teams within 1.5 tiles of the public central relay. Eight uncontested seconds secure it; opposing armed mobile units contest capture. Extra squads do not speed capture. Progress decays when no capturing infantry remain. Ownership grants six-tile central vision, blocked by rocks, until recaptured. It also permits new construction within six tiles of the relay on currently visible terrain. Leave two tiles around the relay clear. Losing ownership removes this forward construction permission; existing buildings keep operating. Completed refineries service known ore within five tiles (limited by the miner's configured work radius), including deposits beyond the core's normal mining area. Build a forward refinery, recruit a harvester there and protect its delivery route. Relay position, ownership and capture status are public broadcast information; surrounding units still obey fog. Ollama can issue a validated capture mission to infantry.

### Save and resume

**F6 records a replay** of the current match — the starting world, every order you or the model issue, and a
world-state hash every thirty ticks — and writes it to the player data directory when you press F6 again.
**F7 opens the replay list**, which shows each recording's map, time, input count and hash-sample count;
choosing one plays it through the normal renderer, Delete removes it, Space pauses, 1–4 select 1×/2×/4×/8×,
the arrow keys seek (Shift for thirty seconds), comma and period step between the recorded orders, Home and
End jump to either end, a thin timeline above the bottom panel shows progress with a mark per order, and
Escape leaves playback or closes the list. The timeline is also mouse-driven: hovering it names the nearest
recorded order (labelled on the canvas and in the event feed) and clicking or dragging it seeks there, with
the drag previewing while held and replaying to the point on release. Long matches can be zoomed with `+`
and `-` or the wheel into a window around the playhead — the zoom steps are derived from the recording, so a
six-second fixture still has usable levels and an hour-long match gains half-minute windows — and a thin
strip under the track shows the whole recording with a bracket around the visible window. `L` opens the list of
recorded orders — time, action, unit and destination per row — where clicking a row seeks to that order and
the row nearest the playhead stays highlighted, so finding a moment in a long match does not depend on
reading marks on the timeline. Inside that list `F` cycles the kind of order (move, attack, build and
recruit, other orders), `U` cycles by unit, the up and down keys select a row and Enter jumps to it, with the
selection and the playhead highlight kept visually distinct. The replay list can **export** a
recording to `Desktop/Signal Front replays` (opening the folder) or **copy its details**, including the file
checksum, to the clipboard, and `D` during playback writes a **diagnostics bundle** — the divergent tick with
both hashes, the orders around it and a snapshot of both teams and every living unit — which is also written
automatically if a replay ever stops reproducing its recording. Every recording carries a checksum of its own
starting snapshot and inputs, so an altered copy is shown as `DAMAGED` in the list and reported by
`--replay-verify` instead of silently replaying as a different match. Press `K` during playback (or **Diagnostics** in the
replay list) to read the newest bundle inside the game — the split with both hashes, the orders around it,
both teams' economy and the unit mix at that moment — and copy its one-line summary for a report. Press `J`
(or **Compare newest two** in the replay list) to compare the two newest recordings — same map and factions, so
orders per minute, the action mix, the first order, the longest gap between orders and each run's outcome are
directly comparable — with the differences listed as notes and the report written to
`replays/comparisons/`. The same comparison is available from the shell with `--replay-compare`, which makes
"did that model or rules change alter how a match was played?" a one-line answer after two runs. Press `Y` (or **Diff newest two** in the
replay list) to compare two recordings of the same match sample by sample: it reports the first tick whose
world hash differs, how many samples agreed before it, both hashes, the orders around that moment on each
side, and can jump straight to the divergence in playback. Seeking replays the recording to that point rather than
approximating it, and every hash sample passed on the way is still compared, so a jump cannot hide a
divergence. Playback re-simulates the match from the recording and compares every hash
sample, so a recording that no longer reproduces is reported on screen instead of silently looking wrong;
`--replay-verify=<file>` performs the same check headlessly. Because the simulation is deterministic, a
replay is orders plus a seed rather than a video, and the file stays a few kilobytes.

F5 or **Save** writes one quicksave slot during an active skirmish, including while paused. F9, **Load**, or **Load saved skirmish** on the menu restores it paused; Space resumes. Training and completed matches cannot overwrite the skirmish save.

The versioned JSON save lives at Godot `user://saves/quicksave.json`. Writes validate data, flush temporary files and replace the slot. The previous valid quicksave is kept as `quicksave.json.bak`; damaged primary files never replace a valid backup. If the primary is missing, damaged or incompatible, loading tries the backup and explicitly reports recovery while keeping the primary file unchanged. Saves preserve economy, production, units and manual tasks, ore intelligence, exploration, relay ownership, and in-flight siege shells. Pending model requests, selection groups and visual shot flashes are not retained. Loading discards old requests and refreshes unit revisions; the saved AI mode is restored; a selected local model is requested again on resume, while rules-only saves skip inference. If neither copy is usable, loading reports an error without replacing the current session. Multiple slots and migration from future schema versions are not yet implemented.

### Air reconnaissance

After a completed barracks, build a **Drone bay** ($300, 14 seconds, 25 power) and recruit **Wisp scouts** ($100, 8 seconds, 70 HP). Wisps are unarmed individual AI units that fly over terrain, reveal a six-tile area and can be moved manually with right-click. Their airframe is drawn above a ground shadow; the minimap uses hollow circles. Ground and air units are requested separately so Wisp-specific reconnaissance instructions do not inherit infantry defense rules. Scout missions choose from public map sectors; they never reveal hidden enemy state to the model.

**Sentinel arrays** ($220, 12 seconds, 20 power) counter aircraft, with 5.8-tile weapon range subject to visibility and clear firing lines. They cannot damage ground units or intercept missiles. Ordinary ground weapons and ground shell splash cannot damage Wisps. The computer can build a Sentinel after observing an airborne intruder. Wisps do not capture relays, harvest, attack or receive ground-rover repairs; replace lost scouts through the bay. Ground, air and sea units share the 64-unit mobile cap, including queued production. Hornet attack drones, Kestrel interceptors, Atlas cruise missiles and Aegis interception are implemented; swarm balance and final art remain in progress.

New saves use schema version 3, including expanded map geometry, airborne positions and scout missions; version 1/2 compact saves remain loadable. `--ai-air-benchmark` checks actual local-model scout and threatened-retreat choices in controlled fixtures; it is not a full-match balance benchmark.

### Settings and audio

F10 or the menu Settings button opens effects volume, music volume, mute and pause-on-focus-loss settings. Opening the panel pauses an active match; closing restores the previous pause state. Settings persist in `user://settings.cfg`. Pause on focus loss defaults to on: switching apps pauses a local match, and Space resumes it manually. Closing settings after a focus loss also keeps the match paused. Disable the option to let battles continue in the background. Synthesized cues cover UI buttons, completion notices, each weapon class (cannon, rifle, rocket, drone gun, anti-air, point defence, naval, siege and missile), shell launches, incoming whistles, shell impacts, destruction and results, with a ten-voice playback limit, per-class rate limiting and quietest-voice eviction. The background bed is a hum-only industrial drone rather than a melody: a detuned root stack whose frequencies are snapped to exact loop multiples, with a quieter, tenser layer while fighting is visible. Visible fighting fades that layer in, pause fades music out, and warnings/results duck music below important cues. Music has its own persistent volume slider (default 0.18, migrated once from the old 0.3 default); master mute covers both music and effects. Final subjective mix review remains open.

Combat destruction now produces a short flash, shock ring, drifting smoke and debris, scaled for infantry, vehicles and buildings. Existing wreck markers remain after the 2.4-second effect. Only witnessed, currently visible destruction is shown or sounded. Cancellation and salvage do not trigger combat explosions; transient effects are not restored from saves.

### Controls

Click selects a friendly unit/building; double-click takes every unit of that type on screen. Drag selects mobile units; Shift adds. Right-click ground moves, right-click enemy attacks; holding the right button and dragging scrolls the view, as does pushing the pointer against the battlefield edge. Ctrl/Cmd + right-click forces fire. A then right-click attack-moves. Shift + right-click queues an order behind the current one (up to eight steps, shown as a fainter chain on the selected unit); a plain right-click replaces the queued plan, and Q clears it with the rest of the plan. S stops, G guards, D deploys siege crawlers and Atlas carriers, X scatters. Tab selects armed mobile units. H holds, Q restores AI control. Ctrl/Cmd + 0–9 stores groups; 0–9 recalls. Space jumps to the last event. Pause pauses. Esc cancels placement first, otherwise opens the battle menu.

Player movement orders persist until arrival, and explicit attacks until the target dies; Hold persists until replaced or Q. Attack-move remains player-controlled until Q/another order. Units continue their jobs while model inference is pending.

Group ground moves and attack-moves assign distinct reachable destinations near the clicked point. Mobile units gently separate even while holding, repairing or firing. This is a loose formation: arriving units can displace earlier arrivals, rather than retain exact slots. Narrow passages and dense battles still need further validation.

## AI design

Each eligible mobile unit receives its own validated intent from Ollama. Each side has independent vision; requests include only that side's currently visible enemies and last observed ore quantities. One request contains up to eight ordinary units or two urgent units of the same team, with a required output property for every requested unit ID. Its 30-entry visible observation budget is shared round-robin across those units, retaining visible current targets, then role-relevant targets before nearby units. Artillery prioritizes visible buildings within firing range and clear line of fire; medics retain nearby wounded allies. Buildings do not receive blanket priority. Waiting time raises scheduling priority, with bounded bonuses for wounded units and newly delegated units; older requests can overtake repeated urgent work. BASIC permits attack/advance/hold/repair/harvest; TACTICAL also permits retreat. Selected friendly units can change level. Starting defaults are selected in the menu and inherited by produced units.

AI-controlled armies stage for the first **150 seconds**: only nearby defensive attacks are legal, and autonomous advance is rejected. Infantry can still capture the central relay during this period. Player commands can attack at any time. This is a commander task constraint, not an invulnerability timer. Harvest targets are limited by each harvester's configurable work radius (currently 11 map units from its core, extended by completed friendly refineries serving nearby deposits). Invalid/stale replies are rejected.

The computer uses the same funds, construction and queues, with a rule-based economic director. It builds infrastructure and recruits replacements. When a refinery or harvester is missing, it reserves recovery funds, may salvage completed military buildings, and pauses discretionary military production until the recovery requirement is met. This cannot guarantee recovery if no funds or salvageable assets remain. **Hybrid AI combines per-unit Ollama tactics with local mission and survival rules; Ollama does not select building placements.** Movement, shooting, harvesting/deposit cycles and production run in C#. Normal skirmishes run local reactions even while inference is pending or unavailable. The unit panel identifies rule orders as Rules; the UI still shows model retry status.

Four-unit calls currently take several seconds on the tested M3 Pro. The menu's request gap is additional delay after a response. Larger-army latency, formations and balance still need work.

### AI monitor

Press **F8** or **AI monitor** during a match. The live panel reports in-flight batch size and wall time, median/P95 for the last 64 completed calls, units due for reconsideration, longest due-queue wait in simulation time, failures and rejected orders. It does not pause the game. Queue age starts when a unit becomes due for reconsideration in the current session; historical save time is excluded. Loading or restarting resets request statistics. The selected-unit detail also shows time since its last accepted model decision; older saves have no recorded decision timestamp.

The urgency bonus is bounded; manual orders remain excluded from inference. Scheduling age starts no earlier than unit creation or the current load session, so newly produced units cannot inherit the whole match duration as waiting credit. A 48-unit scheduling test verifies both teams receive batches without mixing team observations. This tests scheduling coverage, not real-time model performance at the unit cap.

### Event-triggered reconsideration

Accepted model missions continue without repeated requests while their relevant situation stays stable. Damage, a changed set of visible nearby enemies, changed nearby repair needs, known mining access, relay ownership, the end of opening restrictions, AI-level changes and lost targets trigger reconsideration. Q also makes the selected unit due again. Manually locked units remain excluded.

Periodic review remains a backstop: 60 seconds for safe mining, 30 for ordinary safe missions, 20 for repair units and 8 when enemies were nearby. These intervals determine when a request becomes due, not when the model will answer. The queue may still delay a due request. Observations are captured before inference; damage during a request still triggers review after that response. The cache is local to a session and discarded on load. Failed or rejected model replies never mark a mission reviewed and never create substitute actions.

### Compact model replies

Normal gameplay requests one explicit unit ID, action and target per requested unit, omitting reason codes to reduce generation work. The UI shows the actual action and a generic Model-selected action label; it does not invent a rationale. Unknown IDs, duplicate IDs and missing decisions reject the response. Rule validation and revision checks still run before each order is applied. No action is synthesized to replace a failed response. Developer comparisons can still request model-selected reason codes; unknown reason codes reject those responses.

Requests omit instructions for roles absent from the batch. Each requested unit includes a critical-health flag (below 25%) and a count of visible hostile weapons covering its position, respecting minimum/maximum range and rock-blocked firing lines. This is potential weapon coverage, not proof an enemy is currently firing or a warning about every projectile already in flight. Fog remains authoritative. These facts inform the model and the local tactical emergency rule. Below 25% health with visible compatible threat coverage, autonomous tactical units retreat immediately. Basic AI and manual orders do not use that reaction. Healthy idle Hornets continue their standing raid after the opening phase.

`--ai-benchmark` compares the original verbose transport with the compact transport using the same opening and combat fixtures, in A/B/B/A order. It calls the actual local `qwen2.5:7b` model, reports elapsed time and accepted orders, and exits unsuccessfully if a batch fails its contract. Results measure these fixtures, not full-army gameplay or all installed models.

### Compact world input

Visible world observations use separate `allies` and `enemies` tables with a column legend. Each row preserves ID, role, health and rounded position; team membership is encoded by its table. The existing 30-observation limit and visibility filtering are unchanged. This is a transport change, not additional fog information or automatic target selection.

`--ai-input-benchmark` compares named records against the grouped tables, keeping compact replies fixed. It creates 24 mobile units per side, tests opening and combat snapshots, and reports model-provided token counts plus input/output timing. These are static inference fixtures; they are not a substitute for a full live match at the unit cap.

## Languages

English is the source language and the translation key: `Loc.T("START SKIRMISH  →")` looks the string up in
`localization/zh_Hans.json` and falls back to English, recording the miss so an audit can report it.
`Loc.Bind` makes the switch live for every label and button created by the shared interface helpers, and the
bundled Noto Sans CJK SC face (SIL OFL 1.1, recorded in `Assets/Fonts/PROVENANCE.md`) is applied as the
default theme font because Godot's fallback font cannot draw Chinese.

Verification is measured rather than asserted: `tools/verify_locale.py` fails on a duplicate, empty, stale or
non-Chinese entry and on any character the shipped face cannot draw, and prints the remaining work
(`pending=143` English strings in the in-match readouts at this checkpoint); `--locale-audit` runs the whole
interface in Chinese, presses the language control and starts a live match (`LOCALE_AUDIT_OK`). The known gaps
(in-match readouts, field-manual bodies, the model-list sentinel label) are listed in `docs/LOCALIZATION.md`.

### Superweapons

The **Storm Conduit** is the first superweapon: a 1200-credit building that needs a vehicle factory and charges
for five minutes. When it is ready, press **V** (or the sidebar badge) and click visible terrain to mark a
storm: after a three-second telegraph, four pulses over six seconds damage ground units and buildings in a
six-tile radius and knock out power there, while aircraft fly through untouched and your own troops are
spared. It is countered by destroying the conduit - the charge goes with it - or by cutting its power, which
pauses the charge until full power returns.
The **Missile Silo** is the second: 1400 credits, gated behind a vehicle factory like the conduit, charging
for seven minutes. `N` marks a target and the missile flies for eight seconds, visible to both sides and
**shootable**, so Aegis or Sentinel fire is the counter. A landing warhead does 600 damage at the centre
falling to 120 at seven tiles, halves it for aircraft, damages everyone inside - your own units included -
and leaves radiation for fifteen seconds. `--superweapon-audit` plays both superweapons through the real
interface and fails on the first disagreement;

### The other three superweapons

The **Chrono Chamber** (1000 credits, four-minute charge) shifts the six nearest ground units to marked
terrain: the arrival point and every traveller are ringed for two seconds first, and arrivals are briefly
stunned. The **Field Emitter** (900 credits, three-minute charge) raises a four-tile dome for twelve seconds
in which friendly units and buildings take no damage at all - from shells, a storm or a warhead. The
**Missile Silo**'s warhead is described above. Charges are owned by their buildings: a blackout pauses them and
losing the building loses the charge, which is the counter every time.

### Airlift

The **Lifter** (300 credits, needs a barracks) carries four infantry over water, cliffs and walls. Select
troops and right-click a friendly lifter to board them, then press `U` (or use the sidebar button) to unload
them onto the nearest clear ground. Passengers are genuinely inside: nothing on the battlefield can see,
target or damage them until they are dropped, and if the lifter is shot down they are lost with it.

### Faction superweapons

The four superweapons are faction technology rather than shared content: **Bastion Union** builds the storm
conduit (lightning storm) and the field emitter (a damage-proof dome), **Veil Directorate** builds the missile
silo (an interceptable tactical warhead) and the chrono chamber (a marked teleport). The catalog shows the
other side's building as a disabled card that says why, and the computer opponent only builds and only fires
what its own faction owns - so which superweapon you face tells you which faction you are facing.

### Strike aircraft

The drone bay also builds two aircraft the Hornet cannot replace. The **Skyhammer** (400 credits, needs a
vehicle factory) carries one heavy bomb: it releases from 3.2 tiles with a 1.2-tile minimum range and a 14 s
reload, so firing commits it to flying through its target rather than hovering, and it cannot fight air. The
**Marauder** (340 credits, needs a barracks) is a slow, tough gunship that loiters and keeps firing in short
bursts. A Sentinel array or an interceptor engages either one and neither can answer, which is what keeps the
air layer a trade rather than a win button.

## Verification

```sh
dotnet build --nologo
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . -- --self-test
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . -- --self-test --live-ollama
```

Tests cover construction, prerequisites, occupancy, finite mining, deposits, queues, refunds, power loss, production, player-order protection, AI guard/mining constraints, core victory and computer development. The live test actually calls Ollama, including a harvester decision. Manual Godot playtests are recorded in `docs/PLAYTEST.md`.

## Scope and implementation

Current milestone: **B — tactical skirmish, in progress**. Independent fog, an informational minimap, scouting memory and rock-blocked line of fire are implemented. Two selectable faction variants and eleven selectable maps, each with its own ground palette; full faction matchup balance remains unverified. Rocket teams and siege crawlers are available. Versioned quicksave/load is implemented. Original synthesized effects and persistent audio settings are implemented. No tech center or Steam integration yet; the original ambient/combat score is implemented. A Windows cross-export exists, but native Windows validation is deferred while macOS is prioritized. Buildings have single-cell navigation footprints with spacing checks; movement separation is basic. Hidden enemy buildings do not yet have last-seen silhouettes.

`Scripts/Content.cs` defines current costs and stats; `Combat.cs` defines weapon damage, reload and role descriptions; `Simulation.cs` owns economy/combat/rules; `EconomyUI.cs` owns build/recruit UI and structure drawing; `Main.cs` owns session/input/rendering; `OllamaBrain.cs` handles local model snapshots/requests; `Vision.cs` owns visibility, remembered ore intelligence and the minimap. Further decomposition and data Resources are planned.

Mac dependencies verified: Godot 4.7.2 .NET, SDK 10.0.201. `NuGet.Config` includes the local installed Godot package directory. Windows/Steam work is deferred.

Development launches through `run-macos.command` print a unique `.build-cache/game-*` log path. `OLLAMA_REQUEST` includes per-unit scheduling context; `OLLAMA_REJECT` distinguishes stale/manual control and attack-target failures. Request age is distinct from the F8 due-queue age. These logs are local debugging evidence, not a claim that all rejected orders are model errors.

Analyze one native trace with `python3 tools/analyze_ai_log.py PATH --output report.json`. Use `--start-line N` to isolate an older log segment after a load. The report separates completed-batch acceptance, timing, request triggers and rejection causes; scheduling age is not continuous queue residence.

`--ai-reason-benchmark` compares model-selected reason codes with the action/target-only response now used by gameplay, using the same full-army opening/combat observations in A/B/B/A order. Legal orders alone do not establish tactical quality.

For each fully accepted combat batch, the benchmark now advances the actual simulation for 15 seconds and emits an `AI_COMBAT_ROLLOUT` JSON record: net HP loss on each side, selected-unit survival and HP, enemy core HP, player artillery shells fired, selected-unit travel and credits spent. Each comparison starts from a fresh identical fixture. These are single-decision rollouts with no later model decisions or inference-time simulation advancement; they do not measure full-match responsiveness or establish balance. Damage totals include the surrounding army, and healing can offset net HP loss.

`--ai-fixture-audit` prints the combat benchmark’s visible enemies, directly shootable targets and which of those targets survive the observation budget. The audit and inference benchmarks share one fixture builder.

`--ai-strategy-benchmark` compares hold, tank retreat, artillery core targeting, and their combination in that same combat fixture using validated explicit orders. This developer-only scripted comparison never replaces live model decisions. It uses the same rollout metrics as the inference benchmark; JSON identifies each run with a `strategy` field.

`--ai-role-benchmark` isolates a 20%-health tank facing a rocket team at two or three tiles, and an artillery unit with only the enemy core in range. It prints actual observations, model decisions in both output formats and subsequent combat outcomes. `--ai-role-controls` checks the three-tile escape opportunity with explicit Hold/Retreat orders: Hold must result in death and Retreat in survival. These developer probes do not replace live AI decisions or establish full-game tactical quality.

Inference benchmarks accept `--benchmark-model=NAME` to test an explicitly installed Ollama model against the same fixtures. They default to qwen2.5:7b and log the selected model; this developer option does not change the gameplay model selection.

Model output uses action-dependent target constraints: hold/advance/retreat require -1, capture requires 20000, and attack/repair/harvest require nonnegative IDs followed by world-state validation. The game rejects invalid targetless replies without rewriting them or changing the unit’s order.

`./run-macos.command -- --destruction-preview` opens a visual-only effect viewer. Space plays/pauses; 1, 2 and 3 freeze flash, smoke and fade phases. `--pause-on-destruction` instead runs the normal game and pauses once at its first witnessed visible combat destruction, for native integration inspection. These are explicit developer options, not normal match behavior.

Construction buttons show missing prerequisites or the extra credits needed. Click an unavailable option during active play to see its explanation; funds are only charged after a valid placement. Available options show build time and their power supply/consumption.

`--ai-facts-benchmark` compares full and experimental lean requested-unit facts in A/B/B/A order with action-only replies and grouped world tables fixed. Lean facts omit repeated faction/speed/team, non-harvester cargo/preferredOre, and the ore table when no harvester is requested. Weapon ranges, HP, critical-health/threat facts, positions, current actions, observed allies/enemies and relay data remain. Gameplay still uses full facts pending native queue validation. `--ai-role-benchmark --lean-facts` probes the candidate with the critical-health and artillery fixtures.

For native candidate validation, `./run-macos.command -- --lean-facts` applies the experimental observation reduction to live model requests. Omit the flag for the retained full-facts default.

`--ai-batch-benchmark` compares four- and eight-unit batches for the same 24-unit allied army in a dense combat fixture, in 4/8/8/4 order. It uses full facts and action-only replies, sequential calls, and no simulation advancement during inference. It logs individual orders, cumulative army decision time and a 15-second rollout after complete legal coverage. Transport/format failures abort the experiment with a nonzero exit; partial output is not a successful army result. Normal gameplay now uses the validated adaptive keyed-output scheduler; use --fixed-batches for the legacy four-unit transport.

Add `--keyed-output` to `--ai-batch-benchmark` to test a required object property for every requested unit ID, with independently model-selected action/target values. The decoder rejects missing, unknown, duplicate or noncanonical unit keys and unexpected/duplicate decision fields. Revision and gameplay rule validation remain in place. Normal gameplay now uses this keyed format with adaptive batching.

Normal gameplay (also accepted with `./run-macos.command -- --adaptive-batches`) uses keyed replies with up to eight ordinary units or up to two urgent units per request. Urgency means below 35% HP and currently covered by a visible ready hostile weapon with clear line of fire. Existing bounded priority chooses the leading unit/team; aged ordinary work can still lead, and ordinary batches stop before an urgent unit. Manual orders remain excluded. This only schedules model requests: it does not choose emergency actions or preempt inference already in flight. Adaptive batching is now the normal default; --fixed-batches restores the legacy four-unit array-output path. Role probes also accept `--ai-role-benchmark --keyed-output`.

### Hornet attack drone (prototype)

Drone Bay can now produce the Hornet: a fragile airborne ground attacker. Use it against exposed troops and miners; Sentinel arrays counter it. Each drone retains its own AI setting and orders. It cannot attack aircraft or capture objectives. Computer opponents can produce limited numbers after their opening buildup. Endurance/rearming and swarm-scale balance are not implemented yet.

The game starts in borderless fullscreen on macOS and Windows. Use Settings → Display, or press F11 (Fn+F11 on Macs using media keys), to toggle windowed mode. The minimum logical canvas is 1280×800; wider screens expand the battlefield instead of adding side borders. The sidebar and lower HUD adapt to the viewport. Fullscreen and window switching have been checked on one Mac display; Windows and multiple monitors still need verification. Exiting fullscreen centers a window fitted within 85% of the current display’s usable area.

### Battlefield camera

Scroll over the battlefield to zoom (75–250%), anchored under the pointer. Hold the middle mouse button and drag to pan; Home resets the view. Keyboard alternatives: +/= and - zoom around the battlefield center, and arrow keys pan. The minimap and controls stay at their normal size. New skirmishes reset the camera. Native render audits cover zoom/reset and full-width layout; pointer-driven full-match acceptance is still incomplete.

Click the tactical minimap to center the battlefield on that location; the small white ring marks the current view center. Minimap clicks preserve selection and pending building placement, and do not issue unit orders.

### Prism tank (Bastion only)

A completed Photon array unlocks the Prism tank at the vehicle factory: $650, 28 seconds, 160 HP. It charges for 0.85 seconds, fires a ground-only beam at up to 6.2 tiles, and splits into at most two nearby visible enemies at half damage. Primary damage is 18 against infantry, 55 against vehicles and 80 against structures; recovery is 3.2 seconds. Movement and losing the target cancel charging. Its light armor makes screening units important. Veil and Resonance cannot produce it.

Armored ground vehicles now use body spacing and steer around each other; formation destinations spread with the selection size. Infantry and support workers retain soft crowd separation so service areas remain usable. Walkable plateaus lift units, contact shadows and weapon effects, and clicks map back to the raised surface. The three factions have original Blender infantry and rocket-infantry models rendered in 16 directions; this adds equipment detail, not a skeletal walking animation.

### Photon array

A completed vehicle factory unlocks the Photon array: $420, 18 seconds, 420 HP, 50 power demand. Scroll the BUILD list to find it. It requires full power, charges a ground-target beam for one second, then deals 80 damage to armor/buildings or 30 to infantry before 2.8 seconds of recovery. Blackout, insufficient power, or loss of target interrupts charge. Air units and longer-range siege are its intended counters. Up to two ready allied arrays within 4 tiles and with a clear link can contribute +50% damage each. Contributors enter cooldown and cannot also fire their own shot.

## Assets, provenance and trade marks

Terrain has cell height. A height field derived from each map's rock set raises the spine of a ridge one
level above its rim, deepens the cliff wall to match and draws sloped scree at the foot of long cliffs;
map data can also author walkable high ground (`Plateaus` rectangles with a level) and the `Ramps` cells
that join two levels. Height is a rule as well as a look: a unit steps between equal heights freely, steps
one level only through a ramp cell, and refuses a cliff, while ground standing a level above the plain
sees one tile further. **None of the ten shipped battlefields use authored elevation yet**, so the current
maps play exactly as before and the scripted matches are unchanged; the mechanism is ready for map
authoring. See `docs/NEXT_STEP_PLAN.md` phases T2.5 and T3.

All artwork, audio and map data in this project were created for it: raster textures by image generation
with retained prompts, units and effects by procedural C# drawing, sound and music by runtime synthesis,
and hand-authored map data. `docs/licenses/PROJECT_ASSETS.md` and `ASSET_INVENTORY.json` record the
per-asset provenance, and `THIRD_PARTY.md` lists the engine and runtime notices plus the reference
projects that informed the design without contributing any code.

No Command & Conquer or Red Alert asset, brand or audio file is included. Command & Conquer™ and
Command & Conquer: Red Alert™ are trademarks or registered trademarks of Electronic Arts Inc.; this is an
independent project that is not affiliated with, endorsed by or supported by Electronic Arts Inc.

The project policy is closed source / rights retained and is stated in the root [`LICENSE`](LICENSE). Until 2026-09-16 thirty-three source files carried a conflicting GPL notice referring to that then-absent file; the owner removed those notices as a policy decision, and the provenance question they raised is **not** resolved by their removal. The evidence, the affected files and the upstream screen are retained in [SOURCE_LICENSE_REVIEW.md](docs/SOURCE_LICENSE_REVIEW.md) and `docs/playtests/license-header-history.json`. Public distribution clearance remains open.

## Jev player

**Jev plays / API** starts a Bastion player driven by TypeSafe Jev, with a collapsible decision panel and a loopback API for external controllers. See [setup, API contract and verification](docs/JEV_PLAYER_API.md).
