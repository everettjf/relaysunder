# City street paint and drainage details — 2026-09-26

Long city branches now carry sparse center dashes and small sidewalk drainage grates. They are cached flat decoration, not additional collision or path constraints. Dashed sections stop short of bends, termini and junctions; grates avoid asphalt and intersections. The layout caps dashes at 256 and grate strokes at 192 per district; grates are omitted below 0.85 zoom. Existing parking paint and crosswalks remain intact.

The extended world-atlas native diagnostic samples endpoints and midpoints against verified clear corridors, checks dashes lie on asphalt and grate endpoints stay off asphalt, and retains normal-match office entry/save and road topology checks. Its draw timings are not accepted as foreground frame pacing. The source change is newer than the v6 application; no package update is part of this increment.

Overall city density, greenspace, more environment props and final visual acceptance remain open. This adds two specific street details, not a completed city-art pass.

In-progress city batch: build passed and the native world-atlas audit exited 0 across all 33 maps, including corridor/paint checks and normal office-entry/save checks. Map 13 and 21 street screenshots were inspected. Log: `.build-cache/street-detail-native.log`. Focus loss was recorded; timings are not foreground FPS evidence. Preview regeneration and inventory refresh are intentionally pending until the larger city batch stabilizes; current preview provenance is stale relative to these source changes. No complete-stage claim is made.
