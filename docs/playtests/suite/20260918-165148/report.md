# Automated playtest suite

Matches: 39. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 501s | computer-versus-computer only, not a target | — |
| Match duration, P10-P90 | 342-1226s | computer-versus-computer only, not a target | — |
| Matches reaching relay overtime | 5/39 | resolved after 1080s | PASS |
| Alliance matches resolved with no surviving enemy ally | 3/3 | all | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player median at Standard | 554s | 420-780s | PASS |
| Scripted-player median at Relaxed | 1175s | 420-780s | FAIL |
| Scripted-player median at Veteran | 568s | 420-780s | PASS |
| Rushed matches | 9 | computer-versus-computer only, not a target | — |
| Matches that finished | 39/39 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 67% | 35%-65% | FAIL |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 35/39 | most | PASS |
| Matches building a superweapon | 4/39 | more than none | PASS |
| Matches firing a superweapon | 2/39 | more than none | PASS |
| Matches expanding to a second refinery | 26/39 | most | PASS |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 440s | 0 | 0 | 158s | 2 | 4 | 0 | 0 | 52 | 159 | 0 |
| A-cross | Bastion-Veil-rot1 | 368s | 1 | 0 | 158s | 1 | 3 | 0 | 0 | 54 | 111 | 0 |
| A-cross | Bastion-Resonance-rot0 | 369s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 52 | 102 | 0 |
| A-cross | Bastion-Resonance-rot1 | 432s | 0 | 1 | 158s | 2 | 4 | 0 | 0 | 54 | 146 | 0 |
| A-cross | Veil-Resonance-rot0 | 551s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 60 | 212 | 0 |
| A-cross | Veil-Resonance-rot1 | 500s | 1 | 0 | 158s | 2 | 4 | 1 | 0 | 58 | 173 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 543s | 1 | 1 | 158s | 0 | 4 | 0 | 0 | 70 | 201 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 463s | 0 | 1 | 158s | 1 | 4 | 1 | 0 | 56 | 156 | 0 |
| B-mirror | Veil-Veil-rot0 | 436s | 0 | 0 | 157s | 2 | 4 | 0 | 0 | 63 | 155 | 0 |
| B-mirror | Veil-Veil-rot1 | 501s | 1 | 0 | 157s | 1 | 4 | 1 | 0 | 54 | 208 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 600s | 1 | 1 | 158s | 1 | 4 | 0 | 0 | 62 | 197 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 536s | 1 | 0 | 158s | 0 | 4 | 0 | 0 | 60 | 203 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1238s | 1 | 1 | 158s | 1 | 4 | 2 | 2 | 24 | 143 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1242s | 2 | - | 158s | 0 | 0 | 0 | 2 | 24 | 183 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 440s | 0 | 0 | 158s | 2 | 4 | 0 | 0 | 52 | 159 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 368s | 1 | 0 | 158s | 1 | 3 | 0 | 0 | 54 | 111 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 412s | 0 | 0 | 158s | 0 | 0 | 0 | 0 | 58 | 108 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 463s | 0 | 1 | 158s | 0 | 1 | 0 | 0 | 58 | 105 | 0 |
| E-layout | 3-owners | 268s | 0 | 0 | 160s | 0 | 2 | 0 | 0 | 84 | 151 | 0 |
| E-layout | 4-owners | 567s | 3 | 3 | 163s | 0 | 1 | 0 | 0 | 108 | 193 | 0 |
| E-layout | 6-owners | 342s | 0 | 0 | 162s | 0 | 0 | 0 | 0 | 162 | 271 | 0 |
| H-alliance | coalition-3 | 211s | 1 | 1 | 157s | 2 | 5 | 0 | 0 | 79 | 87 | 0 |
| H-alliance | coalition-4 | 192s | 1 | 1 | 157s | 2 | 6 | 0 | 0 | 103 | 70 | 0 |
| H-alliance | teams-6 | 618s | 4 | 4 | 158s | 1 | 4 | 0 | 0 | 157 | 352 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 480s | 0 | 0 | 158s | 2 | 5 | 0 | 0 | 62 | 180 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 685s | 0 | 1 | 158s | 0 | 0 | 0 | 0 | 62 | 225 | 0 |
| G-coastal | 4-owners-coastal | 612s | 0 | 0 | 163s | 0 | 1 | 0 | 0 | 83 | 289 | 0 |
| F-player | Frontier Expanse-Bastion | 457s | 0 | 0 | 170s | 0 | 2 | 0 | 0 | 53 | 75 | 0 |
| F-player | Frontier Expanse-Veil | 665s | 0 | 0 | 171s | 0 | 2 | 0 | 0 | 55 | 86 | 0 |
| F-player | Tempest Coast-Bastion | 1242s | 0 | 0 | 170s | 1 | 7 | 0 | 0 | 54 | 65 | 0 |
| F-player | Tempest Coast-Veil | 486s | 0 | 0 | 171s | 1 | 4 | 0 | 0 | 54 | 83 | 0 |
| F-player | Mesa Shelf-Bastion | 501s | 1 | 1 | 166s | 1 | 5 | 0 | 0 | 51 | 67 | 0 |
| F-player | Mesa Shelf-Veil | 554s | 1 | 1 | 166s | 2 | 4 | 0 | 0 | 52 | 74 | 0 |
| F-player-difficulty | Frontier Expanse-Bastion-Relaxed | 1226s | 1 | 1 | 170s | 1 | 5 | 0 | 0 | 45 | 43 | 0 |
| F-player-difficulty | Frontier Expanse-Bastion-Veteran | 400s | 0 | 0 | 170s | 0 | 2 | 0 | 0 | 60 | 76 | 0 |
| F-player-difficulty | Tempest Coast-Bastion-Relaxed | 1175s | 1 | 1 | 170s | 1 | 5 | 0 | 0 | 45 | 50 | 0 |
| F-player-difficulty | Tempest Coast-Bastion-Veteran | 677s | 1 | 1 | 170s | 2 | 5 | 0 | 0 | 57 | 73 | 0 |
| F-player-difficulty | Mesa Shelf-Bastion-Relaxed | 540s | 0 | 0 | 166s | 1 | 4 | 0 | 0 | 40 | 82 | 0 |
| F-player-difficulty | Mesa Shelf-Bastion-Veteran | 568s | 1 | 1 | 166s | 2 | 5 | 0 | 0 | 57 | 70 | 0 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
