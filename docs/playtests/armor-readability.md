# Battle tank visual pass

Battle tanks now use a direction-aware isometric hull, protected drive pods, rear cooling slots, raised faceted turret, and split rail barrel. Team strips appear on both pods, the turret and barrel tip. All geometry is rendered at the current display resolution. Simulation, prices, damage, selection hit radius and movement remain unchanged.

`--camera-render-audit --armor-render --native-resolution` supplies eight stationary headings across both teams. Allied tanks provide normal visibility; no reveal override is used. This is a visual fixture, not an economic playthrough. The base, zoom and reset captures passed at 3456×2160 content inside a 3840×2160 window. `armor-native.png` was visually inspected after removing overlapping fixture scouts: all eight tanks are visible, with legible direction and allegiance. Material complexity still differs from the generated building sprites, and infantry/other vehicles remain to be improved.

Build: zero warnings/errors. Native Apple M3 Pro Metal full-army benchmark: 1,800 measured frames, initial 80 aircraft, 32 ground units, 16 ships, 12 buildings, 120 water tiles; periodic resets, minimum 89 surviving mobile units. No model calls. Frame median 16.77 ms, P95 18.50 ms, maximum 21.56 ms. Main drawing CPU median 9.068 ms. See `armor-full-armies-performance.log`.

Compared with the preceding compact-health checkpoint (16.65/17.40 ms frame median/P95, 8.394 ms drawing median), this pass adds measurable rendering cost. These are individual runs, not a controlled repeated statistical comparison, and do not prove sustained 60 FPS. Further optimization is required before claiming that target. Windows and exported application archives were not validated or refreshed for this pass.
