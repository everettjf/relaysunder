# Playable swarm capacity — 2026-09-09

Normal per-team capacity increased from 24 to 64 mobile units, including queued production. Standard and Veteran computer army targets now use that same capacity; Relaxed retains its 12-unit strategic target. Prices, build times, income, individual rules, difficulty recruitment intervals and model scheduling are unchanged. HUD capacity and refusal messages derive from the shared constant. This is a gameplay change requiring balance work, not a cosmetic benchmark setting.

Eight new simulation checks produce 64 Hornets through paid timed production, reject a 65th order without charging, round-trip a full army through validated save serialization, release one casualty slot, reserve it for replacement production, and refund/release it on cancellation. This fixture starts with $20,000 and provided infrastructure to isolate production correctness; it does not establish natural mining economy pacing. No drones are spawned directly in this fixture.

Build passed with zero warnings/errors. All 552 simulation checks passed in `swarm-cap-tests.log`; full UI audit passed in `swarm-cap-ui.log`, including the updated population refusal explanation. Save format remains unchanged.

## Scripted-match observations

The first six-match run retained the benchmark player's obsolete 20-unit recruiting ceiling. All six computer wins are preserved in `swarm-cap-skirmishes.log`; they cannot establish symmetric-cap balance. The script was then changed to use Simulation.UnitCap for all military production. Its other economic and command policies remain unchanged.

Final results in `swarm-cap-matched-skirmishes.log`:

| Map | Player faction | Seconds | Winner |
| --- | --- | ---: | --- |
| Ashen Crossing | Bastion | 350 | Computer |
| Ashen Crossing | Veil | 273 | Computer |
| Split Basin | Bastion | 228 | Computer |
| Split Basin | Veil | 231 | Computer |
| Tidal Reach | Bastion | 261 | Player |
| Tidal Reach | Veil | 310 | Computer |

All ended through core destruction within the 900-second bound. Five computer wins warrant further difficulty/economy/counterplay inspection. The scripts still do not use all player mechanics (including naval procurement/support/relay expansion), and six deterministic runs are not a win-rate estimate. They do not establish complete human playability, natural 64-drone buildup, or the intended longer match pacing.

The new maximum permits 128 mobile units across both teams. Earlier 90-object rendering measurements do not verify that load, especially with local inference. A combined-arms maximum-capacity performance check and native full matches remain required. Current Mac/Windows archives predate this change; release readiness is not claimed.
