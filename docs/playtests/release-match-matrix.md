# Current-package full skirmish matrix

Package built UTC: 2026-09-09T20:12:38.501715+00:00

The exported macOS binary ran three scripted player policies across three maps, both factions and all three difficulties. Ordinary starting resources, paid building/recruitment APIs, local rules, 30 Hz simulation, 900-second per-match limit. No GUI, rendering, sound, model inference or human input. Starting states and policies are deterministic; these are coverage cases, not independent statistical trials.

| Scripted policy | Difficulty | Finished | Player wins | Game seconds |
|---|---|---:|---:|---:|
| Advance | Relaxed | 6/6 | 6/6 | 198–215 |
| Advance | Standard | 6/6 | 1/6 | 250–389 |
| Advance | Veteran | 6/6 | 1/6 | 246–601 |
| Defend | Relaxed | 6/6 | 6/6 | 198–215 |
| Defend | Standard | 6/6 | 1/6 | 286–502 |
| Defend | Veteran | 6/6 | 1/6 | 246–810 |
| Siege + support | Relaxed | 6/6 | 6/6 | 194–216 |
| Siege + support | Standard | 6/6 | 1/6 | 224–487 |
| Siege + support | Veteran | 6/6 | 2/6 | 200–408 |

All 54 cases ended through command-core destruction. Per-tick checks rejected negative team credits and reserved population exceeding the cap; no such failure occurred. These cases found no timeout, but do not establish absence of stalemates for other player choices.

Standard/Veteran outcomes are not strictly ordered across deterministic policies. Do not treat scripted win proportions as a human difficulty curve, or retune costs from this matrix alone. The Relaxed cases consistently provide an easier opponent to these policies.

Next uncovered acceptance step: an uninterrupted native match with the actual _Process accumulator, live HUD/audio, normal renderer and no periodic fixture resets, including final debrief and restart. Current matrix does not close that gate. Model concurrency, subjective balance and distribution acceptance remain open.
