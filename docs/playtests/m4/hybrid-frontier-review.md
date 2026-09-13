# Native hybrid Frontier match

Source `971a82a`, Apple M3 Pro, native 3840×2160, Frontier Expanse / Bastion / Standard / fortified scripted player, real qwen2.5:7b. No fixture resets or synchronous PNG captures. No concurrent build or stress test. Process exited 0.

The computer destroyed the player core at 546.75 game seconds / 546.92 wall seconds. The actual debrief restart button created a fresh live match. This case therefore did not reproduce the previous late-game timeout. It does not prove every map or tactical choice is stall-free.

59 requests, 164 applied decisions, zero failures, three obsolete cancellations and 90 rejected orders were recorded. While inference was pending, simulation advanced at 0.999 real time. Reply application averaged 0.20 ms (max 1.73 ms), but rendering cadence was poor: full P95 39.93 ms, inference-pending P95 41.59 ms versus idle 16.91 ms. 2649 of 2650 intervals above 33 ms began with inference pending. Average game-process CPU was 0.543 cores. This supports testing inference contention rather than treating reply-application CPU as the cause; it is not an isolated GPU attribution.

All sampled frames were focused. Peak mobile population was 53. Resident samples peaked at 328.75 MB, managed at 24.73 MB; these sparse samples are not a leak proof. Player mining stopped at 8800 earned and empty miners remained near the depleted home field while the opponent expanded. The opponent subsequently won; that observation alone is not a diagnosed mining bug or balance acceptance.

A same-source, same-map, same-faction and same-policy 1.5B control is the next comparison. Full M1/M4 hybrid acceptance remains open, especially performance under local inference and other focus-map coverage. Raw evidence: `hybrid-frontier-7b.log`.

## Completed small-model control

The qwen2.5:1.5b control on the same source/configuration also ended with the computer destroying the player core: 551.22 game seconds / 551.30 wall seconds. Debrief restart passed and the process exited 0. There were 156 requests, 576 applied decisions, zero failures, one obsolete cancellation and 162 rejected orders. Request acceptance counts do not measure tactical quality.

Full P95 was 16.97 ms across 33,065 intervals; inference-pending P95 17.01 ms (21,029 frames, no interval above 33 ms), idle P95 16.90 ms. Two idle intervals exceeded 33 ms, with maximum 100.75 ms. Inference real-time ratio was 0.996. The last 64 completed requests had median latency 3.22 s, P95 3.90 s. Both games had similar peak mobile counts (53 vs 52), but their actual economies and actions differed; this is a matched setup, not identical frame-by-frame workload or an intelligence benchmark.

These results support starting with a small local model on this Mac, keeping rules-only available and retaining larger models as an explicit choice. A model-selector tooltip now explains this tradeoff without changing saved choices or disabling hybrid behavior. This does not certify all models, machines or dense sustained loads. Broader art, balance and exact-package acceptance remain open.

Evidence: `hybrid-frontier-small.log`; both logs report all frames focused and quiet live audio. No screenshot saving or concurrent build/stress task ran during either match.
