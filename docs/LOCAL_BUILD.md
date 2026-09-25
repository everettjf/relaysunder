# Orbiraze — Mac development build 0.1.0

This describes the local development package produced by the export script, not the finished public release. The renamed app was exported locally with the official Godot 4.7.2 .NET export templates. The package bundles Apple Silicon and Intel binaries plus its own .NET runtime. Native testing covers Apple Silicon; Intel and clean-machine compatibility remain unverified. This archive contains no Steam or Windows installer.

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
| `--camera-render-audit --map-picker-memory-audit` | cycles all 39 scenic views at 1280×800 without screenshots and reports renderer video-memory peak, texture-counter availability, and process RSS |
| `--camera-render-audit --render-performance --terrain-performance-map=<index> --long-performance --frame-interval-probe` | 1800 native frames of a fixed two-army map battle; the map index is zero-based and the probe checks frame-interval measurement. `--terrain-review-wide` centers a wider 0.65× view for ecosystem screenshots; it is not the frame-time reference fixture |
| `--hide-wetland-layer` | diagnostic render-only switch for measuring the wetland overlay's draw cost |
| `--tutorial-flow-audit` | all 39 current map/faction guided-training cases through the real handlers |
| `--naval-training-audit` | the naval drill's build, sail, combat, paid repair and graduation path |
| `--music-audit` | the score's layers, ducking, transitions and clean shutdown |
| `--quit-flow-audit` | three immediate startup/confirmed-exit runs without retained audio objects |
| `--draw-phases` | breaks the draw callback into sections for the first three frames |

The last two commands are the acceptance evidence: the archive verification prints `ARCHIVE_OK` after the
extracted app passes its own `TESTS_OK`, the UI, music and quit audits, all 22 training cases, the naval
training lifecycle and — with `--native` — the drone, rotation and 13-map preview captures. The preflight
reports `bundle_signature_valid` true and the four signing/notarization gates false for this ad-hoc build; see
`docs/SIGNING.md` to close them.

## Start playing

Open Orbiraze.app. Choose **Rules only (no model)** to play immediately. **Guided Training** teaches selection, movement, the economy, production, relay capture and AI delegation. **Naval drill** teaches shoreline construction, frigate combat and paid repairs. Training cannot overwrite your skirmish quicksave.

For a regular match, choose a battlefield, faction and difficulty, then **START SKIRMISH**. Destroy the enemy command core while protecting your own core and ore income. Thirteen maps are available; **Tidal Reach**, **Tempest Coast**, **Glacier Strait** and **Ashfall Atoll** reward naval play. The map picker defaults to three real battle-camera views (base, center, landmark); Tactical shows routes and Height shows relative H0–H3 elevation and ramps. English is the default; Settings (F10) also offers Simplified Chinese, including all six field manual chapters.

| Battlefield | Size | Layout |
| --- | --- | --- |
| Ashen Crossing | 48 × 36 | Open flanks and a central relay |
| Split Basin | 48 × 36 | Parallel ridges and three approaches |
| Tidal Reach | 48 × 36 | Coastal bases with a northern sea lane |
| Frontier Expanse | 96 × 72 | Default large land map and distant bases |
| Iron Corridor | 80 × 60 | Broad armored routes and ridge passages |
| Tempest Coast | 96 × 72 | Large coastal theater and deep inland routes |
| Glacier Strait | 96 × 72 | Frozen sea channel, two land bridges and a contested island |
| Canyon Pass | 80 × 60 | Desert ridgelines with three crossings |
| Bitumen Flats | 80 × 60 | Open oil plain, eight deposits and scattered pump clusters |
| Ashfall Atoll | 96 × 72 | Volcanic crater island inside a landlocked sea |
| Mesa Shelf | 80 × 60 | Two mirrored mesas with ramp-only access; the high ground overlooks the middle |
| Mire Delta | 80 × 60 | Walkable shallow peat wetlands, reeds, and a dry H1 route reached by ramps |
| Frost Summit | 80 × 60 | Snowbound mountains and a climbable H2 ridge with mirrored ramp approaches |

Build a power plant, refinery, barracks and vehicle factory. Harvesters deliver ore before you receive credits. The central relay provides vision and permits forward construction after infantry captures it. Ground, air and sea units share a 64-unit cap, including queued production.

## Controls and interface

- Left-click selects; drag a box selects troops; Tab selects your army.
- Right-click ground to move, an enemy to attack, or the relay with infantry to capture it.
- A then right-click issues attack-move. H holds position. Q restores selected units' AI control.
- Select troops to configure Basic/Tactical AI and retreat policy. Select structures for repair, salvage or queue cancellation.
- BUILD and RECRUIT share the sidebar catalog. Menu contains pause, save/load, settings, main menu, surrender and quit.
- When your command core takes damage, a warning appears above the minimap. Click it to center the camera on your core. Repeated warning sounds are limited.
- Opening Menu temporarily pauses the battle. Closing it restores your prior pause state. Use the Pause key or Menu → Pause / resume to toggle explicit pause. Space jumps to the last event.
- F1 opens the scrolling field manual; F8 shows AI status; F10 opens settings. Mac function keys may require Fn.

Choose the **Battlefield** row (marked **change**) in the setup screen to inspect starting cores, ore fields, ridges and sea lanes for the selected battlefield. Press Esc to return to setup. macOS Cmd+Q and window close ask before exiting, just like Quit game; Keep playing preserves the current pause state.

The game starts in fullscreen with HiDPI rendering. The logical canvas expands to fill wider screens; it is not a fixed low-resolution framebuffer. F11 or Settings → Display switches to a screen-fitted window. The opening camera adapts to the battlefield; zooming changes the world view while the HUD keeps its own size. Wheel or + / - zooms, right-drag or middle-drag or the battlefield edge pans, arrow keys pan and Home returns to your base. Right-click orders units and holding it scrolls; Space jumps to the last event, Pause pauses and Esc opens the battle menu. S stops, G guards, D deploys siege crawlers and Atlas carriers, X scatters, Ctrl/Cmd + right-click forces fire, Ctrl/Cmd + 0–9 stores groups and double-clicking a unit takes every unit of that type on screen. Click the minimap to look elsewhere without issuing orders. Pause on focus loss is enabled by default and can be changed in settings.

## Combined arms

Drone bays produce Wisp scouts, Hornet ground-attack drones and Kestrel interceptors. Sentinels counter aircraft; Kestrels fight air targets only. Damaged Tactical aircraft can return to a bay for paid repairs.

A factory unlocks Photon arrays: charged ground-only beams requiring full power, with cooperation from up to two nearby ready arrays. Aircraft and long-range siege can counter them. Atlas carriers deploy to launch delayed conventional cruise missiles. Aegis point defense intercepts cruise missiles when fully powered; it does not intercept ordinary artillery shells.

On Tidal Reach or Tempest Coast, build a Coastal shipyard on the shoreline and recruit Tidebreaker frigates. Set its rally point on water. Frigates attack surface targets and coastal structures; Tactical frigates can return for paid shipyard repairs. The field manual explains roles, counters and service requirements.

Bastion favors armor and repair and uses Siege Pulse. Veil favors combat mobility and uses Blackout Field. Blackout temporarily disables enemy buildings and their power generation; shortages can slow production elsewhere. Support costs $400 and requires an operational factory, full power, a ready cooldown and currently visible target terrain.

## Saves and settings

F5 saves an active skirmish. F9 or Load restores it paused; use Pause or Menu → Pause / resume to continue. Saves and settings live in Godot's application-data folder for **Orbiraze**. On a normal launch, missing files from the former **RA7 · Signal Front** folder are copied once; the old folder remains untouched.

There is one quicksave slot, `saves/quicksave.json`, plus the previous valid save at `quicksave.json.bak`. If the primary is missing, damaged or incompatible, loading tries the backup and explicitly reports recovery without rewriting the primary. If neither copy is usable, your current session stays intact. Backup-write failure prevents primary replacement. The current save format is version 3. Older version 1/2 saves retain their original compact map geometry when loaded.

Settings include separate music and effects volume, master mute, display mode and pause on focus loss. Music adds a combat rhythm during visible fighting and lowers itself for important warnings; it uses separate channels from sound effects. Music/effects volume, mute and focus-pause preferences persist. Display mode can be changed for the current session; new launches start fullscreen. Main menu and quit actions warn before discarding an unfinished match.

## Optional model providers

Rules-only play needs no model installation. For hybrid tactics, run Ollama with a local chat model, refresh the in-game model list and select it. Unit decisions use `http://127.0.0.1:11434`; Ollama and model weights are not bundled. C# rules handle movement, combat, economy and urgent reactions while the model proposes individual tactical orders. Player orders retain priority. Model latency and full-army hybrid behavior still need broader acceptance testing.

For an OpenAI-compatible chat service, open **API settings** in the main menu. Supply its base URL, model name and an API key if required, then apply and select the entry prefixed **API /**. The JSON mode option requests structured output when the service supports it. Remote endpoints require HTTPS; local HTTP is allowed on loopback. The base URL, model and JSON preference are stored locally. The API key is held for the session and is not written into settings or saves. Provider errors leave local rules active.

AI level controls the selected units' behavior independently of opponent difficulty. Basic and Tactical units both keep ordinary movement and combat rules; Tactical units can perform emergency retreats and service returns. Manual orders stay authoritative until Q releases them.

## Build status and verification

The application is ad-hoc signed and not notarized. Public signing, clean-machine/Intel testing, Steam work, full-match human acceptance, final art/audio, accessibility and balance remain open. Do not disable system security settings to install it. Runtime versions and bundle metadata are in BUILD.json; license notices accompany the archive.

The archive verifier checks checksum, ZIP integrity, required notices and signature, then runs the extracted app's simulation tests, UI/music lifecycle checks, all 39 map/faction guided-training walkthroughs and naval training outside the repository. These are automated checks, not a substitute for a complete human-played match. Current native rendering and performance evidence is recorded in the repository under docs/playtests.

To rebuild from source, use Godot 4.7.2 .NET and a compatible .NET SDK:

    ./export-macos.command /path/to/Godot_v4.7.2-stable_mono_export_templates.tpz
    python3 tools/verify_macos_archive.py

Later exports reuse cached templates. Set RA7_GODOT_ENGINE if Godot is installed outside /Applications/Godot_mono.app. Output is under dist/. macOS prefers Metal; OpenGL compatibility fallback on older hardware remains unverified. Windows work is deferred while macOS is prioritized.

## Optional distribution preflight

`python3 tools/check_macos_release.py` inspects the app signature, Developer ID, hardened runtime, stapled ticket and Gatekeeper assessment without modifying or uploading the app. A nonzero result means those checks have not all passed; it is not gameplay acceptance. Notarization execution is currently deferred at the user’s request. The current local package remains ad-hoc signed.

## Model player

Choose **AI opponent / API** to watch Jev or experimental local Laya MLX control a faction against the rules AI. Jev needs `JEV_API_KEY` in the environment, as a literal assignment in `~/.zshrc`, or in the session-only password field. For Laya, start `./run-laya-macos.command` on an Apple Silicon Mac before choosing **Laya MLX local**; see [Laya local setup](LAYA_LOCAL.md). The right-hand panel shows decisions and model metrics and collapses from its header. Choose **External API** to control the player through the authenticated local game API at `127.0.0.1:18771`. Each match has a new token, available from **Copy API connection**.

New matches offer 1,200, 5,000 (default), or 10,000 starting credits equally for all seats. Jev defaults to a 200 ms request interval, adjustable to 100/500/1,000 ms, with one request in flight. New resource fields occupy a broad mineral bed with rock clusters and a mine entrance. Click anywhere in the field to assign a harvester. Starting fields favor the perimeter where land access permits; contested fields remain in the interior. Archived saves retain their original resource layout.
