# Automated playtest suite

Matches: 21. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 381s | 720-1080s | FAIL |
| Match duration, P10-P90 | 292-1020s | inside the target band | FAIL |
| Rushed matches | 14 | 0 below 420s | FAIL |
| Matches that finished | 19/21 | all | FAIL |
| Spawn slot 0 win share (cross+mirror) | 50% | 35%-65% | PASS |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 21/21 | most | PASS |
| Matches building a superweapon | 2/21 | more than none | PASS |
| Matches firing a superweapon | 2/21 | more than none | PASS |
| Matches expanding to a second refinery | 12/21 | most | PASS |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 381s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 55 | 135 | 0 |
| A-cross | Bastion-Veil-rot1 | 850s | 0 | 1 | 158s | 0 | 3 | 0 | 0 | 58 | 150 | 0 |
| A-cross | Bastion-Resonance-rot0 | 351s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 56 | 114 | 0 |
| A-cross | Bastion-Resonance-rot1 | 362s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 55 | 118 | 0 |
| A-cross | Veil-Resonance-rot0 | 289s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 55 | 82 | 0 |
| A-cross | Veil-Resonance-rot1 | 378s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 55 | 123 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 405s | 0 | 0 | 158s | 0 | 3 | 0 | 0 | 57 | 128 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 1800s | - | - | 158s | 3 | 7 | 0 | 0 | 55 | 114 | 3 |
| B-mirror | Veil-Veil-rot0 | 322s | 0 | 0 | 157s | 2 | 3 | 0 | 0 | 58 | 105 | 0 |
| B-mirror | Veil-Veil-rot1 | 411s | 1 | 0 | 157s | 2 | 4 | 0 | 0 | 56 | 138 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 502s | 1 | 1 | 158s | 0 | 4 | 0 | 0 | 56 | 149 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 453s | 0 | 1 | 158s | 1 | 4 | 0 | 0 | 55 | 144 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1800s | - | - | 158s | 2 | 7 | 3 | 1 | 24 | 77 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1020s | 0 | 1 | 158s | 1 | 3 | 2 | 2 | 24 | 74 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 381s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 55 | 135 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 850s | 0 | 1 | 158s | 0 | 3 | 0 | 0 | 58 | 150 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 312s | 1 | 1 | 158s | 0 | 1 | 0 | 0 | 66 | 101 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 411s | 0 | 1 | 158s | 0 | 1 | 0 | 0 | 64 | 115 | 0 |
| E-layout | 3-owners | 292s | 0 | 0 | 159s | 0 | 3 | 0 | 0 | 81 | 140 | 0 |
| E-layout | 4-owners | 216s | 3 | 3 | 167s | 0 | 1 | 0 | 0 | 110 | 161 | 0 |
| E-layout | 6-owners | 364s | 0 | 0 | 163s | 0 | 1 | 0 | 0 | 166 | 267 | 0 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
