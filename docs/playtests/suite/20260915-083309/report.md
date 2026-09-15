# Automated playtest suite

Matches: 30. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 503s | 720-1080s | FAIL |
| Match duration, P10-P90 | 417-643s | P10 above 420s, P90 within 1242s | FAIL |
| Matches reaching relay overtime | 1/30 | resolved after 1080s | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player match duration, median | 505s | 720-1080s | FAIL |
| Rushed matches | 5 | 0 below 420s | FAIL |
| Matches that finished | 30/30 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 42% | 35%-65% | PASS |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 28/30 | most | PASS |
| Matches building a superweapon | 2/30 | more than none | PASS |
| Matches firing a superweapon | 1/30 | more than none | PASS |
| Matches expanding to a second refinery | 22/30 | most | PASS |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 643s | 1 | 1 | 158s | 1 | 2 | 0 | 0 | 50 | 131 | 0 |
| A-cross | Bastion-Veil-rot1 | 470s | 1 | 0 | 158s | 0 | 2 | 0 | 0 | 50 | 94 | 0 |
| A-cross | Bastion-Resonance-rot0 | 572s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 50 | 102 | 0 |
| A-cross | Bastion-Resonance-rot1 | 437s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 50 | 95 | 0 |
| A-cross | Veil-Resonance-rot0 | 465s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 50 | 94 | 0 |
| A-cross | Veil-Resonance-rot1 | 575s | 1 | 0 | 158s | 1 | 3 | 0 | 0 | 50 | 116 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 467s | 1 | 1 | 158s | 1 | 2 | 0 | 0 | 50 | 107 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 417s | 0 | 1 | 158s | 1 | 1 | 0 | 0 | 50 | 90 | 0 |
| B-mirror | Veil-Veil-rot0 | 548s | 1 | 1 | 157s | 1 | 2 | 0 | 0 | 50 | 114 | 0 |
| B-mirror | Veil-Veil-rot1 | 526s | 0 | 1 | 157s | 0 | 2 | 0 | 0 | 50 | 106 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 591s | 1 | 1 | 158s | 2 | 3 | 0 | 0 | 50 | 109 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 493s | 1 | 0 | 158s | 2 | 3 | 0 | 0 | 50 | 104 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1228s | 0 | 0 | 158s | 0 | 3 | 2 | 2 | 24 | 103 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 802s | 1 | 0 | 158s | 1 | 3 | 1 | 0 | 24 | 109 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 643s | 1 | 1 | 158s | 1 | 2 | 0 | 0 | 50 | 131 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 470s | 1 | 0 | 158s | 0 | 2 | 0 | 0 | 50 | 94 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 547s | 1 | 1 | 158s | 0 | 0 | 0 | 0 | 54 | 114 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 392s | 0 | 1 | 158s | 0 | 1 | 0 | 0 | 54 | 107 | 0 |
| E-layout | 3-owners | 238s | 2 | 2 | 162s | 0 | 1 | 0 | 0 | 79 | 114 | 0 |
| E-layout | 4-owners | 485s | 3 | 3 | 164s | 0 | 0 | 0 | 0 | 104 | 199 | 0 |
| E-layout | 6-owners | 492s | 0 | 0 | 163s | 1 | 4 | 0 | 0 | 156 | 266 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 416s | 0 | 0 | 158s | 2 | 4 | 0 | 0 | 43 | 95 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 418s | 0 | 1 | 158s | 2 | 4 | 0 | 0 | 46 | 120 | 0 |
| G-coastal | 4-owners-coastal | 558s | 3 | 3 | 164s | 1 | 5 | 0 | 0 | 76 | 257 | 0 |
| F-player | Frontier Expanse-Bastion | 479s | 1 | 1 | 170s | 1 | 1 | 0 | 0 | 48 | 80 | 0 |
| F-player | Frontier Expanse-Veil | 533s | 1 | 1 | 171s | 2 | 2 | 0 | 0 | 48 | 78 | 0 |
| F-player | Tempest Coast-Bastion | 634s | 1 | 1 | 170s | 3 | 6 | 0 | 0 | 47 | 57 | 0 |
| F-player | Tempest Coast-Veil | 503s | 1 | 1 | 171s | 1 | 5 | 0 | 0 | 48 | 60 | 0 |
| F-player | Mesa Shelf-Bastion | 476s | 1 | 1 | 166s | 2 | 4 | 0 | 0 | 39 | 67 | 0 |
| F-player | Mesa Shelf-Veil | 505s | 1 | 1 | 168s | 1 | 4 | 0 | 0 | 44 | 64 | 0 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
