# Signal Front — Mac development build 0.1.0

This is a local development build, not the finished public release. The app bundles Apple Silicon and Intel binaries plus its own .NET runtime. Native testing covers Apple Silicon; Intel and clean-machine compatibility remain unverified. This archive contains no Steam or Windows installer.

For current blockers and evidence links, start from [TODO.md](../TODO.md) and [EVIDENCE_INDEX.md](EVIDENCE_INDEX.md).

## Start playing

Open Signal Front.app. Choose **Rules only (no model)** to play immediately. **Guided Training** teaches selection, movement, the economy, production, relay capture and AI delegation. **Naval drill** teaches shoreline construction, frigate combat and paid repairs. Training cannot overwrite your skirmish quicksave.

For a regular match, choose a battlefield, faction and difficulty, then **Deploy Squad**. Destroy the enemy command core while protecting your own core and ore income. Three maps are available; choose **Tidal Reach** for naval combat. All game text is English.

Build a power plant, refinery, barracks and vehicle factory. Harvesters deliver ore before you receive credits. The central relay provides vision and permits forward construction after infantry captures it. Ground, air and sea units share a 64-unit cap, including queued production.

## Controls and interface

- Left-click selects; drag a box selects troops; Tab selects your army.
- Right-click ground to move, an enemy to attack, or the relay with infantry to capture it.
- A then right-click issues attack-move. H holds position. Q restores selected units' AI control.
- Select troops to configure Basic/Tactical AI and retreat policy. Select structures for repair, salvage or queue cancellation.
- BUILD and RECRUIT share the sidebar catalog. Menu contains pause, save/load, settings, main menu, surrender and quit.
- When your command core takes damage, a warning appears above the minimap. Click it to center the camera on your core. Repeated warning sounds are limited.
- Opening Menu temporarily pauses the battle. Closing it restores your prior pause state. Space toggles explicit pause.
- F1 opens the scrolling field manual; F8 shows AI status; F10 opens settings. Mac function keys may require Fn.

The game starts in fullscreen with HiDPI rendering. The logical canvas expands to fill wider screens; it is not a fixed low-resolution framebuffer. F11 or Settings → Display switches to a screen-fitted window. Scroll or + / - zooms; middle-drag or arrow keys pans; Home resets. Click the minimap to look elsewhere without issuing orders. Pause on focus loss is enabled by default and can be changed in settings.

## Combined arms

Drone bays produce Wisp scouts, Hornet ground-attack drones and Kestrel interceptors. Sentinels counter aircraft; Kestrels fight air targets only. Damaged Tactical aircraft can return to a bay for paid repairs.

A factory unlocks Photon arrays: charged ground-only beams requiring full power, with cooperation from up to two nearby ready arrays. Aircraft and long-range siege can counter them. Atlas carriers deploy to launch delayed conventional cruise missiles. Aegis point defense intercepts cruise missiles when fully powered; it does not intercept ordinary artillery shells.

On Tidal Reach, build a Coastal shipyard on the shoreline and recruit Tidebreaker frigates. Set its rally point on water. Frigates attack surface targets and coastal structures; Tactical frigates can return for paid shipyard repairs. The field manual explains roles, counters and service requirements.

Bastion favors armor and repair and uses Siege Pulse. Veil favors combat mobility and uses Blackout Field. Blackout temporarily disables enemy buildings and their power generation; shortages can slow production elsewhere. Support costs $400 and requires an operational factory, full power, a ready cooldown and currently visible target terrain.

## Saves and settings

F5 saves an active skirmish. F9 or Load restores it paused; Space resumes. Saves and settings live in Godot's application-data folder for **RA7 · Signal Front**, shared with development runs.

There is one quicksave slot, `saves/quicksave.json`, plus the previous valid save at `quicksave.json.bak`. If the primary is missing, damaged or incompatible, loading tries the backup and explicitly reports recovery without rewriting the primary. If neither copy is usable, your current session stays intact. Backup-write failure prevents primary replacement. Current version 2 saves can load version 1 ground saves.

Settings include effects volume, mute, display mode and pause on focus loss. Main menu and quit actions warn before discarding an unfinished match.

## Optional local model

Rules-only play needs no model installation. For hybrid tactics, run Ollama with a local chat model, refresh the in-game model list and select it. Unit decisions use `http://127.0.0.1:11434`; Ollama and model weights are not bundled. C# rules handle movement, combat, economy and urgent reactions while the model proposes individual tactical orders. Player orders retain priority. Model latency and full-army hybrid behavior still need broader acceptance testing.

## Build status and verification

The application is ad-hoc signed and not notarized. Public signing, clean-machine/Intel testing, Steam work, full-match human acceptance, final art/audio, accessibility and balance remain open. Do not disable system security settings to install it. Runtime versions and bundle metadata are in BUILD.json; license notices accompany the archive.

The archive verifier checks checksum, ZIP integrity, required notices and signature, then runs the extracted app's simulation tests, UI lifecycle checks and all six map/faction guided-training walkthroughs outside the repository. These are automated checks, not a substitute for a complete human-played match. Current native rendering and performance evidence is recorded in the repository under docs/playtests.

To rebuild from source, use Godot 4.7.2 .NET and a compatible .NET SDK:

    ./export-macos.command /path/to/Godot_v4.7.2-stable_mono_export_templates.tpz
    python3 tools/verify_macos_archive.py

Later exports reuse cached templates. Set RA7_GODOT_ENGINE if Godot is installed outside /Applications/Godot_mono.app. Output is under dist/. macOS prefers Metal; OpenGL compatibility fallback on older hardware remains unverified. Windows work is deferred while macOS is prioritized.

## Optional distribution preflight

`python3 tools/check_macos_release.py` inspects the app signature, Developer ID, hardened runtime, stapled ticket and Gatekeeper assessment without modifying or uploading the app. A nonzero result means those checks have not all passed; it is not gameplay acceptance. Notarization execution is currently deferred at the user’s request. The current local package remains ad-hoc signed.
