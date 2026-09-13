# Local M1–M4 acceptance status

Review base: runtime `0006b7e`, rendering audit `4b8c246`. This is an evidence map, not a completion declaration. Package identity and its latest verification live in PLAYTEST_CANDIDATE.md.

| Requirement | Evidence | Remaining |
| --- | --- | --- |
| Rules + optional model, manual order priority, recovery | 1310 rules; strike/boundary regressions; historical actual 1.5B/7B full matches | Current focused model-concurrent acceptance |
| Complete local matches | 18 focus difficulty cases end; Mesa causal regressions preserved | Human pacing and AI-pressure judgment; current matrix after the boundary fix also passes (playtests/m2/current-focus-matches.md) |
| Map variety, spacing, sea/land/air, two factions | Eleven map previews, coastal legal construction and frigate fire, balance baseline, basic and mixed counter experiments | Route/faction preference and naturally occurring tactical issues from play |
| Current visuals and English-first UI | Roster rotation, warm infantry/defense materials, sidebar contexts, relay labels, actual 64-aircraft formation captures | Subjective full-battle readability and art judgment; no claim every overlapping aircraft remains individually visible |
| Teaching, saves/replays, settings, sound, exit | Current rule suite, package tutorials, archive UI/music/quit; historical full sweep 21/22 | Final candidate user save/reopen session and subjective mix |
| Native input and fullscreen | Automated layout/camera checks; actual app click/start/debrief works | Focus-dependent edge scrolling remains uncertified after programmatic and application Raise attempts |
| Performance | Historical focused 4K ordinary/1.5B matches near 17 ms P95; dense/large-model limitations documented | Focused native dense current-role workload, then model concurrency/endurance as appropriate |
| Standalone macOS delivery | Exported app/ZIP with build identity, archive integrity and native verification | Refresh PLAYTEST_CANDIDATE after current archive process completes; another physical Mac unverified |

No known reproducible gameplay failure is being hidden by a passing benchmark: recently found strike-order failures were fixed and retained in regression tests. There is no evidence supporting a new gameplay change merely to bypass unavailable desktop focus. Preserve the actual focus guard.

Next user-dependent action is the short focus check in LOCAL_ACCEPTANCE_STEPS.md. A negative result needs reproduction details and further repair; a positive result enables trustworthy native performance measurement. Continue remaining work only where new evidence identifies an actionable requirement; do not rerun the same unfocused benchmark or invent cosmetic changes to manufacture progress.
