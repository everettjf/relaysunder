# Air-defense approach coverage and controlled comparison

Added a diagnostic legacy-placement switch to the same source binary and per-tower Sentinel shot observations to the skirmish results. Coverage and legacy modes each completed six Standard combined-arms matches. Times and winners reproduced the previous separate-build outcomes. This comparison isolates the placement policy more closely than comparing different packages; it still uses one deterministic scripted strategy per map/faction.

The first coverage candidate placed Tidal/Bastion's tower at (22,12), behind the core, and recorded zero Sentinel shots over the match. The legacy version built at (16,8) and recorded 61 shots across two successive towers. These observations expose poor practical engagement coverage; they do not alone prove why the entire match outcome changed.

The revised ranking retains core coverage first, then adds coverage of the public frontal approach five tiles toward the opposing starting core, before current visible aircraft and building coverage. Range and rock line constraints apply to that point. This is a static defensive corridor, not knowledge of hidden enemy positions. Added a regression that compares two explicitly legal forward/rear sites, preventing an invalid rear site from making the test pass trivially.

Source build succeeded with zero warnings/errors; all 660 checks passed. Six revised full matches ended through core destruction with valid funds/population. Results in map/faction order:

| Case | Seconds | Player wins | Observed Sentinel shots |
| --- | ---: | --- | ---: |
| Ashen / Bastion | 444 | Yes | 122 |
| Ashen / Veil | 415 | Yes | 90 |
| Split / Bastion | 340 | Yes | 49 |
| Split / Veil | 335 | Yes | 49 |
| Tidal / Bastion | 389 | Yes | 61 |
| Tidal / Veil | 426 | Yes | 42 |

Tidal/Bastion now reproduces the legacy duration and shot total instead of the first candidate's zero-fire placement. Tidal/Veil remains a player win, versus the legacy computer win at 317 seconds. More shots and longer survival are not sufficient evidence of stronger defense; the remaining matchup requires native engagement, power, economy and navigation inspection. No numeric damage or cost tuning was applied to force a particular winner.

Shot observations deduplicate emitted Shot records and attribute each new Sentinel shot to the most recent tower at its immutable firing position, including one destroyed during that tick. They count firing events, not kills or effective damage. The legacy flag is diagnostic-only and not persisted to saved games.

Evidence: air-placement-ab-build.log, air-placement-ab-coverage.log, air-placement-ab-legacy.log; revised air-placement-front-build.log, air-placement-front-tests.log, air-placement-front-combined.log. Current macOS package is unchanged at the verified 655-check funding version. The candidate remains source-only pending combat review.
