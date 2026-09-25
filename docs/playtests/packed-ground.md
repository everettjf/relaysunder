# Experimental ground-unit string choices

Source-only experiment; normal gameplay and the existing macOS package retain nested keyed {a,t} decisions. No candidate promotion.

The candidate represents each ground unit's reply as an ID-keyed action:target string, with snapshot candidate enums derived from visible observations, role, AI level, opening constraints, public relay and known mining areas. It reuses strict keyed identity and allowed-choice decoding, and Simulation.Apply remains the final current-state validator. No observation fields are removed. Air and naval requests are excluded. This changes output representation and snapshot constraints together; it is not a pure serialization-only A/B.

Run after dotnet build: Godot --headless --path . -- --packed-ground-benchmark. The default benchmark model is the existing qwen2.5:7b; --benchmark-model can select an installed model. For each of critical-tank, critical-escape and isolated-artillery, fresh identical simulations run baseline/candidate/candidate/baseline with action-only keyed output.

All 12 calls passed explicit legality and role checks. Both variants retreated critical tanks. The two-tile case remained fatal in all four runs; the three-tile escape survived with 2 HP in all four. Artillery held and fired five shells for 312 core damage in all four. These single-unit fixtures cover neither mixed formations nor economy/recovery choices.

The six baseline replies used 19–20 output tokens; six candidate replies used 8–10. Mean reported generation time was 1.130 versus 0.510 seconds. Candidate prompts added 29 tokens. Warm/cold request timings vary with cache state; this does not demonstrate full-match speedup or GPU-contention relief. Source build and the existing 619 checks passed.

The 24-unit mixed army subsequently completed baseline/candidate/candidate/baseline with all 96 orders accepted and exact requested IDs. Total request seconds were 51.834 / 39.529 / 11.783 / 24.772; output tokens were 417 / 199 / 199 / 417 and input tokens 5571 / 5658 / 5658 / 5571. The large repeat speedup in both formats prevents attributing wall-time improvement to the candidate alone. All four made identical choices (Harvester harvested; every other unit held) and identical 15-second rollouts. In particular, Medic standby was legal but failed its support role. Transcript: `packed-ground-army.log`.

Dedicated Harvester and Medic checks subsequently found correct mining income but failed healthy escort under both output formats. Support-fact prompt variants traded off ordinary support and critical retreat; neither is ready for promotion. See `support-model-quality.md` for the full outcome matrix. The separate model-hold/local-repair issue has been fixed in normal gameplay. Keep packed output disabled in normal play; shorter output alone is not promotion evidence. Raw role/rollout logs and JSON are adjacent.
