# Signal Front — local macOS candidate

## Exact build

- Exported source: `b76c14c0adeac66dc3d8ebbc79e760c52742fc2f`; clean source snapshot: `True`.
- App: `dist/Signal Front.app`.
- ZIP: `dist/Signal Front-macOS-local.zip`.
- ZIP SHA-256: `aaf6077d83e07981e6a4c573a1302fb94fed45cd99c66d5e8678244dac90ec61`.
- Packaged UTC: `2026-09-13T09:59:39.200286+00:00`.
- BUILD.json in the archive identifies the app. Later documentation commits do not change that binary. This is local, ad-hoc signed and not notarized; no Steam/public publication.

## Verified for this archive

The extracted archive suite with `--native` exited 0. It ran outside the repository with a system-only PATH and external .NET variables removed. Checks passed: 1298 rules, basic UI, 695-entry localization, all four superweapons, strike aircraft and transport, music controls, three clean immediate exits, all 22 map/faction tutorials, naval training, cached/direct drone controls, both render paths across 360 headings and 240 critical views, and 11 map previews. Checksum, CRC, required files and bundle signature passed.

Evidence: [archive log](playtests/m4/archive-b76c14c.log). The earlier failed archive exposed an outdated eight-position superweapon fixture; this build contains its repair using the real legal construction path.

This is not a claim that every M1–M4 requirement is complete. Remaining gates include roster-wide visual quality, balance/route acceptance, broader sustained dense/model-concurrent performance and human feel. Recent source-native 7B/1.5B complete-match measurements belong to source `971a82a`, not a full-match measurement of this exact archive. Another physical Mac has not been tested here.

## Short player check when ready

1. Extract the ZIP, open the app, choose Rules only and finish Guided Training. Check text, mouse/trackpad, sound and fullscreen/window switching.
2. Play both factions, including one Tempest Coast match. Build, expand, use air/naval counters and finish a game. Save, quit, reopen and load once.
3. Optionally try a small installed local model; if generation causes stutter, compare Rules only. Keep the same map and report the model name.

Feedback: build / Mac and macOS / map, faction, difficulty / model or rules / steps / expected versus actual / screenshot or replay. Second-Mac startup is useful if available, but is not assumed verified.

Development continues against the [unified plan](DEVELOPMENT_PLAN_V1.md); this checklist does not transfer unfinished implementation to the player.
