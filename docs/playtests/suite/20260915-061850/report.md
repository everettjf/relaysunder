# Automated playtest suite

Matches: 21. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 365s | 720-1080s | FAIL |
| Match duration, P10-P90 | 291-1800s | inside the target band | FAIL |
| Rushed matches | 14 | 0 below 420s | FAIL |
| Matches that finished | 17/21 | all | FAIL |
| Spawn slot 0 win share (cross+mirror) | 50% | 35%-65% | PASS |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 20/21 | most | PASS |
| Matches building a superweapon | 2/21 | more than none | PASS |
| Matches firing a superweapon | 1/21 | more than none | PASS |
| Matches expanding to a second refinery | 13/21 | most | PASS |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 1800s | - | - | 158s | 2 | 7 | 0 | 0 | 55 | 120 | 2 |
| A-cross | Bastion-Veil-rot1 | 361s | 0 | 1 | 158s | 2 | 4 | 0 | 0 | 64 | 128 | 0 |
| A-cross | Bastion-Resonance-rot0 | 348s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 55 | 108 | 0 |
| A-cross | Bastion-Resonance-rot1 | 340s | 0 | 1 | 158s | 1 | 4 | 0 | 0 | 55 | 115 | 0 |
| A-cross | Veil-Resonance-rot0 | 284s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 55 | 82 | 0 |
| A-cross | Veil-Resonance-rot1 | 343s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 55 | 104 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 365s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 55 | 110 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 542s | 1 | 0 | 158s | 0 | 4 | 0 | 0 | 55 | 166 | 0 |
| B-mirror | Veil-Veil-rot0 | 308s | 0 | 0 | 157s | 2 | 3 | 0 | 0 | 59 | 94 | 0 |
| B-mirror | Veil-Veil-rot1 | 376s | 1 | 0 | 157s | 0 | 4 | 0 | 0 | 57 | 136 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 387s | 1 | 1 | 158s | 1 | 4 | 0 | 0 | 55 | 138 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 1800s | - | - | 158s | 2 | 8 | 0 | 0 | 55 | 130 | 4 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1800s | - | - | 158s | 2 | 6 | 4 | 0 | 24 | 67 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 803s | 1 | 0 | 158s | 0 | 3 | 2 | 1 | 24 | 108 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 1800s | - | - | 158s | 2 | 7 | 0 | 0 | 55 | 120 | 2 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 361s | 0 | 1 | 158s | 2 | 4 | 0 | 0 | 64 | 128 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 515s | 0 | 0 | 158s | 0 | 0 | 0 | 0 | 66 | 123 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 411s | 0 | 1 | 158s | 0 | 1 | 0 | 0 | 64 | 117 | 0 |
| E-layout | 3-owners | 291s | 0 | 0 | 159s | 0 | 3 | 0 | 0 | 81 | 139 | 0 |
| E-layout | 4-owners | 216s | 3 | 3 | 167s | 0 | 1 | 0 | 0 | 110 | 161 | 0 |
| E-layout | 6-owners | 361s | 0 | 0 | 163s | 0 | 1 | 0 | 0 | 166 | 266 | 0 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
