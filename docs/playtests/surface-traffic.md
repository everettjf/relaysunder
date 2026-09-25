# Surface traffic and waypoint steering — September 10, 2026

Opposing harvest trips could reach a stable nose-to-nose equilibrium: movement toward the path and collision separation cancelled each other. Reproducing the rejected coastal ore/refinery geometry yielded only $320 income and one produced unit by 150 seconds. Relocating the starting ore avoided that particular layout in the preceding map checkpoint but did not repair movement.

The simulation now records units that actually moved during each tick. Friendly surface units with opposing active routes can steer to opposite sides, checking both proposed positions against their terrain layer and trying the other side when obstructed. Missions, targets, order ownership and manual locks are preserved. Stationary units, including batteries that stopped to fire despite retaining an advance path, do not qualify as moving traffic. Aircraft retain their existing formation and overflight behavior.

Passing exposed a second problem: both vehicles could circle a shared intermediate path point while trying to get within the original 0.08-tile tolerance. Surface intermediate nodes now accept a 0.42-tile radius, entirely within the node's cell. Final destinations and aircraft retain 0.08-tile precision. Every movement and avoidance displacement still checks legal land/water positions. Movement intent is transient, rebuilt per tick, and requires no save-format change.

## Evidence

- The focused suite has 19 checks: opposing manual tank/harvester/ship trips, with and without a rock detour; actual arrivals and preserved destinations/ownership; two batteries firing without spurious lateral traffic steering; the original mining geometry with open, northern-rock and southern-rock approaches; continuous legal-terrain checks and preserved manual mining assignments.
- Original-layout mining now delivers $4000 by 150 seconds in the open and southern-rock cases, and $4160 in the northern-rock case. All produce 23 units. This is ordinary mining and paid production, not injected credits.
- Full standalone verification reaches 750 checks. The intermediate 744-check run and focused additions are retained; the final complete suite is also rerun inside the exported archive.
- Native 3840 × 2160 captures at 30, 32, 34, 60 and 150 simulated seconds verify the original geometry, ongoing cargo cycles and manual ownership. An observer-only visibility overlay exposes the enemy mining sector for inspection; it adds no entities or resources and does not alter the opponent's own vision. This is a rendering/behavior inspection, not a sustained performance benchmark.

See `surface-traffic-before.log`, `surface-traffic-focused.log`, `surface-traffic-native.log`, `mining-traffic-30.png`, `mining-traffic-34.png` and `mining-traffic-150.png`.

## Full-match effects and remaining work

A miners-only candidate fixed income but exposed tank and ship traffic lockups: both Tidal diagnostic cases reached the 900-second cap. Generalized passing with strict center-point following also failed to resolve whole battles. These candidate logs are retained in `mining-only-traffic-matches.log` and `surface-traffic-strict-waypoints-matches.log`; neither candidate was packaged.

With passing and intermediate waypoint steering together, all six Standard fortified-combined-arms cases ended by core destruction:

| Map | Player faction | Seconds | Winner |
| --- | --- | ---: | --- |
| Ashen Crossing | Bastion | 297 | Computer |
| Ashen Crossing | Veil | 276 | Computer |
| Split Basin | Bastion | 297 | Computer |
| Split Basin | Veil | 276 | Computer |
| Tidal Reach | Bastion | 277 | Computer |
| Tidal Reach | Veil | 374 | Computer |

These results are functional completion evidence, not balance acceptance. The fixed scripted player loses all six and the battles are shorter than the preceding checkpoint. Human-play pacing, opponent aggression, expansion recovery and visual crowd overlap remain release work. Passing is local avoidance for opposing moving allies; it is not a complete formation/pathfinding redesign or a guarantee that every arbitrary crowd configuration resolves.

The local macOS development package is independently extracted and checked for checksum/CRC, signature, 750 standalone rules, UI/lifecycle, six guided tutorial cases, and naval combat/service/retry. The accepted identity is in `dist/BUILD.json`; results are in `surface-traffic-archive.log`. Public release gates remain incomplete.
