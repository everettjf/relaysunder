# Tempest Coast native late-match stall — 2026-09-10

Baseline: extracted 835-check macOS development package, Tempest Coast / Bastion / Standard, rules only, fortified scripted player, native 3840 × 2160 at default 0.8 zoom, quiet active audio. No concurrent builds or other game tests ran during this baseline.

The audit timed out at 900 simulation seconds (904.6 wall seconds). Both cores remained at 1500 HP. Team 1 had 638 credits, exhausted its home ore and retained many critically wounded ground troops at home. Audio activity stopped increasing after the fighting subsided. This is failed gameplay acceptance, not a performance pass.

Full baseline evidence: [tempest-native-stall.log](tempest-native-stall.log). No model was requested, so this stall is independent of inference or provider failure.

A specific cause is optional naval saving taking precedence over repairing the existing army. The computer held less than its naval reserve, had no repair rover, and ordinary production could not spend the reserved funds. Candidate recovery now prioritizes normal paid repair-rover production when at least three armed ground casualties are near home, no rover exists or is queued, population/queue limits permit it, and purchase leaves at least 90 repair credits. An integration fixture verifies production and actual paid healing; the native source rerun below now completes this particular stalled case.

The baseline also exposed a lone wounded rover stuck in a completed rules retreat. Local repair can now resume for an ally already within repair range after retreat completes without nearby incoming threats or an observed imminent shell. Explicit player orders and retreat movement remain authoritative; no self-healing or resources are granted.

## Source recovery rerun

The repaired source completed the same native Tempest/Bastion/Standard/fortified/rules-only scenario at 416.99 game seconds (421.31 wall). Computer victory by core destruction, 121 observed local repair pulses, and actual debrief replay passed. No engine ERROR or exception was recorded. Full log: [tempest-native-recovery.log](tempest-native-recovery.log).

This run preceded music integration and was isolated from other game runs/builds. Native 3840 × 2160 frame median 27.80 ms, P95 32.48 ms, max 1195.57 ms, peak 55 mobile units / 3 naval units, sampled managed peak 11.9 MB. The audit takes screenshots during play, which can contribute to spikes. This is a gameplay recovery result, not a satisfactory 60-FPS performance result or all-map balance acceptance. The new code has not yet been independently verified in a fresh archive.
