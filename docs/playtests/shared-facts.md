# Shared static unit facts experiment — September 9, 2026

The candidate factors identical static attributes out of requested unit rows into requested.shared. Independent id, health, threat, AI level, orders and other state remain on requested.units. Different static values also remain per unit. It preserves all facts rather than dropping fields. Two checks reconstruct the original JSON exactly and ensure differing speed and independent health are not shared; 633 source checks passed.

The candidate is an explicit Decide parameter, false by default, used only by --shared-facts-benchmark. No normal runtime request or distribution package was changed. The native map/faction audit additions also remain source-only.

Real qwen2.5:7b requests ran baseline/candidate/candidate/baseline on fresh identical worlds. Mixed four-role input increased from 1401 to 1410 tokens and the tank changed from advance to hold. The 15-second simulation summaries were identical, which does not establish equivalent tactical quality. Do not promote this format for mixed roles.

Eight-Infantry input dropped from 1791 to 1505 tokens (286 tokens, about 16%). All decisions and recorded rollouts matched. A second eight-Infantry fixture mixed healthy units, critical tactical units, and critical basic units under visible threat. Both formats selected retreat only for the two critical tactical units, with identical remaining decisions and rollout summaries. Input fell from 1798 to 1512 tokens. Both complete runs exited zero.

Cold-ish first-pair total timings for ordinary Infantry were 10.88/9.92 seconds and for mixed-health Infantry 10.80/9.41 seconds (baseline/candidate). Repeated identical requests had prefill near 0.05 seconds and total near 5.4–5.5 seconds for either format: cache reuse dominates these samples. Initial mixed-role execution overlapped the source test suite, and existing apps remained active. These data do not prove a full-game latency improvement.

Next useful verification is same-role cohorts for artillery/tanks and faction-dependent attributes, then a changing-world native integration that preserves per-unit health/threat decisions. Do not enable solely because legal application or token reduction passed. Source compile passed with zero warnings/errors; the latest critical benchmark extends only diagnostics.

Evidence: shared-facts-benchmark.log, shared-critical-benchmark.log, shared-facts-results.json, shared-facts-tests.log.

## Armor extension

Eight-Tank and eight-Artillery fixtures deliberately mix Bastion/Veil unit attributes on one team as a serialization stress case, not a normal faction roster. Each contains healthy, critical Tactical and critical Basic units. Tank decisions and 15-second rollouts matched; input fell 1573 to 1406 tokens. Artillery input fell 1648 to 1460, but both formats failed the stronger explicit visible-base attack objective: all non-retreat units held. Application and retreat policy remained valid, while the artillery audit correctly exited one. Both formats left the enemy core undamaged in the original nearest-target automatic fire rollout. This uncovered a local weapon-priority gap fixed separately; shared facts remain disabled by default. See shared-tank.log and shared-artillery.log.
