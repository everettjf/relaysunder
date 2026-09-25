# Automated playtest suite

Matches: 21. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 294s | 720-1080s | FAIL |
| Match duration, P10-P90 | 209-565s | inside the target band | FAIL |
| Rushed matches | 16 | 0 below 420s | FAIL |
| Matches that finished | 21/21 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 75% | 35%-65% | FAIL |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 21/21 | most | PASS |
| Matches building a superweapon | 0/21 | more than none | FAIL |
| Matches firing a superweapon | 0/21 | more than none | FAIL |
| Matches expanding to a second refinery | 1/21 | most | FAIL |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 232s | 0 | 0 | 158s | 0 | 1 | 0 | 0 | 57 | 63 |
| A-cross | Bastion-Veil-rot1 | 230s | 1 | 0 | 158s | 0 | 2 | 0 | 0 | 55 | 61 |
| A-cross | Bastion-Resonance-rot0 | 295s | 0 | 0 | 159s | 0 | 2 | 0 | 0 | 54 | 77 |
| A-cross | Bastion-Resonance-rot1 | 289s | 0 | 1 | 159s | 1 | 2 | 0 | 0 | 56 | 80 |
| A-cross | Veil-Resonance-rot0 | 223s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 54 | 60 |
| A-cross | Veil-Resonance-rot1 | 223s | 0 | 1 | 158s | 0 | 2 | 0 | 0 | 56 | 56 |
| B-mirror | Bastion-Bastion-rot0 | 314s | 0 | 0 | 159s | 0 | 2 | 0 | 0 | 55 | 90 |
| B-mirror | Bastion-Bastion-rot1 | 347s | 0 | 1 | 159s | 0 | 2 | 0 | 0 | 55 | 86 |
| B-mirror | Veil-Veil-rot0 | 209s | 0 | 0 | 157s | 0 | 1 | 0 | 0 | 55 | 59 |
| B-mirror | Veil-Veil-rot1 | 365s | 1 | 0 | 157s | 0 | 2 | 0 | 0 | 58 | 88 |
| B-mirror | Resonance-Resonance-rot0 | 565s | 0 | 0 | 159s | 0 | 2 | 0 | 0 | 54 | 108 |
| B-mirror | Resonance-Resonance-rot1 | 463s | 1 | 0 | 159s | 0 | 2 | 0 | 0 | 55 | 102 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 823s | 1 | 1 | 158s | 0 | 4 | 0 | 0 | 24 | 117 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 571s | 0 | 1 | 158s | 0 | 4 | 0 | 0 | 23 | 83 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 232s | 0 | 0 | 158s | 0 | 1 | 0 | 0 | 57 | 63 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 230s | 1 | 0 | 158s | 0 | 2 | 0 | 0 | 55 | 61 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 294s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 65 | 98 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 446s | 0 | 1 | 158s | 0 | 1 | 0 | 0 | 64 | 116 |
| E-layout | 3-owners | 205s | 0 | 0 | 136s | 0 | 1 | 0 | 0 | 85 | 108 |
| E-layout | 4-owners | 208s | 3 | 3 | 136s | 0 | 1 | 0 | 0 | 120 | 158 |
| E-layout | 6-owners | 312s | 0 | 0 | 139s | 0 | 1 | 0 | 0 | 180 | 268 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
