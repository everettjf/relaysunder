# Automated playtest suite

Matches: 87. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 544s | computer-versus-computer only, not a target | — |
| Match duration, P10-P90 | 365-892s | computer-versus-computer only, not a target | — |
| Matches reaching relay overtime | 5/87 | resolved after 1080s | PASS |
| Alliance matches resolved with no surviving enemy ally | 3/3 | all | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player median at Standard | 543s | 420-780s | PASS |
| Scripted-player median at Relaxed | 595s | 420-780s | PASS |
| Scripted-player median at Veteran | 578s | 420-780s | PASS |
| Rushed matches | 15 | computer-versus-computer only, not a target | — |
| Matches that finished | 87/87 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 50% | 35%-65% | PASS |
| First combat, median | 169s | at least 60s | PASS |
| Matches reaching a tech building | 85/87 | most | PASS |
| Matches building a superweapon | 15/87 | more than none | PASS |
| Matches firing a superweapon | 3/87 | more than none | PASS |
| Matches expanding to a second refinery | 68/87 | most | PASS |
| Errors | 0 | 0 | PASS |

## Focus-map scripted player by faction

All ordered matchups are included on Frontier Expanse, Tempest Coast and Mesa Shelf. Owner 0 uses one fixed diagnostic policy from the authored player start; these matches do not swap classic-map spawns. The table measures reachability and pacing, not human balance or faction win rates.

| Player faction | Finished | Player wins | Median duration | Median first combat |
|---|---:|---:|---:|---:|
| Bastion | 6/6 | 0/6 | 549s | 170s |
| Veil | 6/6 | 3/6 | 574s | 171s |
| Resonance | 6/6 | 1/6 | 526s | 170s |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 641s | 0 | 0 | 156s | 2 | 4 | 1 | 0 | 70 | 188 | 0 |
| A-cross | Bastion-Veil-rot1 | 387s | 0 | 1 | 155s | 2 | 3 | 0 | 0 | 55 | 106 | 0 |
| A-cross | Bastion-Resonance-rot0 | 370s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 54 | 100 | 0 |
| A-cross | Bastion-Resonance-rot1 | 352s | 0 | 1 | 156s | 2 | 3 | 0 | 0 | 53 | 102 | 0 |
| A-cross | Veil-Resonance-rot0 | 430s | 1 | 1 | 155s | 2 | 3 | 0 | 0 | 54 | 113 | 0 |
| A-cross | Veil-Resonance-rot1 | 365s | 0 | 1 | 156s | 2 | 3 | 0 | 0 | 53 | 106 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 318s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 53 | 88 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 409s | 0 | 1 | 156s | 2 | 3 | 0 | 0 | 55 | 126 | 0 |
| B-mirror | Veil-Veil-rot0 | 406s | 1 | 1 | 155s | 2 | 3 | 0 | 0 | 57 | 124 | 0 |
| B-mirror | Veil-Veil-rot1 | 455s | 0 | 1 | 155s | 2 | 3 | 0 | 0 | 58 | 134 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 450s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 53 | 116 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 456s | 0 | 1 | 156s | 2 | 3 | 0 | 0 | 53 | 140 | 0 |
| A-cross | Bastion-Veil-rot0@FrontierExpanse | 425s | 1 | 1 | 173s | 2 | 4 | 0 | 0 | 56 | 94 | 0 |
| A-cross | Bastion-Veil-rot1@FrontierExpanse | 631s | 0 | 1 | 173s | 2 | 3 | 2 | 0 | 56 | 120 | 0 |
| A-cross | Bastion-Resonance-rot0@FrontierExpanse | 574s | 0 | 0 | 175s | 2 | 3 | 1 | 0 | 56 | 113 | 0 |
| A-cross | Bastion-Resonance-rot1@FrontierExpanse | 641s | 0 | 1 | 175s | 2 | 3 | 1 | 0 | 56 | 109 | 0 |
| A-cross | Veil-Resonance-rot0@FrontierExpanse | 512s | 0 | 0 | 173s | 0 | 3 | 0 | 0 | 59 | 105 | 0 |
| A-cross | Veil-Resonance-rot1@FrontierExpanse | 480s | 0 | 1 | 173s | 2 | 3 | 1 | 0 | 56 | 98 | 0 |
| B-mirror | Bastion-Bastion-rot0@FrontierExpanse | 718s | 1 | 1 | 175s | 2 | 3 | 1 | 0 | 56 | 143 | 0 |
| B-mirror | Bastion-Bastion-rot1@FrontierExpanse | 858s | 1 | 0 | 175s | 2 | 3 | 0 | 0 | 56 | 156 | 0 |
| B-mirror | Veil-Veil-rot0@FrontierExpanse | 948s | 0 | 0 | 171s | 2 | 3 | 0 | 0 | 56 | 178 | 0 |
| B-mirror | Veil-Veil-rot1@FrontierExpanse | 716s | 0 | 1 | 171s | 2 | 3 | 2 | 0 | 67 | 124 | 0 |
| B-mirror | Resonance-Resonance-rot0@FrontierExpanse | 588s | 0 | 0 | 175s | 2 | 3 | 0 | 0 | 56 | 110 | 0 |
| B-mirror | Resonance-Resonance-rot1@FrontierExpanse | 924s | 1 | 0 | 175s | 2 | 3 | 0 | 0 | 56 | 143 | 0 |
| A-cross | Bastion-Veil-rot0@TempestCoast | 608s | 0 | 0 | 173s | 2 | 4 | 1 | 0 | 57 | 103 | 0 |
| A-cross | Bastion-Veil-rot1@TempestCoast | 542s | 0 | 1 | 173s | 0 | 4 | 0 | 0 | 53 | 97 | 0 |
| A-cross | Bastion-Resonance-rot0@TempestCoast | 680s | 1 | 1 | 175s | 2 | 4 | 1 | 0 | 59 | 106 | 0 |
| A-cross | Bastion-Resonance-rot1@TempestCoast | 889s | 1 | 0 | 175s | 0 | 3 | 0 | 0 | 69 | 99 | 0 |
| A-cross | Veil-Resonance-rot0@TempestCoast | 859s | 1 | 1 | 173s | 0 | 2 | 0 | 0 | 54 | 178 | 0 |
| A-cross | Veil-Resonance-rot1@TempestCoast | 544s | 0 | 1 | 173s | 2 | 4 | 0 | 0 | 58 | 72 | 0 |
| B-mirror | Bastion-Bastion-rot0@TempestCoast | 668s | 0 | 0 | 175s | 0 | 4 | 0 | 0 | 60 | 94 | 0 |
| B-mirror | Bastion-Bastion-rot1@TempestCoast | 647s | 1 | 0 | 175s | 2 | 4 | 0 | 0 | 60 | 97 | 0 |
| B-mirror | Veil-Veil-rot0@TempestCoast | 595s | 0 | 0 | 172s | 2 | 4 | 0 | 0 | 53 | 87 | 0 |
| B-mirror | Veil-Veil-rot1@TempestCoast | 678s | 1 | 0 | 172s | 2 | 4 | 0 | 0 | 48 | 104 | 0 |
| B-mirror | Resonance-Resonance-rot0@TempestCoast | 667s | 0 | 0 | 175s | 1 | 4 | 0 | 0 | 56 | 109 | 0 |
| B-mirror | Resonance-Resonance-rot1@TempestCoast | 505s | 1 | 0 | 175s | 2 | 4 | 0 | 0 | 55 | 81 | 0 |
| A-cross | Bastion-Veil-rot0@MesaShelf | 478s | 1 | 1 | 168s | 2 | 2 | 0 | 0 | 55 | 101 | 0 |
| A-cross | Bastion-Veil-rot1@MesaShelf | 579s | 1 | 0 | 168s | 2 | 3 | 0 | 0 | 53 | 106 | 0 |
| A-cross | Bastion-Resonance-rot0@MesaShelf | 587s | 0 | 0 | 169s | 2 | 3 | 0 | 0 | 54 | 118 | 0 |
| A-cross | Bastion-Resonance-rot1@MesaShelf | 469s | 0 | 1 | 169s | 2 | 2 | 0 | 0 | 55 | 99 | 0 |
| A-cross | Veil-Resonance-rot0@MesaShelf | 1242s | 0 | 0 | 168s | 0 | 0 | 0 | 0 | 53 | 162 | 0 |
| A-cross | Veil-Resonance-rot1@MesaShelf | 442s | 0 | 1 | 168s | 2 | 3 | 0 | 0 | 54 | 101 | 0 |
| B-mirror | Bastion-Bastion-rot0@MesaShelf | 423s | 0 | 0 | 169s | 0 | 2 | 0 | 0 | 64 | 98 | 0 |
| B-mirror | Bastion-Bastion-rot1@MesaShelf | 754s | 1 | 0 | 169s | 0 | 3 | 0 | 0 | 59 | 156 | 0 |
| B-mirror | Veil-Veil-rot0@MesaShelf | 801s | 0 | 0 | 167s | 0 | 1 | 0 | 0 | 52 | 142 | 0 |
| B-mirror | Veil-Veil-rot1@MesaShelf | 475s | 1 | 0 | 167s | 0 | 2 | 0 | 0 | 61 | 111 | 0 |
| B-mirror | Resonance-Resonance-rot0@MesaShelf | 1030s | 0 | 0 | 169s | 0 | 0 | 0 | 0 | 54 | 141 | 0 |
| B-mirror | Resonance-Resonance-rot1@MesaShelf | 770s | 1 | 0 | 169s | 2 | 3 | 0 | 0 | 58 | 121 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 892s | 0 | 0 | 156s | 2 | 4 | 2 | 1 | 26 | 150 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1242s | 0 | 1 | 156s | 0 | 2 | 2 | 1 | 26 | 204 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 641s | 0 | 0 | 156s | 2 | 4 | 1 | 0 | 70 | 188 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 387s | 0 | 1 | 155s | 2 | 3 | 0 | 0 | 55 | 106 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 243s | 1 | 1 | 155s | 0 | 2 | 0 | 0 | 58 | 64 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 651s | 1 | 0 | 155s | 0 | 1 | 0 | 0 | 59 | 130 | 0 |
| E-layout | 3-owners | 344s | 0 | 0 | 154s | 2 | 2 | 0 | 0 | 78 | 156 | 0 |
| E-layout | 4-owners | 266s | 1 | 1 | 160s | 0 | 1 | 0 | 0 | 109 | 190 | 0 |
| E-layout | 6-owners | 432s | 4 | 4 | 158s | 1 | 2 | 0 | 0 | 158 | 313 | 0 |
| H-alliance | coalition-3 | 212s | 1 | 1 | 154s | 4 | 4 | 0 | 0 | 78 | 67 | 0 |
| H-alliance | coalition-4 | 204s | 1 | 1 | 157s | 5 | 6 | 0 | 0 | 105 | 66 | 0 |
| H-alliance | teams-6 | 402s | 1 | 1 | 156s | 4 | 6 | 0 | 0 | 151 | 283 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 504s | 0 | 0 | 156s | 0 | 4 | 0 | 0 | 36 | 88 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 496s | 1 | 0 | 156s | 0 | 2 | 0 | 0 | 39 | 84 | 0 |
| G-coastal | 4-owners-coastal | 343s | 0 | 0 | 160s | 0 | 3 | 0 | 0 | 89 | 192 | 0 |
| F-player | Frontier Expanse-Bastion-vs-Veil | 469s | 1 | 1 | 170s | 1 | 2 | 0 | 0 | 52 | 84 | 0 |
| F-player | Frontier Expanse-Bastion-vs-Resonance | 679s | 1 | 1 | 173s | 2 | 5 | 1 | 0 | 56 | 98 | 0 |
| F-player | Frontier Expanse-Veil-vs-Bastion | 552s | 0 | 0 | 171s | 1 | 2 | 0 | 0 | 56 | 105 | 0 |
| F-player | Frontier Expanse-Veil-vs-Resonance | 1262s | 0 | 0 | 171s | 1 | 3 | 0 | 0 | 55 | 79 | 0 |
| F-player | Frontier Expanse-Resonance-vs-Bastion | 463s | 1 | 1 | 173s | 3 | 5 | 0 | 0 | 55 | 80 | 0 |
| F-player | Frontier Expanse-Resonance-vs-Veil | 482s | 1 | 1 | 170s | 3 | 5 | 0 | 0 | 53 | 75 | 0 |
| F-player | Tempest Coast-Bastion-vs-Veil | 549s | 1 | 1 | 170s | 2 | 7 | 0 | 0 | 53 | 75 | 0 |
| F-player | Tempest Coast-Bastion-vs-Resonance | 487s | 1 | 1 | 173s | 3 | 7 | 1 | 0 | 59 | 65 | 0 |
| F-player | Tempest Coast-Veil-vs-Bastion | 484s | 1 | 1 | 171s | 1 | 7 | 0 | 0 | 53 | 67 | 0 |
| F-player | Tempest Coast-Veil-vs-Resonance | 1242s | 0 | 0 | 171s | 1 | 8 | 0 | 0 | 53 | 63 | 0 |
| F-player | Tempest Coast-Resonance-vs-Bastion | 543s | 1 | 1 | 173s | 2 | 7 | 0 | 0 | 53 | 72 | 0 |
| F-player | Tempest Coast-Resonance-vs-Veil | 461s | 1 | 1 | 170s | 1 | 6 | 0 | 0 | 53 | 74 | 0 |
| F-player | Mesa Shelf-Bastion-vs-Veil | 531s | 1 | 1 | 166s | 1 | 3 | 0 | 0 | 49 | 85 | 0 |
| F-player | Mesa Shelf-Bastion-vs-Resonance | 699s | 1 | 1 | 167s | 2 | 6 | 0 | 0 | 51 | 89 | 0 |
| F-player | Mesa Shelf-Veil-vs-Bastion | 438s | 1 | 1 | 166s | 2 | 4 | 0 | 0 | 48 | 61 | 0 |
| F-player | Mesa Shelf-Veil-vs-Resonance | 574s | 1 | 1 | 166s | 3 | 6 | 0 | 0 | 49 | 76 | 0 |
| F-player | Mesa Shelf-Resonance-vs-Bastion | 544s | 1 | 1 | 167s | 2 | 5 | 0 | 0 | 49 | 96 | 0 |
| F-player | Mesa Shelf-Resonance-vs-Veil | 526s | 0 | 0 | 166s | 1 | 2 | 0 | 0 | 49 | 104 | 0 |
| F-player-difficulty | Frontier Expanse-Bastion-Relaxed | 1242s | 0 | 0 | 170s | 0 | 5 | 1 | 1 | 38 | 176 | 0 |
| F-player-difficulty | Frontier Expanse-Bastion-Veteran | 551s | 0 | 0 | 170s | 1 | 2 | 0 | 0 | 59 | 94 | 0 |
| F-player-difficulty | Tempest Coast-Bastion-Relaxed | 499s | 0 | 0 | 170s | 1 | 4 | 0 | 0 | 40 | 78 | 0 |
| F-player-difficulty | Tempest Coast-Bastion-Veteran | 722s | 1 | 1 | 170s | 2 | 7 | 0 | 0 | 57 | 85 | 0 |
| F-player-difficulty | Mesa Shelf-Bastion-Relaxed | 595s | 1 | 1 | 166s | 2 | 6 | 0 | 0 | 36 | 65 | 0 |
| F-player-difficulty | Mesa Shelf-Bastion-Veteran | 578s | 1 | 1 | 166s | 2 | 5 | 0 | 0 | 51 | 90 | 0 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
