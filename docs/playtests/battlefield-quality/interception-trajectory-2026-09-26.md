# Interception trajectory alignment — 2026-09-26

Interception events previously retained a fixed-height approximation independent of the rendered missile path. Events now retain the immutable intercepted Shell and impact time. The view evaluates the same cruise/warhead path used for flight, so source/target elevation, payload arc and captured progress agree after removal from the live shell collection. Defender faction and origin remain captured facts. Target selection, cooldown and damage rules are unchanged; this transient visual event is not a persisted snapshot field.

`--camera-render-audit --interception-trajectory-render` prepares hills, power and charged silos, then uses normal attack/power commands and fixed ticks. Twelve fixtures cover three defender factions, Atlas/warhead and elevated source/target, at two zooms. Half intercept immediately; half recover from a prepared disable window timed relative to actual launch (Atlas deployment must finish first). After interception, the launcher is removed as fixture cleanup and simulation continues past the original impact, checking no target damage, blast or radiation. Prepared charge/disabling is not a normal-match or human-control test.

Full self-test: TESTS_OK 5038, exit 0; no errors. Build: zero errors, NU1900 network warning. The added regression retains removed missile facts and the fixed hit time after further ticks. Logs are `.build-cache/interception-trajectory-selftest.log`, `.build-cache/interception-trajectory-build.log` and `.build-cache/interception-trajectory-native-final.log`.

This source is newer than the v5 package. Remaining broad goals include naval/air weapons, detailed silo artwork, city/environment finish, foreground performance, human inputs, audio listening and match balance. This report does not claim those are complete.

Final native run exited 0: all 12 fixtures/24 captures passed; mid-flight progress was 0.444 for Atlas and 0.504 for warheads. Representative Veil Atlas and Resonance warhead images were visually inspected. All 138 previews were recaptured/imported; 237-asset inventory and source manifest passed.

![interception-Veil-atlas-source-1.5](interception-Veil-atlas-source-1.5.png)

![interception-Resonance-warhead-source-1.5](interception-Resonance-warhead-source-1.5.png)
