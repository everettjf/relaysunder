# Screen-space health bars — 2026-09-09

Health overlays now use fixed screen-space dimensions while their anchors continue following the world/camera. Ordinary mobile bars are 20 logical pixels wide, selected mobile bars 28, building bars 44, with 3-pixel fills. Selected units also get a light outline. Previously 25/50-wide bars and their thickness scaled with battlefield zoom. Existing visible/living/selected-or-damaged collection, HP fractions and team colors remain unchanged; no unit's bar is omitted to achieve the reduction.

Build passed with zero warnings/errors. Native base/zoom/reset captures passed at 3456x2160 content. `compact-health-native.png` was visually inspected: crowded bars cover less of the combat scene. A separate selected-interceptor capture was inspected (`selected-health-native.png`, `selected-health-render.log`) and shows the bordered full-health bar above the selected aircraft. Fixed screen dimensions retain HiDPI rendering; they are not low-resolution raster sprites.

The same 1800-frame full-army workload in `compact-health-render.log` reports median frame interval 16.65 ms, P95 17.40 ms and maximum 19.78 ms. This is essentially unchanged from the preceding tracer pass, not a new performance improvement. Initial mobiles 128, minimum 89, no model calls; all standard fixture caveats still apply.

Dense unit geometry and effects can still overlap. No health-bar packing/aggregation, Windows runtime, full human match or package refresh was performed. Release readiness remains unproven.
