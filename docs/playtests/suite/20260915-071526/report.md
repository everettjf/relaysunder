# Automated playtest suite

Matches: 27. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 503s | 720-1080s | FAIL |
| Match duration, P10-P90 | 360-1242s | P10 above 420s, P90 within 1242s | FAIL |
| Matches reaching relay overtime | 6/27 | resolved after 1080s | PASS |
| Scripted-player match duration, median | 536s | 720-1080s | FAIL |
| Rushed matches | 9 | 0 below 420s | FAIL |
| Matches that finished | 27/27 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 42% | 35%-65% | PASS |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 25/27 | most | PASS |
| Matches building a superweapon | 2/27 | more than none | PASS |
| Matches firing a superweapon | 2/27 | more than none | PASS |
| Matches expanding to a second refinery | 18/27 | most | PASS |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 398s | 0 | 0 | 158s | 2 | 4 | 0 | 0 | 53 | 121 | 0 |
| A-cross | Bastion-Veil-rot1 | 1242s | 2 | - | 158s | 0 | 0 | 0 | 0 | 49 | 178 | 0 |
| A-cross | Bastion-Resonance-rot0 | 360s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 52 | 100 | 0 |
| A-cross | Bastion-Resonance-rot1 | 503s | 0 | 1 | 158s | 1 | 4 | 0 | 0 | 49 | 145 | 0 |
| A-cross | Veil-Resonance-rot0 | 399s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 55 | 115 | 0 |
| A-cross | Veil-Resonance-rot1 | 1241s | 0 | 1 | 158s | 1 | 4 | 0 | 0 | 55 | 144 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 696s | 1 | 1 | 158s | 0 | 4 | 0 | 0 | 53 | 146 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 410s | 0 | 1 | 158s | 1 | 4 | 0 | 0 | 49 | 137 | 0 |
| B-mirror | Veil-Veil-rot0 | 521s | 1 | 1 | 157s | 1 | 3 | 0 | 0 | 53 | 144 | 0 |
| B-mirror | Veil-Veil-rot1 | 398s | 1 | 0 | 157s | 2 | 3 | 0 | 0 | 50 | 137 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 1218s | 1 | 1 | 158s | 1 | 4 | 0 | 0 | 51 | 142 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 1242s | 1 | 0 | 158s | 0 | 4 | 0 | 0 | 49 | 145 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1242s | 0 | 0 | 158s | 0 | 3 | 1 | 1 | 24 | 108 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1038s | 0 | 1 | 158s | 1 | 3 | 2 | 2 | 24 | 74 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 398s | 0 | 0 | 158s | 2 | 4 | 0 | 0 | 53 | 121 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 1242s | 2 | - | 158s | 0 | 0 | 0 | 0 | 49 | 178 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 320s | 1 | 1 | 158s | 0 | 1 | 0 | 0 | 66 | 101 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 434s | 0 | 1 | 158s | 0 | 1 | 0 | 0 | 64 | 115 | 0 |
| E-layout | 3-owners | 285s | 0 | 0 | 159s | 1 | 3 | 0 | 0 | 77 | 130 | 0 |
| E-layout | 4-owners | 529s | 3 | 3 | 154s | 1 | 3 | 0 | 0 | 94 | 222 | 0 |
| E-layout | 6-owners | 414s | 3 | 3 | 160s | 1 | 3 | 0 | 0 | 142 | 270 | 0 |
| F-player | Frontier Expanse-Bastion | 435s | 0 | 0 | 170s | 0 | 2 | 0 | 0 | 48 | 71 | 0 |
| F-player | Frontier Expanse-Veil | 727s | 1 | 1 | 171s | 1 | 5 | 0 | 0 | 48 | 86 | 0 |
| F-player | Tempest Coast-Bastion | 577s | 1 | 1 | 170s | 2 | 7 | 0 | 0 | 47 | 66 | 0 |
| F-player | Tempest Coast-Veil | 463s | 1 | 1 | 171s | 1 | 7 | 0 | 0 | 48 | 52 | 0 |
| F-player | Mesa Shelf-Bastion | 465s | 1 | 1 | 166s | 1 | 4 | 0 | 0 | 49 | 61 | 0 |
| F-player | Mesa Shelf-Veil | 536s | 1 | 1 | 165s | 0 | 3 | 0 | 0 | 48 | 68 | 0 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
