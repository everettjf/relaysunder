# Current candidate release sweep

Source `ff840b9`, runtime and exported app `f340887`. Command `python3 -u tools/verify_release.py --native --determinism` completed with exit 1: 21/22 gates passed.

The sole failed gate is native UI layout: the display did not grant focus after GrabFocus, and the test refuses to certify edge scrolling without a focused window. This is a failed prerequisite, not evidence of successful native controls. No focus guard was bypassed.

Passed: assets, localization, documentation/flags, 1310 rules, replay, powers, strike aircraft, terrain/camera, menu/overlays, review/debrief/manual, 22 tutorials, naval training, music/quit, extracted native archive and two-run determinism (87 result lines byte-identical). Complete output: `full-sweep-ff840b9.log`.

This supersedes the old sweep for current-code technical coverage. Focused dense/model performance and player feel remain separate gates. The programmatic drawing changes are packaged, but staged art screenshots do not establish crowded-battle readability. Continue actual-window focus investigation and remaining M2/M3/M4 acceptance; do not mark the goal complete.
