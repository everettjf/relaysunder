# Automated playtest suite

Matches: 21. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 388s | 720-1080s | FAIL |
| Match duration, P10-P90 | 282-518s | inside the target band | FAIL |
| Rushed matches | 15 | 0 below 420s | FAIL |
| Matches that finished | 21/21 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 58% | 35%-65% | PASS |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 20/21 | most | PASS |
| Matches building a superweapon | 0/21 | more than none | FAIL |
| Matches firing a superweapon | 0/21 | more than none | FAIL |
| Matches expanding to a second refinery | 1/21 | most | FAIL |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Loser at home | Winner at own core |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 376s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 52 | 93 | 0 | 17600 |
| A-cross | Bastion-Veil-rot1 | 388s | 0 | 1 | 158s | 0 | 2 | 0 | 0 | 52 | 98 | 0 | 17600 |
| A-cross | Bastion-Resonance-rot0 | 310s | 0 | 0 | 159s | 0 | 2 | 0 | 0 | 52 | 83 | 0 | 16320 |
| A-cross | Bastion-Resonance-rot1 | 326s | 0 | 1 | 159s | 0 | 2 | 0 | 0 | 52 | 81 | 0 | 16480 |
| A-cross | Veil-Resonance-rot0 | 450s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 52 | 93 | 0 | 22400 |
| A-cross | Veil-Resonance-rot1 | 316s | 0 | 1 | 158s | 0 | 2 | 0 | 0 | 52 | 82 | 0 | 16480 |
| B-mirror | Bastion-Bastion-rot0 | 551s | 0 | 0 | 159s | 0 | 2 | 0 | 0 | 52 | 106 | 0 | 20640 |
| B-mirror | Bastion-Bastion-rot1 | 637s | 1 | 0 | 159s | 0 | 1 | 0 | 0 | 52 | 119 | 0 | 20640 |
| B-mirror | Veil-Veil-rot0 | 388s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 52 | 85 | 0 | 17760 |
| B-mirror | Veil-Veil-rot1 | 331s | 0 | 1 | 158s | 0 | 2 | 0 | 0 | 52 | 83 | 0 | 16640 |
| B-mirror | Resonance-Resonance-rot0 | 483s | 1 | 1 | 159s | 0 | 2 | 0 | 0 | 53 | 95 | 0 | 19840 |
| B-mirror | Resonance-Resonance-rot1 | 514s | 1 | 0 | 159s | 0 | 2 | 0 | 0 | 52 | 96 | 0 | 19200 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 414s | 1 | 1 | 158s | 0 | 4 | 0 | 0 | 24 | 73 | 0 | 17920 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 416s | 0 | 1 | 158s | 0 | 4 | 0 | 0 | 23 | 74 | 0 | 17920 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 376s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 52 | 93 | 0 | 17600 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 388s | 0 | 1 | 158s | 0 | 2 | 0 | 0 | 52 | 98 | 0 | 17600 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 518s | 1 | 1 | 158s | 0 | 0 | 0 | 0 | 66 | 110 | 0 | 17760 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 313s | 0 | 1 | 158s | 0 | 1 | 0 | 0 | 64 | 105 | 0 | 16640 |
| E-layout | 3-owners | 199s | 0 | 0 | 159s | 0 | 1 | 0 | 0 | 80 | 97 | 0 | 17760 |
| E-layout | 4-owners | 269s | 3 | 3 | 167s | 0 | 1 | 0 | 0 | 112 | 176 | 0 | 28480 |
| E-layout | 6-owners | 282s | 3 | 3 | 163s | 0 | 1 | 0 | 0 | 171 | 253 | 0 | 39200 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
