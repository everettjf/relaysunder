# Automated playtest suite

Matches: 21. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 396s | 720-1080s | FAIL |
| Match duration, P10-P90 | 264-1800s | inside the target band | FAIL |
| Rushed matches | 12 | 0 below 420s | FAIL |
| Matches that finished | 18/21 | all | FAIL |
| Spawn slot 0 win share (cross+mirror) | 50% | 35%-65% | PASS |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 20/21 | most | PASS |
| Matches building a superweapon | 2/21 | more than none | PASS |
| Matches firing a superweapon | 1/21 | more than none | PASS |
| Matches expanding to a second refinery | 14/21 | most | PASS |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Loser at home | Winner at own core |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 264s | 0 | 0 | 158s | 2 | 2 | 0 | 0 | 54 | 83 | 0 | 14 |
| A-cross | Bastion-Veil-rot1 | 388s | 0 | 1 | 158s | 0 | 4 | 0 | 0 | 54 | 135 | 0 | 14 |
| A-cross | Bastion-Resonance-rot0 | 342s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 55 | 104 | 0 | 20 |
| A-cross | Bastion-Resonance-rot1 | 518s | 0 | 1 | 158s | 1 | 3 | 0 | 0 | 58 | 145 | 0 | 18 |
| A-cross | Veil-Resonance-rot0 | 462s | 1 | 1 | 158s | 1 | 4 | 0 | 0 | 54 | 146 | 0 | 9 |
| A-cross | Veil-Resonance-rot1 | 291s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 56 | 84 | 0 | 23 |
| B-mirror | Bastion-Bastion-rot0 | 396s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 58 | 127 | 0 | 16 |
| B-mirror | Bastion-Bastion-rot1 | 424s | 1 | 0 | 158s | 2 | 3 | 0 | 0 | 58 | 139 | 0 | 6 |
| B-mirror | Veil-Veil-rot0 | 661s | 0 | 0 | 157s | 0 | 4 | 0 | 0 | 59 | 152 | 0 | 16 |
| B-mirror | Veil-Veil-rot1 | 304s | 0 | 1 | 157s | 2 | 3 | 0 | 0 | 54 | 85 | 0 | 22 |
| B-mirror | Resonance-Resonance-rot0 | 391s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 55 | 125 | 0 | 15 |
| B-mirror | Resonance-Resonance-rot1 | 1800s | - | - | 158s | 2 | 8 | 0 | 0 | 54 | 117 | 0 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1800s | - | - | 158s | 2 | 5 | 4 | 2 | 24 | 76 | 0 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1800s | - | - | 158s | 2 | 6 | 4 | 0 | 24 | 65 | 0 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 264s | 0 | 0 | 158s | 2 | 2 | 0 | 0 | 54 | 83 | 0 | 14 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 388s | 0 | 1 | 158s | 0 | 4 | 0 | 0 | 54 | 135 | 0 | 14 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 567s | 1 | 1 | 158s | 0 | 0 | 0 | 0 | 66 | 115 | 0 | 8 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 405s | 0 | 1 | 158s | 0 | 1 | 0 | 0 | 64 | 117 | 0 | 11 |
| E-layout | 3-owners | 298s | 0 | 0 | 159s | 1 | 3 | 0 | 0 | 84 | 141 | 0 | 17 |
| E-layout | 4-owners | 216s | 3 | 3 | 167s | 0 | 1 | 0 | 0 | 110 | 161 | 0 | 8 |
| E-layout | 6-owners | 463s | 3 | 3 | 163s | 0 | 2 | 0 | 0 | 166 | 273 | 0 | 6 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
