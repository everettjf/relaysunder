# Tactical scout anti-air routing

Tactical rule-controlled Wisp reconnaissance now finds an air route around currently visible, ready, enabled hostile weapons capable of targeting air. A 0.6-tile margin surrounds weapon range. Direct safe routes remain one segment; otherwise a bounded cardinal-grid BFS finds a detour. Segment checks prevent crossing coverage between waypoints. A scout already within coverage may move outward, with a positive outward direction constraint. Unreachable destinations are skipped. Active local scout routes are reconsidered every 1.2 simulation seconds; if no route remains, the unit holds. Basic and explicit player/model scout missions retain their existing behavior.

Uses current observed enemies only; no hidden-unit queries influence routing. This is conservative coverage avoidance: it does not model cooldown windows or provide protection against newly appearing/moving threats. Loss of visibility can remove a threat from the next plan; persistent intelligence memory is not implemented here.

Build passed with zero warnings/errors. TESTS_OK 564 (`scout-routing-tests.log`, exit 0), including five new checks for hidden-threat exclusion, segment-by-segment detour, covered destination refusal, disabled-defense direct route, and outward escape. Existing manual/model priority and scout save checks pass.

Six siege-policy Standard matches all end in computer victory (`scout-routing-skirmishes.log`, exit 0):

| Map | Player faction | Seconds | Player Wisps produced/alive | Player missile launches |
| --- | --- | ---: | --- | ---: |
| Ashen Crossing | Bastion | 409 | 1/1 | 19 |
| Ashen Crossing | Veil | 252 | 1/1 | 5 |
| Split Basin | Bastion | 250 | 1/1 | 0 |
| Split Basin | Veil | 518 | 2/1 | 32 |
| Tidal Reach | Bastion | 390 | 3/1 | 7 |
| Tidal Reach | Veil | 568 | 3/0 | 27 |

Tidal/Bastion scout production falls from eight in 511 seconds to three in 390 seconds; four other cases have one or two scouts. This supports improved avoidance in some matchups, but changed durations and strategies preclude attributing every casualty to routing. Tidal/Veil still loses all three scouts. All-computer victories indicate this policy/game combination still needs balance work; survival is not a win guarantee. Native flight-path inspection, large-swarm performance and export refresh remain outstanding.
