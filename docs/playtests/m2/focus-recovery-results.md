# Focus map recovery regression

Source: working changes following 84cc748, committed with this evidence. Standard difficulty, fortified scripted player against local rules, ordinary resources, 900 game-second cap. Winner 0 is the scripted player; winner 1 is the computer. This is not a human balance or visual acceptance test.

| Map | Player faction | Game seconds | Winner | Finished |
| --- | --- | ---: | ---: | --- |
| Frontier Expanse | Bastion | 419 | 0 | True |
| Frontier Expanse | Veil | 546 | 0 | True |
| Tempest Coast | Bastion | 473 | 1 | True |
| Tempest Coast | Veil | 729 | 1 | True |
| Mesa Shelf | Bastion | 456 | 1 | True |
| Mesa Shelf | Veil | 428 | 1 | True |

All six runs ended by gameplay. The earlier Tempest Coast / Veil run hit the 900-second cap with a stalled economy; the new run ends at 729 seconds. The full rule suite passes 1,293 checks. Evidence: `focus-after-budget-recovery.log`, `../m1/relay-budget-tests.log`, and the saved coastal reproduction described in `../m1/relay-budget-recovery.md`.

Open gate: these coastal runs have not established meaningful naval participation. Wider building spacing restricts available home shoreline construction; investigate actual legal port sites before changing map/build radii. M2 and the full M1–M4 objective remain incomplete. Headless run timings are not native frame-rate measurements.
