# Automated playtest suite

Matches: 21. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 430s | 720-1080s | FAIL |
| Match duration, P10-P90 | 388-810s | inside the target band | FAIL |
| Rushed matches | 9 | 0 below 420s | FAIL |
| Matches that finished | 20/21 | all | FAIL |
| Spawn slot 0 win share (cross+mirror) | 25% | 35%-65% | FAIL |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 20/21 | most | PASS |
| Matches building a superweapon | 1/21 | more than none | PASS |
| Matches firing a superweapon | 1/21 | more than none | PASS |
| Matches expanding to a second refinery | 1/21 | most | FAIL |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Loser at home | Winner at own core |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 388s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 52 | 88 | 0 | 8 |
| A-cross | Bastion-Veil-rot1 | 470s | 0 | 1 | 158s | 0 | 3 | 0 | 0 | 52 | 101 | 0 | 6 |
| A-cross | Bastion-Resonance-rot0 | 810s | 1 | 1 | 159s | 0 | 2 | 0 | 0 | 52 | 129 | 0 | 6 |
| A-cross | Bastion-Resonance-rot1 | 497s | 0 | 1 | 159s | 0 | 2 | 0 | 0 | 52 | 100 | 0 | 13 |
| A-cross | Veil-Resonance-rot0 | 430s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 52 | 88 | 0 | 13 |
| A-cross | Veil-Resonance-rot1 | 389s | 0 | 1 | 158s | 0 | 3 | 0 | 0 | 52 | 92 | 0 | 10 |
| B-mirror | Bastion-Bastion-rot0 | 632s | 1 | 1 | 159s | 0 | 2 | 0 | 0 | 52 | 116 | 0 | 9 |
| B-mirror | Bastion-Bastion-rot1 | 403s | 0 | 1 | 159s | 0 | 2 | 0 | 0 | 52 | 86 | 0 | 11 |
| B-mirror | Veil-Veil-rot0 | 403s | 0 | 0 | 158s | 0 | 3 | 0 | 0 | 52 | 85 | 0 | 10 |
| B-mirror | Veil-Veil-rot1 | 406s | 0 | 1 | 158s | 0 | 2 | 0 | 0 | 52 | 89 | 0 | 12 |
| B-mirror | Resonance-Resonance-rot0 | 596s | 1 | 1 | 159s | 0 | 2 | 0 | 0 | 52 | 100 | 0 | 8 |
| B-mirror | Resonance-Resonance-rot1 | 425s | 0 | 1 | 159s | 0 | 2 | 0 | 0 | 52 | 93 | 0 | 9 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 921s | 0 | 0 | 158s | 0 | 4 | 0 | 0 | 24 | 111 | 0 | 8 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1200s | - | - | 158s | 1 | 5 | 2 | 1 | 24 | 114 | 0 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 388s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 52 | 88 | 0 | 8 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 470s | 0 | 1 | 158s | 0 | 3 | 0 | 0 | 52 | 101 | 0 | 6 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 567s | 1 | 1 | 158s | 0 | 0 | 0 | 0 | 66 | 115 | 0 | 8 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 405s | 0 | 1 | 158s | 0 | 1 | 0 | 0 | 64 | 117 | 0 | 11 |
| E-layout | 3-owners | 198s | 0 | 0 | 159s | 0 | 1 | 0 | 0 | 80 | 102 | 0 | 6 |
| E-layout | 4-owners | 216s | 3 | 3 | 167s | 0 | 1 | 0 | 0 | 110 | 161 | 0 | 8 |
| E-layout | 6-owners | 463s | 3 | 3 | 163s | 0 | 2 | 0 | 0 | 166 | 273 | 0 | 6 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
