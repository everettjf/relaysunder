# Native model concurrency and match pacing — 2026-09-10

## Scope

One complete real-time match per run on **Frontier Expanse** (96 × 72, the largest land map),
Bastion, Standard difficulty, the scripted `combined-arms` player policy, and live
`qwen2.5:7b` served by local Ollama. Native fullscreen 3840 × 2160, ordinary `_Process` with a
measured wall delta and the 30 Hz accumulator, quiet live audio, real debrief replay at the end.
No capture directory was passed, so no screenshots were taken and frame timing excludes capture
cost.

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- \
  --native-match-audit --audit-model=qwen2.5:7b --audit-map=frontier \
  --audit-faction=bastion --audit-policy=combined-arms
```

This is two automated matches on one Apple M3 Pro, not human play, not balance evidence, and not
other hardware. The two runs ended differently (computer win, then player win), which is exactly
why the outcome is not used for any balance claim here.

## Model concurrency: the game keeps running during inference

Requests are serialized by the single `pending` slot, so there is never more than one model
request in flight; `maxBatchUnits` is the number of units inside one request, not concurrent
requests. The audit now records the game time that advances while a request is pending.

| Run | Frames with a request in flight | Game seconds during inference | Wall seconds during inference | Real-time ratio |
|---|---:|---:|---:|---:|
| 1 | 23,182 of 26,847 | 411.61 | 412.05 | 0.999 |
| 2 | 20,499 of 24,173 | 370.22 | 370.38 | 1.000 |

The wall-delta simulation advanced one game-second per wall-second for the whole 6–7 minutes of
inference. A local 7B model is therefore concurrent with gameplay: it does not pause, throttle or
stall the simulation loop.

| Run | Game s | Wall s | Frames | Requests | Applied | Failed | Cancelled | Rejected | Batch max | Request latency median / P95 / max |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| 1 | 473.21 | 473.34 | 26,847 | 51 | 169 | 0 | 2 | 56 | 8 | 8.18 / 13.35 / 13.98 s |
| 2 | 431.68 | 431.84 | 24,173 | 48 | 161 | 0 | 2 | 48 | 8 | 6.67 / 13.35 / 13.55 s |

No model failures occurred in either match, and both ended with a successful real debrief replay.
Roughly 86% of all frames had a request in flight, so the match is dominated by waiting on the
model rather than by idle time.

## Frame pacing: the tail is not game bookkeeping

| Run | All frames | While a request was in flight | While idle |
|---|---|---|---|
| 1 | median 16.65, P95 34.19, max 93.11 ms | median 16.64, P95 35.15, max 61.44 | median 16.66, P95 16.89, max 93.11 |
| 2 | median 16.66, P95 34.58, max 86.26 ms, 1454 over 33.3 ms, 35 over 50 ms | median 16.65, P95 35.49, max 54.53, 1453 over 33.3 ms | median 16.67, P95 16.89, max 86.26, 1 over 33.3 ms |

Both runs hold a 16.65–16.67 ms median, and both show a P95 near 34.5 ms. In run 2, **1,453 of
the 1,454 slow frames occurred while a model request was in flight**; the single worst frame of
the match (86.26 ms) was an idle frame. Six percent of frames missed two vsync intervals while
inference was running, against one frame in 3,674 when it was not.

The obvious in-game explanation does not hold: applying a model reply — including the pathfinding
its orders trigger — cost **9.2 ms in total across 46 replies, 0.20 ms mean and 2.20 ms
maximum**. Reply application is not the cause of the tail.

The remaining correlation is with the local inference process itself. `ollama` runs on the same
machine and uses the same GPU that Metal rendering uses, so CPU/GPU contention from generation is
the consistent explanation. This is an inference, not a measurement: no GPU counter, CPU profile
or scheduler trace was captured, and the audit cannot separate OS scheduling noise from
contention. What is measured is that the game's own per-frame model work is negligible and that
the slow frames cluster exactly where a local request is generating.

**Stable 60 fps during local model inference is therefore not established**: P95 is about 34.5 ms
in both runs. The offline dense fixture without a model met the same threshold with no ordinary
interval above 33.3 ms, so this is specific to running a local model alongside the game.

## Memory

Run 2 sampled resident memory every 30 game seconds: 342.2 MB at 30 s, 338.2 at 120 s, 287.0 at
210 s, 291.1 at 300 s and 280.0 at 390 s, with the peak sampled value equal to the first sample.
Managed heap stayed between 8.5 and 13.8 MB. Run 1 went 210.6 → 227.2 MB resident, peaking at
12.9 MB managed. Over 6–8 minutes of live-model play neither run shows sampled memory growth.
These are sparse 30-second samples, not a leak proof or a peak GPU-memory measurement, and the two
runs have very different baselines because the machine's memory state differed.

## Window focus

Run 2 held focus for all 24,173 frames and run 1 for all 26,847 frames. The earlier
`dense-endurance` finding that an unfocused window changes the pacing regime therefore does not
apply to either of these matches; the numbers above are focused-window numbers. The audit now
prints the focus fraction with every run so this can always be checked.

## Limits

- Two automated scripted matches on one Apple M3 Pro with one model, one map, one faction and one
  policy. Not human play, not balance evidence, not Windows, not Intel, not a release package.
- No profiler, GPU counter or power measurement was used; the contention explanation is inferred
  from the correlation and from the negligible in-game apply cost.
- The audit cannot distinguish a dropped presented frame from a late `FramePostDraw` callback;
  intervals are engine callbacks, not display presentation timestamps.
- Model latency (6.7–13.4 s) dominates the match, so these results are specific to a local 7B
  model on this machine; a remote provider or a smaller model would change the balance between
  waiting and rendering.

## Next

- Separate game cost from local-inference contention by repeating with the OpenAI-compatible
  remote provider path, or by sampling CPU/GPU utilisation during a run.
- Repeat on Iron Corridor and Tempest Coast and with the Veil faction to check whether the P95
  tail persists across maps.
- Decide whether the single-request design should change; nothing measured here shows a game-side
  need for concurrent requests, only for lower local inference contention.

Raw evidence: `playtests/model-concurrency-run1.log` and `playtests/model-concurrency-run2.log`.
Both exited cleanly with `NATIVE_MATCH_REPLAY_OK`; the only error lines are the sandbox-blocked
`user://logs` writes. No gameplay, art, saved user state or distribution package changed during
this measurement.
