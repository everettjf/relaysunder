# Signal Front — local macOS candidate

## Exact build

- Exported source: `f34088721589a91ca330f2a02e759e9750ee1aa7`; clean source snapshot: `True`.
- App: `dist/Signal Front.app`.
- ZIP: `dist/Signal Front-macOS-local.zip`.
- ZIP SHA-256: `45ebc56835597c9fa7674403050f9cb22425187e0a5af18ec1604036a7301b49`.
- Packaged UTC: `2026-09-13T11:12:10.525263+00:00`.
- BUILD.json in the archive identifies the app. Later documentation commits do not change that binary. This is local, ad-hoc signed and not notarized; no Steam/public publication.

This build includes offline strike-aircraft missions, bombing-pass mission recovery (including save/load), warm infantry/defense/aircraft materials and the earlier aircraft visibility repair. Its source gameplay passed all 18 focus-map/faction/difficulty matches; this is not a native full-match run of the archive.

## Verified for this archive

The extracted archive suite with `--native` exited 0. It ran outside the repository with a system-only PATH and external .NET variables removed. Checks passed: 1310 rules, basic UI, 695-entry localization, all four superweapons, strike aircraft and transport, music controls, three clean immediate exits, all 22 map/faction tutorials, naval training, cached/direct drone controls, both render paths across 360 headings and 240 critical views, and 11 map previews. Checksum, CRC, required files and bundle signature passed.

Evidence: [archive log](playtests/m4/archive-f340887.log). The earlier failed archive exposed an outdated eight-position superweapon fixture; this build contains its repair using the real legal construction path.

This is not a claim that every M1–M4 requirement is complete. Remaining gates include roster-wide visual quality, balance/route acceptance, broader sustained dense/model-concurrent performance and human feel. Recent source-native 7B/1.5B complete-match measurements belong to source `971a82a`, not a full-match measurement of this exact archive. Another physical Mac has not been tested here.

## Full sweep status

Current source `ff840b9` / runtime `f340887` completed the full native/determinism sweep with **21/22 gates passed**, exit 1. The native UI window did not gain focus after GrabFocus, so focused edge scrolling remains uncertified. Every other gate passed, including extracted archive and two-run determinism (87 result lines byte-identical). See [current review](playtests/m4/current-sweep-review.md). Focused dense performance and human experience remain open; this candidate is not fully accepted.

## Short player check when ready

1. Extract the ZIP, open the app, choose Rules only and finish Guided Training. Check text, mouse/trackpad, sound and fullscreen/window switching.
2. Play both factions, including one Tempest Coast match. Build, expand, use air/naval counters and finish a game. Save, quit, reopen and load once.
3. Optionally try a small installed local model; if generation causes stutter, compare Rules only. Keep the same map and report the model name.

Feedback: build / Mac and macOS / map, faction, difficulty / model or rules / steps / expected versus actual / screenshot or replay. Second-Mac startup is useful if available, but is not assumed verified.

Development continues against the [unified plan](DEVELOPMENT_PLAN_V1.md); this checklist does not transfer unfinished implementation to the player.
