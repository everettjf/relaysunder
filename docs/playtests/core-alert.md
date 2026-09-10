# Command-core damage alert

September 9, 2026. The player's command core now has a compact actionable warning above the minimap. Clicking centers the current zoomed camera on the core. Display lasts six simulation seconds after observed health loss and refreshes on further damage; sound requests are limited to one per twelve simulation seconds. Existing mute/volume controls apply. Menus pause simulation time, so the warning does not expire while inspecting a paused battle.

The tracker reads only the player's own core HP; it does not inspect attackers, their positions or hidden enemy state. Enemy-core damage and healing do not trigger it. A new or loaded simulation establishes a fresh baseline without announcing preexisting damage. Completed matches suppress the alert. This is per-frame net HP-loss detection, not an event log of every individual hit.

Eight new state checks cover opening silence, enemy damage, own damage, repeated-damage sound limiting, healing/expiry, later sounds, loaded damaged state and completed match suppression. Actual UI handler checks cover the warning, world-label avoidance, locate at 1.7x zoom and result suppression. Existing UI/lifecycle suite passed. Native Metal 3840 x 2160 render passed, including the warning's bottom edge staying above the minimap title; default button theme padding initially made it too tall and was corrected with explicit compact styles. See core-alert-ui.log, core-alert-native.log and core-alert-native.png. Native visual fixture applies HP loss directly; it does not constitute a complete human combat test.

Archive verification now requires CORE_ALERT_UI_OK. Bundled player guide describes the control. Final package evidence follows.

Final Mac archive built 2026-09-09T17:07:26.197800+00:00. Independent verification exited 0: 609 tests, UI/lifecycle including CORE_ALERT_UI_OK, all six training/graduation cases, checksum/CRC/signature and required asset notices passed. SHA256 a7e92f4295e0582ace6408421361d7dfb64d8fc1cd48b0defa3715c8c8aac4e2. Evidence: core-alert-macos-archive.log and core-alert-standalone-*.log. Still an ad-hoc development build; release gates remain open.
