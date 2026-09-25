# Computer support funding and targeting

September 9, 2026. New ComputerSupport policy uses current vision and ordinary resources. An operational, fully powered factory, two harvesters or queued replacements, completed refinery, ready support cooldown and difficulty timing are required. Four ready armed mobile units justify reserving $650 against routine ground/drone purchases and expansion, unless a visible base raid or unfulfilled naval/missile technology takes priority. Initial infrastructure and urgent air-defense purchases retain precedence. Successful casts cost the normal $400; reserve ends immediately on cooldown or target loss. No new persistent state or save format. Veil prioritizes visible generators, Bastion visible cores.

## Same 18-match workload before and after

Scripted siege player with support enabled, ordinary opening resources, three maps and three difficulties, both player factions. No model/human input. All 18 finished (194–487 seconds); nonnegative credits and reserved population cap checked each tick. Computer support usage increased from 0 to 3 casts across three Standard matches. Split Basin against Bastion included ten seconds of actual player-generator blackout. Relaxed games ended before their 240-second support gate. Veteran still cast none in this workload; spending pressure and base defense remain constraints.

| Difficulty | Map | Player faction | Seconds | Winner | Computer casts |
|---|---|---|---:|---|---:|
| Relaxed | Ashen Crossing | Bastion | 216 | Player | 0 |
| Relaxed | Ashen Crossing | Veil | 203 | Player | 0 |
| Relaxed | Split Basin | Bastion | 204 | Player | 0 |
| Relaxed | Split Basin | Veil | 194 | Player | 0 |
| Relaxed | Tidal Reach | Bastion | 203 | Player | 0 |
| Relaxed | Tidal Reach | Veil | 204 | Player | 0 |
| Standard | Ashen Crossing | Bastion | 381 | Computer | 0 |
| Standard | Ashen Crossing | Veil | 295 | Computer | 0 |
| Standard | Split Basin | Bastion | 306 | Computer | 1 |
| Standard | Split Basin | Veil | 224 | Computer | 1 |
| Standard | Tidal Reach | Bastion | 359 | Player | 0 |
| Standard | Tidal Reach | Veil | 487 | Computer | 1 |
| Veteran | Ashen Crossing | Bastion | 252 | Player | 0 |
| Veteran | Ashen Crossing | Veil | 288 | Computer | 0 |
| Veteran | Split Basin | Bastion | 200 | Computer | 0 |
| Veteran | Split Basin | Veil | 309 | Computer | 0 |
| Veteran | Tidal Reach | Bastion | 328 | Player | 0 |
| Veteran | Tidal Reach | Veil | 408 | Computer | 0 |

Logs: support-budget-skirmishes.log; baseline: support-grid-skirmishes.log. This is scenario evidence, not a human win-rate estimate or final faction balance certification.

An initial regression fixture expected a cast at $650 while its first Drone bay was missing; the director correctly spent $300 on infrastructure first. The cast fixture now includes established air infrastructure, and a separate assertion preserves initial-infrastructure priority. This was a test setup correction, not a change to that priority. Full regression result and final package verification are recorded below.

Full suite: 591 checks passed; build had zero warnings/errors. New Mac app built 2026-09-09T16:30:16.948938+00:00. Independent extraction exited 0, passing all 591 standalone checks, actual UI lifecycle/camera/minimap audit, signature, checksum and archive integrity. SHA256: b7ba61c32e11c92d3128f41df876891467a4da49a2fdd8a470d2b315fdfbf56e. Evidence: support-budget-macos-archive.log and support-budget-standalone-*.log. Ad-hoc development build; release gates remain open.
