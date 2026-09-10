# Tactical scout patrol

Tactical Wisp scouts now revisit public sectors that are explored but no longer visible once no uncharted unreserved destination is available. Patrol order rotates through the public site list from the preceding destination, avoids sectors assigned to other scouts and retains an active route. It does not query hostile positions. Basic exploration-complete behavior and explicit player/model mission priority remain unchanged.

Build passed with zero warnings/errors. Full suite: TESTS_OK 559, exit 0 (`scout-patrol-tests.log`). Added checks for Tactical visibility-refresh patrol, no revision churn en route, and save restoration of the destination. Existing basic exploration, split destinations and explicit player/model priority checks pass.

Six siege-policy Standard skirmishes all finish (exit 0):

| Map | Player faction | Seconds | Winner | Player missile launches |
| --- | --- | ---: | --- | ---: |
| Ashen Crossing | Bastion | 361 | Computer | 11 |
| Ashen Crossing | Veil | 456 | Computer | 9 |
| Split Basin | Bastion | 283 | Computer | 0 |
| Split Basin | Veil | 288 | Computer | 0 |
| Tidal Reach | Bastion | 302 | Player | 7 |
| Tidal Reach | Veil | 303 | Computer | 5 |

Raw match evidence: `scout-patrol-skirmishes.log`. This player policy does not yet procure Wisp scouts, so full matches exercise computer scouts and player missile operations rather than a complete player Wisp–Atlas cooperation policy. Isolated rules tests cover player patrol. Outcomes are not proof of improved balance; several matches become shorter. Native patrol readability, sustained scouting under air-defense pressure and player coordinated siege remain to verify. Exports predate these changes.
