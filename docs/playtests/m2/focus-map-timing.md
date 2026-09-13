# Focus-map contact and expansion timing

Current source after `77c4c77`, with diagnostic milestone recording only. Three focus maps, both player factions, Standard, fortified scripted player, rules-only. All six matches finished; final durations match the earlier construction-radius baseline. First mobile damage/loss samples now distinguish initial contact from later core damage. Damage is an observed HP decrease, not a claim about its exact weapon source or the first shot fired.

| Map / faction | First mobile damage s | First mobile loss s | Player second refinery s | First core damage s | End s |
| --- | ---: | ---: | ---: | ---: | ---: |
| Frontier Expanse / Bastion | 170.31 | 172.41 | 115.03 | 499.13 | 593 |
| Frontier Expanse / Veil | 171.21 | 175.51 | 115.03 | 403.36 | 430 |
| Tempest Coast / Bastion | 170.31 | 172.44 | 118.07 | 447.91 | 470 |
| Tempest Coast / Veil | 171.21 | 175.51 | 118.07 | 421.89 | 494 |
| Mesa Shelf / Bastion | 165.71 | 167.94 | 99.87 | 386.09 | 415 |
| Mesa Shelf / Veil | 165.31 | 169.94 | 96.83 | 435.02 | 589 |

Initial contact occurs around 165–173 seconds, well before core damage at 386–499 seconds. The close contact timings across maps can reflect the shared scripted opening, so they do not prove geometry is equivalent or that human openings take the same time. The second refinery is an expansion proxy, not proof of delivered remote ore or route diversity. These observations do not justify reducing base separation just to shorten the late-game interval.

Next balance review should target mixed armies and alternative approaches, rather than changing all unit costs from these six outcomes. Human pacing, alternate-path usefulness and repeated map play remain open. Evidence: `focus-map-timing.log`; benchmark exited 0, six completed cases. Build zero errors. No game rule or map changed.
