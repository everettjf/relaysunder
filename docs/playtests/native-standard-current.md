# Native Standard skirmish — 2026-09-09

Played the current standalone Mac app through CUA mouse/keyboard input: Standard, Ashen Crossing, Bastion, Rules only, Tactical local AI. This was an actual UI-driven normal match, not the scripted benchmark or a training fixture.

Observed sequence: deploy and pause; build power plant; build refinery near the northern ore; mining income; build barracks; send starting infantry toward the relay; build factory; enemy attack destroys barracks; call Siege Pulse at the incoming force; queue five paid tanks; pause/resume with queue countdown; first tank completes; enemy destroys command core.

Native result: DEFEAT / Command core destroyed / Time 184s / AI orders 0 / Income $1760 / Units built 1. The log records winner 1 at 184.11037 seconds (`native-standard-current.log`). No quicksave or load action was used. The starting infantry reached/captured the relay before being lost; the relay's allied state was visible during the attack.

Clicked Play again after defeat and verified a reset to $1200, power 0/20, units 3/64, full core, fresh fog and 90-second support cooldown. Returned through the leave-match confirmation, opened F10, then quit through the explicit confirmation. Process inspection confirmed the standalone game was no longer running. Screenshots were inspected in the CUA conversation; they were not exported as local files.

This does not establish balanced difficulty or competent human play. Tool round trips and analysis delays consumed substantial unpaused time; military production began late and only one tank completed. The loss demonstrates a complete native lifecycle and responsive economic/combat UI, not a justified difficulty nerf. No late-game swarm, victory, naval game or live-model match was covered here.

## Issue found and fixed in source

The power plant and refinery detail pane incorrectly said to set a rally point and manage production. `BuildingGuidance.cs` now limits this hint to actual producer types, explains power/ore roles for the non-producers, and gives a construction-management hint while unfinished. Existing detailed shipyard/drone-bay/weapon guidance remains. Build and full UI audit passed (`building-guidance-ui.log`); the changed copy was reviewed in source, not in another native run. This small fix is newer than the app used above.

## Package checkpoint

To avoid the native automation tool targeting Godot Project Manager instead of the game process, the current source was exported to its uniquely identified standalone application. The initial menu-only Godot process was explicitly stopped; no game had been started in it.

Mac archive built 2026-09-09T12:46:44.007574+00:00, version 0.1.0, includes the 64-unit capacity and rendering/readability improvements through compact health bars. SHA256 `05d35e450aa77f493b7a1184877fe4812e258156f005b30f90ebfb8f371b90b4`. Independent extraction passed checksum, CRC, required files, ad-hoc signature, 552 simulation checks and UI checks (`readability-macos-refresh.log`, `readability-macos-archive.log`, `readability-macos-archive-ui.log`, `readability-macos-archive-tests.log`). The building-guidance copy correction above is not included in this archive. Windows remains older and runtime-unverified; public signing/notarization, balance, complete visual quality and Steam gates remain open.
