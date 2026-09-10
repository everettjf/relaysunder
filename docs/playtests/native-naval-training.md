# Native naval training playthrough — 2026-09-09

Played the actual Godot desktop window using mouse and keyboard, with Rules only and Bastion on Tidal Reach. No simulation time acceleration, fixture commands or save-file changes were used. The exercise intentionally provides support buildings and $2600.

Completed the five stages: placed the coastal shipyard, recruited a Tidebreaker, selected it and issued a manual water movement order, defeated the approaching enemy through automatic surface fire, and manually returned to the yard for paid repairs. Enemy attack targeting was automatic; a manual right-click attack was not tested in this run.

Observed the native victory panel: “Naval training complete: shipyard, launch, movement, combat and service.” Time 245 s, AI orders 0, income $0, units built 1. HUD credits $1755. Runtime reports MATCH_END winner=0 time=245.2901 decisions=0. Returned to the main menu and exited through Settings > Quit game > confirmation; process session 37099 exited with code 0.

The captured victory screen still showed 413/414 HP. The prior completion tolerance allowed a fractional shortfall, and integer truncation of fractional health could also make the display misleading. Following the run, completion now requires actual maximum HP and health labels use consistent whole-number formatting. The automated naval audit now checks that a 0.005 HP shortfall cannot complete the exercise and that the last paid repair does complete it. The contact instructions also explain that the incoming opponent may initially be outside vision and that automatic fire is valid.

This verifies the training loop on macOS, not a full competitive naval skirmish, Windows runtime, or release readiness. Native screenshots were inspected in the CUA conversation; the saved runtime log is native-naval-training.log. Post-fix behavior is covered separately by naval-training-flow.log.

Post-fix verification: build succeeded with no compile errors; two NU1900 warnings reported unavailable NuGet vulnerability metadata under restricted network access. The naval flow audit passed, including the final fractional-HP regression and retry/reset checks. UI layout audit with --settle-audio passed and exited without a runtime error or leak warning. Running the UI audit without that settling flag emitted an exit-time ObjectDB warning; the passing log includes the settling period, not a claim that abrupt audio teardown was fixed.
