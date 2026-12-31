# Signal Front 0.1.0 — macOS playtest

This is the first local playtest candidate. Public release timing has not been announced.

## Your battlefield

Build an economy, maintain power and defend your command core while commanding armor, infantry, drones, aircraft and naval forces. Choose Bastion, Veil or Resonance. Configure two to six participants for free-for-all or alliance battles, including computer-versus-computer observation. New multiplayer layouts expand with participant count. The classic eleven-map skirmish selection remains available.

Each unit uses local rules. Choose Basic or Tactical behavior and configure retreat thresholds; direct orders let you take control when timing matters. Optional local models or compatible API providers can contribute decisions, but no model is required to play.

The factions offer different support powers: Bastion's Storm Conduit and Field Emitter, Veil's Missile Silo and Chrono Chamber, and Resonance's Signal Spire. Lifter transports carry infantry. Guided training, artillery and naval drills introduce the controls and economy. Save and resume skirmishes, then review recorded matches.

## Current additions

- Completed buildings extend your construction area, allowing connected expansion.
- `/money` grants the local player 10,000 credits; `/fast` toggles rapid construction and production for that player only. Computer timing is unchanged.
- F1 → Unit encyclopedia lists each faction’s available units and buildings, costs, prerequisites and abilities under the current saved rules.
- Faction-specific building samples and tank, artillery, attack-drone, repair-rover and harvester direction atlases are integrated. Harvesters show actual cargo, extraction and delivery feedback. The full visual upgrade is still in progress.
- Smoother terrain/fog presentation and cached minimap markers reduce rendering work. Short protected-unit tests improved; complete long-run and natural-match performance acceptance remains open.

## New presentation

The orange-cloud drone icon and sunset menu establish the game's visual identity. In battle, warm cream panels, dark text and orange action highlights make production and commands easier to read. Team colors remain distinct from interface accents.

Menus, settings, help, replay panels and match results share the updated theme. Menu buttons accept keyboard focus, and focused text remains readable. English is the default; Simplified Chinese and six translated manual chapters are available. macOS fullscreen/windowed transitions have been stabilized.

## Start playing

Extract `Signal Front-macOS-local.zip` and follow its `READ_ME.md`. Start with **Rules only (no model)** and **GUIDED TRAINING / start here**. The bundled application includes its runtime; Godot and a .NET SDK are not needed to play. This local candidate is not notarized.

Use **F1** for the manual and **F10** for settings. **F11** changes display mode; some Mac keyboards require Fn. **F5** saves a skirmish. Use **Menu** or Pause to pause; Space jumps to the latest event.

## Known limits

- Balance, visual consistency and the battle audio mix still need player feedback.
- Optional model decisions vary with model, hardware and latency; some earlier long matches stalled. Local fallback and recovery have improvements, but broad late-game acceptance remains open.
- Physical Intel Mac performance and installation on another clean Mac remain unverified. Minimum hardware requirements are not final.
- Keyboard page switching has a bounded interactive check; complete mouse-free navigation and controller support are not established.
- Multiplayer, a campaign, Steam achievements, Steam Cloud, Condor bombers and Windows delivery are not included in this candidate.

## Help shape the first release

First, spend ten minutes checking whether the text is comfortable and the next action is clear. Then try one complete match with each faction, including a coastal map. Report the first confusing or broken step, your Mac model and macOS version, map, faction and difficulty. Include the build revision from `BUILD.json`, reproduction steps, and a screenshot or replay when available.

The included `BUILD.json` identifies the application revision, and `READ_ME.md` provides installation and control details. Automated checks are not a substitute for your judgment of the game's pace and feel.
