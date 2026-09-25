# Live air AI findings — 2026-09-08

Update: the user subsequently approved rules plus model control. See [HYBRID_AI.md](HYBRID_AI.md) for the implemented local reaction layer. The pure-model experiments below remain historical evidence; they are no longer the sole control strategy for normal skirmishes.

Two release gaps are now reproduced: inference can return after a drone dies, and healthy Hornets can repeatedly idle without raiding. Neither is fixed by this investigation. Default Hornet instructions were restored after the attempted replacement regressed retreat choices.

## Trace evidence

The instrumented 90-second run used the same developer scenario as SWARM_BASELINE.md. It completed nine calls, applied 37 decisions, rejected three, and ended with 13/16 drones alive. All three rejected decisions named already destroyed Wisps (`Unit unavailable`). Times below are simulated seconds from fixture start, with combat continuing during inference.

| Wisp ID | Latest request / HP | Death | Reply | Returned action |
|---:|---:|---:|---:|---|
| 38 | 32.71 / 34 | 34.01 | 39.77 | scout |
| 42 | 32.71 / 52 | 36.11 | 39.77 | retreat |
| 40 | 78.80 / 70 | 82.13 | 82.60 | scout |

These traces establish late replies, including one retreat arriving after death. They do not establish that faster responses would always save the units: request snapshots, chosen directions, exposure and defense damage still matter. The runner now separately records damage, pending requests, eligibility waiting, request HP, returned action and rejection reason. Its due-wait metric excludes units already in flight. Raw evidence: [live-air-trace.log](playtests/live-air-trace.log).

All 16 accepted Hornet decisions in this run were hold. Enemy ground units remained alive. This is a separate mission-quality failure, not merely a throughput issue.

## Rejected change

An optional `targetsInRange` fact and more explicit raid instructions did not make eight healthy Hornets leave an empty starting area after time 150. A subsequent priority-based prompt also regressed some critical-health retreat decisions. Inspection of the actual outgoing payload confirmed time=220, full health, targetsInRange=0, no visible enemies and advance in the allowed enum; the response still chose hold. No schema omission explains this instance.

The prior Hornet prompt is restored. The range fact is opt-in via `--hornet-range-facts`; request dumping is opt-in via `--dump-ai-request`. These flags exist for diagnosis, not normal play. The cohort benchmark now includes the eight-unit idle-raid case and correctly fails if drones do not advance. `--air-idle-only` isolates it. The newly exposed failing quality gate must not be hidden by treating valid JSON as successful AI.

Evidence: [initial idle failure](playtests/hornet-idle-before.log), [rejected replacement](playtests/hornet-raid-prompt-rejected.log), [request payload and response](playtests/hornet-idle-request.log).

Next work must preserve the separate configuration and survival checks while addressing the raid mission. Do not ship the failed prompt replacement or claim that latency has been solved. Large swarms, finite sortie supply, missiles, aircraft and full-match release gates remain open.

## Batch and output-format isolation

With the restored prompt, a single healthy Hornet at time 220 also chose hold (4.180 seconds). Adding a compact reason returned hold / "Defend current position" (3.744 seconds). Full field names and a free-text reason returned hold / "No threats" (4.489 seconds). All three correctly failed the idle-raid gate. This rules out batch size as the sole cause; neither tested reason format fixed the mission failure.

Reproduce with `--ai-air-cohort-benchmark --air-idle-only --air-idle-count=1`, adding `--air-reasons` or `--air-named-output` for the alternatives. These options affect only the idle case. Logs: [single](playtests/idle-single.log), [compact reason](playtests/idle-single-reason.log), [named output](playtests/idle-named.log).

The additional `--air-opening` option sets the idle fixture to time 60 and expects hold instead of advance. It preserves the opposite phase as a regression case. The default qwen2.5:7b passed all eight opening decisions (11.519 seconds); this does not erase its failed post-opening raid gate. Current source builds without warnings/errors and passes 262 rule checks.

## Newer local model comparison

Downloaded official `qwen3:4b-instruct-2507-q4_K_M` (2.5 GB, registry digest prefix `0edcdef34593`, Apache 2.0) with Ollama 0.33.3; the pull completed SHA256 verification. [Official model entry](https://ollama.com/library/qwen3:4b-instruct-2507-q4_K_M). No default model or gameplay prompt was changed.

Running the complete air cohort benchmark with `--benchmark-model=qwen3:4b-instruct-2507-q4_K_M` passed 8/8 Wisp and 8/8 Hornet mixed-state checks, then failed all 8 idle-raid checks: every healthy idle Hornet still chose hold. Batch wall times were 14.617, 10.437 and 11.631 seconds respectively. The first batch includes cold loading/prefill; this single run is not a controlled speed comparison. [Raw results](playtests/air-qwen3-cohort.log).

The candidate is not promoted. A newer model alone did not fix the standing raid mission. Next isolate schema effects (including action ordering and constrained versus unconstrained generation) from mission wording using the same snapshots, while retaining opening, survival and AI-level checks. This is an investigation direction, not a confirmed cause. No hidden local fallback was added.

## Schema isolation and explicit phase experiment

`tools/probe_ai_schema.py` replays an `AI_REQUEST_PAYLOAD` locally. On the same single-unit snapshot, the original schema, reversed enum order, JSON-only format and unconstrained output all returned hold. Unconstrained output also used markdown fences and a different action field name: it is not a drop-in production format. [Source request](playtests/schema-source.log), [format comparison](playtests/schema-probe.log).

Neither an explicit raid-mission prompt nor reducing the facts to time, ID, AI level, critical health, incoming threats and enemies solved the single-unit case. With `--mission --minimal --explain`, qwen2.5:7b stated that time 220 was less than 150 and therefore DEFEND. This is an observed explanation error, not proof of a unique internal cause. [Explanation](playtests/explain-mission-probe.log).

An engine experiment replaced the Hornet time-comparison sentence with `The current match phase is RAID. When no useful target is visible, choose advance with target -1 to search for enemies.` (opening alternative: `The current match phase is OPENING DEFENSE. When no useful target is visible, choose hold with target -1.`). All other prompt rules and schema options remained unchanged.

Both models retained 16/16 mixed-state passes. qwen2.5:7b then incorrectly retreated all eight healthy idle drones; qwen3:4b-instruct-2507-q4_K_M advanced six and held two. [7B result](playtests/phase-cohort.log), [4B result](playtests/phase-qwen3-cohort.log). Explicit phase helped the candidate but did not pass the release gate. The experimental engine flag and prompt edit were removed; normal behavior remains unchanged. The replay tool remains for diagnosis. Next investigate the candidate's two remaining idle decisions with per-unit and repeated cohort cases before any promotion.

## Native complete-match baseline — September 9

The exported 4K qwen2.5:7b match finished and replayed with 148 applied decisions, but response median was 10.85 s, maximum logged request age 103.5 s, and frame P95 24.99 ms. This is a working lifecycle with unresolved responsiveness/performance, not a recommendation for fast model reactions. See [native full-match evidence](playtests/hybrid-native-match.md). Smaller-model quality failures above are still open; speed alone is insufficient for promotion.
