# Sentinel architecture pass

2026-09-09: replaced the Sentinel's flat rectangle/semicircle symbol with a fixed isometric armored platform, raised mast, twin three-cell launcher magazines, sensor crown and team identification strips. Sensor illumination reflects operational power; construction darkens the structure. Combat values and targeting are unchanged.

Validation: C# build succeeded with zero warnings/errors. The native Metal camera fixture exited 0; `sentinel-native-render.log` records a 3840×2160 window and 3456×2160 aspect-fitted content. `sentinel-native.png` was visually inspected: paired magazines and contrasting top/side surfaces remain readable at normal zoom, and the scout route/hold audit still passes. No new full simulation run was needed for this isolated drawing change.

This improves silhouette and depth, but remains procedural geometry rather than the textured building finish. Current fixture also shows relay text overlapping nearby defense architecture; label placement still needs work. Disabled/construction visuals, mass-defense performance, Windows native rendering, and package refresh have not been verified in this pass.
