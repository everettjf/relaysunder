# City facade variation — 2026-09-26

The high-rise variants differed mainly at their roofs and repeated the same pale
horizontal facade. The second high-rise now uses graphite panels and continuous
vertical fins; the first retains pale floor bands. The second mid-rise uses warm
sandstone. This improves district variation at normal battle zoom without changing
building heights, window centers/dimensions, footprints, office eligibility or
capacity, street geometry, pathfinding or simulation rules.

[Atlas before/after](city-facade-comparison-2026-09-26.png) ·
[Native day view](city-facade-day-2026-09-26.png) ·
[Native snow close-up](city-facade-snow-2026-09-26.png) ·
[Native night view](city-facade-night-2026-09-26.png).

The original Blender generator rebuilt all 128 frames and the editable model.
The CPU alpha mask was regenerated and checked bit-for-bit after resource reload.
Fins occupy the gaps between window columns and stay inside the existing trim
envelope; the courtyard and walkable margins have no new solid props. Atlas size,
frame count and texture import settings remain unchanged. Re-rendering also
changed small pixel details in other frames, so the complete regenerated atlas is
recorded, rather than claiming that only the 16 redesigned frames changed.

## Validation

- Landscape verifier: 128 building frames, 18 tree frames, dry/snow bounds,
  transparent margins, projection metadata, import/export settings and alpha mask.
- Native office audit: 42 captures; maps 13/20/21, capacities 2/4/6, both variants,
  zooms 0.8/1.5, visible-body picking, four-face garrison window projection and
  unchanged world hashes.
- Native night audit: 42 captures; day/night comparisons, office/window picking,
  hidden-office damage/collapse memory, unknown lights, reduced motion, military
  bodies and settings. Both native processes exited zero without engine errors.
- The linked day, snow, night and atlas comparison images were visually inspected.
- All 138 real battle-camera map previews were regenerated and imported, with
  source provenance and asset inventory refreshed after completion.
- Python syntax, documentation and whitespace checks passed. This resource batch
  changed no C# gameplay code; the preceding source batch's validation is recorded
  [separately](office-task-input-2026-09-26.md).

[Frame hashes and native check records](city-facade-2026-09-26.json) identify this
increment. Logs are `.build-cache/city-facade-*.log`. The initial asset check correctly
reported stale map previews before they were regenerated; the final check follows
that regeneration.

This is newer than the unchanged v8 package. No new app bundle was exported or
signed. Final art acceptance, broader building-shape diversity, foreground FPS,
physical mouse box selection, audio and human balance review remain open.
