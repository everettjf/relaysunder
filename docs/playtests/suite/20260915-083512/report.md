# Automated playtest suite

Matches: 30. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 576s | 720-1080s | FAIL |
| Match duration, P10-P90 | 331-1330s | P10 above 420s, P90 within 1242s | FAIL |
| Matches reaching relay overtime | 7/30 | resolved after 1080s | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player match duration, median | 646s | 720-1080s | FAIL |
| Rushed matches | 11 | 0 below 420s | FAIL |
| Matches that finished | 30/30 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 58% | 35%-65% | PASS |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 30/30 | most | PASS |
| Matches building a superweapon | 2/30 | more than none | PASS |
| Matches firing a superweapon | 2/30 | more than none | PASS |
| Matches expanding to a second refinery | 18/30 | most | PASS |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 394s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 55 | 135 | 0 |
| A-cross | Bastion-Veil-rot1 | 1330s | 1 | 0 | 158s | 0 | 3 | 0 | 0 | 58 | 151 | 0 |
| A-cross | Bastion-Resonance-rot0 | 367s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 56 | 117 | 0 |
| A-cross | Bastion-Resonance-rot1 | 376s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 55 | 119 | 0 |
| A-cross | Veil-Resonance-rot0 | 311s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 55 | 82 | 0 |
| A-cross | Veil-Resonance-rot1 | 397s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 55 | 123 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 442s | 0 | 0 | 158s | 0 | 3 | 0 | 0 | 57 | 129 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 1315s | 0 | 1 | 158s | 1 | 4 | 0 | 0 | 55 | 141 | 0 |
| B-mirror | Veil-Veil-rot0 | 335s | 0 | 0 | 157s | 2 | 3 | 0 | 0 | 58 | 105 | 0 |
| B-mirror | Veil-Veil-rot1 | 1142s | 1 | 0 | 157s | 2 | 4 | 0 | 0 | 56 | 139 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 601s | 1 | 1 | 158s | 0 | 4 | 0 | 0 | 56 | 149 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 491s | 0 | 1 | 158s | 1 | 4 | 0 | 0 | 55 | 145 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1330s | 0 | 0 | 158s | 0 | 3 | 1 | 1 | 24 | 108 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1064s | 0 | 1 | 158s | 1 | 3 | 2 | 2 | 24 | 74 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 394s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 55 | 135 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 1330s | 1 | 0 | 158s | 0 | 3 | 0 | 0 | 58 | 151 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 331s | 1 | 1 | 158s | 0 | 1 | 0 | 0 | 66 | 102 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 451s | 0 | 1 | 158s | 0 | 1 | 0 | 0 | 64 | 115 | 0 |
| E-layout | 3-owners | 331s | 0 | 0 | 159s | 0 | 3 | 0 | 0 | 81 | 148 | 0 |
| E-layout | 4-owners | 513s | 0 | 0 | 167s | 1 | 3 | 0 | 0 | 110 | 229 | 0 |
| E-layout | 6-owners | 257s | 3 | 3 | 163s | 0 | 1 | 0 | 0 | 166 | 255 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 1015s | 0 | 0 | 158s | 0 | 1 | 0 | 0 | 49 | 165 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 333s | 0 | 1 | 158s | 2 | 4 | 0 | 0 | 46 | 99 | 0 |
| G-coastal | 4-owners-coastal | 576s | 1 | 1 | 163s | 0 | 3 | 0 | 0 | 78 | 221 | 0 |
| F-player | Frontier Expanse-Bastion | 646s | 1 | 1 | 170s | 0 | 1 | 0 | 0 | 49 | 94 | 0 |
| F-player | Frontier Expanse-Veil | 607s | 1 | 1 | 171s | 2 | 4 | 0 | 0 | 55 | 78 | 0 |
| F-player | Tempest Coast-Bastion | 1330s | 0 | 0 | 170s | 1 | 7 | 0 | 0 | 52 | 53 | 0 |
| F-player | Tempest Coast-Veil | 1330s | 0 | 0 | 171s | 1 | 6 | 0 | 0 | 53 | 54 | 0 |
| F-player | Mesa Shelf-Bastion | 610s | 0 | 0 | 166s | 1 | 2 | 0 | 0 | 45 | 119 | 0 |
| F-player | Mesa Shelf-Veil | 595s | 1 | 1 | 165s | 2 | 3 | 0 | 0 | 46 | 91 | 0 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
