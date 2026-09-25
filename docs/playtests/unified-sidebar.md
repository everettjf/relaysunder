# Unified battle sidebar — 2026-09-23

The radar and powers now share the right production column. Four tabs separate buildings, defenses, infantry and vehicles. Troop selection exposes Move / Attack / Stop / Guard / Deploy / Scatter directly, with explicit Manual / Guard / Auto counts and a separate AI strategy panel. Move targeting ignores contextual attack, boarding, mining and capture targets.

Recruit badges total every producer’s queue, while progress stays with an active producer until its job finishes. Locate production selects the current or last recruited producer. Building placement preserves troop selection. Placement cancellation consumes the right-button release; a producer’s rally point changes only on a click release, never on a camera drag.

## Verification

- Build passed with 8 existing warnings and no errors.
- [Simulation suite](unified-sidebar-tests.log): `TESTS_OK 2543`.
- [UI regression](unified-sidebar-ui.log): `UI_LAYOUT_OK`, including `UNIFIED_SIDEBAR_OK`, naval placement/rally/recruitment and existing production feedback. New assertions cover multi-factory counts and stable progress, locating production, four categories, placement selection/cancel, right drag versus rally, explicit Move, manual/guard counts, strategy visibility, and radar commands through `_Input`.
- [Chinese runtime audit](unified-sidebar-locale.log): translated controls, live language roundtrip and bundled CJK glyphs. Strict locale source verification passed with 995 entries and no missing/stale keys; Python fontTools is unavailable, so static glyph coverage was not run.
- [Superweapon regression](unified-sidebar-superweapon.log).
- Native capture completed for four categories, selected troops/buildings, AI strategy, Move targeting and Chinese states. [Chinese sidebar capture](unified-sidebar-zh.png).
- [Native window audit](unified-sidebar-native.log): fullscreen transitions and five window sizes passed (1920×1080, 2560×1080, 1600×1200, 1280×1024 and 1024×768). The later control audit stopped because the OS reported the window unfocused despite GrabFocus and app activation. Native edge-scroll acceptance is therefore **not certified** by this run. Headless input regressions passed; they do not replace that native focus check.

The general documentation check still reports two pre-existing references to absent generated cache files in PARTICIPANT_AI_PROGRESS.md and PLAYTEST.md. No generated files were fabricated to satisfy those references.
