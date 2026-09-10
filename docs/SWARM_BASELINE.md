# Swarm baseline — 2026-09-08

Machine: Apple M3 Pro, 18 GiB RAM. Godot 4.7.2 .NET, headless Debug build, qwen2.5:7b. One ascending-count run; cache and warm-up effects are not controlled. Raw evidence: [swarm-baseline.log](playtests/swarm-baseline.log).

The current local model is the limiting factor in this fixture. All 112 individual intents were accepted, but a complete first decision sweep took 24.7–84.8 seconds. This does not meet a responsive large-swarm experience. Keep the normal population cap unchanged.

| Actual drones | Simulation median / P95 (ms) | First 8 decisions (s) | All drone decisions (s) | Accepted |
|---:|---:|---:|---:|---:|
| 16 | 0.27 / 1.91 | 13.6 | 24.7 | 16/16 |
| 32 | 0.43 / 1.86 | 9.8 | 42.9 | 32/32 |
| 64 | 0.97 / 2.48 | 8.2 | 84.8 | 64/64 |

## Method and limits

- Each fixture adds 24 enemy ground units to two command cores and 16/32/64 separately instantiated friendly drones, alternating Wisp and Hornet. The development fixture bypasses recruitment caps; the normal cap remains 24.
- Simulation measurement orders drones across the map, warms up for 60 ticks, then times 900 ticks at 30 Hz (30 simulated seconds). Ground targets can be damaged and die; this is not a fixed-density sustained firefight. There are no anti-air defenses in this fixture.
- All drones survived the simulation runs; enemy ground survivors were 20, 15 and 15 respectively. The largest run allocated about 26.6 MB on the simulation thread across 30 seconds. Rendering, frame pacing and GPU cost were not measured.
- The model test uses a fresh fixture. It requests role-homogeneous groups of eight, Wisps first, then Hornets, applying each returned ID/revision through the real validator. Each drone is requested once. No model fallback or squad-level substitute is used.
- Simulation is frozen during inference. Times describe an initial serialized sweep, not live scheduler queue age, damage-to-reaction latency, or tactical quality. Ground units are present as context but are not themselves sent for decisions, so this is not a complete-army scheduling benchmark.
- Zero errors/rejections demonstrate contract validity only. Healthy hold/advance/scout choices were not separately scored for strategic usefulness.

## Next performance gate

Compare smaller local models with the focused air-role prompts, including critical-health survival and invalid-target cases, before considering a role-specific model. Measure load/switch costs and full mixed-army latency before changing the default. Preserve independent IDs, per-unit settings, manual authority and validated model intents. Afterwards run native rendering and live combat at increasing counts; do not infer playability from these headless timings.

Reproduce: `./run-macos.command --headless -- --swarm-benchmark --swarm-model`. Omit `--swarm-model` for simulation-only measurements. Optional `--benchmark-model=NAME` selects an already installed local model.

## Lightweight model quality gate

With the focused air prompts, qwen2.5:3b selected scout instead of retreat for a threatened critical-health Wisp (1.22s response); qwen2.5:1.5b selected retreat for a healthy unthreatened Wisp (1.95s). Both runs stopped at their first failed task, so they do not provide complete speed comparisons or evidence about all Hornet cases. Neither candidate is promoted. Logs: [3B](playtests/air-3b-quality.log), [1.5B](playtests/air-15b-quality.log).

A new `--ai-air-cohort-benchmark` tests eight Wisps and eight Hornets in separate batches, mixing healthy, critical-safe, critical-threatened tactical, and critical-threatened basic units. The initial 7B run issued prohibited retreat to both basic Wisps; validation rejected those intents. Unit-keyed schemas now exclude retreat individually for basic AI (or globally non-tactical requests), while preserving model choice among other actions and tactical peers' retreat capability. The repeated 16-unit cohort passed all contract and scenario checks. This is configuration fidelity evidence, not a new swarm throughput result or live battle reaction guarantee. Logs: [before](playtests/air-cohort-before.log), [after](playtests/air-cohort-after.log).

A development-only shorter air-response format has passed two 16-unit quality cohorts with reduced output tokens but inconsistent timing gains. See [PACKED_AIR_EXPERIMENT.md](PACKED_AIR_EXPERIMENT.md). No population or default-format change is justified yet.

## Live scheduling baseline

Added `--live-air-benchmark`. It runs the existing adaptive scheduler with 16 drones (8 Wisps, 8 Hornets), 24 stationary ground defenders and one Sentinel. Local-model inference proceeds while the simulation continues on real elapsed time; completed intents pass the normal validator. Ground defenders hold manually and are not sent for inference. It is a 90-second developer scenario, not a full economic match.

The existing nested format produced the following result: 90.01 wall seconds / 89.96 simulated seconds; 6 completed calls; 35 applied intents; 2 rejected intents; no model call errors; 13/16 surviving drones; every drone received at least one accepted decision; 24/24 enemy ground units survived. The first 16 intents were applied by 32.76 wall seconds. One remaining request was deliberately cancelled at the 90-second boundary. Maximum time since last request among units currently requiring review was 51.66 seconds. This includes normal review cadence and is not a direct measure of queue waiting or damage-to-response latency.

The runner did not record rejection reasons or per-hit timestamps, so the three drone losses cannot be causally assigned to inference delay. No rendering performance was measured. This result supplies a reproducible live baseline and demonstrates a continuing responsiveness gap; it is not evidence that the release gate is met. Raw log: [live-air-baseline.log](playtests/live-air-baseline.log). Reproduce with `./run-macos.command --headless -- --live-air-benchmark`.

Detailed follow-up identified late replies to destroyed scouts and repeated idle Hornet decisions. See [LIVE_AI_FINDINGS.md](LIVE_AI_FINDINGS.md); the attempted task-prompt replacement was rejected and reverted.
