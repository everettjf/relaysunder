# Automated playtest suite

Matches: 87. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 508s | computer-versus-computer only, not a target | — |
| Match duration, P10-P90 | 339-736s | computer-versus-computer only, not a target | — |
| Matches reaching relay overtime | 3/87 | resolved after 1080s | PASS |
| Alliance matches resolved with no surviving enemy ally | 3/3 | all | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player median at Standard | 543s | 420-780s | PASS |
| Scripted-player median at Relaxed | 595s | 420-780s | PASS |
| Scripted-player median at Veteran | 578s | 420-780s | PASS |
| Rushed matches | 20 | computer-versus-computer only, not a target | — |
| Matches that finished | 87/87 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 56% | 35%-65% | PASS |
| First combat, median | 169s | at least 60s | PASS |
| Matches reaching a tech building | 87/87 | most | PASS |
| Matches building a superweapon | 14/87 | more than none | PASS |
| Matches firing a superweapon | 3/87 | more than none | PASS |
| Matches expanding to a second refinery | 77/87 | most | PASS |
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
| A-cross | Bastion-Veil-rot0 | 307s | 0 | 0 | 157s | 2 | 3 | 0 | 0 | 52 | 85 | 0 |
| A-cross | Bastion-Veil-rot1 | 381s | 0 | 1 | 157s | 2 | 3 | 0 | 0 | 52 | 124 | 0 |
| A-cross | Bastion-Resonance-rot0 | 307s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 52 | 89 | 0 |
| A-cross | Bastion-Resonance-rot1 | 357s | 1 | 0 | 158s | 2 | 3 | 0 | 0 | 55 | 105 | 0 |
| A-cross | Veil-Resonance-rot0 | 327s | 0 | 0 | 157s | 2 | 3 | 0 | 0 | 52 | 97 | 0 |
| A-cross | Veil-Resonance-rot1 | 417s | 1 | 0 | 157s | 2 | 3 | 0 | 0 | 59 | 139 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 330s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 52 | 91 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 339s | 1 | 0 | 158s | 2 | 3 | 0 | 0 | 52 | 101 | 0 |
| B-mirror | Veil-Veil-rot0 | 376s | 1 | 1 | 157s | 2 | 3 | 0 | 0 | 54 | 109 | 0 |
| B-mirror | Veil-Veil-rot1 | 359s | 0 | 1 | 157s | 2 | 3 | 0 | 0 | 52 | 104 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 727s | 1 | 1 | 158s | 2 | 4 | 0 | 0 | 53 | 251 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 415s | 1 | 0 | 158s | 2 | 3 | 0 | 0 | 55 | 140 | 0 |
| A-cross | Bastion-Veil-rot0@FrontierExpanse | 590s | 0 | 0 | 175s | 2 | 3 | 0 | 0 | 73 | 111 | 0 |
| A-cross | Bastion-Veil-rot1@FrontierExpanse | 616s | 0 | 1 | 174s | 2 | 3 | 0 | 0 | 60 | 120 | 0 |
| A-cross | Bastion-Resonance-rot0@FrontierExpanse | 494s | 0 | 0 | 178s | 2 | 2 | 0 | 0 | 61 | 91 | 0 |
| A-cross | Bastion-Resonance-rot1@FrontierExpanse | 468s | 0 | 1 | 178s | 2 | 3 | 0 | 0 | 60 | 97 | 0 |
| A-cross | Veil-Resonance-rot0@FrontierExpanse | 544s | 1 | 1 | 174s | 0 | 2 | 0 | 0 | 59 | 107 | 0 |
| A-cross | Veil-Resonance-rot1@FrontierExpanse | 498s | 0 | 1 | 175s | 2 | 2 | 0 | 0 | 60 | 101 | 0 |
| B-mirror | Bastion-Bastion-rot0@FrontierExpanse | 962s | 0 | 0 | 178s | 2 | 3 | 2 | 0 | 60 | 178 | 0 |
| B-mirror | Bastion-Bastion-rot1@FrontierExpanse | 501s | 1 | 0 | 178s | 2 | 3 | 0 | 0 | 66 | 108 | 0 |
| B-mirror | Veil-Veil-rot0@FrontierExpanse | 610s | 1 | 1 | 172s | 2 | 3 | 0 | 0 | 59 | 112 | 0 |
| B-mirror | Veil-Veil-rot1@FrontierExpanse | 479s | 0 | 1 | 172s | 2 | 2 | 0 | 0 | 62 | 98 | 0 |
| B-mirror | Resonance-Resonance-rot0@FrontierExpanse | 566s | 1 | 1 | 178s | 2 | 3 | 0 | 0 | 60 | 99 | 0 |
| B-mirror | Resonance-Resonance-rot1@FrontierExpanse | 604s | 0 | 1 | 178s | 2 | 3 | 1 | 0 | 60 | 96 | 0 |
| A-cross | Bastion-Veil-rot0@TempestCoast | 418s | 0 | 0 | 176s | 0 | 3 | 0 | 0 | 44 | 79 | 0 |
| A-cross | Bastion-Veil-rot1@TempestCoast | 669s | 1 | 0 | 174s | 2 | 4 | 0 | 0 | 49 | 117 | 0 |
| A-cross | Bastion-Resonance-rot0@TempestCoast | 436s | 0 | 0 | 178s | 2 | 3 | 0 | 0 | 57 | 82 | 0 |
| A-cross | Bastion-Resonance-rot1@TempestCoast | 606s | 0 | 1 | 176s | 2 | 4 | 1 | 0 | 52 | 111 | 0 |
| A-cross | Veil-Resonance-rot0@TempestCoast | 669s | 1 | 1 | 176s | 2 | 4 | 1 | 0 | 62 | 121 | 0 |
| A-cross | Veil-Resonance-rot1@TempestCoast | 531s | 0 | 1 | 176s | 2 | 4 | 1 | 0 | 53 | 96 | 0 |
| B-mirror | Bastion-Bastion-rot0@TempestCoast | 645s | 1 | 1 | 178s | 2 | 4 | 0 | 0 | 53 | 100 | 0 |
| B-mirror | Bastion-Bastion-rot1@TempestCoast | 913s | 1 | 0 | 176s | 2 | 4 | 0 | 0 | 51 | 135 | 0 |
| B-mirror | Veil-Veil-rot0@TempestCoast | 852s | 1 | 1 | 174s | 2 | 4 | 0 | 0 | 47 | 132 | 0 |
| B-mirror | Veil-Veil-rot1@TempestCoast | 587s | 1 | 0 | 174s | 2 | 4 | 0 | 0 | 53 | 106 | 0 |
| B-mirror | Resonance-Resonance-rot0@TempestCoast | 736s | 0 | 0 | 178s | 2 | 4 | 1 | 0 | 52 | 125 | 0 |
| B-mirror | Resonance-Resonance-rot1@TempestCoast | 666s | 0 | 1 | 176s | 2 | 5 | 0 | 0 | 55 | 123 | 0 |
| A-cross | Bastion-Veil-rot0@MesaShelf | 466s | 0 | 0 | 168s | 2 | 2 | 0 | 0 | 61 | 97 | 0 |
| A-cross | Bastion-Veil-rot1@MesaShelf | 508s | 1 | 0 | 168s | 2 | 3 | 0 | 0 | 61 | 99 | 0 |
| A-cross | Bastion-Resonance-rot0@MesaShelf | 425s | 0 | 0 | 169s | 2 | 3 | 0 | 0 | 56 | 86 | 0 |
| A-cross | Bastion-Resonance-rot1@MesaShelf | 427s | 0 | 1 | 169s | 0 | 3 | 0 | 0 | 56 | 100 | 0 |
| A-cross | Veil-Resonance-rot0@MesaShelf | 626s | 0 | 0 | 168s | 2 | 3 | 2 | 0 | 56 | 115 | 0 |
| A-cross | Veil-Resonance-rot1@MesaShelf | 435s | 0 | 1 | 168s | 2 | 3 | 0 | 0 | 56 | 97 | 0 |
| B-mirror | Bastion-Bastion-rot0@MesaShelf | 701s | 0 | 0 | 169s | 2 | 3 | 2 | 0 | 56 | 144 | 0 |
| B-mirror | Bastion-Bastion-rot1@MesaShelf | 438s | 1 | 0 | 169s | 2 | 3 | 0 | 0 | 56 | 108 | 0 |
| B-mirror | Veil-Veil-rot0@MesaShelf | 481s | 0 | 0 | 167s | 0 | 3 | 0 | 0 | 55 | 96 | 0 |
| B-mirror | Veil-Veil-rot1@MesaShelf | 583s | 0 | 1 | 166s | 2 | 3 | 0 | 0 | 56 | 125 | 0 |
| B-mirror | Resonance-Resonance-rot0@MesaShelf | 471s | 0 | 0 | 169s | 2 | 3 | 0 | 0 | 58 | 94 | 0 |
| B-mirror | Resonance-Resonance-rot1@MesaShelf | 438s | 1 | 0 | 169s | 2 | 3 | 0 | 0 | 56 | 87 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 730s | 1 | 1 | 158s | 1 | 4 | 2 | 1 | 26 | 133 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 849s | 0 | 1 | 160s | 2 | 4 | 2 | 1 | 26 | 110 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 307s | 0 | 0 | 157s | 2 | 3 | 0 | 0 | 52 | 85 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 381s | 0 | 1 | 157s | 2 | 3 | 0 | 0 | 52 | 124 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 409s | 0 | 0 | 157s | 0 | 1 | 0 | 0 | 60 | 117 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 513s | 1 | 0 | 157s | 0 | 1 | 0 | 0 | 59 | 118 | 0 |
| E-layout | 3-owners | 236s | 0 | 0 | 157s | 0 | 3 | 0 | 0 | 83 | 133 | 0 |
| E-layout | 4-owners | 568s | 3 | 3 | 164s | 0 | 3 | 0 | 0 | 113 | 276 | 0 |
| E-layout | 6-owners | 471s | 0 | 0 | 163s | 3 | 3 | 0 | 0 | 162 | 296 | 0 |
| H-alliance | coalition-3 | 231s | 1 | 1 | 158s | 7 | 5 | 0 | 0 | 80 | 84 | 0 |
| H-alliance | coalition-4 | 207s | 1 | 1 | 157s | 9 | 7 | 0 | 0 | 107 | 77 | 0 |
| H-alliance | teams-6 | 1072s | 4 | 4 | 160s | 4 | 4 | 1 | 0 | 162 | 521 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 582s | 0 | 0 | 157s | 0 | 3 | 0 | 0 | 51 | 205 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 362s | 0 | 1 | 157s | 3 | 4 | 0 | 0 | 49 | 86 | 0 |
| G-coastal | 4-owners-coastal | 407s | 3 | 3 | 165s | 2 | 3 | 0 | 0 | 91 | 251 | 0 |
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
