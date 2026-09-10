# Native guided-training playthrough

2026-09-09, current source on Apple M3 Pro, Godot 4.7.2 .NET. Real CUA mouse/keyboard interaction, no fixture command, no simulation edits, no injected resources or time acceleration. Rules only, Standard, Ashen Crossing, Bastion Union. Fullscreen menu observed; native coordinate click initially failed with noWindowsAvailable. Reconnected to Godot_mono by app path and switched with F11 to windowed mode, then completed training.

Observed and performed: started Guided Training; Tab selected guards; right-click moved them; clicked Build and placed power, refinery, barracks; ore delivered automatically; recruited rifle squad; placed factory; recruited Bulwark tank; Tab selected troops and right-clicked relay; relay turned allied; Q completed delegation. Victory screen displayed training completion, 279 seconds, AI orders 0, income $3200, units built 2. No save was written. Log corroborates MATCH_END at 279.42 seconds with decisions 0.

Then clicked result Main menu, opened F10 settings, clicked Quit game and confirmed Quit game. Native dialog and buttons were legible. The original game process exited with status 0; the unrelated Godot project manager remained open.

Findings: stage 9 said Battle tank while the Bastion recruit button said Bulwark tank. Fixed source to use the actual faction name. The displayed Ctrl/Cmd group shortcut only handled Ctrl; added Meta handling to match the Mac hint. Building construction still resembles a completed building apart from status/progress indicators; a construction visual pass remains needed. Default world scale leaves substantial empty screen area and troops remain visually simplistic.

Scope: this proves one full rules-only ground training path on the development Mac, not adversarial skirmish balance, optional-model training, Windows, clean-machine distribution, sea/air tutorials or full release readiness. Screenshots of stages and victory are in the conversation's CUA results; this file is the session record, not a substitute for those observations.
