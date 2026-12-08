# Orbiraze 0.9.0 — macOS release candidate

Open **Orbiraze.app** to play; it bundles its own runtime (.NET; the 0.9.0 candidate carried Apple Silicon and Intel binaries,
the local playtest export is Apple silicon only since 0.12.0), so nothing else needs installing. What is new is in `RELEASE_NOTES.md`. This candidate is ad-hoc signed and not notarized: macOS blocks
the first launch, and System Settings → Privacy & Security → *Open Anyway* allows it once. Do not disable system
security settings. Native testing has covered Apple Silicon; Intel and other clean machines are not yet verified. This
archive contains no Steam or Windows installer.

The archive includes BUILD.json with the exported source revision, source fingerprint, build timestamps and application file hashes and Licenses for dependency and asset notices. Detailed development evidence and remaining release work are retained in the source repository.

## Quick controls

F1 opens the manual; choose **Unit encyclopedia** for faction units and buildings. During a player-controlled match, `/money` grants 10,000 credits and `/fast` toggles rapid construction/production for your own side. Both are saved and recorded in replays. Ordinary costs, prerequisites, power requirements and production exits still apply.

## Rebuilding this package

```
./export-macos.command /path/to/Godot_v4.7.2-stable_mono_export_templates.tpz # first run; captures source identity, exports and packages
./export-macos.command              # later runs use the cached templates
python3 tools/verify_macos_archive.py # extracts outside the repository and runs the packaged app's audits
python3 tools/verify_macos_archive.py --native   # …plus the native render captures and rotation audit
python3 tools/check_macos_release.py  # the five distribution checks
python3 tools/verify_docs.py          # every documented tool path and flag still exists in the source
python3 tools/verify_docs.py --require-flag-index   # docs/DEVELOPER_FLAGS.md matches the source
python3 tools/verify_release.py --determinism       # every gate above, in order, plus the two-run check
```

`tools/verify_release.py` runs all of the gates in one sweep and prints one line per gate, then
`RELEASE_SWEEP_OK n/n` or the failing gate's own output. Add `--native` to include the archive's native render
branch. It exists because the gates live in several tools and a stale archive is easy to miss: the first sweep
caught exactly that — the packaged `READ_ME.md` no longer matched this file after an edit — and the fix was to
repackage rather than to relax the check (`playtests/release-sweep-caught-stale-archive.log`).

### Verification flags

Every flag the source handles is listed in `docs/DEVELOPER_FLAGS.md` (generated; the check above keeps it
current). The ones used most:

| Flag | What it does |
| --- | --- |
| `--self-test` | runs the whole rule suite headlessly and prints `TESTS_OK <n>` |
| `--brand-data-audit` | checks that the title-change copy imports missing saves and replays without overwriting existing settings or deleting the old data |
| `--skirmish-benchmark` | scripted map/faction matches; add `--record-replays=<dir>` to keep a recording per match |
| `--playtest-suite` | the computer-versus-computer pacing and fairness suite (duels on four battlefields, mirrors, difficulty, layouts, alliances, coastal, focus maps); `--playtest-groups=A-cross,B-mirror` keeps named groups and `--playtest-rules-revision=<n>` replays the matrix under an older rules revision, both for bisection |
| `--replay-benchmark` | records, replays and hash-verifies six long matches (including Mesa Shelf, Mire Delta and Frost Summit), then writes one recording to disk |
| `--replay-verify=<file>` | replays one recording headlessly, reporting the first divergent tick and writing a diagnostics bundle |
| `--replay-diff=<a>,<b>` | compares two recordings sample by sample (exit 0 identical, 2 divergent) |
| `--replay-compare` | compares the two newest recordings and writes a report |
| `--skirmish-compare=<a>,<b>` | classifies two benchmark logs per match; `--skirmish-replays=<dirA>,<dirB>` adds order counts |
| `--replay-storage` | what each replay folder holds, the retention policy and what the next cleanup would remove |
| `--prune-recordings=<dir>[,keep[,maxMB]]` | applies the retention policy to any folder |
| `--routing-benchmark --routing-units=64` | pathfinding at the unit cap, cold and sustained |
| `--ui-layout-audit` | menu, sidebar, replay panels, resize sweep and the real-key paths, headless-capable |
| `--locale-audit` | runs the interface in Simplified Chinese, presses the language control, then starts a live match; `python3 tools/verify_locale.py` checks the table, its glyph coverage and the remaining English literals |
| `--native-match-audit` | a full 4K native match with per-frame pacing, slow-frame attribution and CPU/memory samples |
| `--terrain-audit` | terrain geometry and height invariants, optionally with captures |
| `--terrain-route-audit` | run two faction skirmishes on Frost Summit against a flat-height diagnostic copy, checking that real movement and high-ground fire change with the authored elevation |
| `--generate-map-previews` | recapture each map's three real battle-camera views; then run `python3 tools/verify_map_previews.py --record` |
| `--camera-render-audit` | camera, zoom and render captures; `--expanded-map-render`, `--map-picker-render`, `--rotation-render-audit`, `--drone-detail-render` select fixtures |
| `--camera-render-audit --map-picker-memory-audit` | cycles all current scenic views at 1280×800 without screenshots and reports renderer video-memory peak, texture-counter availability, and process RSS |
| `--camera-render-audit --render-performance --terrain-performance-map=<index> --long-performance --frame-interval-probe` | 1800 native frames of a fixed two-army map battle; the map index is zero-based and the probe checks frame-interval measurement. `--terrain-review-wide` centers a wider 0.65× view for ecosystem screenshots; it is not the frame-time reference fixture |
| `--hide-wetland-layer` | diagnostic render-only switch for measuring the wetland overlay's draw cost |
| `--tutorial-flow-audit` | all current map/faction guided-training cases through the real handlers |
| `--naval-training-audit` | the naval drill's build, sail, combat, paid repair and graduation path |
| `--music-audit` | the score's layers, ducking, transitions and clean shutdown |
| `--quit-flow-audit` | three immediate startup/confirmed-exit runs without retained audio objects |
| `--draw-phases` | breaks the draw callback into sections for the first three frames |

Archive verification prints `ARCHIVE_OK` only after the extracted app passes its configured checks, including rules, UI, audio, training and optional native captures. Counts depend on the current source. These checks do not establish human playability, frame-rate targets or public distribution readiness. A source-only or PCK-only check does not validate an application archive.

## Start playing

Open Orbiraze.app; no model or account is needed. **GUIDED TRAINING / start here** teaches selection, movement, the economy, production, relay capture and AI delegation. **Campaign** has three short missions with objectives (Operation Beachhead, Hold the Line, Decapitation), each unlocking the next, plus any missions you export from the map editor. The artillery and naval drills (Advanced settings) teach siege, shoreline construction, frigate combat and paid repairs. Training cannot overwrite your skirmish quicksave.

For a regular match, choose a battlefield, faction and opponent, then **START SKIRMISH**. **Custom battle** supports 2–6 seats with at most one human; zero humans starts a spectator match. Each map has a fixed seat count. Destroy enemy command cores while protecting your own core and ore income.

There are 43 selectable battlefields: ten hand-authored maps, twenty procedural worlds and thirteen Reforged maps, from 240 × 180 to 320 × 240 tiles. **Willowbend Valley** is the default, and the list opens on the ten hand-authored battlefields. The map picker offers three real battle-camera views plus tactical routes and relative heights. English and Simplified Chinese are available in Settings (F10).

Starting credits are 1,200, 5,000 (default), or 10,000, applied equally to all seats. Each seat selects its faction, controller and spawn position. Rules controllers support Normal, Hard and Brutal difficulty.

Build a power plant, refinery, barracks and vehicle factory. Harvesters deliver ore before you receive credits. The central relay provides vision and permits forward construction after infantry captures it. Ground, air and sea units share a 64-unit cap, including queued production and soldiers inside transports or offices.

## City buildings and garrisons

High-rise districts leave walkable gaps between building footprints. Only marked office buildings accept rifle squads and rocket teams; other scenery cannot be occupied. Select troops and right-click an empty or your own office. They must reach the entrance before entering. Small, medium and large offices hold 2, 4 and 6 soldiers; each occupant fires its own weapon with 25% damage bonus and one extra tile of range.

Select your occupied office and use **Evacuate garrison** to leave. If exits are blocked, some or all soldiers remain inside; clear the space and issue evacuation again. Full offices reject additional troops, allied owners cannot share a building, and office entry/attack orders currently cannot be queued with Shift.

Roadside offices provide defensive positions. Tanks and other weapons that can attack ground structures can destroy them. Watch the building health and damage effects: collapse kills remaining occupants and leaves walkable rubble. Evacuate before collapse. Enemy occupants and damage remain subject to scouting and fog of war.

## Controls and interface

- Left-click selects; drag a box selects troops; Tab selects your army.
- Right-click ground to move, an enemy to attack, or the relay with infantry to capture it.
- A then right-click issues attack-move. H holds position. Q restores selected units' AI control.
- Select troops to configure Basic/Tactical AI and retreat policy. Select structures for repair, salvage or queue cancellation.
- BUILD and RECRUIT share the sidebar catalog. Menu contains pause, save/load, settings, main menu, surrender and quit.
- When your command core takes damage, a warning appears above the minimap. Click it to center the camera on your core. Repeated warning sounds are limited.
- Opening Menu temporarily pauses the battle. Closing it restores your prior pause state. Use the Pause key or Menu → Pause / resume to toggle explicit pause. Space jumps to the last event.
- F1 opens the scrolling field manual; F8 shows AI status; F10 opens settings. Mac function keys may require Fn.
- The sidebar shows picture icons by section (Buildings, Defenses, Infantry, Vehicles). Click a building to build it in the sidebar, click again when READY and place it; right-click a card to hold or cancel. Shift-click recruits five.
- **Engineers** (barracks): right-click an enemy building to capture it, a damaged one of yours to repair it, or an oil derrick / field hospital to take it.
- **Walls** (Defenses): when ready, hold the left button and drag to lay a straight line; each extra segment costs the same as the first.
- **Bridges**: Ctrl/Cmd + right-click a bridge to fire on it; an engineer rebuilds a fallen one. **Crates** on the field reward the first ground unit to reach them.
- A powered **radar station** is needed for the battlefield map in new matches.

Choose the **Battlefield** row (marked **change**) in the setup screen to inspect starting cores, ore fields, ridges and sea lanes for the selected battlefield. Press Esc to return to setup. macOS Cmd+Q and window close ask before exiting, just like Quit game; Keep playing preserves the current pause state.

The game starts in fullscreen with HiDPI rendering. The logical canvas expands to fill wider screens; it is not a fixed low-resolution framebuffer. F11 or Settings → Display switches to a screen-fitted window. The opening camera adapts to the battlefield; zooming changes the world view while the HUD keeps its own size. Wheel or + / - zooms, right-drag or middle-drag or the battlefield edge pans, arrow keys pan and Home returns to your base. Right-click orders units and holding it scrolls; Space jumps to the last event, Pause pauses and Esc opens the battle menu. S stops, G guards, D deploys siege crawlers and Atlas carriers, X scatters, Ctrl/Cmd + right-click forces fire, Ctrl/Cmd + 0–9 stores groups and double-clicking a unit takes every unit of that type on screen. Click the minimap to look elsewhere without issuing orders. Pause on focus loss is enabled by default and can be changed in settings.

## Combined arms

Drone bays produce Wisp scouts, Hornet ground-attack drones and Kestrel interceptors. Sentinels counter aircraft; Kestrels fight air targets only. Damaged Tactical aircraft can return to a bay for paid repairs.

A factory unlocks Photon arrays: charged ground-only beams requiring full power, with cooperation from up to two nearby ready arrays. Aircraft and long-range siege can counter them. Atlas carriers deploy to launch delayed conventional cruise missiles. Aegis point defense intercepts cruise missiles when fully powered; it does not intercept ordinary artillery shells.

On Tidal Reach or Tempest Coast, build a Coastal shipyard on the shoreline and recruit Tidebreaker frigates. Set its rally point on water. Frigates attack surface targets and coastal structures; Tactical frigates can return for paid shipyard repairs. The field manual explains roles, counters and service requirements.

Bastion favors armor and repair and uses Siege Pulse. Veil favors combat mobility and uses Blackout Field. Blackout temporarily disables enemy buildings and their power generation; shortages can slow production elsewhere. Support costs $400 and requires an operational factory, full power, a ready cooldown and currently visible target terrain.

## Saves and settings

F5 saves an active skirmish. F9 or Load restores it paused; use Pause or Menu → Pause / resume to continue. Saves and settings live in Godot's application-data folder for **Orbiraze**. On a normal launch, missing files from the former **RA7 · Signal Front** folder are copied once; the old folder remains untouched.

There is one quicksave slot, `saves/quicksave.json`, plus the previous valid save at `quicksave.json.bak`. If the primary is missing, damaged or incompatible, loading tries the backup and explicitly reports recovery without rewriting the primary. If neither copy is usable, your current session stays intact. Backup-write failure prevents primary replacement. This unreleased build validates current-version saves and replays; compatibility with older development builds is not a release requirement.

Settings include separate music and effects volume, master mute, display mode and pause on focus loss. **Music** plays the eight-track soundtrack by default; switch to the adaptive score (which adds a combat rhythm during visible fighting) or a single theme, and use **Next track** to skip. Music lowers itself for important warnings and uses separate channels from sound effects. Music/effects volume, mute and focus-pause preferences persist. Display mode can be changed for the current session; new launches start fullscreen. Main menu and quit actions warn before discarding an unfinished match.

## Optional model providers

Rules-only play needs no model installation. The supported optional model controllers are **Jev** and, on macOS, **Laya**. Select them in **Advanced settings → Configure AI opponent** or per seat in **Custom battle**. Jev needs an API key; keys are retained in memory for the application session. Laya requires its local service on port 18772; the model weights are not bundled. See [Laya local setup](LAYA_LOCAL.md).

C# rules continue movement, combat, economy and urgent reactions while model requests are pending. Player orders retain priority. Real-service reliability and full-match model behavior require their own verification; automated mock-service tests do not establish them.

AI level controls the selected units' behavior independently of opponent difficulty. Basic and Tactical units both keep ordinary movement and combat rules; Tactical units can perform emergency retreats and service returns. Manual orders stay authoritative until Q releases them.

## Build status and verification

The standard local export workflow applies an ad-hoc signature and does not notarize. Consult BUILD.json for a particular archive's status. Public signing, clean-machine/Intel testing, Steam work, full-match human acceptance, final art/audio, accessibility and balance remain open. Do not disable system security settings to install it. Runtime versions and bundle metadata are in BUILD.json; license notices accompany the archive.

The archive verifier checks checksum, ZIP integrity, required notices and signature, then runs the extracted app's simulation tests, UI/music lifecycle checks, the current map/faction guided-training walkthroughs and naval training outside the repository. These are automated checks, not a substitute for a complete human-played match. Current native rendering and performance evidence is recorded in the repository under docs/playtests.

To rebuild from source, use Godot 4.7.2 .NET and a compatible .NET SDK:

    ./export-macos.command /path/to/Godot_v4.7.2-stable_mono_export_templates.tpz
    python3 tools/verify_macos_archive.py

Later exports reuse cached templates. Set RA7_GODOT_ENGINE if Godot is installed outside /Applications/Godot_mono.app. Output is under dist/. macOS prefers Metal; OpenGL compatibility fallback on older hardware remains unverified. Windows work is deferred while macOS is prioritized.

## Optional distribution preflight

`python3 tools/check_macos_release.py` inspects the app signature, Developer ID, hardened runtime, stapled ticket and Gatekeeper assessment without modifying or uploading the app. A nonzero result means those checks have not all passed; it is not gameplay acceptance. Notarization execution is currently deferred at the user’s request. The standard local packaging workflow remains ad-hoc signed; a separate resource pack is not an application package.

## Model player

Choose **Advanced settings → Configure AI opponent** to watch Jev or experimental local Laya MLX control a faction against the rules AI. Jev needs `JEV_API_KEY` in the environment, as a literal assignment in `~/.zshrc`, or in the session-only password field. For Laya, start `./run-laya-macos.command` on an Apple Silicon Mac before choosing **Laya MLX local**; see [Laya local setup](LAYA_LOCAL.md). The right-hand panel shows decisions and model metrics and collapses from its header.

New matches offer 1,200, 5,000 (default), or 10,000 starting credits equally for all seats. Jev defaults to a 200 ms request interval, adjustable to 100/500/1,000 ms, with one request in flight. New resource fields occupy a broad mineral bed with rock clusters and a mine entrance. Click anywhere in the field to assign a harvester. Starting fields favor the perimeter where land access permits; contested fields remain in the interior.

## Ground traffic audit

Use `--ground-traffic-audit` to measure ground traffic on the same 30 Hz scenarios.
Run `godot --headless --path . res://Scripts/Diagnostics/DiagnosticHost.tscn -- --ground-traffic-audit`.
Set `RA7_TRAFFIC_BURST_ONLY=1` to run the 64-unit crossing in both directions and both routing modes.
Each case compares continuous play with a run restored from a mid-crossing save.
Set `RA7_TRAFFIC_PATH_EXPANSION_LIMIT` to test a search-work ceiling in the diagnostic build.
