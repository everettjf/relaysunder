# Current exported difficulty and pacing audit

Build: `dist/BUILD.json` timestamp `2026-09-09T23:19:55.301854+00:00`, development 0.1.0. This supersedes the older difficulty matrix for the current artillery behavior. No gameplay values were changed in this audit.

Two completed headless runs used `--skirmish-benchmark --all-difficulties`, with `--defensive-player` added for the second run. Each log contains its 18-match completion marker and 18 result records. All 36 records report `Finished=true` and `Command core destroyed`. The benchmark checks nonnegative credits and the 64-unit reservation cap on every tick. These are scripted local-rule matches, not human balance or native performance acceptance.

| Player policy | Difficulty | Player wins | Median seconds | Range |
| --- | --- | ---: | ---: | --- |
| baseline | Relaxed | 6/6 | 206 | 198–215 |
| baseline | Standard | 1/6 | 306.5 | 251–426 |
| baseline | Veteran | 1/6 | 281.5 | 246–584 |
| defensive | Relaxed | 6/6 | 206 | 198–215 |
| defensive | Standard | 1/6 | 363.5 | 286–501 |
| defensive | Veteran | 0/6 | 339.5 | 246–391 |

## Interpretation and next balance decision

Relaxed is consistently more forgiving for these scripts. Standard and Veteran are not reliably separated by baseline win count: each yields one player win. Defensive play loses all six Veteran cases but wins one Standard case. The Ashen/Bastion baseline reversal disappears under defensive play, so this evidence does not justify simply increasing Veteran damage or resources.

The release pacing target remains unproven: every case ends within 198–584 seconds, versus the previously planned 12–18-minute match. Neither policy produces an Atlas or launches a cruise missile. Tidebreakers appear in only 7/36 games, with at most two produced by both teams combined per game. Hornet production peaks at three per match across both teams, likewise inconsistent with validating large drone warfare. These counts are lifetime production, not peak simultaneous presence.

Coverage limitations matter: these player scripts do not request Atlas, naval units, support powers or relay expansion. Low late-game presence is therefore a gap in both test coverage and demonstrated gameplay, not proof that those systems cannot be used. Their opposing computer can choose naval and missile technology, but no computer Atlas appeared either. More repetitions of these same scripts will not establish the requested combined-arms experience.

Next substantive pacing work should inspect a full economy/technology-focused match using ordinary player APIs: secure a relay expansion, fund distant ore collection, invest in air/naval/missile technology, and record when those investments can first contribute before a core falls. Use the existing siege policy as a partial comparison; it includes missile procurement but still lacks naval/expansion commands. Separate failure to afford technology from navigation, target knowledge and early core exposure before tuning starting funds, tech costs or assault timing.

Evidence: `current-difficulty-matrix.log`, `current-defensive-matrix.log`, and `current-pacing-results.json`. No package rebuild was necessary; this audit reads the current exported app.
