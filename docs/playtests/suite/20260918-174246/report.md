# Automated playtest suite

Matches: 39. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 534s | computer-versus-computer only, not a target | — |
| Match duration, P10-P90 | 244-1242s | computer-versus-computer only, not a target | — |
| Matches reaching relay overtime | 7/39 | resolved after 1080s | PASS |
| Alliance matches resolved with no surviving enemy ally | 3/3 | all | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player median at Standard | 1242s | 420-780s | FAIL |
| Scripted-player median at Relaxed | 524s | 420-780s | PASS |
| Scripted-player median at Veteran | 523s | 420-780s | PASS |
| Rushed matches | 9 | computer-versus-computer only, not a target | — |
| Matches that finished | 39/39 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 75% | 35%-65% | FAIL |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 39/39 | most | PASS |
| Matches building a superweapon | 5/39 | more than none | PASS |
| Matches firing a superweapon | 2/39 | more than none | PASS |
| Matches expanding to a second refinery | 29/39 | most | PASS |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 534s | 0 | 0 | 158s | 2 | 4 | 0 | 0 | 61 | 182 | 0 |
| A-cross | Bastion-Veil-rot1 | 669s | 0 | 1 | 158s | 1 | 4 | 0 | 0 | 77 | 206 | 0 |
| A-cross | Bastion-Resonance-rot0 | 270s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 56 | 76 | 0 |
| A-cross | Bastion-Resonance-rot1 | 421s | 1 | 0 | 158s | 1 | 3 | 0 | 0 | 63 | 135 | 0 |
| A-cross | Veil-Resonance-rot0 | 578s | 0 | 0 | 158s | 0 | 4 | 1 | 0 | 64 | 202 | 0 |
| A-cross | Veil-Resonance-rot1 | 464s | 1 | 0 | 158s | 2 | 3 | 1 | 0 | 61 | 143 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 478s | 1 | 1 | 158s | 0 | 4 | 0 | 0 | 55 | 157 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 445s | 1 | 0 | 158s | 1 | 3 | 0 | 0 | 55 | 148 | 0 |
| B-mirror | Veil-Veil-rot0 | 1242s | 0 | 0 | 157s | 0 | 3 | 0 | 0 | 62 | 222 | 0 |
| B-mirror | Veil-Veil-rot1 | 847s | 0 | 1 | 157s | 1 | 4 | 0 | 0 | 62 | 218 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 305s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 57 | 85 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 403s | 1 | 0 | 158s | 2 | 3 | 0 | 0 | 56 | 113 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1037s | 1 | 1 | 158s | 1 | 4 | 2 | 2 | 24 | 146 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1242s | 1 | 0 | 158s | 1 | 4 | 2 | 1 | 24 | 154 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 534s | 0 | 0 | 158s | 2 | 4 | 0 | 0 | 61 | 182 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 669s | 0 | 1 | 158s | 1 | 4 | 0 | 0 | 77 | 206 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 548s | 0 | 0 | 158s | 0 | 1 | 0 | 0 | 64 | 110 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 608s | 1 | 0 | 158s | 0 | 1 | 0 | 0 | 66 | 120 | 0 |
| E-layout | 3-owners | 217s | 0 | 0 | 161s | 0 | 2 | 0 | 0 | 85 | 129 | 0 |
| E-layout | 4-owners | 223s | 0 | 0 | 169s | 0 | 1 | 0 | 0 | 113 | 176 | 0 |
| E-layout | 6-owners | 262s | 3 | 3 | 164s | 0 | 2 | 0 | 0 | 166 | 250 | 0 |
| H-alliance | coalition-3 | 244s | 1 | 1 | 160s | 4 | 6 | 0 | 0 | 79 | 92 | 0 |
| H-alliance | coalition-4 | 199s | 1 | 1 | 158s | 2 | 6 | 0 | 0 | 104 | 76 | 0 |
| H-alliance | teams-6 | 710s | 4 | 4 | 160s | 0 | 3 | 0 | 0 | 161 | 411 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 1242s | 1 | 1 | 158s | 1 | 4 | 0 | 0 | 68 | 192 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 363s | 0 | 1 | 158s | 2 | 4 | 0 | 0 | 57 | 100 | 0 |
| G-coastal | 4-owners-coastal | 1099s | 2 | 2 | 168s | 0 | 5 | 0 | 0 | 90 | 253 | 0 |
| F-player | Frontier Expanse-Bastion | 1242s | 1 | 1 | 170s | 1 | 1 | 0 | 0 | 55 | 99 | 0 |
| F-player | Frontier Expanse-Veil | 1242s | 0 | 0 | 172s | 1 | 1 | 0 | 0 | 55 | 84 | 0 |
| F-player | Tempest Coast-Bastion | 1242s | 0 | 0 | 170s | 1 | 6 | 0 | 0 | 54 | 72 | 0 |
| F-player | Tempest Coast-Veil | 599s | 1 | 1 | 172s | 2 | 7 | 1 | 0 | 63 | 57 | 0 |
| F-player | Mesa Shelf-Bastion | 484s | 1 | 1 | 166s | 1 | 4 | 0 | 0 | 47 | 71 | 0 |
| F-player | Mesa Shelf-Veil | 538s | 1 | 1 | 167s | 2 | 4 | 0 | 0 | 48 | 74 | 0 |
| F-player-difficulty | Frontier Expanse-Bastion-Relaxed | 524s | 0 | 0 | 170s | 2 | 4 | 0 | 0 | 46 | 76 | 0 |
| F-player-difficulty | Frontier Expanse-Bastion-Veteran | 421s | 0 | 0 | 170s | 1 | 2 | 0 | 0 | 56 | 80 | 0 |
| F-player-difficulty | Tempest Coast-Bastion-Relaxed | 503s | 0 | 0 | 171s | 1 | 4 | 0 | 0 | 43 | 63 | 0 |
| F-player-difficulty | Tempest Coast-Bastion-Veteran | 528s | 0 | 0 | 170s | 1 | 6 | 0 | 0 | 56 | 65 | 0 |
| F-player-difficulty | Mesa Shelf-Bastion-Relaxed | 569s | 0 | 0 | 166s | 1 | 2 | 0 | 0 | 40 | 96 | 0 |
| F-player-difficulty | Mesa Shelf-Bastion-Veteran | 523s | 1 | 1 | 166s | 1 | 4 | 0 | 0 | 48 | 75 | 0 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
