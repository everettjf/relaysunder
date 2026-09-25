# Signal Front — local macOS candidate

Updated 2026-09-13 after defense/counterplay optimization. Local test build, not a public release.

## Exact build

- Base revision: `94993ab54e2f4cc5b2101d60bd9591d5c88c04f3` with uncommitted readiness/defense changes; not a clean commit build.
- Source snapshot SHA-256: `ec9da7a038acfac0881f86f8871c504ce3d503b8419431f8828aab63fc6e7e2b`.
- Packaged UTC: `2026-09-13T18:34:03.342589+00:00`.
- App: `dist/Signal Front.app`.
- ZIP: `dist/Signal Front-macOS-local.zip`.
- ZIP SHA-256: `5fc3d204eadd3ae859294a6016d932cd413bb5a6de18f8127d6fafd79e03ce73`.
- `dist/BUILD.json` records exact app file hashes. Subsequent report edits do not change the binary.

Includes camera missed-release recovery, Chinese guided training and clickable pause recovery, early visible-threat warnings with counters, contextual bilingual debriefs and late-game capped-army assembly recovery.

## Verified

The complete `python3 tools/verify_release.py --native --determinism` sweep passed **22/22**, exit 0: 1348 rules, native input/layout/rendering, 22 tutorial cases, independent extracted archive execution, localization, air/naval/support features, audio/exit, and 87 scripted result lines identical across two runs. The fortified/threat-aware 18-case focus matrix improved from 16 completed games to 18; Standard/Veteran results were unchanged. Other policy results and their limits are recorded explicitly.

Evidence: [optimization report](playtests/defense-optimization-2026-09-13.md), [controlled results](playtests/defense-optimization-results.json), [full sweep](playtests/defense-optimization-release-sweep.log).

## Remaining acceptance

Local ad-hoc signing only; no notarization or public publication. Full real-input matches, save/quit/reopen/load/finish flow, cross-window camera drag tests, focused sustained dense/model workloads, subjective art/audio, independent clean-Mac and physical Intel checks remain open. Notices review is not cleared.

The earlier mouse retest encountered a desktop tool window-identification failure; passing native input regressions does not replace that real-mouse acceptance. See [remaining work](../TODO.md). Automated checks do not certify overall fun, balance or completion of M1–M4.

This historical package had two participants, with no human networking. The later 2–6 seat implementation has been exported and independently verified as a new local test package; see the [current candidate](../PLAYTEST_CANDIDATE.md), [manual playtest guide](../PARTICIPANT_MANUAL_PLAYTEST.md) and [participant release checklist](../PARTICIPANT_RELEASE_CHECKLIST.md). Human networking remains outside the current scope.
