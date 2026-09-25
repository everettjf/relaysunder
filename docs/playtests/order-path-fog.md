# Friendly route preview above fog

Moved selected allied-unit route rendering into a dedicated pass after fog. The preview now includes its full path and endpoint ring even over unexplored terrain. Only ready team-0 selected units contribute routes; enemy paths are never drawn. Fog visibility and simulation planning are unchanged. HUD/minimap and child UI panels render later, retaining their overlay order.

Build passed with zero warnings/errors. Native Metal scout-detour fixture passed base/zoom/reset captures at 3456×2160 content, process exit 0 (`order-path-fog-render.log`). `order-path-fog-native.png` was visually inspected: both route segments and the endpoint are visible across the fog, whereas the preceding screenshot lost the lower segment. The normal battlefield layout has no route/UI overlap in this capture. This is a visual fixture, not a full flight or arbitrary-camera clipping test. Exports remain at the previous checkpoint.
