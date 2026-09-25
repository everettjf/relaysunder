# Local M1–M4 acceptance status

Historical review base: `94993ab` working-tree defense/counterplay candidate, full native/determinism sweep 22/22 at that time. The current Orbiraze 2–6 seat package and its 2739 packaged checks are recorded in [PLAYTEST_CANDIDATE.md](PLAYTEST_CANDIDATE.md). The table below remains an M1–M4 historical evidence map; open work is tracked in [TODO.md](TODO.md) and the [participant release checklist](PARTICIPANT_RELEASE_CHECKLIST.md).

| Requirement | Evidence | Remaining |
| --- | --- | --- |
| Rules + optional model, manual order priority, recovery | 1348 rules; strike/boundary regressions; historical actual 1.5B/7B full matches | Current focused model-concurrent acceptance |
| Complete local matches | 18 focus difficulty cases end; Mesa causal regressions preserved | Human pacing and AI-pressure judgment; current matrix after the boundary fix also passes (playtests/m2/current-focus-matches.md) |
| Map variety, spacing, sea/land/air, two factions | Eleven map previews, coastal legal construction and frigate fire, balance baseline, basic and mixed counter experiments | Route/faction preference and naturally occurring tactical issues from play |
| Current visuals and English-first UI | Roster rotation, warm infantry/defense materials, sidebar contexts, relay labels, actual 64-aircraft formation captures | Subjective full-battle readability and art judgment; no claim every overlapping aircraft remains individually visible |
| Teaching, saves/replays, settings, sound, exit | Current rule suite, package tutorials, archive UI/music/quit; current full sweep 22/22 | Final candidate user save/reopen session and subjective mix |
| Native input and fullscreen | User confirms edge scrolling starts; `a91a031` missed-release repair passes headless UI regression | User reported unintended camera following after leaving the edge; exact real-mouse sequence remains open; current native UI/focus audit passes |
| Performance | Historical focused 4K ordinary/1.5B matches near 17 ms P95; dense/large-model limitations documented | Focused native dense current-role workload, then model concurrency/endurance as appropriate |
| Standalone macOS delivery | Exported app/ZIP with build identity, archive integrity and native verification | Current archive includes the camera and defense fixes and passes native verification; another physical Mac remains unverified |

The user-reported camera issue is not closed by the headless regression. Source repair `a91a031` addresses missed mouse releases, and the current exported package includes it, but the exact user sequence has not been fully retested on the repair. Previously fixed strike-order failures remain covered by regression tests.

Next: use the corrected candidate to repeat the edge → interior and drag-release checks in [LOCAL_ACCEPTANCE_STEPS.md](LOCAL_ACCEPTANCE_STEPS.md), then perform focused native performance measurement. Preserve the actual focus guard; user confirmation that edge scrolling starts does not certify stopping, all input cases or benchmark focus. See [the detailed TODO](TODO.md) for remaining M1–M4 work and deferred scope.
