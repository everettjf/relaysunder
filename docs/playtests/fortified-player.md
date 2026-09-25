# Paid fortification and progression review

The diagnostic combined-arms player now has an opt-in `--fortified-player` variant. It starts maintaining two turrets after 90 seconds, ahead of its drone bay, with ordinary build costs, construction time, power demand and budget reservation. Losses trigger rebuilding. No resources or units are granted. The default computer policy is unchanged; relay objectives remain disabled.

## Full-match comparison

The initial variant chooses legal sites nearest two forward anchors. A second placement pass ranks legal sites by clear explored coverage of the central home approach, using the same cell estimates now displayed to players. Only this placement criterion changes between the normal and coverage columns. The relay column uses the initial nearest-anchor player against the previous experimental relay-garrison opponent.

| Map / player faction | Nearest sites, normal opponent | Nearest sites, relay opponent | Coverage sites, normal opponent | Coverage winner |
|---|---:|---:|---:|---|
| Ashen Crossing / Bastion | 399s | 442s | 404s | Player |
| Ashen Crossing / Veil | 350s | 451s | 379s | Player |
| Split Basin / Bastion | 189s | 279s | 201s | Computer |
| Split Basin / Veil | 234s | 312s | 194s | Computer |
| Tidal Reach / Bastion | 385s | 432s | 411s | Player |
| Tidal Reach / Veil | 400s | 385s | 388s | Player |

All 18 matches reached core destruction. Coverage placement produced four player wins versus three with nearest placement, but this is one deterministic player policy rather than a measured human win rate. In Split Basin/Bastion, initial towers at (5,8) and (5,13) fired 10 and 0 shots; coverage sites (6,9) and (4,9) fired 7 and 35. Split Basin/Veil likewise changed from one inactive initial tower to both initial towers firing. The coverage runs still lost on Split Basin at 201 and 194 seconds. Better weapon access does not by itself solve pacing or the 12–18-minute design target.

The policy repeatedly rebuilds forward turrets under enemy fire. Several replacements die during construction without firing, consuming credits that a human could redirect or save. These results must not be used to justify a global health/damage change without comparing stronger defensive choices.

## Computer technology observations

Thirty-second snapshots expose workers, completed production, reserved population, current visible structures/base raids and technology reserve. In the nearest-site normal Ashen/Veil case, at 300s the computer had two workers, a factory, one visible structure and a $900 reserve but only $381. By 330s a visible base raid had released the reserve. In relay Split/Bastion, the game ended at 279s with a $900 reserve and $457, before purchase. Relay Ashen/Veil had an Atlas queued/alive by 450s but ended at 451s without launching. In other games factories/workers were destroyed. Tidal cases with intact production did launch missiles. These snapshots identify multiple progression constraints; they are not a complete expenditure trace or proof that every budget path is correct.

Next: improve defensive composition/rebuild decisions and inspect the short Split Basin openings in native play. Keep the relay candidate disabled.

Evidence: `fortified-player-normal.log`, `fortified-player-relay.log`, `fortified-player-coverage.log`, `fortified-player-results.json`. Current diagnostic command: `--skirmish-benchmark --fortified-player --economy-trace`; add `--relay-objective` only for the experimental opponent. Historical nearest-site results precede the coverage ranking change.
