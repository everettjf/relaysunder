# Automated playtest suite

Matches: 87. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 551s | computer-versus-computer only, not a target | — |
| Match duration, P10-P90 | 318-791s | computer-versus-computer only, not a target | — |
| Matches reaching relay overtime | 5/87 | resolved after 1080s | PASS |
| Alliance matches resolved with no surviving enemy ally | 3/3 | all | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player median at Standard | 543s | 420-780s | PASS |
| Scripted-player median at Relaxed | 595s | 420-780s | PASS |
| Scripted-player median at Veteran | 578s | 420-780s | PASS |
| Rushed matches | 18 | computer-versus-computer only, not a target | — |
| Matches that finished | 87/87 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 46% | 35%-65% | PASS |
| First combat, median | 169s | at least 60s | PASS |
| Matches reaching a tech building | 86/87 | most | PASS |
| Matches building a superweapon | 14/87 | more than none | PASS |
| Matches firing a superweapon | 4/87 | more than none | PASS |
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
| A-cross | Bastion-Veil-rot0 | 337s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 52 | 86 | 0 |
| A-cross | Bastion-Veil-rot1 | 325s | 0 | 1 | 155s | 2 | 3 | 0 | 0 | 54 | 90 | 0 |
| A-cross | Bastion-Resonance-rot0 | 422s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 52 | 93 | 0 |
| A-cross | Bastion-Resonance-rot1 | 275s | 0 | 1 | 156s | 2 | 3 | 0 | 0 | 53 | 79 | 0 |
| A-cross | Veil-Resonance-rot0 | 597s | 1 | 1 | 155s | 2 | 3 | 0 | 0 | 53 | 133 | 0 |
| A-cross | Veil-Resonance-rot1 | 679s | 1 | 0 | 156s | 0 | 2 | 0 | 0 | 53 | 134 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 308s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 52 | 89 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 421s | 0 | 1 | 156s | 2 | 3 | 0 | 0 | 53 | 107 | 0 |
| B-mirror | Veil-Veil-rot0 | 300s | 1 | 1 | 155s | 2 | 3 | 0 | 0 | 52 | 80 | 0 |
| B-mirror | Veil-Veil-rot1 | 305s | 0 | 1 | 155s | 2 | 3 | 0 | 0 | 53 | 92 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 318s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 53 | 86 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 333s | 0 | 1 | 156s | 2 | 3 | 0 | 0 | 54 | 93 | 0 |
| A-cross | Bastion-Veil-rot0@FrontierExpanse | 723s | 0 | 0 | 172s | 2 | 3 | 0 | 0 | 56 | 125 | 0 |
| A-cross | Bastion-Veil-rot1@FrontierExpanse | 788s | 0 | 1 | 172s | 0 | 1 | 0 | 0 | 57 | 127 | 0 |
| A-cross | Bastion-Resonance-rot0@FrontierExpanse | 669s | 1 | 1 | 174s | 2 | 3 | 1 | 0 | 58 | 121 | 0 |
| A-cross | Bastion-Resonance-rot1@FrontierExpanse | 607s | 0 | 1 | 174s | 2 | 2 | 0 | 0 | 58 | 106 | 0 |
| A-cross | Veil-Resonance-rot0@FrontierExpanse | 595s | 0 | 0 | 172s | 2 | 3 | 1 | 0 | 58 | 109 | 0 |
| A-cross | Veil-Resonance-rot1@FrontierExpanse | 491s | 0 | 1 | 172s | 1 | 2 | 0 | 0 | 58 | 118 | 0 |
| B-mirror | Bastion-Bastion-rot0@FrontierExpanse | 758s | 0 | 0 | 174s | 2 | 3 | 2 | 0 | 58 | 147 | 0 |
| B-mirror | Bastion-Bastion-rot1@FrontierExpanse | 741s | 0 | 1 | 174s | 2 | 3 | 1 | 0 | 58 | 150 | 0 |
| B-mirror | Veil-Veil-rot0@FrontierExpanse | 745s | 0 | 0 | 170s | 2 | 3 | 1 | 0 | 55 | 142 | 0 |
| B-mirror | Veil-Veil-rot1@FrontierExpanse | 605s | 1 | 0 | 170s | 2 | 3 | 1 | 0 | 56 | 103 | 0 |
| B-mirror | Resonance-Resonance-rot0@FrontierExpanse | 906s | 1 | 1 | 174s | 0 | 3 | 0 | 0 | 58 | 152 | 0 |
| B-mirror | Resonance-Resonance-rot1@FrontierExpanse | 623s | 0 | 1 | 174s | 0 | 3 | 0 | 0 | 58 | 119 | 0 |
| A-cross | Bastion-Veil-rot0@TempestCoast | 791s | 1 | 1 | 172s | 2 | 4 | 0 | 0 | 49 | 120 | 0 |
| A-cross | Bastion-Veil-rot1@TempestCoast | 767s | 1 | 0 | 172s | 2 | 4 | 1 | 0 | 47 | 130 | 0 |
| A-cross | Bastion-Resonance-rot0@TempestCoast | 584s | 0 | 0 | 174s | 2 | 4 | 0 | 0 | 48 | 110 | 0 |
| A-cross | Bastion-Resonance-rot1@TempestCoast | 519s | 0 | 1 | 174s | 0 | 4 | 0 | 0 | 48 | 93 | 0 |
| A-cross | Veil-Resonance-rot0@TempestCoast | 501s | 0 | 0 | 172s | 1 | 4 | 0 | 0 | 50 | 93 | 0 |
| A-cross | Veil-Resonance-rot1@TempestCoast | 1006s | 1 | 0 | 172s | 1 | 4 | 1 | 1 | 81 | 169 | 0 |
| B-mirror | Bastion-Bastion-rot0@TempestCoast | 662s | 1 | 1 | 174s | 0 | 4 | 0 | 0 | 48 | 119 | 0 |
| B-mirror | Bastion-Bastion-rot1@TempestCoast | 519s | 1 | 0 | 174s | 1 | 4 | 0 | 0 | 48 | 92 | 0 |
| B-mirror | Veil-Veil-rot0@TempestCoast | 643s | 0 | 0 | 171s | 1 | 4 | 0 | 0 | 54 | 123 | 0 |
| B-mirror | Veil-Veil-rot1@TempestCoast | 695s | 1 | 0 | 171s | 2 | 4 | 1 | 0 | 46 | 108 | 0 |
| B-mirror | Resonance-Resonance-rot0@TempestCoast | 663s | 1 | 1 | 174s | 2 | 4 | 0 | 0 | 55 | 108 | 0 |
| B-mirror | Resonance-Resonance-rot1@TempestCoast | 585s | 1 | 0 | 174s | 2 | 4 | 0 | 0 | 48 | 94 | 0 |
| A-cross | Bastion-Veil-rot0@MesaShelf | 811s | 1 | 1 | 168s | 0 | 2 | 0 | 0 | 53 | 126 | 0 |
| A-cross | Bastion-Veil-rot1@MesaShelf | 398s | 1 | 0 | 169s | 1 | 2 | 0 | 0 | 53 | 91 | 0 |
| A-cross | Bastion-Resonance-rot0@MesaShelf | 484s | 0 | 0 | 169s | 2 | 3 | 0 | 0 | 54 | 91 | 0 |
| A-cross | Bastion-Resonance-rot1@MesaShelf | 562s | 0 | 1 | 170s | 2 | 3 | 0 | 0 | 54 | 106 | 0 |
| A-cross | Veil-Resonance-rot0@MesaShelf | 288s | 0 | 0 | 168s | 0 | 2 | 0 | 0 | 53 | 70 | 0 |
| A-cross | Veil-Resonance-rot1@MesaShelf | 766s | 0 | 1 | 168s | 0 | 3 | 0 | 0 | 57 | 146 | 0 |
| B-mirror | Bastion-Bastion-rot0@MesaShelf | 512s | 0 | 0 | 169s | 2 | 3 | 0 | 0 | 54 | 112 | 0 |
| B-mirror | Bastion-Bastion-rot1@MesaShelf | 397s | 1 | 0 | 170s | 0 | 3 | 0 | 0 | 54 | 94 | 0 |
| B-mirror | Veil-Veil-rot0@MesaShelf | 405s | 0 | 0 | 167s | 0 | 2 | 0 | 0 | 52 | 99 | 0 |
| B-mirror | Veil-Veil-rot1@MesaShelf | 764s | 1 | 0 | 167s | 0 | 0 | 0 | 0 | 57 | 133 | 0 |
| B-mirror | Resonance-Resonance-rot0@MesaShelf | 655s | 0 | 0 | 169s | 2 | 3 | 0 | 0 | 58 | 116 | 0 |
| B-mirror | Resonance-Resonance-rot1@MesaShelf | 671s | 0 | 1 | 170s | 0 | 3 | 0 | 0 | 54 | 137 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1242s | 1 | 1 | 156s | 0 | 3 | 2 | 2 | 26 | 178 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1227s | 0 | 1 | 156s | 2 | 4 | 2 | 1 | 26 | 139 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 337s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 52 | 86 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 325s | 0 | 1 | 155s | 2 | 3 | 0 | 0 | 54 | 90 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 460s | 1 | 1 | 155s | 0 | 2 | 0 | 0 | 58 | 111 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 605s | 1 | 0 | 155s | 0 | 1 | 0 | 0 | 60 | 132 | 0 |
| E-layout | 3-owners | 276s | 0 | 0 | 155s | 2 | 3 | 0 | 0 | 78 | 137 | 0 |
| E-layout | 4-owners | 634s | 3 | 3 | 161s | 3 | 4 | 0 | 0 | 112 | 275 | 0 |
| E-layout | 6-owners | 521s | 0 | 0 | 160s | 2 | 3 | 0 | 0 | 158 | 303 | 0 |
| H-alliance | coalition-3 | 220s | 1 | 1 | 156s | 4 | 4 | 0 | 0 | 78 | 74 | 0 |
| H-alliance | coalition-4 | 205s | 1 | 1 | 158s | 6 | 7 | 0 | 0 | 108 | 71 | 0 |
| H-alliance | teams-6 | 513s | 1 | 1 | 157s | 4 | 4 | 0 | 0 | 152 | 381 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 663s | 0 | 0 | 156s | 0 | 4 | 0 | 0 | 36 | 86 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 353s | 1 | 0 | 156s | 0 | 4 | 0 | 0 | 37 | 63 | 0 |
| G-coastal | 4-owners-coastal | 467s | 3 | 3 | 161s | 3 | 5 | 0 | 0 | 90 | 234 | 0 |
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
