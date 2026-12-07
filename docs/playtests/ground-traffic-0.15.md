# Ground traffic in the 0.15 macOS preview

The original vehicle movement distinguishes a parked obstacle that should make room from a moving obstruction that
clears as traffic advances. Orbiraze keeps an advancing column on its existing route while it waits for space.
A parked hull can yield when its own movement and combat state allow it. [EA Red Alert `Drive`, 0dc09bb](https://github.com/electronicarts/CnC_Red_Alert/blob/0dc09bb1d6188d1ec79ab4765b22a48b75ffee32/CODE/DRIVE.CPP#L1079-L1130)

The 30 Hz offline audit runs each scenario twice and compares the final world hashes. It counts passage after a
unit clears the far side of the throat, and arrival when the unit stops within 0.45 cells of the original goal.
The stall count is the longest interval without at least 0.12 cells of progress toward the goal before passage.
A detour that first leads away from the goal can count toward that interval.

| Scenario | 0.14 arrivals in 40 s | 0.15 passage | 0.15 arrivals in 40 s | 0.15 longest interval |
| --- | ---: | ---: | ---: | ---: |
| Following a slower vehicle | 1/3 | 3/3 | 3/3 | 10 ticks |
| Two parked friendly vehicles | 0/3 | 3/3 | 3/3 | 11 ticks |
| Opposing traffic | 2/2 | 2/2 | 2/2 | 43 ticks |
| 0.14 imported bridge | 1/4 | 4/4 | 1/4 | 10 ticks |
| Mixed vehicles and infantry | 1/4 | 4/4 | 3/4 | 10 ticks |
| 64-unit burst | 4/64 | 20/64 | 12/64 | 1,199 ticks |

The bridge regression also recorded three explicit move commands and 21 world hashes over 600 ticks. Two separate
recordings matched and the serialized replay passed `--replay-verify`. A paid tank cleared a factory's only
open exit after the parked artillery moved aside. A manually assigned harvester delivered 320 credits with a
parked tank and opposing traffic in its work area.

The 64-unit run reduced path computations from 1,876 to 102. The 0.14 simulation-step P99 was 10.79–11.74 ms
over two runs. On 0.15 the ordinary path budget kept the P99 near 2 ms while deferred requests reached a seven-tick
P99 bucket and six-tick observed maximum. This is a controlled headless simulation on Apple silicon.

The comparison also tested the Zero Hour approach of limiting per-step work by cells examined. On this workload
the 500-cell and 1,500-cell caps raised the deferred-request P99 bucket to 19 and 9 ticks, respectively. The
production scheduler retains the existing request-count budget. The experimental cap is available only to the
diagnostic build. [EA Zero Hour `processPathfindQueue`, 0a05454](https://github.com/electronicarts/CnC_Generals_Zero_Hour/blob/0a05454d8574207440a5fb15241b98ad0b435590/GeneralsMD/Code/GameEngine/Source/GameLogic/AI/AIPathfind.cpp#L5919-L5940)

Run the audit with `--ground-traffic-audit`. The replay and raw timing logs go under the local build cache.
