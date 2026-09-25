# Packed air response experiment — 2026-09-08

Status: development-only; normal games continue using nested keyed decisions. No model, unit cap or gameplay default changed.

Each air unit can return an `action:target` string under its exact ID rather than nested action/target fields. The grammar enumerates multiple currently legal choices per unit from its capabilities, AI level, public scout sites and the already observed enemy set. It never selects an action based on health. Returned identities, snapshot choices, missing/duplicate keys, revisions, visibility and manual control are still validated. This experimental path supports keyed, action-only air batches only.

The first packed run reused conflicting response instructions and failed three Hornet quality cases (unthreatened units retreated). Raw failure: [packed-air-first.log](playtests/packed-air-first.log). A single consistent packed prompt then passed the 16-unit Wisp/Hornet cohort in two successive runs. These are frozen-simulation scenario checks, not full tactical-quality or live survival guarantees.

| Run order | Format | Wisp / Hornet seconds | Wisp / Hornet output tokens | Quality |
|---:|---|---:|---:|---:|
| 1 | Packed | 10.82 / 7.27 | 105 / 60 | 16/16 |
| 2 | Existing | 8.75 / 6.89 | 171 / 141 | 16/16 |
| 3 | Packed | 7.64 / 4.17 | 105 / 85 | 16/16 |
| 4 | Existing | 8.70 / 7.16 | 171 / 141 | 16/16 |

Output size decreased, but total latency did not improve consistently: the first packed pair was slower; the second was about 25.5% faster (11.81s versus 15.86s). Later recorded prefill was about 0.05–0.07s per batch, with most time in generation. This is a small sequential test on a shared machine with warm caches, different prompts and constrained choice sets; it does not isolate serialization alone or establish stable performance.

260 rule/contract checks passed after adding identity, duplicate/missing-key and forbidden-choice coverage. Next: repeat swarm-scale and live-scheduler tests before any default change, and retain the ability to compare or remove this experimental path.

Reproduce the quality check with `./run-macos.command --headless -- --ai-air-cohort-benchmark --packed-air`. Omit `--packed-air` for the existing format. `--swarm-benchmark --swarm-model --packed-air` is also wired for the next scale comparison but has not yet been run.

## Scale follow-up

The packed 16/32/64-drone first sweeps took 24.70/46.26/97.03 seconds, versus the earlier nested-format baseline of 24.73/42.95/84.75. All 112 packed intents were accepted with no call errors or rejected decisions, but there is no sustained speed advantage. These were separate sequential runs on a shared machine, not a randomized controlled benchmark; do not infer a precise slowdown ratio. This route is not promoted and is no longer the immediate optimization priority. It remains opt-in for reproduction only. Raw log: [swarm-packed.log](playtests/swarm-packed.log).
