# Automated playtest suite

Matches: 30. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 501s | 720-1080s | FAIL |
| Match duration, P10-P90 | 334-1157s | P10 above 420s, P90 within 1242s | FAIL |
| Matches reaching relay overtime | 4/30 | resolved after 1080s | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player match duration, median | 560s | 720-1080s | FAIL |
| Rushed matches | 9 | 0 below 420s | FAIL |
| Matches that finished | 30/30 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 58% | 35%-65% | PASS |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 29/30 | most | PASS |
| Matches building a superweapon | 1/30 | more than none | PASS |
| Matches firing a superweapon | 1/30 | more than none | PASS |
| Matches expanding to a second refinery | 25/30 | most | PASS |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 590s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 64 | 131 | 0 |
| A-cross | Bastion-Veil-rot1 | 442s | 0 | 1 | 158s | 1 | 4 | 0 | 0 | 60 | 139 | 0 |
| A-cross | Bastion-Resonance-rot0 | 1157s | 0 | 0 | 158s | 1 | 4 | 0 | 0 | 69 | 145 | 0 |
| A-cross | Bastion-Resonance-rot1 | 297s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 56 | 82 | 0 |
| A-cross | Veil-Resonance-rot0 | 326s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 56 | 107 | 0 |
| A-cross | Veil-Resonance-rot1 | 353s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 55 | 99 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 452s | 1 | 1 | 158s | 2 | 3 | 0 | 0 | 67 | 135 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 1112s | 0 | 1 | 158s | 1 | 3 | 0 | 0 | 59 | 137 | 0 |
| B-mirror | Veil-Veil-rot0 | 569s | 0 | 0 | 157s | 1 | 4 | 0 | 0 | 73 | 138 | 0 |
| B-mirror | Veil-Veil-rot1 | 334s | 1 | 0 | 157s | 2 | 3 | 0 | 0 | 55 | 110 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 521s | 0 | 0 | 158s | 1 | 4 | 0 | 0 | 66 | 137 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 440s | 1 | 0 | 158s | 1 | 4 | 0 | 0 | 59 | 133 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1242s | 1 | 1 | 158s | 1 | 4 | 2 | 0 | 24 | 83 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1242s | 2 | - | 158s | 0 | 0 | 0 | 1 | 24 | 120 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 590s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 64 | 131 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 442s | 0 | 1 | 158s | 1 | 4 | 0 | 0 | 60 | 139 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 386s | 1 | 1 | 158s | 0 | 1 | 0 | 0 | 65 | 104 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 510s | 1 | 0 | 158s | 0 | 1 | 0 | 0 | 66 | 125 | 0 |
| E-layout | 3-owners | 303s | 0 | 0 | 159s | 1 | 2 | 0 | 0 | 86 | 135 | 0 |
| E-layout | 4-owners | 441s | 1 | 1 | 167s | 0 | 1 | 0 | 0 | 113 | 215 | 0 |
| E-layout | 6-owners | 399s | 3 | 3 | 163s | 0 | 1 | 0 | 0 | 168 | 283 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 410s | 0 | 0 | 158s | 1 | 5 | 0 | 0 | 60 | 125 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 398s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 57 | 121 | 0 |
| G-coastal | 4-owners-coastal | 501s | 2 | 2 | 163s | 1 | 4 | 0 | 0 | 87 | 243 | 0 |
| F-player | Frontier Expanse-Bastion | 560s | 1 | 1 | 170s | 1 | 1 | 0 | 0 | 52 | 86 | 0 |
| F-player | Frontier Expanse-Veil | 545s | 1 | 1 | 171s | 1 | 1 | 0 | 0 | 55 | 71 | 0 |
| F-player | Tempest Coast-Bastion | 720s | 1 | 1 | 170s | 1 | 5 | 0 | 0 | 52 | 65 | 0 |
| F-player | Tempest Coast-Veil | 482s | 1 | 1 | 171s | 1 | 7 | 0 | 0 | 55 | 52 | 0 |
| F-player | Mesa Shelf-Bastion | 548s | 1 | 1 | 166s | 3 | 3 | 0 | 0 | 48 | 83 | 0 |
| F-player | Mesa Shelf-Veil | 574s | 0 | 0 | 165s | 1 | 2 | 0 | 0 | 49 | 90 | 0 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
