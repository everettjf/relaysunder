# Automated playtest suite

Matches: 21. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 360s | 720-1080s | FAIL |
| Match duration, P10-P90 | 306-803s | inside the target band | FAIL |
| Rushed matches | 16 | 0 below 420s | FAIL |
| Matches that finished | 19/21 | all | FAIL |
| Spawn slot 0 win share (cross+mirror) | 17% | 35%-65% | FAIL |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 21/21 | most | PASS |
| Matches building a superweapon | 2/21 | more than none | PASS |
| Matches firing a superweapon | 1/21 | more than none | PASS |
| Matches expanding to a second refinery | 17/21 | most | PASS |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 345s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 57 | 106 | 0 |
| A-cross | Bastion-Veil-rot1 | 323s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 56 | 106 | 0 |
| A-cross | Bastion-Resonance-rot0 | 344s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 58 | 107 | 0 |
| A-cross | Bastion-Resonance-rot1 | 335s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 57 | 108 | 0 |
| A-cross | Veil-Resonance-rot0 | 1800s | - | - | 158s | 2 | 5 | 0 | 0 | 57 | 127 | 2 |
| A-cross | Veil-Resonance-rot1 | 583s | 0 | 1 | 158s | 1 | 3 | 0 | 0 | 57 | 148 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 365s | 1 | 1 | 158s | 2 | 3 | 0 | 0 | 57 | 121 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 363s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 56 | 117 | 0 |
| B-mirror | Veil-Veil-rot0 | 360s | 1 | 1 | 157s | 2 | 3 | 0 | 0 | 62 | 122 | 0 |
| B-mirror | Veil-Veil-rot1 | 365s | 0 | 1 | 157s | 2 | 3 | 0 | 0 | 55 | 119 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 438s | 1 | 1 | 158s | 1 | 4 | 0 | 0 | 57 | 150 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 373s | 0 | 1 | 158s | 2 | 2 | 0 | 0 | 57 | 126 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1800s | - | - | 158s | 2 | 6 | 4 | 0 | 24 | 67 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 803s | 1 | 0 | 158s | 0 | 3 | 2 | 1 | 24 | 108 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 345s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 57 | 106 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 323s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 56 | 106 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 414s | 1 | 1 | 158s | 2 | 3 | 0 | 0 | 63 | 126 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 306s | 0 | 1 | 157s | 2 | 2 | 0 | 0 | 64 | 95 | 0 |
| E-layout | 3-owners | 202s | 0 | 0 | 160s | 0 | 2 | 0 | 0 | 90 | 127 | 0 |
| E-layout | 4-owners | 251s | 3 | 3 | 136s | 0 | 1 | 0 | 0 | 118 | 164 | 0 |
| E-layout | 6-owners | 319s | 3 | 3 | 139s | 0 | 1 | 0 | 0 | 180 | 273 | 0 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
