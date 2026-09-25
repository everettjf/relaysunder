# Scripted skirmish baseline — 2026-09-09

Six Standard-difficulty matches, three maps, both selectable player factions against the other faction. Local rules only, no model requests. Ordinary simulation starting resources, construction costs, queues, damage, fog and victory condition. Runs advance simulation at 30 ticks per simulated second without real-time waiting. This is headless diagnostic evidence, not native human play or a balance certification.

| Map | Player faction | Duration | Winner | Player / computer units produced |
| --- | --- | --- | --- | --- |
| Ashen Crossing | Bastion | 3:44 | Scripted player | 28 / 25 |
| Ashen Crossing | Veil | 3:41 | Scripted player | 26 / 22 |
| Split Basin | Bastion | 5:46 | Computer | 39 / 43 |
| Split Basin | Veil | 4:08 | Computer | 31 / 33 |
| Tidal Reach | Bastion | 5:54 | Scripted player | 41 / 39 |
| Tidal Reach | Veil | 5:34 | Scripted player | 50 / 41 |

## Findings and decisions

All six matches reached core destruction before the 900-second cap. The player script won four and the computer won two; this tiny deterministic sample is not a win-rate estimate. Map and faction choice change outcomes, but sides and strategies were not randomized.

All matches are far shorter than the 12–18 minute design target. The roster does not develop fully: no Tidebreaker is present in either side’s produced-unit history in these runs. Do not mark pacing, combined-arms progression or naval balance complete. Do not lengthen games by hiding a defeat timer or simply multiplying core health. The next pacing work should inspect base defense and reinforcement behavior, and whether technology funding and staging gates postpone sea/air options beyond realistic match duration.

The scripted player does not capture the relay, use support weapons, issue targeted micro, or recruit ships. Thus absence of player naval combat is a strategy limitation; absence of computer naval production identifies an observed gap worth investigating, not proof that all naval matches fail. This baseline intentionally does not certify expansion play.

## Reproducible strategy

Player construction prioritizes power, a refinery near known starting ore, barracks, factory, power headroom, visible-air-threat Sentinel, and a funded late Drone bay. Reserve planned construction cost before military purchases; prioritize replacement miners and factory production. Recruit rockets, rifles, one rover, two siege crawlers, tanks and a small air contingent through ordinary production APIs. At 150 seconds or later, groups of at least six healthy waiting ground units receive a player attack-move toward the public enemy core sector. No enemy-hidden troop positions are used by the script. Local unit rules and the unmodified computer director run normally.

An earlier script spent construction funds on infantry and placed its refinery poorly. Its losses are retained in skirmish-unreserved-player.log as diagnostic history; they were not used to tune game stats. The corrected script is the current baseline. No gameplay balance values were changed in this pass.

Run after building:

```sh
dotnet build --no-restore --nologo
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . -- --skirmish-benchmark
```

Evidence: skirmish-baseline.log. Source: ../../Scripts/SkirmishBenchmark.cs. Build had no compiler errors; NU1900 reports unavailable NuGet vulnerability metadata. Benchmark exited 0 with SKIRMISH_BENCHMARK_COMPLETE; no runtime error or warning in the benchmark log.

Source SHA256: `8326583d8693f780c6b69d9b5ee6c16933080d3192ce80475518df3fe51f162e`.
