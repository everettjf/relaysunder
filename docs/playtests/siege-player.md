# Siege player ordinary-economy benchmark

Added opt-in `--siege-player` (includes defensive behavior). From 180 seconds, with a factory, two harvesters and a visible hostile building, the player policy saves 550 credits for one Atlas; essential planned building costs remain reserved. It buys through the normal factory queue. No grant, direct spawn or combat-rule change. Missile launches are recorded from unique live cruise-shell records after each simulation tick.

Build passed with zero warnings/errors; six Standard scenarios executed, exit 0. One scenario did not finish by the 900-second benchmark limit.

| Map | Player faction | Seconds | Outcome | Player missile launches |
| --- | --- | ---: | --- | ---: |
| Ashen Crossing | Bastion | 900 | Unfinished | 15 |
| Ashen Crossing | Veil | 370 | Computer | 7 |
| Split Basin | Bastion | 307 | Computer | 0 |
| Split Basin | Veil | 277 | Computer | 0 |
| Tidal Reach | Bastion | 357 | Player | 8 |
| Tidal Reach | Veil | 402 | Computer | 13 |

Four games now include real cruise-missile launches from normally produced player units. All computer launch counts remain zero. In unfinished Ashen/Bastion, the computer has a ready Aegis at the end, but this run did not record interception counts, so actual successful interception is unproven. The surviving player Atlas is at approximately (3.33,13.95), Rules hold, Missile battery: awaiting targets in range, with no path.

This improves coverage of ordinary procurement and firing, but exposes missing forward scouting/battery repositioning in the scripted policy. The incomplete game remains a failed completion outcome; the benchmark marker only indicates that all scenarios ran. The two short Split Basin losses still have no missiles. No claim of balanced missiles, full naval/air integration, human playability or release readiness follows. Next inspect observation-driven battery advances without granting hidden target knowledge. Raw evidence: `siege-player-skirmishes.log`.
