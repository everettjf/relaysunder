# Automated playtest suite

Matches: 51. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 508s | computer-versus-computer only, not a target | — |
| Match duration, P10-P90 | 348-1237s | computer-versus-computer only, not a target | — |
| Matches reaching relay overtime | 6/51 | resolved after 1080s | PASS |
| Alliance matches resolved with no surviving enemy ally | 3/3 | all | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player median at Standard | 555s | 420-780s | PASS |
| Scripted-player median at Relaxed | 601s | 420-780s | PASS |
| Scripted-player median at Veteran | 581s | 420-780s | PASS |
| Rushed matches | 9 | computer-versus-computer only, not a target | — |
| Matches that finished | 51/51 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 50% | 35%-65% | PASS |
| First combat, median | 163s | at least 60s | PASS |
| Matches reaching a tech building | 50/51 | most | PASS |
| Matches building a superweapon | 5/51 | more than none | PASS |
| Matches firing a superweapon | 2/51 | more than none | PASS |
| Matches expanding to a second refinery | 47/51 | most | PASS |
| Errors | 0 | 0 | PASS |

## Focus-map scripted player by faction

All ordered matchups are included on Frontier Expanse, Tempest Coast and Mesa Shelf. Owner 0 uses one fixed diagnostic policy from the authored player start; these matches do not swap classic-map spawns. The table measures reachability and pacing, not human balance or faction win rates.

| Player faction | Finished | Player wins | Median duration | Median first combat |
|---|---:|---:|---:|---:|
| Bastion | 6/6 | 0/6 | 565s | 170s |
| Veil | 6/6 | 2/6 | 566s | 171s |
| Resonance | 6/6 | 2/6 | 465s | 170s |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 957s | 0 | 0 | 157s | 1 | 4 | 0 | 0 | 61 | 205 | 0 |
| A-cross | Bastion-Veil-rot1 | 463s | 0 | 1 | 157s | 2 | 4 | 0 | 0 | 57 | 161 | 0 |
| A-cross | Bastion-Resonance-rot0 | 316s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 54 | 91 | 0 |
| A-cross | Bastion-Resonance-rot1 | 349s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 53 | 89 | 0 |
| A-cross | Veil-Resonance-rot0 | 492s | 0 | 0 | 157s | 2 | 4 | 0 | 0 | 56 | 184 | 0 |
| A-cross | Veil-Resonance-rot1 | 491s | 1 | 0 | 157s | 2 | 4 | 0 | 0 | 62 | 176 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 411s | 1 | 1 | 158s | 2 | 3 | 0 | 0 | 55 | 148 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 348s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 54 | 108 | 0 |
| B-mirror | Veil-Veil-rot0 | 313s | 0 | 0 | 157s | 2 | 3 | 0 | 0 | 52 | 84 | 0 |
| B-mirror | Veil-Veil-rot1 | 447s | 1 | 0 | 157s | 2 | 4 | 0 | 0 | 57 | 159 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 430s | 1 | 1 | 158s | 2 | 3 | 0 | 0 | 54 | 157 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 975s | 0 | 1 | 158s | 1 | 4 | 1 | 0 | 54 | 216 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1242s | 0 | 0 | 158s | 0 | 1 | 2 | 1 | 24 | 152 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 846s | 1 | 0 | 158s | 1 | 4 | 2 | 1 | 24 | 148 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 957s | 0 | 0 | 157s | 1 | 4 | 0 | 0 | 61 | 205 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 463s | 0 | 1 | 157s | 2 | 4 | 0 | 0 | 57 | 161 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 479s | 1 | 1 | 158s | 2 | 3 | 0 | 0 | 56 | 121 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 993s | 1 | 0 | 158s | 0 | 0 | 0 | 0 | 56 | 160 | 0 |
| E-layout | 3-owners | 277s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 83 | 139 | 0 |
| E-layout | 4-owners | 409s | 3 | 3 | 166s | 0 | 1 | 0 | 0 | 109 | 197 | 0 |
| E-layout | 6-owners | 508s | 3 | 3 | 162s | 3 | 3 | 0 | 0 | 162 | 305 | 0 |
| H-alliance | coalition-3 | 262s | 1 | 1 | 158s | 6 | 6 | 0 | 0 | 82 | 93 | 0 |
| H-alliance | coalition-4 | 200s | 1 | 1 | 157s | 2 | 6 | 0 | 0 | 103 | 65 | 0 |
| H-alliance | teams-6 | 508s | 1 | 1 | 160s | 3 | 5 | 0 | 0 | 159 | 332 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 1237s | 0 | 0 | 158s | 1 | 5 | 0 | 0 | 57 | 200 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 541s | 0 | 1 | 158s | 2 | 5 | 0 | 0 | 52 | 201 | 0 |
| G-coastal | 4-owners-coastal | 1242s | 3 | 3 | 163s | 0 | 5 | 0 | 0 | 72 | 265 | 0 |
| F-player | Frontier Expanse-Bastion-vs-Veil | 477s | 1 | 1 | 170s | 3 | 5 | 0 | 0 | 56 | 81 | 0 |
| F-player | Frontier Expanse-Bastion-vs-Resonance | 555s | 1 | 1 | 173s | 2 | 5 | 0 | 0 | 54 | 108 | 0 |
| F-player | Frontier Expanse-Veil-vs-Bastion | 507s | 1 | 1 | 171s | 2 | 4 | 0 | 0 | 54 | 84 | 0 |
| F-player | Frontier Expanse-Veil-vs-Resonance | 591s | 1 | 1 | 171s | 1 | 4 | 0 | 0 | 55 | 89 | 0 |
| F-player | Frontier Expanse-Resonance-vs-Bastion | 461s | 1 | 1 | 173s | 3 | 5 | 0 | 0 | 57 | 73 | 0 |
| F-player | Frontier Expanse-Resonance-vs-Veil | 678s | 0 | 0 | 170s | 1 | 2 | 0 | 0 | 52 | 123 | 0 |
| F-player | Tempest Coast-Bastion-vs-Veil | 526s | 1 | 1 | 170s | 2 | 7 | 0 | 0 | 53 | 68 | 0 |
| F-player | Tempest Coast-Bastion-vs-Resonance | 611s | 1 | 1 | 173s | 2 | 7 | 0 | 0 | 53 | 79 | 0 |
| F-player | Tempest Coast-Veil-vs-Bastion | 500s | 1 | 1 | 171s | 1 | 5 | 0 | 0 | 53 | 72 | 0 |
| F-player | Tempest Coast-Veil-vs-Resonance | 1242s | 0 | 0 | 171s | 1 | 7 | 0 | 0 | 53 | 69 | 0 |
| F-player | Tempest Coast-Resonance-vs-Bastion | 464s | 1 | 1 | 173s | 3 | 7 | 1 | 0 | 54 | 57 | 0 |
| F-player | Tempest Coast-Resonance-vs-Veil | 454s | 1 | 1 | 170s | 1 | 7 | 0 | 0 | 53 | 62 | 0 |
| F-player | Mesa Shelf-Bastion-vs-Veil | 565s | 1 | 1 | 166s | 2 | 5 | 0 | 0 | 49 | 85 | 0 |
| F-player | Mesa Shelf-Bastion-vs-Resonance | 631s | 1 | 1 | 167s | 2 | 6 | 0 | 0 | 49 | 94 | 0 |
| F-player | Mesa Shelf-Veil-vs-Bastion | 566s | 0 | 0 | 166s | 1 | 2 | 0 | 0 | 49 | 103 | 0 |
| F-player | Mesa Shelf-Veil-vs-Resonance | 534s | 1 | 1 | 166s | 2 | 4 | 0 | 0 | 51 | 74 | 0 |
| F-player | Mesa Shelf-Resonance-vs-Bastion | 465s | 1 | 1 | 167s | 1 | 4 | 0 | 0 | 51 | 70 | 0 |
| F-player | Mesa Shelf-Resonance-vs-Veil | 1242s | 0 | 0 | 166s | 1 | 3 | 0 | 0 | 49 | 76 | 0 |
| F-player-difficulty | Frontier Expanse-Bastion-Relaxed | 1242s | 0 | 0 | 170s | 1 | 6 | 2 | 0 | 38 | 157 | 0 |
| F-player-difficulty | Frontier Expanse-Bastion-Veteran | 713s | 0 | 0 | 170s | 1 | 2 | 0 | 0 | 59 | 134 | 0 |
| F-player-difficulty | Tempest Coast-Bastion-Relaxed | 510s | 0 | 0 | 170s | 1 | 4 | 0 | 0 | 40 | 82 | 0 |
| F-player-difficulty | Tempest Coast-Bastion-Veteran | 581s | 1 | 1 | 170s | 2 | 7 | 0 | 0 | 58 | 64 | 0 |
| F-player-difficulty | Mesa Shelf-Bastion-Relaxed | 601s | 0 | 0 | 166s | 1 | 4 | 0 | 0 | 38 | 95 | 0 |
| F-player-difficulty | Mesa Shelf-Bastion-Veteran | 491s | 1 | 1 | 166s | 1 | 3 | 0 | 0 | 52 | 79 | 0 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
