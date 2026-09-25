# Automated playtest suite

Matches: 21. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 388s | 720-1080s | FAIL |
| Match duration, P10-P90 | 310-551s | inside the target band | FAIL |
| Rushed matches | 14 | 0 below 420s | FAIL |
| Matches that finished | 21/21 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 58% | 35%-65% | PASS |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 20/21 | most | PASS |
| Matches building a superweapon | 1/21 | more than none | PASS |
| Matches firing a superweapon | 0/21 | more than none | FAIL |
| Matches expanding to a second refinery | 1/21 | most | FAIL |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Loser at home | Winner at own core |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 376s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 52 | 93 | 0 | 12 |
| A-cross | Bastion-Veil-rot1 | 388s | 0 | 1 | 158s | 0 | 2 | 0 | 0 | 52 | 98 | 0 | 6 |
| A-cross | Bastion-Resonance-rot0 | 310s | 0 | 0 | 159s | 0 | 2 | 0 | 0 | 52 | 83 | 0 | 10 |
| A-cross | Bastion-Resonance-rot1 | 326s | 0 | 1 | 159s | 0 | 2 | 0 | 0 | 52 | 81 | 0 | 13 |
| A-cross | Veil-Resonance-rot0 | 450s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 52 | 93 | 0 | 10 |
| A-cross | Veil-Resonance-rot1 | 316s | 0 | 1 | 158s | 0 | 2 | 0 | 0 | 52 | 82 | 0 | 9 |
| B-mirror | Bastion-Bastion-rot0 | 551s | 0 | 0 | 159s | 0 | 2 | 0 | 0 | 52 | 106 | 0 | 8 |
| B-mirror | Bastion-Bastion-rot1 | 651s | 1 | 0 | 159s | 0 | 1 | 0 | 0 | 52 | 119 | 0 | 7 |
| B-mirror | Veil-Veil-rot0 | 388s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 52 | 85 | 0 | 8 |
| B-mirror | Veil-Veil-rot1 | 331s | 0 | 1 | 158s | 0 | 2 | 0 | 0 | 52 | 83 | 0 | 11 |
| B-mirror | Resonance-Resonance-rot0 | 446s | 1 | 1 | 159s | 0 | 2 | 0 | 0 | 53 | 93 | 0 | 8 |
| B-mirror | Resonance-Resonance-rot1 | 508s | 1 | 0 | 159s | 0 | 2 | 0 | 0 | 52 | 94 | 0 | 8 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 761s | 0 | 0 | 158s | 0 | 4 | 1 | 0 | 23 | 93 | 0 | 10 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 410s | 0 | 1 | 158s | 0 | 4 | 0 | 0 | 23 | 72 | 0 | 7 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 376s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 52 | 93 | 0 | 12 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 388s | 0 | 1 | 158s | 0 | 2 | 0 | 0 | 52 | 98 | 0 | 6 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 514s | 1 | 1 | 158s | 0 | 0 | 0 | 0 | 66 | 116 | 0 | 8 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 313s | 0 | 1 | 158s | 0 | 1 | 0 | 0 | 64 | 105 | 0 | 11 |
| E-layout | 3-owners | 199s | 0 | 0 | 159s | 0 | 1 | 0 | 0 | 80 | 97 | 0 | 6 |
| E-layout | 4-owners | 210s | 2 | 2 | 167s | 0 | 1 | 0 | 0 | 112 | 154 | 0 | 9 |
| E-layout | 6-owners | 344s | 3 | 3 | 163s | 0 | 1 | 0 | 0 | 171 | 265 | 0 | 6 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
