# Signal Front — local macOS candidate

## Exact build

- Exported source: `23410bd23442abd8cd47e2af2c70232ccd397c4f`; clean source snapshot: `True`.
- App: `dist/Signal Front.app`.
- ZIP: `dist/Signal Front-macOS-local.zip`.
- ZIP SHA-256: `3c6f960d9adf94658900bfb99f051bac990447e8ae4a9b0fc235e1293b4c5fb7`.
- Packaged UTC: `2026-09-13T10:22:58.847875+00:00`.
- BUILD.json in the archive identifies the app. Later documentation commits do not change that binary. This is local, ad-hoc signed and not notarized; no Steam/public publication.

This build includes the Skyhammer/Marauder/Lifter body visibility repair, removal of inappropriate drone overlays, and the render-dispatch regression guard.

## Verified for this archive

The extracted archive suite with `--native` exited 0. It ran outside the repository with a system-only PATH and external .NET variables removed. Checks passed: 1298 rules, basic UI, 695-entry localization, all four superweapons, strike aircraft and transport, music controls, three clean immediate exits, all 22 map/faction tutorials, naval training, cached/direct drone controls, both render paths across 360 headings and 240 critical views, and 11 map previews. Checksum, CRC, required files and bundle signature passed.

Evidence: [archive log](playtests/m4/archive-23410bd.log). The earlier failed archive exposed an outdated eight-position superweapon fixture; this build contains its repair using the real legal construction path.

This is not a claim that every M1–M4 requirement is complete. Remaining gates include roster-wide visual quality, balance/route acceptance, broader sustained dense/model-concurrent performance and human feel. Recent source-native 7B/1.5B complete-match measurements belong to source `971a82a`, not a full-match measurement of this exact archive. Another physical Mac has not been tested here.

## Full sweep status

The subsequent complete source/archive sweep finished 21/22: native UI edge-scroll assertion failed; all other gates, including two-run determinism, passed. Focus is a possible cause, not proven. See [full sweep review](playtests/m4/full-sweep-review.md). This candidate is not fully accepted.

## Short player check when ready

1. Extract the ZIP, open the app, choose Rules only and finish Guided Training. Check text, mouse/trackpad, sound and fullscreen/window switching.
2. Play both factions, including one Tempest Coast match. Build, expand, use air/naval counters and finish a game. Save, quit, reopen and load once.
3. Optionally try a small installed local model; if generation causes stutter, compare Rules only. Keep the same map and report the model name.

Feedback: build / Mac and macOS / map, faction, difficulty / model or rules / steps / expected versus actual / screenshot or replay. Second-Mac startup is useful if available, but is not assumed verified.

Development continues against the [unified plan](DEVELOPMENT_PLAN_V1.md); this checklist does not transfer unfinished implementation to the player.
