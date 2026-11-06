# Automated playtest suite

Matches: 87. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 637s | computer-versus-computer only, not a target | — |
| Match duration, P10-P90 | 461-1242s | computer-versus-computer only, not a target | — |
| Matches reaching relay overtime | 15/87 | resolved after 1080s | PASS |
| Alliance matches resolved with no surviving enemy ally | 3/3 | all | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player median at Standard | 543s | 420-780s | PASS |
| Scripted-player median at Relaxed | 595s | 420-780s | PASS |
| Scripted-player median at Veteran | 578s | 420-780s | PASS |
| Rushed matches | 6 | computer-versus-computer only, not a target | — |
| Matches that finished | 87/87 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 44% | 35%-65% | PASS |
| First combat, median | 169s | at least 60s | PASS |
| Matches reaching a tech building | 84/87 | most | PASS |
| Matches building a superweapon | 3/87 | more than none | PASS |
| Matches firing a superweapon | 3/87 | more than none | PASS |
| Matches expanding to a second refinery | 57/87 | most | PASS |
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
| A-cross | Bastion-Veil-rot0 | 673s | 1 | 1 | 157s | 2 | 3 | 0 | 0 | 52 | 137 | 0 |
| A-cross | Bastion-Veil-rot1 | 676s | 0 | 1 | 157s | 0 | 3 | 0 | 0 | 52 | 119 | 0 |
| A-cross | Bastion-Resonance-rot0 | 631s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 52 | 107 | 0 |
| A-cross | Bastion-Resonance-rot1 | 620s | 1 | 0 | 158s | 0 | 1 | 0 | 0 | 52 | 116 | 0 |
| A-cross | Veil-Resonance-rot0 | 1103s | 1 | 1 | 157s | 0 | 2 | 0 | 0 | 52 | 147 | 0 |
| A-cross | Veil-Resonance-rot1 | 718s | 0 | 1 | 157s | 0 | 2 | 0 | 0 | 52 | 105 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 551s | 0 | 0 | 158s | 0 | 2 | 0 | 0 | 52 | 109 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 622s | 1 | 0 | 158s | 0 | 2 | 0 | 0 | 52 | 130 | 0 |
| B-mirror | Veil-Veil-rot0 | 1242s | 2 | - | 156s | 0 | 0 | 0 | 0 | 52 | 125 | 0 |
| B-mirror | Veil-Veil-rot1 | 1242s | 0 | 1 | 157s | 0 | 1 | 0 | 0 | 52 | 144 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 585s | 1 | 1 | 158s | 2 | 3 | 0 | 0 | 52 | 107 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 1242s | 2 | - | 158s | 0 | 0 | 0 | 0 | 52 | 125 | 0 |
| A-cross | Bastion-Veil-rot0@FrontierExpanse | 721s | 1 | 1 | 174s | 0 | 3 | 0 | 0 | 58 | 129 | 0 |
| A-cross | Bastion-Veil-rot1@FrontierExpanse | 629s | 1 | 0 | 175s | 2 | 3 | 0 | 0 | 59 | 127 | 0 |
| A-cross | Bastion-Resonance-rot0@FrontierExpanse | 537s | 0 | 0 | 176s | 0 | 3 | 0 | 0 | 58 | 107 | 0 |
| A-cross | Bastion-Resonance-rot1@FrontierExpanse | 558s | 0 | 1 | 176s | 2 | 3 | 0 | 0 | 58 | 111 | 0 |
| A-cross | Veil-Resonance-rot0@FrontierExpanse | 637s | 0 | 0 | 176s | 2 | 3 | 0 | 0 | 60 | 105 | 0 |
| A-cross | Veil-Resonance-rot1@FrontierExpanse | 1135s | 0 | 1 | 174s | 2 | 3 | 0 | 0 | 66 | 198 | 0 |
| B-mirror | Bastion-Bastion-rot0@FrontierExpanse | 490s | 1 | 1 | 176s | 2 | 3 | 0 | 0 | 58 | 112 | 0 |
| B-mirror | Bastion-Bastion-rot1@FrontierExpanse | 740s | 1 | 0 | 176s | 2 | 3 | 0 | 0 | 72 | 129 | 0 |
| B-mirror | Veil-Veil-rot0@FrontierExpanse | 893s | 1 | 1 | 174s | 2 | 3 | 0 | 0 | 60 | 131 | 0 |
| B-mirror | Veil-Veil-rot1@FrontierExpanse | 634s | 0 | 1 | 173s | 0 | 1 | 0 | 0 | 58 | 125 | 0 |
| B-mirror | Resonance-Resonance-rot0@FrontierExpanse | 992s | 1 | 1 | 176s | 0 | 3 | 0 | 0 | 60 | 166 | 0 |
| B-mirror | Resonance-Resonance-rot1@FrontierExpanse | 919s | 1 | 0 | 176s | 2 | 1 | 0 | 0 | 58 | 155 | 0 |
| A-cross | Bastion-Veil-rot0@TempestCoast | 583s | 0 | 0 | 176s | 1 | 2 | 0 | 0 | 59 | 108 | 0 |
| A-cross | Bastion-Veil-rot1@TempestCoast | 1222s | 1 | 0 | 175s | 1 | 4 | 0 | 0 | 59 | 148 | 0 |
| A-cross | Bastion-Resonance-rot0@TempestCoast | 781s | 0 | 0 | 178s | 2 | 2 | 0 | 0 | 59 | 119 | 0 |
| A-cross | Bastion-Resonance-rot1@TempestCoast | 758s | 0 | 1 | 178s | 0 | 1 | 0 | 0 | 49 | 108 | 0 |
| A-cross | Veil-Resonance-rot0@TempestCoast | 699s | 0 | 0 | 175s | 2 | 4 | 0 | 0 | 74 | 104 | 0 |
| A-cross | Veil-Resonance-rot1@TempestCoast | 677s | 0 | 1 | 176s | 0 | 2 | 0 | 0 | 53 | 114 | 0 |
| B-mirror | Bastion-Bastion-rot0@TempestCoast | 771s | 1 | 1 | 178s | 2 | 4 | 0 | 0 | 74 | 120 | 0 |
| B-mirror | Bastion-Bastion-rot1@TempestCoast | 854s | 1 | 0 | 178s | 2 | 4 | 0 | 0 | 54 | 115 | 0 |
| B-mirror | Veil-Veil-rot0@TempestCoast | 795s | 0 | 0 | 173s | 2 | 3 | 0 | 0 | 62 | 112 | 0 |
| B-mirror | Veil-Veil-rot1@TempestCoast | 642s | 1 | 0 | 173s | 2 | 4 | 0 | 0 | 51 | 107 | 0 |
| B-mirror | Resonance-Resonance-rot0@TempestCoast | 681s | 0 | 0 | 178s | 2 | 4 | 0 | 0 | 59 | 104 | 0 |
| B-mirror | Resonance-Resonance-rot1@TempestCoast | 737s | 0 | 1 | 178s | 2 | 4 | 0 | 0 | 60 | 119 | 0 |
| A-cross | Bastion-Veil-rot0@MesaShelf | 1109s | 1 | 1 | 167s | 0 | 2 | 0 | 0 | 73 | 181 | 0 |
| A-cross | Bastion-Veil-rot1@MesaShelf | 686s | 0 | 1 | 167s | 2 | 3 | 0 | 0 | 72 | 141 | 0 |
| A-cross | Bastion-Resonance-rot0@MesaShelf | 594s | 0 | 0 | 169s | 0 | 2 | 0 | 0 | 48 | 105 | 0 |
| A-cross | Bastion-Resonance-rot1@MesaShelf | 504s | 0 | 1 | 169s | 1 | 2 | 0 | 0 | 49 | 100 | 0 |
| A-cross | Veil-Resonance-rot0@MesaShelf | 569s | 0 | 0 | 167s | 0 | 2 | 0 | 0 | 50 | 100 | 0 |
| A-cross | Veil-Resonance-rot1@MesaShelf | 261s | 0 | 1 | 167s | 2 | 2 | 0 | 0 | 47 | 45 | 0 |
| B-mirror | Bastion-Bastion-rot0@MesaShelf | 1461s | 1 | 1 | 169s | 0 | 0 | 0 | 0 | 70 | 231 | 0 |
| B-mirror | Bastion-Bastion-rot1@MesaShelf | 745s | 1 | 0 | 169s | 0 | 1 | 0 | 0 | 61 | 135 | 0 |
| B-mirror | Veil-Veil-rot0@MesaShelf | 281s | 1 | 1 | 166s | 2 | 2 | 0 | 0 | 48 | 43 | 0 |
| B-mirror | Veil-Veil-rot1@MesaShelf | 250s | 0 | 1 | 166s | 2 | 2 | 0 | 0 | 48 | 42 | 0 |
| B-mirror | Resonance-Resonance-rot0@MesaShelf | 803s | 0 | 0 | 169s | 0 | 2 | 0 | 0 | 57 | 125 | 0 |
| B-mirror | Resonance-Resonance-rot1@MesaShelf | 953s | 0 | 1 | 169s | 1 | 3 | 0 | 0 | 57 | 140 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1242s | 1 | 1 | 155s | 0 | 3 | 0 | 1 | 25 | 170 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1242s | 0 | 1 | 155s | 0 | 2 | 0 | 1 | 25 | 181 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 673s | 1 | 1 | 157s | 2 | 3 | 0 | 0 | 52 | 137 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 676s | 0 | 1 | 157s | 0 | 3 | 0 | 0 | 52 | 119 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 591s | 0 | 0 | 156s | 0 | 1 | 0 | 0 | 59 | 122 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 1242s | 1 | 0 | 156s | 0 | 1 | 0 | 0 | 59 | 115 | 0 |
| E-layout | 3-owners | 541s | 1 | 1 | 160s | 0 | 3 | 0 | 0 | 80 | 159 | 0 |
| E-layout | 4-owners | 1241s | 0 | 0 | 162s | 0 | 1 | 0 | 0 | 104 | 220 | 0 |
| E-layout | 6-owners | 504s | 0 | 0 | 161s | 3 | 3 | 0 | 0 | 154 | 296 | 0 |
| H-alliance | coalition-3 | 202s | 1 | 1 | 157s | 2 | 2 | 0 | 0 | 78 | 75 | 0 |
| H-alliance | coalition-4 | 209s | 1 | 1 | 155s | 6 | 5 | 0 | 0 | 101 | 67 | 0 |
| H-alliance | teams-6 | 425s | 4 | 4 | 160s | 2 | 2 | 0 | 0 | 154 | 284 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 380s | 0 | 0 | 157s | 2 | 3 | 0 | 0 | 32 | 76 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 486s | 1 | 0 | 159s | 2 | 4 | 0 | 0 | 37 | 73 | 0 |
| G-coastal | 4-owners-coastal | 704s | 3 | 3 | 162s | 3 | 4 | 0 | 0 | 68 | 274 | 0 |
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
