# Sentinel picking follows its architecture

2026-09-09. The new Sentinel tower exceeded the old generic 30-pixel ground-anchor selection radius. Its antenna, sensor head, and outer launcher surfaces could be visibly present without accepting a click. `BattleHit` now tests the individual projected solid blocks and narrow antenna segment; empty corners of a broad bounding rectangle remain unselectable. Rendering and picking share the same isometric coordinate projection. Existing troop-first selection priority is unchanged.

Validation: build passed with zero warnings/errors. The native camera audit checked antenna, crown, both magazines, platform, and an empty margin at camera scales 0.7, 1.0, and 1.6. It exited 0 with `SENTINEL_PICKING_OK` and `SCOUT_HOLD_RENDER_OK`, rendering 3456×2160 content in a 3840×2160 fullscreen window. See `sentinel-picking-native.log`.

These checks call the hit-test used by mouse selection; they do not represent a physical mouse interaction test or exhaustive overlapping-unit selection coverage. Distribution archives still require refreshing for recent source changes.
