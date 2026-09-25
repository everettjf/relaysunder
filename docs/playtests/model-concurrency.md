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

**Stable 60 fps during local 7B model inference is therefore not established**: P95 is about 34.5 ms
in both runs. The offline dense fixture without a model met the same threshold with no ordinary
interval above 33.3 ms, and the controlled comparison below shows a small local model meeting it
too, so the failure is specific to the larger local model running alongside the game.

## Controlled comparison: no model, a 1.5B model and a 7B model

The same command on the same map (Frontier Expanse), faction (Bastion), scripted policy
(combined-arms), Standard difficulty, 3840 × 2160, live audio, real-time `_Process` and a focused
window. The only difference is which model, if any, serves decisions. `ps` and `top` are blocked
in this environment, so process CPU is read from the process's own `TotalProcessorTime`.

| Configuration | Match end | Game s | Frames | Median | P95 | Frames over 33.3 ms | Request latency median | Requests | Applied | Game CPU, average cores |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| No model (rules only) | computer wins | 255.69 | 15,337 | 16.66 | 17.04 | 3 | — | 0 | 0 | 0.528 |
| qwen2.5:1.5b | computer wins | 295.28 | 17,704 | 16.67 | 16.99 | 6 | 1.9 s | 95 | 325 | 0.478 |
| qwen2.5:7b | computer wins | 253.83 | 14,728 | 16.65 | 31.76 | 558 | 7.0 s | 28 | 104 | 0.501 |

The rules-only and 7B rows are nearly the same match length (255.69 s against 253.83 s) with almost
the same peak living count (58 against 57), so they are closely comparable. Three other completed
7B runs of the identical configuration measured P95 34.19–34.58 ms with 1,405–1,454 slow frames over
23,660–26,847 frames, and one further 7B run stalled at the 900-second cap (below).

This resolves the question the previous section left open:

- The 1.5B run exercises the **same in-game model path more heavily** than the 7B runs — 95 requests
  and 325 applied decisions against 28 and 104, 21.6 ms of total reply application, 2.35 ms worst
  case — and shows **no frame tail at all** (P95 16.99 ms, six slow frames in 17,704, against 558 in
  14,728 for 7B). In-game model bookkeeping therefore cannot explain the tail.
- The game process used 0.478–0.528 cores in all three configurations, including the completed 7B
  run at 0.501: the same CPU with no model, a small model and a large model. The game is not doing
  more work; frames are waiting.
- The tail tracks the cost of local inference itself. A 1.5B model on this machine is
  indistinguishable from no model; a 7B model is not.

Contention for shared machine resources — the `ollama` process competing for CPU, GPU and memory
bandwidth with Metal rendering — remains the consistent explanation, now supported by a control
that changes model size while holding the game path fixed and by process CPU that does not move.
It is still not a GPU counter or a scheduler trace: no permitted sampling path for those was found
in this environment. Peak living units were 58, 51 and 57 across the three configurations, so
match density is not the difference.

## Reproduced hybrid stall

One of five 7B runs on this configuration reached the audit's 900-second limit instead of finishing. At the cap both command cores were at full health (1500/1500), two scripted player
artillery sat at (76, 37) with advance orders toward the enemy core at (85, 36) — about nine tiles
away, outside their 6.5-tile range — with enemy structures blocking the approach, and the
computer's harvesters reported no reachable ore. The rules-only and 1.5B runs completed the
identical configuration. This is the same class of failure recorded for the earlier Tidal/Veil
case and is not fixed by this round; it is a scripted-player and AI-strategy observation, not human
play. The audit now prints its pacing and CPU telemetry before aborting on a timeout, so a stalled
run no longer loses its evidence.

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

- Automated scripted matches on one Apple M3 Pro with two models, one map, one faction and one
  policy. Not human play, not balance evidence, not Windows, not Intel, not a release package.
- No profiler, GPU counter, power measurement or per-process CPU sampler was available: `ps` and
  `top` are blocked in this environment. The contention explanation rests on controls that change
  model size while holding the game path fixed, plus in-process CPU that does not move.
- The 7B game-CPU figure comes from a completed run, but only one completed 7B run was captured with
  CPU accounting; the three earlier completed 7B runs predate that instrumentation.
- The audit cannot distinguish a dropped presented frame from a late `FramePostDraw` callback;
  intervals are engine callbacks, not display presentation timestamps.
- Model latency (6.7–13.4 s for 7B, 1.9 s for 1.5B) dominates the match, so these results are
  specific to local models on this machine; a remote provider would change the balance between
  waiting and rendering.

## Next

- Repeat the three-way control on Iron Corridor and Tempest Coast and with the Veil faction to
  check whether the 7B tail and the 1.5B null result hold across maps.
- Establish why one of five 7B runs reached the 900-second cap while rules-only and 1.5B finished;
  the scripted player's stalled artillery approach is the concrete lead.
- Decide whether the single-request design should change; nothing measured here shows a game-side
  need for concurrent requests, only for lower local inference contention.
- If a permitted GPU/CPU sampling path becomes available, confirm the contention explanation
  directly instead of by controls.

Raw evidence: `playtests/model-concurrency-run1.log` and `playtests/model-concurrency-run2.log`
(the first two 7B matches); `playtests/model-pacing-rules.log`,
`playtests/model-pacing-qwen2.5-1.5b.log`, `playtests/model-pacing-qwen2.5-7b-stalled.log` and
`playtests/model-pacing-qwen2.5-7b-repeat.log` for the controlled comparison. The only error lines
are the sandbox-blocked `user://logs` writes; the stalled run ends with the audit's explicit
`Native full-match timeout`. No art, saved user state or distribution package changed.
