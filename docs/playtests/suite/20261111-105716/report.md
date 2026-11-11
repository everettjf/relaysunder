# Automated playtest suite

Matches: 87. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 552s | computer-versus-computer only, not a target | — |
| Match duration, P10-P90 | 360-869s | computer-versus-computer only, not a target | — |
| Matches reaching relay overtime | 6/87 | resolved after 1080s | PASS |
| Alliance matches resolved with no surviving enemy ally | 3/3 | all | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player median at Standard | 543s | 420-780s | PASS |
| Scripted-player median at Relaxed | 595s | 420-780s | PASS |
| Scripted-player median at Veteran | 578s | 420-780s | PASS |
| Rushed matches | 18 | computer-versus-computer only, not a target | — |
| Matches that finished | 87/87 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 56% | 35%-65% | PASS |
| First combat, median | 170s | at least 60s | PASS |
| Matches reaching a tech building | 86/87 | most | PASS |
| Matches building a superweapon | 14/87 | more than none | PASS |
| Matches firing a superweapon | 5/87 | more than none | PASS |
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
| A-cross | Bastion-Veil-rot0 | 392s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 52 | 103 | 0 |
| A-cross | Bastion-Veil-rot1 | 390s | 0 | 1 | 155s | 2 | 3 | 0 | 0 | 54 | 88 | 0 |
| A-cross | Bastion-Resonance-rot0 | 460s | 1 | 1 | 156s | 2 | 2 | 0 | 0 | 52 | 104 | 0 |
| A-cross | Bastion-Resonance-rot1 | 478s | 0 | 1 | 156s | 1 | 3 | 0 | 0 | 53 | 119 | 0 |
| A-cross | Veil-Resonance-rot0 | 346s | 1 | 1 | 155s | 2 | 3 | 0 | 0 | 53 | 90 | 0 |
| A-cross | Veil-Resonance-rot1 | 303s | 0 | 1 | 156s | 2 | 3 | 0 | 0 | 53 | 89 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 327s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 52 | 88 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 813s | 0 | 1 | 156s | 0 | 2 | 0 | 0 | 56 | 178 | 0 |
| B-mirror | Veil-Veil-rot0 | 345s | 1 | 1 | 155s | 2 | 3 | 0 | 0 | 52 | 86 | 0 |
| B-mirror | Veil-Veil-rot1 | 333s | 0 | 1 | 155s | 2 | 3 | 0 | 0 | 53 | 84 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 336s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 52 | 94 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 402s | 0 | 1 | 156s | 1 | 3 | 0 | 0 | 55 | 105 | 0 |
| A-cross | Bastion-Veil-rot0@FrontierExpanse | 1294s | 1 | 1 | 172s | 0 | 1 | 1 | 1 | 55 | 286 | 0 |
| A-cross | Bastion-Veil-rot1@FrontierExpanse | 668s | 1 | 0 | 172s | 2 | 3 | 0 | 0 | 56 | 143 | 0 |
| A-cross | Bastion-Resonance-rot0@FrontierExpanse | 558s | 0 | 0 | 174s | 2 | 3 | 0 | 0 | 57 | 110 | 0 |
| A-cross | Bastion-Resonance-rot1@FrontierExpanse | 869s | 0 | 1 | 173s | 2 | 2 | 0 | 0 | 58 | 144 | 0 |
| A-cross | Veil-Resonance-rot0@FrontierExpanse | 792s | 1 | 1 | 172s | 2 | 3 | 1 | 0 | 77 | 149 | 0 |
| A-cross | Veil-Resonance-rot1@FrontierExpanse | 693s | 1 | 0 | 172s | 1 | 3 | 1 | 0 | 61 | 147 | 0 |
| B-mirror | Bastion-Bastion-rot0@FrontierExpanse | 607s | 0 | 0 | 174s | 2 | 3 | 0 | 0 | 57 | 121 | 0 |
| B-mirror | Bastion-Bastion-rot1@FrontierExpanse | 694s | 1 | 0 | 173s | 2 | 3 | 2 | 0 | 57 | 139 | 0 |
| B-mirror | Veil-Veil-rot0@FrontierExpanse | 753s | 1 | 1 | 171s | 2 | 3 | 0 | 0 | 54 | 146 | 0 |
| B-mirror | Veil-Veil-rot1@FrontierExpanse | 642s | 1 | 0 | 171s | 2 | 3 | 1 | 0 | 53 | 143 | 0 |
| B-mirror | Resonance-Resonance-rot0@FrontierExpanse | 773s | 0 | 0 | 174s | 1 | 3 | 0 | 0 | 58 | 113 | 0 |
| B-mirror | Resonance-Resonance-rot1@FrontierExpanse | 617s | 1 | 0 | 173s | 2 | 3 | 1 | 0 | 58 | 113 | 0 |
| A-cross | Bastion-Veil-rot0@TempestCoast | 868s | 0 | 0 | 172s | 1 | 4 | 2 | 1 | 51 | 162 | 0 |
| A-cross | Bastion-Veil-rot1@TempestCoast | 604s | 1 | 0 | 173s | 2 | 4 | 0 | 0 | 46 | 92 | 0 |
| A-cross | Bastion-Resonance-rot0@TempestCoast | 642s | 0 | 0 | 174s | 2 | 4 | 0 | 0 | 52 | 93 | 0 |
| A-cross | Bastion-Resonance-rot1@TempestCoast | 584s | 0 | 1 | 174s | 0 | 4 | 0 | 0 | 48 | 92 | 0 |
| A-cross | Veil-Resonance-rot0@TempestCoast | 410s | 0 | 0 | 173s | 0 | 4 | 0 | 0 | 46 | 73 | 0 |
| A-cross | Veil-Resonance-rot1@TempestCoast | 852s | 1 | 0 | 172s | 0 | 4 | 0 | 0 | 49 | 128 | 0 |
| B-mirror | Bastion-Bastion-rot0@TempestCoast | 560s | 0 | 0 | 174s | 0 | 5 | 0 | 0 | 48 | 91 | 0 |
| B-mirror | Bastion-Bastion-rot1@TempestCoast | 1044s | 0 | 1 | 174s | 0 | 3 | 0 | 0 | 48 | 146 | 0 |
| B-mirror | Veil-Veil-rot0@TempestCoast | 740s | 0 | 0 | 171s | 2 | 4 | 1 | 0 | 60 | 98 | 0 |
| B-mirror | Veil-Veil-rot1@TempestCoast | 915s | 0 | 1 | 171s | 0 | 4 | 0 | 0 | 45 | 141 | 0 |
| B-mirror | Resonance-Resonance-rot0@TempestCoast | 779s | 1 | 1 | 174s | 0 | 3 | 0 | 0 | 48 | 118 | 0 |
| B-mirror | Resonance-Resonance-rot1@TempestCoast | 654s | 1 | 0 | 174s | 2 | 4 | 0 | 0 | 48 | 95 | 0 |
| A-cross | Bastion-Veil-rot0@MesaShelf | 503s | 0 | 0 | 168s | 0 | 3 | 0 | 0 | 53 | 113 | 0 |
| A-cross | Bastion-Veil-rot1@MesaShelf | 709s | 1 | 0 | 169s | 0 | 3 | 0 | 0 | 53 | 135 | 0 |
| A-cross | Bastion-Resonance-rot0@MesaShelf | 440s | 0 | 0 | 170s | 2 | 3 | 0 | 0 | 54 | 96 | 0 |
| A-cross | Bastion-Resonance-rot1@MesaShelf | 640s | 1 | 0 | 170s | 1 | 3 | 0 | 0 | 54 | 130 | 0 |
| A-cross | Veil-Resonance-rot0@MesaShelf | 529s | 0 | 0 | 169s | 2 | 3 | 0 | 0 | 58 | 99 | 0 |
| A-cross | Veil-Resonance-rot1@MesaShelf | 716s | 0 | 1 | 168s | 0 | 4 | 0 | 0 | 53 | 129 | 0 |
| B-mirror | Bastion-Bastion-rot0@MesaShelf | 417s | 0 | 0 | 170s | 0 | 2 | 0 | 0 | 54 | 102 | 0 |
| B-mirror | Bastion-Bastion-rot1@MesaShelf | 747s | 1 | 0 | 170s | 0 | 3 | 0 | 0 | 60 | 119 | 0 |
| B-mirror | Veil-Veil-rot0@MesaShelf | 539s | 0 | 0 | 167s | 2 | 3 | 0 | 0 | 52 | 118 | 0 |
| B-mirror | Veil-Veil-rot1@MesaShelf | 413s | 1 | 0 | 167s | 1 | 2 | 0 | 0 | 52 | 97 | 0 |
| B-mirror | Resonance-Resonance-rot0@MesaShelf | 544s | 0 | 0 | 170s | 1 | 3 | 0 | 0 | 54 | 97 | 0 |
| B-mirror | Resonance-Resonance-rot1@MesaShelf | 441s | 1 | 0 | 170s | 2 | 2 | 0 | 0 | 54 | 95 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1212s | 0 | 0 | 156s | 2 | 4 | 2 | 2 | 26 | 158 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1242s | 0 | 1 | 156s | 0 | 3 | 2 | 1 | 26 | 183 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 392s | 1 | 1 | 156s | 2 | 3 | 0 | 0 | 52 | 103 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 390s | 0 | 1 | 155s | 2 | 3 | 0 | 0 | 54 | 88 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 675s | 1 | 1 | 155s | 0 | 2 | 0 | 0 | 58 | 134 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 721s | 1 | 0 | 155s | 0 | 0 | 0 | 0 | 59 | 150 | 0 |
| E-layout | 3-owners | 499s | 0 | 0 | 155s | 3 | 4 | 0 | 0 | 79 | 199 | 0 |
| E-layout | 4-owners | 397s | 1 | 1 | 161s | 2 | 2 | 0 | 0 | 113 | 228 | 0 |
| E-layout | 6-owners | 449s | 3 | 3 | 158s | 1 | 1 | 0 | 0 | 158 | 287 | 0 |
| H-alliance | coalition-3 | 229s | 1 | 1 | 156s | 4 | 5 | 0 | 0 | 78 | 79 | 0 |
| H-alliance | coalition-4 | 199s | 1 | 1 | 157s | 5 | 6 | 0 | 0 | 109 | 75 | 0 |
| H-alliance | teams-6 | 554s | 4 | 4 | 156s | 4 | 8 | 2 | 0 | 153 | 392 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 650s | 0 | 0 | 156s | 0 | 4 | 0 | 0 | 36 | 84 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 441s | 1 | 0 | 156s | 2 | 4 | 0 | 0 | 37 | 74 | 0 |
| G-coastal | 4-owners-coastal | 360s | 3 | 3 | 162s | 1 | 4 | 0 | 0 | 102 | 223 | 0 |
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
