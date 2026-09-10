# Packaged Tempest hybrid match / geometry failure — 2026-09-10

Package built 2026-09-10T09:26:24.871431+00:00 (commit 30b5365). Tempest Coast / Bastion / Standard, fortified scripted player, real local qwen2.5:7b. Normal native 3840 × 2160 renderer, music and quiet effects. No other game instance or build ran during this match.

The match completed at 469.67 game seconds (474.23 wall) by computer core-destruction victory, and the actual debrief replay button created a fresh live match. There were 45 requests, 139 applied decisions, zero failed calls, three obsolete cancellations and 52 rejected orders. Rejections are validated stale/invalid proposals, not transport failures. Peak mobile count 57, peak naval 4, sampled managed-memory peak 12.8 MB. Frame median 16.66 ms, P95 34.31 ms, max 1256.10 ms; synchronous diagnostic captures contribute to spikes. Do not treat this as all-model or all-map performance acceptance.

The runtime nevertheless recorded two triangulation errors in DrawDefenseTurretArt. The native runner correctly failed despite successful game completion/replay. This package is therefore not clean renderer acceptance.

A subsequent source render fixture reproduced 264 errors across 360 integer headings and 240 critical-angle/zoom views for 15 mobile/defense roles on both teams: 208 turret-side and 56 frigate-bridge-side failures. Both are convex 3D sides becoming edge-on in isometric projection. Explicit triangle indices replace screen-space polygon triangulation for those known quad faces. Corrected source native rendering and both cached/direct extracted-package rendering now pass the same 360 headings and 240 critical views, with no engine errors. Source zero/diagonal captures were pixel-identical to the baseline at those nondegenerate angles. See `drain-rotation-archive.log`. The full repaired-package Tempest hybrid rerun subsequently completes with zero errors and real replay; see `tempest-repaired-hybrid.md`.

Full match log: tempest-hybrid-render-failure.log. The original rotation reproduction is retained locally at .build-cache/rotation-baseline.log; it intentionally contains engine errors.
