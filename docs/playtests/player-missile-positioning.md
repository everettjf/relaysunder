# Player Tactical missile positioning

Previously automatic battery repositioning was restricted to computer team 1. Player Rules batteries acquired visible targets in range, but did not advance toward visible distant structures after rally/idle. Tactical player batteries now share the existing observed-target positioning routine; Basic player batteries remain stationary. Computer enable/time restrictions remain on computer batteries. Existing standing-order guards and manual locks retain priority.

Positioning only uses currently visible hostile structures and explored routes, rejects observed enemy weapon coverage, advances at most four tiles per plan with a three-second planning interval, and preserves the existing stand-off constraints. It is a local heuristic, not guaranteed safety. No hidden structure reveal or damage/economy change.

Build passed with zero warnings/errors. Full simulation suite: TESTS_OK 556 (`player-missile-positioning-tests.log`, exit 0). Four added checks cover player Tactical unexplored-route refusal, observed-target advance while computer is disabled, indefinite manual hold priority, and Basic stationary behavior. Existing computer positioning and stand-off damage checks also pass.

Six ordinary-economy siege-policy Standard matches all finish (`player-missile-positioning-skirmishes.log`, exit 0):

| Map | Player faction | Seconds | Winner | Player launches |
| --- | --- | ---: | --- | ---: |
| Ashen Crossing | Bastion | 361 | Computer | 11 |
| Ashen Crossing | Veil | 456 | Computer | 9 |
| Split Basin | Bastion | 307 | Computer | 0 |
| Split Basin | Veil | 277 | Computer | 0 |
| Tidal Reach | Bastion | 402 | Player | 19 |
| Tidal Reach | Veil | 402 | Computer | 13 |

The previously unfinished Ashen/Bastion case now ends at 361 seconds in computer victory; this is a changed outcome, not evidence that the new behavior improves survival. Tidal/Bastion fires 19 missiles rather than eight and wins. No computer missiles are produced. Short-match pacing and counterplay still need balancing. Manual player choice remains available through Basic/hold/orders. Native visual/input validation and export refresh were not performed for this change.
