# Dense-base visual comparison

The native Tidal/Veil 240-second building positions were reconstructed as a stationary rendering fixture, with the same 1.5 camera zoom and native 3840×2160 window for both captures. No troops or combat were reconstructed; this is a controlled building-silhouette comparison, not another full match.

Six generated building kinds now share their drawing rectangle with alpha-based picking, label bounds and construction scaffolding through BuildingSprite. Normal rendering keeps scale 1 and the same original rectangles. The diagnostic fixture alone switches to 0.82 for the second image. No source bitmap was edited and no normal building cost, placement or pathfinding changed.

Visual judgment: the 0.82 candidate slightly opens some edges but leaves major overlaps within the dense block and weakens scale consistency with the procedural shipyard. It is not enabled in normal gameplay. Further work should evaluate spatial footprint/placement clearance rather than simply shrink the art. That is a gameplay/navigation change and needs its own economy, placement, mining and save-compatibility validation.

Build passed with zero warnings/errors. Native render audit exited 0 and produced DENSE_BASE_COMPARISON_OK and CAMERA_RENDER_OK, with native-size checks. Files: dense-base-build.log, dense-base-native.log, dense-base-original.png, dense-base-compact.png. These captures do not prove clicking accessibility; the rebuilt package separately passed independent UI verification at the normal scale, including existing alpha-picking checks (air-placement-final-archive.log).
