# Automated playtest suite

Matches: 87. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 564s | computer-versus-computer only, not a target | — |
| Match duration, P10-P90 | 392-915s | computer-versus-computer only, not a target | — |
| Matches reaching relay overtime | 8/87 | resolved after 1080s | PASS |
| Alliance matches resolved with no surviving enemy ally | 3/3 | all | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player median at Standard | 543s | 420-780s | PASS |
| Scripted-player median at Relaxed | 595s | 420-780s | PASS |
| Scripted-player median at Veteran | 578s | 420-780s | PASS |
| Rushed matches | 14 | computer-versus-computer only, not a target | — |
| Matches that finished | 87/87 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 54% | 35%-65% | PASS |
| First combat, median | 170s | at least 60s | PASS |
| Matches reaching a tech building | 84/87 | most | PASS |
| Matches building a superweapon | 13/87 | more than none | PASS |
| Matches firing a superweapon | 3/87 | more than none | PASS |
| Matches expanding to a second refinery | 66/87 | most | PASS |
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
| A-cross | Bastion-Veil-rot0 | 456s | 1 | 1 | 156s | 2 | 2 | 0 | 0 | 52 | 104 | 0 |
| A-cross | Bastion-Veil-rot1 | 392s | 0 | 1 | 155s | 2 | 3 | 0 | 0 | 54 | 91 | 0 |
| A-cross | Bastion-Resonance-rot0 | 415s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 52 | 103 | 0 |
| A-cross | Bastion-Resonance-rot1 | 424s | 0 | 1 | 156s | 1 | 3 | 0 | 0 | 53 | 99 | 0 |
| A-cross | Veil-Resonance-rot0 | 399s | 1 | 1 | 155s | 2 | 3 | 0 | 0 | 53 | 105 | 0 |
| A-cross | Veil-Resonance-rot1 | 326s | 0 | 1 | 156s | 2 | 3 | 0 | 0 | 53 | 89 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 474s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 52 | 95 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 846s | 0 | 1 | 156s | 2 | 2 | 0 | 0 | 57 | 165 | 0 |
| B-mirror | Veil-Veil-rot0 | 339s | 1 | 1 | 155s | 2 | 3 | 0 | 0 | 52 | 85 | 0 |
| B-mirror | Veil-Veil-rot1 | 312s | 0 | 1 | 155s | 2 | 3 | 0 | 0 | 53 | 82 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 294s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 52 | 84 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 565s | 1 | 0 | 156s | 0 | 3 | 0 | 0 | 53 | 138 | 0 |
| A-cross | Bastion-Veil-rot0@FrontierExpanse | 1242s | 1 | 1 | 172s | 0 | 2 | 1 | 1 | 55 | 286 | 0 |
| A-cross | Bastion-Veil-rot1@FrontierExpanse | 581s | 1 | 0 | 172s | 2 | 3 | 0 | 0 | 56 | 121 | 0 |
| A-cross | Bastion-Resonance-rot0@FrontierExpanse | 464s | 0 | 0 | 174s | 2 | 3 | 0 | 0 | 57 | 93 | 0 |
| A-cross | Bastion-Resonance-rot1@FrontierExpanse | 564s | 0 | 1 | 173s | 2 | 3 | 0 | 0 | 59 | 116 | 0 |
| A-cross | Veil-Resonance-rot0@FrontierExpanse | 596s | 0 | 0 | 172s | 2 | 3 | 0 | 0 | 56 | 108 | 0 |
| A-cross | Veil-Resonance-rot1@FrontierExpanse | 1181s | 1 | 0 | 172s | 0 | 0 | 0 | 0 | 56 | 238 | 0 |
| B-mirror | Bastion-Bastion-rot0@FrontierExpanse | 607s | 0 | 0 | 174s | 2 | 3 | 0 | 0 | 57 | 121 | 0 |
| B-mirror | Bastion-Bastion-rot1@FrontierExpanse | 574s | 1 | 0 | 173s | 2 | 3 | 0 | 0 | 57 | 120 | 0 |
| B-mirror | Veil-Veil-rot0@FrontierExpanse | 1104s | 1 | 1 | 171s | 0 | 2 | 0 | 0 | 54 | 171 | 0 |
| B-mirror | Veil-Veil-rot1@FrontierExpanse | 676s | 1 | 0 | 171s | 2 | 3 | 1 | 0 | 53 | 138 | 0 |
| B-mirror | Resonance-Resonance-rot0@FrontierExpanse | 628s | 0 | 0 | 174s | 2 | 3 | 0 | 0 | 58 | 115 | 0 |
| B-mirror | Resonance-Resonance-rot1@FrontierExpanse | 708s | 1 | 0 | 173s | 2 | 3 | 1 | 0 | 58 | 129 | 0 |
| A-cross | Bastion-Veil-rot0@TempestCoast | 686s | 0 | 0 | 172s | 2 | 4 | 1 | 0 | 54 | 114 | 0 |
| A-cross | Bastion-Veil-rot1@TempestCoast | 622s | 0 | 1 | 173s | 0 | 4 | 0 | 0 | 46 | 103 | 0 |
| A-cross | Bastion-Resonance-rot0@TempestCoast | 612s | 0 | 0 | 174s | 0 | 4 | 0 | 0 | 56 | 96 | 0 |
| A-cross | Bastion-Resonance-rot1@TempestCoast | 1132s | 1 | 0 | 174s | 2 | 4 | 0 | 0 | 51 | 153 | 0 |
| A-cross | Veil-Resonance-rot0@TempestCoast | 441s | 0 | 0 | 173s | 2 | 4 | 0 | 0 | 46 | 73 | 0 |
| A-cross | Veil-Resonance-rot1@TempestCoast | 609s | 0 | 1 | 172s | 2 | 4 | 0 | 0 | 48 | 98 | 0 |
| B-mirror | Bastion-Bastion-rot0@TempestCoast | 530s | 0 | 0 | 174s | 2 | 4 | 0 | 0 | 53 | 103 | 0 |
| B-mirror | Bastion-Bastion-rot1@TempestCoast | 619s | 0 | 1 | 174s | 2 | 4 | 2 | 0 | 56 | 90 | 0 |
| B-mirror | Veil-Veil-rot0@TempestCoast | 915s | 1 | 1 | 171s | 0 | 3 | 0 | 0 | 45 | 141 | 0 |
| B-mirror | Veil-Veil-rot1@TempestCoast | 605s | 1 | 0 | 171s | 2 | 4 | 1 | 0 | 45 | 99 | 0 |
| B-mirror | Resonance-Resonance-rot0@TempestCoast | 746s | 1 | 1 | 174s | 2 | 4 | 1 | 0 | 52 | 106 | 0 |
| B-mirror | Resonance-Resonance-rot1@TempestCoast | 819s | 0 | 1 | 174s | 2 | 4 | 0 | 0 | 48 | 93 | 0 |
| A-cross | Bastion-Veil-rot0@MesaShelf | 503s | 0 | 0 | 168s | 0 | 3 | 0 | 0 | 53 | 113 | 0 |
| A-cross | Bastion-Veil-rot1@MesaShelf | 551s | 1 | 0 | 169s | 0 | 1 | 0 | 0 | 53 | 111 | 0 |
| A-cross | Bastion-Resonance-rot0@MesaShelf | 428s | 0 | 0 | 170s | 0 | 3 | 0 | 0 | 54 | 102 | 0 |
| A-cross | Bastion-Resonance-rot1@MesaShelf | 629s | 0 | 1 | 170s | 0 | 3 | 0 | 0 | 66 | 123 | 0 |
| A-cross | Veil-Resonance-rot0@MesaShelf | 490s | 0 | 0 | 169s | 2 | 3 | 0 | 0 | 53 | 98 | 0 |
| A-cross | Veil-Resonance-rot1@MesaShelf | 677s | 0 | 1 | 168s | 0 | 2 | 0 | 0 | 53 | 123 | 0 |
| B-mirror | Bastion-Bastion-rot0@MesaShelf | 417s | 0 | 0 | 170s | 0 | 1 | 0 | 0 | 54 | 102 | 0 |
| B-mirror | Bastion-Bastion-rot1@MesaShelf | 687s | 1 | 0 | 170s | 0 | 0 | 0 | 0 | 60 | 123 | 0 |
| B-mirror | Veil-Veil-rot0@MesaShelf | 519s | 0 | 0 | 167s | 2 | 3 | 0 | 0 | 52 | 117 | 0 |
| B-mirror | Veil-Veil-rot1@MesaShelf | 398s | 1 | 0 | 167s | 1 | 2 | 0 | 0 | 52 | 99 | 0 |
| B-mirror | Resonance-Resonance-rot0@MesaShelf | 647s | 0 | 0 | 170s | 0 | 3 | 0 | 0 | 54 | 107 | 0 |
| B-mirror | Resonance-Resonance-rot1@MesaShelf | 753s | 1 | 0 | 170s | 0 | 3 | 0 | 0 | 56 | 129 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1212s | 1 | 1 | 156s | 2 | 3 | 2 | 2 | 26 | 191 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 789s | 1 | 0 | 156s | 2 | 4 | 2 | 0 | 26 | 137 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 456s | 1 | 1 | 156s | 2 | 2 | 0 | 0 | 52 | 104 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 392s | 0 | 1 | 155s | 2 | 3 | 0 | 0 | 54 | 91 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 612s | 1 | 1 | 155s | 0 | 3 | 0 | 0 | 58 | 120 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 819s | 1 | 0 | 155s | 0 | 0 | 0 | 0 | 59 | 168 | 0 |
| E-layout | 3-owners | 735s | 0 | 0 | 155s | 2 | 3 | 0 | 0 | 80 | 254 | 0 |
| E-layout | 4-owners | 586s | 1 | 1 | 161s | 3 | 4 | 0 | 0 | 113 | 293 | 0 |
| E-layout | 6-owners | 385s | 3 | 3 | 158s | 2 | 2 | 0 | 0 | 158 | 283 | 0 |
| H-alliance | coalition-3 | 258s | 1 | 1 | 156s | 4 | 5 | 0 | 0 | 78 | 90 | 0 |
| H-alliance | coalition-4 | 199s | 1 | 1 | 157s | 5 | 6 | 0 | 0 | 109 | 80 | 0 |
| H-alliance | teams-6 | 556s | 0 | 0 | 156s | 4 | 7 | 1 | 0 | 154 | 356 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 650s | 0 | 0 | 156s | 0 | 4 | 0 | 0 | 36 | 83 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 452s | 1 | 0 | 156s | 0 | 3 | 0 | 0 | 37 | 70 | 0 |
| G-coastal | 4-owners-coastal | 358s | 3 | 3 | 162s | 2 | 4 | 0 | 0 | 102 | 215 | 0 |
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
