# Coastal construction capacity

Large-map building clearance is 3.5 tiles, but the home construction radius was still 6.5. In the recorded mature Tempest Coast computer base, the drone bay occupied the central shoreline; the remaining legal port locations fell outside that radius. Economic savings correctly released their reserve because no legal port site existed, so increasing ship priority alone would not solve the problem.

Expanded maps now use a 9-tile home construction radius, shared by legality and the construction preview ring. The outer ring still needs current allied vision. Relay radius remains 6, harvest limits are unchanged, and compact legacy maps retain 6.5. This increases usable base area for both sides while preserving building spacing.

The regression reconstructs the recorded base arrangement, locates a legal shoreline outside the old radius, rejects construction without vision, and pays for actual port construction after visibility returns. It also checks the bounded radius and compact compatibility.

The paired three-map Standard fortified-player run ended all six matches:

| Map | Player faction | Game seconds | Winner (0 player / 1 computer) |
| --- | --- | ---: | ---: |
| Frontier Expanse | Bastion | 593 | 1 |
| Frontier Expanse | Veil | 430 | 1 |
| Tempest Coast | Bastion | 470 | 1 |
| Tempest Coast | Veil | 494 | 1 |
| Mesa Shelf | Bastion | 415 | 0 |
| Mesa Shelf | Veil | 589 | 1 |

Both coastal runs produced two frigates per side, where the prior six-match baseline produced none on those cases. Full source evidence: `focus-expanded-build-space.log`. The change alters openings and timings, so these results support construction and match reliability, not final balance. Native preview and human spacing/readability acceptance remain in the final UI regression.

Final rule regression: `TESTS_OK 1298`. A subsequent coastal run records distinct actual Tidebreaker shot events (both teams combined), not inferred shots from production or target selection:

- Bastion: finished=True, seconds=470, observed frigate shots=43
- Veil: finished=True, seconds=494, observed frigate shots=50

Evidence: `coastal-frigate-fire.log`. These are simulation combat events; native visual and sound verification remain outstanding.
