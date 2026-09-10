# Mining baseline

Command: `Godot --headless --path . -- --mining-benchmark` (2026-09-08). Eight scenarios, 300 simulated seconds each at 30 ticks/second. Real legal refinery/power construction from starting funds; nearest legal refinery site to the home ore, one starting miner or a second normally queued miner. No opponent attacks or model decisions. Existing guards and map terrain remain.

| Map | Side | Miners | Income at 60s | Income at 120s | Income at 300s | Startup payback (s) |
|---|---:|---:|---:|---:|---:|---:|
| Ashen Crossing | 0 | 1 | 2880 | 6240 | 8800 | 16.97 |
| Ashen Crossing | 0 | 2 | 4800 | 8320 | 10240 | 22.57 |
| Ashen Crossing | 1 | 1 | 2880 | 6240 | 8000 | 16.97 |
| Ashen Crossing | 1 | 2 | 4800 | 8000 | 8000 | 22.57 |
| Split Basin | 0 | 1 | 2880 | 6240 | 8000 | 17.93 |
| Split Basin | 0 | 2 | 4960 | 8000 | 8000 | 23.53 |
| Split Basin | 1 | 1 | 2880 | 6240 | 8000 | 16.97 |
| Split Basin | 1 | 2 | 4800 | 8000 | 8000 | 22.57 |

Startup payback includes refinery + power ($450), plus the queued second miner when present ($700 total); the starting miner is free. It is not the incremental payback of the extra miner. First deliveries occur at 12 simulated seconds in these fixtures.

Interpretation: production buildings can be the bottleneck rather than income. The second minute of single-miner income is $3,360, approximately fifteen $220 tanks worth, although one factory cannot produce that many in a minute. Two miners often exhaust the home $8,000 deposit by 120 seconds. Ashen Crossing side 0 subsequently accesses another deposit, so later cumulative income is not a home-deposit-only measurement. This warrants examining mining cycle speed, expansion visibility and side symmetry before changing unit prices.

These results are a close-refinery baseline, not a normal opening replay, player win rate, or source-project comparison. Economy coefficients have not yet changed. Evidence: `playtests/mining-benchmark.log`.

## First tuning pass: 2.4-second extraction batches

Changed `Content.MiningBatchSeconds` from the previous hardcoded 0.7 seconds to 2.4 seconds. Batch value (40), cargo (160), unit prices and build times are unchanged. The approximate sustained collection ceiling is $1,000 per minute per miner before travel/obstruction; discrete 160-credit deliveries can make individual minute samples higher or lower.

| Measure | Before | After |
|---|---:|---:|
| One miner, income by 60s | $2,880 | $800–960 |
| Two miners, income by 60s | $4,800–4,960 | $1,280–1,440 |
| One miner, income by 120s | $6,240 | $1,920 |
| Two miners, income by 120s | $8,000–8,320 | $3,360–3,520 |
| One miner, income by 300s | $8,000–8,800 | $4,800 |
| Initial infrastructure payback, one miner | 16.97–17.93s | 29.10–31.03s |
| Initial infrastructure payback, two miners | 22.57–23.53s | 38.83–40.77s |

This preserves early development while delaying deposit exhaustion. Two miners provide roughly $2,000/minute before travel: a tank factory alone can consume roughly $1,015/minute (220 credits / 13 seconds), leaving less room for parallel infantry, tech, repairs and defenses than before. This is an economic hypothesis, not a verified human difficulty target.

Build passed without warnings/errors and all 347 existing self-tests passed. Six defended-player local-rule simulations still reached core destruction (179–297s), so the basic opponent remains functional. These fixtures do not include a player ground army or model decisions. Logs: `playtests/mining-tuned.log`, `mining-tuned-tests.log`, `mining-tuned-progression.log`. The distribution archive still uses the previous mining cadence.
