# Playing RelaySunder

Controls, battle systems, factions and model-player setup. For current release status, see [TODO](../TODO.md).

## Play

**Custom battle** supports 2–6 seats. Each seat can use Human, Jev, Laya, or Rules (Normal, Hard, Brutal); at most one seat is human, and zero humans starts a spectator match. New setups default to Human + Rules (Normal). Click the numbered map positions to choose each seat's spawn. Jev requires an API key and Laya requires its local service. See the [custom battle guide](../docs/CUSTOM_BATTLE_CONTROLLERS.md) and [current macOS test package](../docs/PLAYTEST_CANDIDATE.md).

From a terminal in the project directory, run:

```sh
./run
```

This rebuilds the current source with compiler optimization, imports assets, and starts the game. Requires the .NET SDK and Godot **4.7.2 .NET** at `/Applications/Godot_mono.app/Contents/MacOS/Godot`; set `RS_GODOT` for a different location. Run `./run --help` for usage. You can also double-click `run-macos.command` in Finder.

Press **F1 → Unit encyclopedia** to browse each faction’s units and buildings, artwork, costs, production requirements and abilities. In a running battle, abilities follow that battle’s saved rules.

During a player-controlled match, press `/`, finish typing `/money`, and press Enter to add **10,000 credits**. Repeat as needed; the command is recorded in replays and the balance is saved. Use `/fast` to toggle instant construction and production for your own faction only; computers keep normal timing. Existing and future jobs finish on the next simulation tick (one unit per producer per tick), subject to power and available exits. Costs and prerequisites remain unchanged. The toggle is saved and recorded in replays.

Modern faction tanks now use offline-rendered hull and turret direction atlases, with independent aiming, ownership stripes and recoil. `--legacy-tank-art` restores the previous renderer for comparison. `--faction-tank-audit` captures all three factions and headings; add `--tank-atlas-benchmark` for the frozen 384-tank ABBA draw comparison. See [the tank atlas pipeline](../Assets/Factions/TANK_ATLAS_PIPELINE.md). Full battle performance remains below the release target. `--faction-art-load-audit` checks runtime resource loading, including from an exported PCK.

The source now builds and runs under the RelaySunder name. With the official Godot 4.7.2 .NET export templates, `./export-macos.command` creates the local `dist/RelaySunder.app` and `dist/RelaySunder-macOS-local.zip` (both excluded from Git). See [local build instructions](../docs/LOCAL_BUILD.md). This is version 0.1.0 for testing; release gates remain incomplete.

New players can choose **GUIDED TRAINING / Start here**. Eleven event-driven steps teach selection, movement, power, refinery delivery, infantry and tank production, relay capture and delegating a selected unit to real local AI. Enemy mobile units and economic development are disabled in this practice session; normal player economics remain active. Model decisions are withheld during the first ten manual lessons and enabled for the final delegation lesson. Training cannot overwrite a skirmish save, and Main menu exits it.

Press **F10 → Language** to switch between English and Simplified Chinese; the change is immediate and is
saved with the other settings.

Double-click `run-macos.command` to play a rules-only skirmish without a model. Use **AI opponent** or **Custom battle** to select Jev; macOS also offers Laya. Windows does not display Laya. Alternatively import `project.godot` in Godot_mono.app, build and press F5.

The home screen is one narrow vertical panel (440 px wide, two thirds of the earlier box) docked to the right edge, so the menu art stays visible, with two pages. The first page holds only the battlefield (with **Preview map**), the opponent and **START SKIRMISH**, plus guided training and Continue; the summary line under the button names the map, faction, opponent and AI mode that this button will launch, and the first three buildings to place. **Advanced settings >** in the panel corner folds away faction, unit-AI level, AI controller setup and the training drills with the AI monitor, and turns into **< Quick start** to come back. **Settings [F10]**, **Field manual [F1]** and **Quit game (Cmd+Q)** stay visible on both pages; closing the window or Cmd+Q asks for the same confirmation.

### Battlefields and camera

Thirty-three battlefields support 2–6 players: twenty new worlds and thirteen remastered originals. **Orbital Freightlands** is the default. Each map has a fixed seat count; choosing a multiplayer map opens its corresponding custom lobby. The picker offers three actual battle-camera views, a tactical view and a relative-height view.

| Players | Size | Battlefields |
|---|---|---|
| 2 | 240 × 180 | Orbital Freightlands, Stormbreak Harbor, Frostwatch Lakes, Amber Dunes, Verdant Coast |
| 3 | 280 × 210 | Emerald Estuary, Caldera Crown, Thunderhead Highlands, Greenheart Confluence |
| 4 | 280 × 210 | Sapphire Lake Cities, Ironwood Frontier, Glacier Sound, Sunken Megalopolis, Coral Bastions, Red Mesa Reservoir |
| 5 | 320 × 240 | Five Rivers Republic, Aurora Peninsula |
| 6 | 320 × 240 | Boreal Federation, Blackwater Refineries, Crown of Islands |

All thirteen original battlefields also return as **Reforged** editions for two players at **240 × 180**. Their original themes are retained with new cities, forests, hills and navigable waters. They appear alongside the twenty new maps; the original small layouts are kept only for historical saves and replays.

The smallest new map has 6.25 times the area of the former largest map. Cities, forests, hills, snowfields and navigable lakes or seas create different routes and cover. Trees and ordinary scenery block ground movement. Marked office buildings can be garrisoned and destroyed; high-rise districts leave walkable gaps between building footprints. Aircraft cross terrain while ships stay in water. Old saves and replays retain their original map definitions. See the [world atlas](development/WORLD_ATLAS.md) for individual descriptions.

The default world zoom is 0.8 instead of 1.6: tiles and units occupy half the previous screen dimensions, revealing roughly four times the area. UI size is unchanged. Wheel/pinch or +/- adjusts zoom from 0.4 to 2.5; Home returns to the home sector at the new default. Click the minimap to navigate long distances.

### Office garrisons

Select rifle squads or rocket teams and right-click a marked empty or your own office. Troops walk to the entrance before entering. Only your own owner can share the garrison; allied seats cannot mix soldiers. Small, medium and large offices hold 2, 4 and 6 soldiers, with low, medium and tall silhouettes to match. The blue facade band identifies eligible offices; ordinary buildings remain scenery. Each fires its own weapon with 25% more damage and one extra tile of range, while remaining part of your unit cap.

Select your occupied building and click **Evacuate garrison**. Blocked soldiers remain inside; clear the space and order evacuation again. Tanks and other suitable weapons can demolish the office. Collapse kills remaining occupants and leaves walkable rubble, so withdraw before it falls. Office entry and attack orders currently reject Shift queueing. F1 → **Ground & bases** explains these rules in both languages.

### Optional model providers

Rules-only skirmishes need no server. The supported model controllers are **Jev** and **Laya**. Open **AI opponent** to choose Jev and enter its API key; on macOS, Laya is also available once its local service is running on port 18772. Windows offers Jev only. Custom battles use the same platform-specific choices for each seat. Keys remain in memory for the current session.

OpenAI-compatible and Ollama configuration/discovery are no longer player features. Old generic model selections cannot restart inference when loading settings or a saved game. Unsupported controller seats fall back to rules on live load; historical replay data remains unchanged.

Choose $1,200, $5,000 (default), or $10,000 starting credits, applied equally to all seats. You begin with a core, guards and a harvester. **Build Power → Refinery → Barracks → Factory**, recruit units and destroy the enemy core. Losing your army does not end the match; replace casualties through production. There is no four-minute cutoff. Surrender is available.

### Build and recruit

- BUILD: choose a structure, then left-click a free tile within the core's highlighted radius, 14 tiles of a completed friendly structure, or the captured relay's forward radius. Esc/right-click cancels placement. Construction takes time and occupies a navigation cell.
- Completed power plants provide supply. If demand exceeds supply, production and powered defenses operate at 35% rate.
- RECRUIT: enqueue units at their required producer. Clicking a unit button automatically selects the appropriate completed building, preferring the current selection.
- Select a building and right-click ground to set its rally point. Up to five items per producer; 64 mobile units per team including reserved queued units.
- Cancel last queued unit: 100% refund. Cancel unfinished construction: 75%. Destruction does not refund queues.
- Select a building and toggle repair in BUILD: $5/sec for 10 HP/sec. Repair rovers spend $3 per repair pulse: 12 HP for Bastion, 9 HP otherwise.
- Salvage a completed non-core building from BUILD: recover 50% of its cost multiplied by remaining health fraction, plus full paid queue costs. The structure disappears and its power/production stop.
- Select a harvester and right-click a known ore deposit to assign mining under player control; Q releases it. New and redirected miners only choose explored deposits within their work radius. When known deposits are depleted, scout an expansion.
- Ore is finite. Harvesters carry up to 160 credits, then return to a completed friendly refinery. The starting harvester has an explicit initial mining assignment; A supported AI controller can change its ore target within its work radius.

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

These are spending and production policies, not free resources or faster build times. All profiles use the same prices, income, vision, unit attributes, support validation and individual local-rule behavior. The 150-second autonomous staging rule remains shared. Harvester recovery remains available even at the strategic army target; the global 64-unit cap includes queued production. Profile balance needs complete-match testing, especially after this capacity increase.

For a currently visible support target, an established computer army can reserve $650 ($400 cast plus $250 operating funds) against routine recruitment and expansion. Mining recovery, visible base raids and unfulfilled naval/missile technology take priority over this saving policy. Cooldown or lost vision releases the reserve. Initial infrastructure and urgent air defense can still spend first. Veil prefers visible power plants for Blackout; Bastion prefers visible command cores for Siege Pulse.

The sidebar Menu temporarily suspends combat, production and model-order application. Closing it resumes only if the battle was running before it opened; explicit pause and application focus-loss pause remain in effect. Settings opened from Menu keep the battle paused until closed. Opening Menu cancels any active selection-box or camera drag.

### Maps

Use **Preview map** to compare the new atlas before deployment. Starting resources have equal allocations per player; terrain connectivity, opening mining, save restoration and short combined-arms replay scenarios are checked on every map. Asymmetric geography still needs full-match balance testing.

### Factions and support

Choose **Bastion Union** or **Veil Directorate**; the computer takes the other faction. These are initial asymmetric variants of the shared ground, air and naval roster, not yet separate technology trees.

- Bastion: tanks, repair rovers and siege crawlers have 15% more maximum health. Repair rovers restore 12 HP per paid pulse. **Siege Pulse** sends three delayed shells to a fixed target area.
- Veil: combat and repair units move 15% faster; harvesters retain their standard speed. **Blackout Field** disables enemy building weapons, production, and power generation within 2.8 tiles for ten seconds. Losing generation can reduce production elsewhere to 35% speed and interrupt full-power defenses. Existing power demand remains reserved; paid building repairs continue.
- Press **R** or the support button, then click currently visible terrain. Each cast costs $400 and requires an operational factory and full power. Initial readiness is 90 seconds into the match; subsequent cooldown is 90 seconds from casting. Both abilities give a 2.5-second activation warning. Destroying or disabling the casting factory, or causing a power deficit during that warning, cancels the cast without a refund.
- The computer's rule-based director can buy support after 180 seconds when it has visible enemy buildings and sufficient funds. It uses the same cost, vision, power and cooldown validation. Mobile-unit intent uses local rules with optional supported AI controllers.
- Saves preserve faction traits, cooldowns, pending casts and active blackouts. Older saves retain neutral unit stats under the Independent faction.

### Central relay

Right-clicking the relay with rifle squads or rocket teams creates a persistent player capture order; Q releases it. Move rifle squads or rocket teams within 1.5 tiles of the public central relay. Eight uncontested seconds secure it; opposing armed mobile units contest capture. Extra squads do not speed capture. Progress decays when no capturing infantry remain. Ownership grants six-tile central vision, blocked by rocks, until recaptured. It also permits new construction within six tiles of the relay on currently visible terrain. Leave two tiles around the relay clear. Losing ownership removes this forward construction permission; existing buildings keep operating. Completed refineries service known ore within five tiles (limited by the miner's configured work radius), including deposits beyond the core's normal mining area. Build a forward refinery, recruit a harvester there and protect its delivery route. Relay position, ownership and capture status are public broadcast information; surrounding units still obey fog. AI controllers can issue a validated capture mission to infantry.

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
recording to `Desktop/RelaySunder replays` (opening the folder) or **copy its details**, including the file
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

The versioned JSON save lives at Godot `user://saves/quicksave.json`. Writes validate data, flush temporary files and replace the slot. The previous valid quicksave is kept as `quicksave.json.bak`; damaged primary files never replace a valid backup. If the primary is missing, damaged or incompatible, loading tries the backup and explicitly reports recovery while keeping the primary file unchanged. Saves preserve economy, production, units and manual tasks, ore intelligence, exploration, relay ownership, and in-flight siege shells. Pending model requests, selection groups and visual shot flashes are not retained. Loading discards old requests and refreshes unit revisions; supported controller modes can resume, while old generic model settings fall back to local rules. If neither copy is usable, loading reports an error without replacing the current session. Multiple slots and migration from future schema versions are not yet implemented.

### Air reconnaissance

After a completed barracks, build a **Drone bay** ($300, 14 seconds, 25 power) and recruit **Wisp scouts** ($100, 8 seconds, 70 HP). Wisps are unarmed individual AI units that fly over terrain, reveal a six-tile area and can be moved manually with right-click. Their airframe is drawn above a ground shadow; the minimap uses hollow circles. Ground and air units are requested separately so Wisp-specific reconnaissance instructions do not inherit infantry defense rules. Scout missions choose from public map sectors; they never reveal hidden enemy state to the model.

**Sentinel arrays** ($220, 12 seconds, 20 power) counter aircraft, with 5.8-tile weapon range subject to visibility and clear firing lines. They cannot damage ground units or intercept missiles. Ordinary ground weapons and ground shell splash cannot damage Wisps. The computer can build a Sentinel after observing an airborne intruder. Wisps do not capture relays, harvest, attack or receive ground-rover repairs; replace lost scouts through the bay. Ground, air and sea units share the 64-unit mobile cap, including queued production. Hornet attack drones, Kestrel interceptors, Atlas cruise missiles and Aegis interception are implemented; swarm balance and final art remain in progress.

New saves use schema version 3, including expanded map geometry, airborne positions and scout missions; version 1/2 compact saves remain loadable. `--ai-air-benchmark` checks actual local-model scout and threatened-retreat choices in controlled fixtures; it is not a full-match balance benchmark.

### Settings and audio

F10 or the menu Settings button opens effects volume, music volume, mute and pause-on-focus-loss settings. Opening the panel pauses an active match; closing restores the previous pause state. Settings persist in `user://settings.cfg`. Pause on focus loss defaults to on: switching apps pauses a local match, and Space resumes it manually. Closing settings after a focus loss also keeps the match paused. Disable the option to let battles continue in the background. Synthesized cues cover UI buttons, completion notices, each weapon class (cannon, rifle, rocket, drone gun, anti-air, point defence, naval, siege and missile), shell launches, incoming whistles, shell impacts, destruction and results, with a ten-voice playback limit, per-class rate limiting and quietest-voice eviction. The background bed is a hum-only industrial drone rather than a melody: a detuned root stack whose frequencies are snapped to exact loop multiples, with a quieter, tenser layer while fighting is visible. Visible fighting fades that layer in, pause fades music out, and warnings/results duck music below important cues. Music has its own persistent volume slider (default 0.18, migrated once from the old 0.3 default); master mute covers both music and effects. Final subjective mix review remains open.

Combat destruction now produces a short flash, shock ring, drifting smoke and debris, scaled for infantry, vehicles and buildings. Existing wreck markers remain after the 2.4-second effect. Only witnessed, currently visible destruction is shown or sounded. Cancellation and salvage do not trigger combat explosions; transient effects are not restored from saves.

### Controls

Click selects a friendly unit/building; double-click takes every unit of that type on screen. Drag selects mobile units; Shift adds. Right-click ground moves, right-click enemy attacks; holding the right button and dragging scrolls the view, as does pushing the pointer against the battlefield edge. Ctrl/Cmd + right-click targets an enemy even where it is not currently visible; from revision 30 it also fires on your own or an allied unit, and on open ground it orders siege crawlers and Atlas carriers to shell that point (other units refuse and say so). An explicit attack stays on its target: the unit keeps closing in and only shoots other enemies in passing. From revision 31 ground vehicles turn at a rate of their own, pivoting on the spot before a sharp turn and running up to speed over a short ramp, their routes are straightened, diagonals are driven at full speed, and structures block the footprint they are drawn with (placement, factory exits and refinery deliveries follow that edge). A then right-click attack-moves. Shift + right-click queues an order behind the current one (up to eight steps, shown as a fainter chain on the selected unit); a plain right-click replaces the queued plan, and Q clears it with the rest of the plan. S stops, G guards, D deploys siege crawlers and Atlas carriers, X scatters. Tab selects armed mobile units. H holds, Q restores AI control. Ctrl/Cmd + 0–9 stores groups; 0–9 recalls. Space jumps to the last event. Pause pauses. Esc cancels placement first, otherwise opens the battle menu.

**Classic control details.** The pointer changes with context before you click: move arrow, attack reticle, no-go sign over known blocked ground, entry marker (transport, garrison), relay flag, harvest, rally flag, sell/repair, and scroll arrows while scrolling. Alt + right-click forces a plain move through enemies, ore and buildings. E selects every unit of the selected types on screen; press E again to take them across the whole map. Shift + 0–9 adds the selection to a group. Ctrl/Cmd + F2–F4 saves a camera view; F2–F4 returns to it. Z arms sell mode and C repair mode (also the **Sell** / **Fix** buttons beside Menu): click your structures one after another, and right-click or Esc ends the mode. A band box that holds combat units leaves harvesters out. Holding an arrow key scrolls smoothly.

Settings → **Controls** adjusts scroll speed and offers: joystick right-drag scrolling (default; the further you pull from the press point, the faster the view moves; untick to drag the map), context cursors, smooth unit motion (units are drawn between the 30 Hz rule steps and turn at a limited rate; visual only), and the classic **left-click orders** scheme (with units selected, left-click orders and right-click deselects; right-drag still scrolls; Shift + left-click queues).

`--no-motion-smoothing` draws units exactly at the rule positions again, for pixel comparisons with older captures. `--control-feel-capture` starts a native match, measures frame-to-frame motion of a moving tank with smoothing off and on, and writes cursor captures (add `--capture-dir=`); on the 2026-09-30 Mac run the unsmoothed tank stood still in 58 of 89 frames (step deviation 0.48 px) and the smoothed one in none (0.01 px).

Player movement orders persist until arrival, and explicit attacks until the target dies; Hold persists until replaced or Q. Attack-move remains player-controlled until Q/another order. Units continue their jobs while model inference is pending.

Group ground moves and attack-moves assign distinct reachable destinations near the clicked point. Mobile units gently separate even while holding, repairing or firing. This is a loose formation: arriving units can displace earlier arrivals, rather than retain exact slots. Narrow passages and dense battles still need further validation.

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

## Model player

**AI opponent / API** lets TypeSafe Jev or experimental local Laya MLX control any of the three factions on five battlefields, with a human-paced decision interval, a collapsible decision panel and a loopback API for external controllers. See [setup, API contract and verification](../docs/JEV_PLAYER_API.md), [Laya local setup](../docs/LAYA_LOCAL.md), and the [action coverage table](../docs/JEV_ACTION_COVERAGE.md).

### Compact battle controls

Recruiting from the sidebar keeps the current battlefield selection. The queue readout follows the last
successful recruitment when no building is selected; explicitly selecting a producer still chooses where
to recruit. The battle menu contains Field manual (F1) and AI monitor (F8), leaving the contextual command
buttons unobstructed. Catalog cards use larger art and names, a short queue count, and full requirement
and production details in tooltips.

On the minimap, left-click or drag to move the camera; right-click to order selected troops or set a selected
producer's rally point. Shift-right-click queues troop orders. Visible enemy dots can be attacked; unseen
enemies are never acquired through the minimap. Construction and support targeting reserve their own
input modes, and paused games and spectators cannot issue minimap orders. Press A then left-click to
attack-move (A + right-click remains supported); Escape cancels targeting. Shift-click toggles a unit in
the current selection, without triggering same-type double-click selection.


### Unified battle sidebar

The right column groups resources, radar, powers, four catalog tabs (Buildings / Defenses / Infantry / Vehicles), and contextual commands. Recruiting and placing buildings preserve troop selection. Queue badges aggregate all factories of a unit type, and progress stays on a producing factory rather than an empty one. Locate production selects the last producer used.

Selected troops expose Move [M], Attack [A], Stop [S], Guard [G], Deploy [D] and Scatter [X]. Move targeting orders movement even over an enemy. Manual / Guard / Auto shows control ownership; AI strategy opens the secondary policy controls. A cancelled placement consumes the complete right click, and dragging with a producer selected pans without resetting its rally point.

## Rain ambience

Settings (F10) → **Rain ambience** enables optional rain and wet streets in Stormbreak Harbor, Sunken Megalopolis and Tempest Coast Reforged. It starts off by default and is saved with other settings. **Reduce environment motion** hides falling rain while retaining the static wet-road material. Weather changes appearance only: movement, sight, damage and economy are unchanged.

## Night ambience

Settings (F10) → **Night ambience** enables cool city lighting, warm windows and frontage lamps in the same three coastal maps. It is off by default. Night and rain are separate choices: enabling one turns the other off. Static night lights remain when environment motion is reduced. Night lighting does not change sight, weapon range or movement.

### 坦克选择与集结

点击坦克可见车身，或用左键拖框覆盖车身即可选择己方单位；框选不包含建筑和敌军。新规则对局的工厂会为车辆寻找互不重叠的可达集结位置，出口堵塞时保留生产队列等待空位。到达集结点后恢复待命，光子坦克可以静止蓄能射击；坦克仍受射程、视野、武器对空能力与建筑遮挡限制。使用 A 攻击移动，或 X 散开可以手动调整阵形。旧存档/回放保留各自规则 revision，不自动升级。

开发验证：`--tank-controls-audit` 在原生窗口通过输入分发检查三档缩放、四个方向的车身点击和框选，并排除敌军与建筑；截图写入 `.build-cache/tank-controls/`。

### 受击自动警觉

新开对局（规则 revision 22 起）中，空闲的武装单位受到敌方伤害后会自动警觉，基础 AI 和战术 AI 都支持，无需连接模型。单位只选择视野内、武器能够攻击的敌人，最多离开本次受击位置 3 格寻找射击位置。连续受击会刷新 8 秒的警觉时间，但不会移动警戒中心。目标消失或警觉到期后尝试回到原位；地形不允许回位时就地待命。

你的手动移动、攻击、停止和排队命令优先；正在采矿、维修或执行其他任务的单位不会被警觉打断。建筑保持原地开火，没有武器的单位不会获得攻击能力。旧存档和旧回放继续使用原有规则。

### 操作反馈与防误操作（revision 23）

- 选中的单位显示顶部轮廓角标和持续数量；拖动框选实时预览候选数量，重叠时优先选择部队。
- 移动显示青色路线与各自终点；攻击显示红色路线和可见目标标记。无法到达、超出战场与队列已满分别提示。
- 新对局的编队终点避开未选中停驻车辆和本方生产出口，地面车辆在手动移动时也绕开车辆；船只保持终点间距。
- M 移动优先到达，A 攻击移动会停车交战后继续；G 守卫当前固定位置，主动在 3 格范围内防御并回位；S 停止清空队列并原地开火。鼠标悬停命令按钮查看说明，选中守卫单位显示警戒圈。
- 双击选择屏幕内同类，Ctrl/Cmd + 1–0 保存编队，数字键选择、双按定位；Space 跳到最近受袭单位，即使它尚未被摧毁。选择区工具提示列出这些快捷键。
- Esc 取消选点、框选、建造或出售确认。生产区“取消末项”全额退款；回收建筑需 4 秒内再次点击确认。建造预览显示占用格和相邻通路，狭窄路口、生产出口会出现风险提示；提示不等于全地图连通性证明。

旧存档及回放保留原有模拟规则。开发验证：`--usability-audit` 在原生窗口通过输入事件验证选择、快捷键、命令、受袭定位和取消/确认流程，并保存截图到 `.build-cache/usability/`。

### 音乐与播报

游戏自带八首原声：四首原创曲目 Iron March、Grid Runner、Cold Front、Signal Lost（由 tools/compose_soundtrack.py 合成），以及四首 OpenGameArt 上的 CC0 公有领域曲目（来源见 Assets/Audio/Music/PROVENANCE.md），默认依次播放。设置中的 **音乐** 还可选：每局轮换三首随战况变化的合成主题（Signal Front、Iron Tide、Red Mesa）或固定一首主题；在 `Assets/Audio/Music/` 放入更多曲目会自动加入原声列表；**下一首** 立即切换。各主题都有平静层，看到交战时叠加鼓点层。播报新增：建筑被我方占领、我方建筑被占领、科技建筑已占领、桥梁被摧毁、雷达离线、目标完成和新目标。所有播报和单位应答都是合成声音，可用同名录音替换；完整的录音清单见 [配音录制脚本](audio/VOICE_SCRIPT.md)。

### 战役

主菜单的 **战役** 包含三个短任务：抢滩行动、坚守防线、斩首行动，完成一个解锁下一个。任务中左上角显示目标清单（■ 完成、□ 进行中、× 失败，并标出剩余数量或时间），触发的消息以横幅显示在战场上方。可以存档读档；结算页列出各目标结果，胜利后可直接进入下一个任务。地图编辑器可把双人地图导出为自定义任务（摧毁敌方核心或坚守若干分钟），显示在战役页的“我的任务”中。任务文件格式与编写方法见 [战役与任务](CAMPAIGN.md)。开发验证：`--campaign-capture` 在原生窗口走完一遍战役流程。

### 建筑动画

纯表现，不改变规则，所有对局（包括旧存档和回放）都会显示：电厂反应环脉动、烟囱冒蒸汽；矿厂传送带运矿，矿车卸货时矿石倾入进料口；生产中的兵营门灯亮起，天线闪烁；无人机坞起降灯绕场流动。建筑受损过半起火，三分之二以上两处起火；施工时上升边缘有焊花。断电时动画停止，电力不足时放慢。火焰与蒸汽由 Blender 渲染（tools/render_ambient_effects.py）。开发验证：`--building-animation-capture` 隔帧截图并确认画面在动。

### 巡逻、碾压、更大的军队与对手风格（0.13.0，revision 35）

**巡逻。** 选中部队后按 P（可在设置中改键），再点击一个位置：单位以攻击移动前往该点，到达后返回出发位置，如此循环，沿途遇敌会交战。按住 Shift 再点可以追加巡逻点，单位按顺序轮流经过出发点和所有巡逻点。下达任何其他命令（移动、停止、攻击等）即结束巡逻。矿车和建筑不能巡逻；巡逻随存档和回放保存。规则早于 revision 30 的旧存档不支持巡逻。

**碾压。** 行驶中的主战坦克、棱镜坦克和矿车会压死车体正下方或正前方的敌方步兵（步兵、火箭兵、工程师）。停着的车辆不会碾压，己方和盟友步兵不受影响，火炮、导弹车和维修车不能碾压。步兵遇到冲过来的坦克应当散开或让开车道。

**更大的军队。** 每方的单位上限随参战方数变化：两方对战 96，三方 80，四方 72，五方和六方仍为 64。电脑在“困难”和“残酷”难度下会用满这个上限。

**对手风格。** 自定义战斗的“规则集”一栏新增三种电脑风格：空军（保持一支多架次的打击机群）、海军（在有海路的地图上建造五艘战舰）和要塞（多建三座炮塔，晚出击、重兵推进）。快速遭遇战的电脑每局随机采用一种风格，开局时在消息栏提示。

**席位让分。** 自定义战斗的高级设置里，每个席位可以选择收入比例（50%–200%），作用于该席位的矿石和油井收入。

**按键设置。** 设置面板的“按键设置”可以修改攻击移动、移动、巡逻、停止、警戒、部署、散开、坚守、交回 AI、全选、选择同类、出售和维修模式的按键。Esc、功能键、数字键、方向键、空格、Pause、Home 和缩放键是固定的，不能指定。两个指令不会共用一个键：新指令拿走按键时，原指令改用被让出的那个键。

**炮艇。** 船坞可以建造第二种战舰“海盗级炮艇”（$300）：航速约为护卫舰的 1.7 倍，机炮射程短，能攻击舰船、沿岸地面目标和空中单位，对建筑伤害低。护卫舰仍然打不到飞机，炮艇适合为它护航。电脑在沿海地图上会为护卫舰配一到两艘炮艇。

**战役扩充到六关。** 新增“长途押运”（护送导弹车抵达中继站）、“断电行动”（先毁电厂再毁核心）和“背水一战”（坚守八分钟，五波进攻含空袭和攻城炮）。

**战后统计。** 结算页的双方对比新增两行：损失的单位与建筑、击毁的敌方单位与建筑（围墙不计）。

**资源读数与建造图标。** 侧栏顶部的资金、电力和兵力改为大号数字加比例条：电力接近用尽时变琥珀色，超出供给时变红。船坞、时空室、力场发生器、雷达和防御建筑的卡片显示本阵营的渲染图。

**录制音效的替换目录。** 把以提示名命名的 `.ogg`、`.wav` 或 `.mp3` 放进 `Assets/Audio/Sfx/`，下次启动即替换对应的合成音效；目录内的说明列出全部提示名。项目目前没有随附录制音效。

**战斗镜头微震与画面调色。** 建筑坍塌、载具爆炸和区域爆破在视野附近时会轻推画面；“减少环境动效”会把它降到四分之一。画质选“高”时，战场画面会按地貌做冷暖调色，并给枪口焰、爆炸和能量武器加一层泛光，水面多一层流动的波光（雨天和夜晚更淡）；爆炸、建筑坍塌、重炮开火和能量武器会照亮周围的地面和单位，载具、飞机和舰船按受光方向明暗变化；标准画质不启用。

以上规则只对 0.13.0 起开始的对局生效；更早的存档和回放保持原有规则（步兵不会被碾压，上限为 64）。

### 车辆间距加大与新美术（0.12.0，revision 34）

新开的自定义战斗、主菜单快速遭遇战与战役使用这条规则；0.12.0 之前的存档和回放保持原样。

- **停下的车辆之间留出间距**：坦克、火炮、光棱坦克等地面战斗车辆停下（停放、待命或原地交火）后，两车中心至少相距 2.1 格（此前 1.7 格）。0.12.0 的单位图更大更清晰，1.7 格时车身在画面上会叠在一起；现在大军停下或交火时能分清每一辆车。行进中的车辆仍按 1.7 格通过坡道和建筑间通道，进攻节奏不变（对比记录见 `docs/playtests/vehicle-spacing-2026-11-07.md`）。矿车、维修车、舰船、步兵和飞机的间距不变。
- **新美术（不改规则，所有对局都显示）**：所有单位 384 像素、32 个方向；核心基地、炮塔（炮头 32 方向转动）、防空塔、点防御、光子阵列、雷达与五种超级武器使用按占地渲染的 Blender 图。

开发验证：自检套件 `BodySpacingTests`（revision 34 间距、存档、哈希与回放）；`--overlap-audit`；`--playtest-suite` 全部对局结束。

### 建筑形状、建筑间通道与加时禁修（0.11.0，revision 33）

新开的自定义战斗、主菜单快速遭遇战与战役使用这些规则；0.11.0 之前的存档和回放保持原样。

- **建筑按用途成形**：战车工厂 4×3 长厂房，出车口在长边；兵营 3×2；矿厂为 L 形，角上是矿石筒仓；电厂与雷达 2×2；核心和其他建筑不变。工厂、兵营、矿厂、电厂和无人机坞使用与占地完全一致的 Blender 渲染。
- **建筑之间留通道**：两座多格建筑之间至少空两格，单格防御与建筑之间空一格（加农炮塔外观较宽，同样空两格）。放置时附近建筑周围的通道格会被标出，与选址重叠的显示为红色。电脑按同样规则布局。
- **新车停放**：工厂出来的车辆停在厂房外，车与车之间留有间隙。
- **中继加时禁修（revision 33）**：进入中继加时（第 1080 秒）后，所有核心都无法再维修——自动维修和维修车都不再生效，持有中继站的一方也一样。此前资金充足的一方可以靠维修抵消加时伤害，把对局拖到封顶；现在核心生命只降不升，僵局一定会分出胜负。加时横幅显示“中继加时 · 核心无法维修”。

开发验证：自检套件 `ShapedFootprintTests`；`--playtest-suite` 全部对局结束。

### 大部队重新规划路线更快（revision 32）

新开的自定义战斗与主菜单快速遭遇战使用 revision 32。

- **寻路预算随队列增长**：每个模拟步仍至少计算 8 条路线；排队等待的请求每满 16 条再多算 1 条，上限 24 条。小规模命令与之前完全一样；整支大军一起改道时在几步内全部拿到新路线，而不是在固定的 8 条预算后面等上一秒多。预算只取决于世界自身的状态，存档、回放仍逐步一致。

旧存档及回放保留固定 8 条的预算。开发验证：自检套件 `PathBurstTests`；无头 `--participant-stress-audit` 输出 `pathWait` 分位数。

### 车辆转向、直线路线与建筑占地（revision 31）

revision 31 引入以下规则；新开的对局当前为 revision 34，同样包含它们。

- **车辆转向与起步**：地面车辆按种类的转向速率转动车体（Atlas 导弹车最慢，支援车最快），需要转过 45° 以上时先原地调头再起步；起步后约 0.4 秒内提到全速。坦克和光棱坦克开火时车体不转，炮塔自行瞄准；步兵、飞机和舰船仍即时转向。
- **直线路线**：玩家下令的车辆路线（绕开停驻车体规划的那种）也会拉直，不再沿网格折线行驶。
- **斜向等速**：地面单位各方向速度相同，斜向不再被压到原网格折线的用时。
- **建筑占地**：指挥核心、车辆工厂、无人机坞、精炼厂、风暴导管、信号尖塔和导弹发射井阻挡 3×3 格；发电厂、兵营、光子阵列、雷达站、超时空室和船坞阻挡十字形 5 格；防御塔、力场发生器和围墙只占 1 格。放置预览按实际占地显示红色格子，占地内有单位或水面（船坞的栈桥除外）时不能放置。出厂口、矿车交货和工程师到达都从占地边缘起算。

旧存档及回放保留原有规则（只阻挡中心格、即时转向、斜向减速）。开发验证：自检套件 `MovementFeelTests`。

### 专一攻击、强制攻击与路点续接（revision 30）

新开的自定义战斗与主菜单快速遭遇战使用 revision 30。

- **攻击专一**：右键指定的攻击目标不在射程内时，单位持续接近它，途中只顺手向射程内的其他敌人开火而不停车；目标死亡或命令被替换后才结束。此前单位会停在第一个进入射程的敌人旁边，不再追击指定目标。
- **强制攻击**：选中部队后 **Ctrl（Mac 上为 Cmd）+ 右键**己方或盟友的单位、建筑即可向它开火（光标显示强制开火准星）；Ctrl/Cmd + 右键空地则命令攻城车和 Atlas 导弹车炮击该点，炮弹持续落下直到换命令。其他单位不能炮击地面，会显示拒绝原因；未探索的地方和最小射程以内不能指定。炮弹只伤害爆炸范围内的敌方单位、办公楼和桥梁。
- **放建筑不再卡住全军**：放下建筑（含侧栏放置与围墙）时只有路线穿过新占用格的单位重新寻路，其余单位继续按原路行驶。此前所有单位都会重新寻路，每步只有 8 条预算，轮不到的单位会原地等待。
- **攻击移动后的路点**：A 攻击移动到达目的地且射程内没有敌人后，继续执行 Shift 排队的下一条命令；有敌人时先打完再走。

旧存档及回放保留原有规则。开发验证：自检套件 `FocusedOrderTests`，`--ui-layout-audit` 中的 `RA2_FEEL_OK` 用真实输入事件检查 Ctrl + 右键。

### 可摧毁的桥梁（revision 29）

revision 29 起的自定义战斗与快速遭遇战启用以下规则。

- 有狭窄水道的地图会在 2–6 格宽、绕行很远的位置自动架起最多 3 座桥（每张地图位置固定）。地面单位可以从桥上通过，船只从桥下通过，桥面上不能建造。
- 选中部队后 **Ctrl（Mac 上为 Cmd）+ 右键**桥面即可攻击桥梁（火炮与导弹车不能直接下令，但它们的炮弹落在桥面上同样会造成伤害；战术弹头会直接炸断附近的桥）。桥梁耐久 1200，受损后桥面变暗并出现裂纹。
- 桥断后桥上的地面单位一同坠毁，所有部队改走其他路线；小地图上断桥显示为红线。
- 工程师右键受损或已断的桥，走到较近一端的岸边后会把桥修满或重建，工程师随之消耗。

旧存档及回放保留原有规则。开发验证：`--bridge-capture` 在有桥的地图上用真实输入攻击并修复一座桥，保存截图（可加 `--capture-dir=`）。

### 围墙（revision 28）

revision 28 起的自定义战斗与快速遭遇战启用以下规则。

- **围墙**（每段 $75，3 秒，需要电厂，位于“防御”分类）：在侧栏建好后，按住左键从第一格拖到另一格，松开即沿较长方向铺一条直线，最多 10 段。第一段已在侧栏付费，其余每段放下时扣 $75；遇到不能放置的格子或资金不足时，围墙在那里停止。拖动时预览显示段数和追加费用。
- 围墙阻挡地面单位，飞机和运输机可以越过。相邻围墙会连成一体；围墙与普通建筑之间至少隔一格，与指挥核心、兵营、工厂、无人机坞、船坞和矿厂之间至少隔两格，出口不会被堵死。围墙不扩大建造范围。
- 部队不会顺手攻击围墙，需要右键指定；电脑部队被围墙挡住去路时会打穿它。

旧存档及回放保留原有规则。

### 奖励箱与经典图标侧栏（revision 27）

revision 27 起的自定义战斗与快速遭遇战启用以下规则。

- **奖励箱**：开局 45 秒后第一次出现，之后每 40 秒在空旷地面掉落一个，地图上最多同时存在（玩家数 + 1，3–6）个。奖励箱只在你当前有视野时可见，任何地面单位走上去即拾取，飞机不能拾取。内容：$500 资金；修满 6 格内己方单位；拾取单位晋升一级（不能晋升的单位改为 $500）；揭示整张地图的地形。拾取处会飘出结果文字。
- **经典图标侧栏**：生产目录改为每行三个图标卡片，一屏约能看到 12 项。图片占满卡片，价格在右上角，底部显示名称；当项目不可用、已就绪或已暂停时，底部改为显示原因或状态。建造时间、耗电与完整说明在鼠标悬停提示里，排队数量在左上角。

旧存档及回放保留原有规则。

### 工程师与科技设施（revision 26）

revision 26 起的自定义战斗与快速遭遇战启用以下规则。

- **工程师**（$300，12 秒，兵营招募）：没有武器。选中后右键敌方建筑（指挥核心除外）即走进去占领，建筑连同原有的生产队列清空后归你；右键受损的己方建筑则修满生命。工程师进入后消失，不算阵亡。指针会显示占领或修理光标；按 Alt 或使用移动指令可以强制普通移动。
- **科技设施**：地图在远离各方基地的矿区旁放置 2–4 座油井，在中继站旁放置一座野战医院。设施不可摧毁，只能由工程师占领，可被对手的工程师夺走。油井每秒为持有者提供 $3；野战医院每秒为 6 格内的己方步兵恢复 2 点生命。旗帜颜色显示持有者，小地图上以小方块标出。
- 电脑在开局约两分钟后会招募一名工程师，去占领它已探明的科技设施；它不占领玩家建筑。

旧存档及回放保留原有规则。

### 雷达站与矿石再生（revision 25）

revision 25 起的自定义战斗与快速遭遇战启用以下规则。

- **雷达站**（$500，14 秒，耗电 40，需要矿厂）：战场小地图需要一座建成且供电充足的雷达站。没有雷达站时小地图显示“无雷达”，电力不足时显示“雷达离线”；此时地图变暗、不显示单位与矿点，也不能点击跳转或下令。雷达工作时顶部有扫描光束。电脑按自己的视野作战，不受影响；观战与回放始终显示小地图。
- **矿石再生**：矿区低于开局矿量时每秒再生，贫矿 3、标准矿 4、富矿 6，直到恢复开局矿量。采空的矿区也会慢慢长回来，后期争夺矿区比等地图采空更重要。

### 行军、侧栏建造与军衔（revision 24）

新开的自定义战斗使用 revision 24。主菜单 START SKIRMISH 开始的快速遭遇战也启用同一套操控与行军规则（revision 21–24 的生产出口间距、受击还击、编队与守卫、行军、侧栏建造、军衔和生产暂停），AI、经济与科技规则保持原样。基础教学也使用当前遭遇战的建造、间距与移动规则。旧存档和回放继续按录制时的规则运行。

点在单位绘制出的身体上即可选中（不再只认脚下位置）；侧栏卡片按下即生效，可快速连点排队。`--ra2-parity-audit` 用真实输入逐项检查这些操作。右键单击即下令：指针按下后移动不超过 10 像素都算单击（原为 4 像素，手抖或触控板点击常被当成拖动滚屏而不下令）。停着的己方车辆优先绕行，只有没有绕行路线时才从中穿过并让其让路。

- **部队行军：** 同一命令里的车辆不再把正在移动的友军当作墙，编队由先到的车辆占据远端，后到的依次补位；停着的己方车辆被挡路时会让开，最后几辆贴着友军停在槽位 1.1 格以内即视为到达。路线刷新按单位错开，等待寻路预算时继续沿原路线行驶，不再整队定时停顿。20 辆坦克横穿开阔地的测试中，80 秒内完成命令的数量由 14 辆提高到 19 辆；同一时刻需要重算路线的 30 辆坦克中，原来 22 辆原地等待，现在全部继续行驶。
- **普通局节奏。** 标准难度快速遭遇战以 15–22 分钟为设计目标。先建矿厂和兵营，派步兵抢中继。七分钟后给外围矿车留护卫，侦察对方集结的位置。电脑守住中继且找不到已看见的外围经济目标时，八分钟后除原有步兵探路外，再派最多两名火箭或装甲前锋试探基地入口，其余部队仍留在中场。主攻前两分钟会出现可点击的倒计时与基地定位按钮；看见接近基地、能够攻击核心的敌军时，预警会优先指出兵种并定位基地。十四分钟左右留一支能打地面和空中的预备队，防备步兵、装甲与飞机先后抵达。你可以随时主动进攻。休闲难度的总攻集结晚两分钟。实际来敌预警只依据已看见的敌军，不会揭开迷雾。
- **基础教学和第一场实战。** 左下角显示当前目标。侧栏描边标出对应页签和卡片。默认建造方式需要点击两次卡片，第一次付款，等到就绪再次点击，随后选择地面。教学中可以直接使用小地图，普通遭遇战需要建成雷达并保持供电。
- **回看基地遇袭。** 在普通遭遇战按 F6 录制。战报会提供本局录像按钮；如果录像覆盖第一次发现敌军威胁基地的时刻，点击会暂停在那里。按 Esc 回到原战报，可以直接再玩一局，对手会沿用这场的作战风格。若当时兵营已就绪、仍待放置，败局战报会标出这件事。
- **八向移动：** 玩家默认开启斜向路线（设置里的 Eight-way movement），每段行进时间仍与网格路线相同。该选项在开局时写入对局，存档和回放保留录制时的移动方式；命令行测试默认仍为网格移动，可用 `--eight-way-movement` 切换。
- **侧栏建造：** 设置 → 操控 → “先建造，后放置”（默认开启）。点击建筑卡片在侧栏付款建造，建筑与防御各有一条通道；显示“就绪”后，可以再次点击卡片，或点击侧栏顶部带建筑名称的“放置”按钮，再左键选择空地。切到步兵或车辆页签也不会丢掉这个入口。放置后约 0.8 秒完成展开。右键卡片取消并全额退款；Esc 只退出放置，建筑保持就绪。电脑与模型玩家仍使用现场施工，时间和价格与侧栏建造相同。
- **军衔：** 武装单位按亲手击毁目标的造价积累经验，达到自身造价 1.5 倍成为老兵（伤害 +10%、受伤 −10%，银色一道 V 标），3.5 倍成为精英（伤害 +20%、受伤 −20%、每秒自修 0.5% 生命，金色两道 V 标）。溅射、炮击弹壳、风暴和弹头不计入击杀经验。
- **生产：** Shift 点击招募卡片一次排队 5 个。右键正在生产的卡片先暂停该任务（进度保留，卡片显示“已暂停”，左键恢复）；再次右键取消一个同类单位（仅当它是某个生产建筑队列的最后一项）并全额退款。生产中的卡片显示时钟式遮罩。
- **血条：** 颜色表示伤势（绿、黄、红），归属看座位标记；鼠标悬停的单位也显示血条。

- **语音与播报：** 每类单位（步兵、火箭兵、装甲、攻城、工程、飞行器、舰船、光棱）用不同音色的无线电“语音”应答选择、移动、攻击、命令和拒绝，每种动作 3 个变体。播报员在单位阵亡、建筑被毁、建造完成、侧栏建筑就绪、单位出厂、晋升、资金不足、出售和基地遇袭时发出提示音，并在战场上方显示字幕。本作不附带真人或 TTS 语音（系统语音的输出仅限个人非商业使用）；把录音按 `Assets/Audio/Voice/README.md` 的文件名放入该目录即可替换对应合成音。
- **视野距离：** 设置 → 操控 → 视野距离（近 / 普通 / 远，对应横向约 32 / 42 / 50 格）。玩家默认“普通”，单位约为原先“远”视角的 1.2 倍大小；开局和 Home 键使用该距离，滚轮仍可自由缩放。

- **步兵动画与爆炸：** 步兵与火箭兵使用 Blender 渲染的 16 方向动画图集：移动时迈步，开火时后坐并有枪口焰（火箭兵有尾焰），阵亡时向后倒地，约 6 秒后淡出。单位被摧毁时播放 Blender 渲染的火球转烟尘逐帧动画。`--static-infantry` 恢复单姿态步兵，`--procedural-explosions` 恢复程序绘制的爆炸，便于对比。重新生成：`Blender --background --factory-startup --python tools/render_faction_tanks.py -- --faction Bastion --unit Infantry --size 128 --samples 16 --animation` 与 `tools/render_effects.py`。

- **战术弹头演出：** 发射时发射井喷出烟柱与尾焰，伴随发射轰鸣和“核弹已发射”播报（敌方发射时响起警报并播报“警告：侦测到核弹发射”）；飞行中有烟迹，再入时弹头发红光。命中瞬间全屏白闪、战场震动（只移动画面，不影响鼠标；“减少环境动态”会减弱震动），冲击波向外扩散，半径内连环爆炸，Blender 渲染的蘑菇云升起约 5.5 秒，地面留下约一分钟的焦土。声音是 6 秒的巨响与滚雷。全部为表现层，规则、存档与回放不变。`--nuke-capture` 截取各阶段画面；`--procedural-explosions` 恢复旧的程序爆炸以便对比。

强制攻击地面与强制攻击友军没有加入：攻城车需要友军侦察才能炮击是本作的既定规则，允许向迷雾中的地面开火会绕过这一限制。
