# Missile procurement observations

Six Standard matches completed with the same results/durations as the preceding difficulty matrix. Build passed without warnings/errors; benchmark exit 0. Added read-only observations every three simulation seconds from time 240, before scripted player commands. Ordinary match resources and behavior are unchanged.

| Map | Player faction | Late samples | Visible enemy building | Missile reserve = 900 | Credits >= 900 | Visible base raid |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Ashen Crossing | Bastion | 36 | 23 | 23 | 0 | 0 |
| Ashen Crossing | Veil | 11 | 7 | 7 | 0 | 0 |
| Split Basin | Bastion | 0 | 0 | 0 | 0 | 0 |
| Split Basin | Veil | 0 | 0 | 0 | 0 | 0 |
| Tidal Reach | Bastion | 7 | 7 | 0 | 0 | 7 |
| Tidal Reach | Veil | 23 | 16 | 13 | 0 | 0 |

The computer reserves 900 credits (550 purchase plus 350 retained funds) for a missile carrier in three games, but no late observation finds it at that affordability threshold. Both Split Basin games end before missile planning starts. In Tidal/Bastion, all seven late observations detect a base raid, consistent with the technology budget being released for survival.

These samples narrow the issue: missile planning is not simply absent. Budget windows, available income and short match duration matter. Sampling is not a complete transaction trace and can miss spending between observations; it does not prove exactly which purchase prevents affordability. The budget amount identifies the missile branch with current prices (naval reserves are 750/730), not a future-proof general telemetry API.

No balance numbers changed. Before tuning procurement thresholds or delaying attacks, improve player-policy coverage of defense/expansion and inspect funding over longer contested matches. Raw evidence: `missile-budget-skirmishes.log`. Scripted matches remain weaker evidence than human play, and these observations do not close late-game or release gates.
