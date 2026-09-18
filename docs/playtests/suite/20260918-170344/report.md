# Automated playtest suite

Matches: 39. Measured on the current working tree; see report.json for every field.

| Property | Measured | Threshold | Verdict |
|---|---:|---:|---|
| Match duration, median | 441s | computer-versus-computer only, not a target | — |
| Match duration, P10-P90 | 277-1242s | computer-versus-computer only, not a target | — |
| Matches reaching relay overtime | 4/39 | resolved after 1080s | PASS |
| Alliance matches resolved with no surviving enemy ally | 3/3 | all | PASS |
| Coastal matches building a shipyard | 3/3 | all | PASS |
| Coastal matches producing a frigate | 3/3 | all | PASS |
| Scripted-player median at Standard | 615s | 420-780s | PASS |
| Scripted-player median at Relaxed | 691s | 420-780s | PASS |
| Scripted-player median at Veteran | 474s | 420-780s | PASS |
| Rushed matches | 14 | computer-versus-computer only, not a target | — |
| Matches that finished | 39/39 | all | PASS |
| Spawn slot 0 win share (cross+mirror) | 58% | 35%-65% | PASS |
| First combat, median | 158s | at least 60s | PASS |
| Matches reaching a tech building | 38/39 | most | PASS |
| Matches building a superweapon | 5/39 | more than none | PASS |
| Matches firing a superweapon | 2/39 | more than none | PASS |
| Matches expanding to a second refinery | 33/39 | most | PASS |
| Errors | 0 | 0 | PASS |

## Per match

| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A-cross | Bastion-Veil-rot0 | 419s | 0 | 0 | 158s | 2 | 4 | 0 | 0 | 58 | 153 | 0 |
| A-cross | Bastion-Veil-rot1 | 472s | 1 | 0 | 158s | 2 | 3 | 1 | 0 | 58 | 158 | 0 |
| A-cross | Bastion-Resonance-rot0 | 358s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 56 | 116 | 0 |
| A-cross | Bastion-Resonance-rot1 | 367s | 0 | 1 | 158s | 2 | 3 | 0 | 0 | 55 | 119 | 0 |
| A-cross | Veil-Resonance-rot0 | 301s | 0 | 0 | 158s | 1 | 3 | 0 | 0 | 55 | 82 | 0 |
| A-cross | Veil-Resonance-rot1 | 455s | 0 | 1 | 158s | 2 | 4 | 0 | 0 | 55 | 161 | 0 |
| B-mirror | Bastion-Bastion-rot0 | 412s | 0 | 0 | 158s | 2 | 3 | 0 | 0 | 58 | 130 | 0 |
| B-mirror | Bastion-Bastion-rot1 | 435s | 0 | 1 | 158s | 2 | 4 | 0 | 0 | 58 | 156 | 0 |
| B-mirror | Veil-Veil-rot0 | 328s | 0 | 0 | 157s | 2 | 3 | 0 | 0 | 58 | 105 | 0 |
| B-mirror | Veil-Veil-rot1 | 414s | 1 | 0 | 157s | 2 | 4 | 0 | 0 | 56 | 140 | 0 |
| B-mirror | Resonance-Resonance-rot0 | 433s | 1 | 1 | 158s | 2 | 4 | 0 | 0 | 57 | 152 | 0 |
| B-mirror | Resonance-Resonance-rot1 | 481s | 0 | 1 | 158s | 2 | 4 | 0 | 0 | 55 | 168 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot0 | 1242s | 0 | 0 | 158s | 1 | 4 | 2 | 2 | 24 | 163 | 0 |
| D-difficulty | Bastion-Veil-Relaxed-rot1 | 1242s | 1 | 0 | 158s | 0 | 3 | 2 | 2 | 24 | 152 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot0 | 419s | 0 | 0 | 158s | 2 | 4 | 0 | 0 | 58 | 153 | 0 |
| D-difficulty | Bastion-Veil-Standard-rot1 | 472s | 1 | 0 | 158s | 2 | 3 | 1 | 0 | 58 | 158 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot0 | 320s | 1 | 1 | 158s | 0 | 1 | 0 | 0 | 66 | 101 | 0 |
| D-difficulty | Bastion-Veil-Veteran-rot1 | 434s | 0 | 1 | 158s | 0 | 1 | 0 | 0 | 64 | 115 | 0 |
| E-layout | 3-owners | 435s | 0 | 0 | 161s | 1 | 2 | 0 | 0 | 85 | 154 | 0 |
| E-layout | 4-owners | 235s | 0 | 0 | 167s | 0 | 1 | 0 | 0 | 110 | 171 | 0 |
| E-layout | 6-owners | 243s | 3 | 3 | 163s | 0 | 2 | 0 | 0 | 166 | 245 | 0 |
| H-alliance | coalition-3 | 277s | 1 | 1 | 158s | 3 | 6 | 0 | 0 | 78 | 100 | 0 |
| H-alliance | coalition-4 | 201s | 1 | 1 | 157s | 2 | 6 | 0 | 0 | 104 | 76 | 0 |
| H-alliance | teams-6 | 424s | 4 | 4 | 159s | 1 | 0 | 0 | 0 | 162 | 283 | 0 |
| G-coastal | Bastion-Veil-coastal-rot0 | 473s | 1 | 1 | 158s | 2 | 5 | 0 | 0 | 49 | 185 | 0 |
| G-coastal | Bastion-Veil-coastal-rot1 | 327s | 0 | 1 | 158s | 2 | 4 | 0 | 0 | 46 | 99 | 0 |
| G-coastal | 4-owners-coastal | 668s | 1 | 1 | 163s | 0 | 4 | 0 | 0 | 78 | 258 | 0 |
| F-player | Frontier Expanse-Bastion | 615s | 1 | 1 | 170s | 1 | 1 | 0 | 0 | 49 | 91 | 0 |
| F-player | Frontier Expanse-Veil | 564s | 1 | 1 | 171s | 2 | 4 | 0 | 0 | 55 | 78 | 0 |
| F-player | Tempest Coast-Bastion | 1242s | 0 | 0 | 170s | 1 | 7 | 0 | 0 | 52 | 53 | 0 |
| F-player | Tempest Coast-Veil | 1242s | 0 | 0 | 171s | 1 | 6 | 0 | 0 | 53 | 54 | 0 |
| F-player | Mesa Shelf-Bastion | 599s | 0 | 0 | 166s | 1 | 2 | 0 | 0 | 45 | 119 | 0 |
| F-player | Mesa Shelf-Veil | 565s | 1 | 1 | 165s | 1 | 3 | 0 | 0 | 46 | 91 | 0 |
| F-player-difficulty | Frontier Expanse-Bastion-Relaxed | 861s | 1 | 1 | 170s | 2 | 1 | 0 | 0 | 41 | 148 | 0 |
| F-player-difficulty | Frontier Expanse-Bastion-Veteran | 474s | 1 | 1 | 170s | 2 | 2 | 0 | 0 | 59 | 72 | 0 |
| F-player-difficulty | Tempest Coast-Bastion-Relaxed | 441s | 0 | 0 | 170s | 1 | 4 | 0 | 0 | 41 | 63 | 0 |
| F-player-difficulty | Tempest Coast-Bastion-Veteran | 682s | 1 | 1 | 170s | 2 | 7 | 0 | 0 | 55 | 65 | 0 |
| F-player-difficulty | Mesa Shelf-Bastion-Relaxed | 691s | 1 | 1 | 166s | 2 | 6 | 1 | 0 | 37 | 76 | 0 |
| F-player-difficulty | Mesa Shelf-Bastion-Veteran | 457s | 1 | 1 | 166s | 1 | 4 | 0 | 0 | 52 | 58 | 0 |

## Caveat on balance

A mirror match makes every decision a tie, and a deterministic simulation must break ties with some
rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about
faction strength. Read the cross-faction rows together with the spawn-slot share above; while that
share is outside its band, the faction columns above are not balance evidence.
