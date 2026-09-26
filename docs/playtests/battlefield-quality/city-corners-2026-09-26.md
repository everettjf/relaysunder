# Service-street corner treatment — 2026-09-26

Square overlapping street caps created projecting hard corners around short branches and turns. `CityDistrictLayout` now clips each ribbon's four outer corners into a convex eight-point outline, entirely inside the previous clear corridor. The centerline endpoints stay covered, retaining L/T junction connectivity. This improves end-cap treatment; it does not straighten the underlying grid street network or change navigation.

Dry road and sidewalk polygons use three adjacent fan quads in the existing ordered texture batch. UVs retain world coordinates. The rain overlay uses the same projection helper, so wet material does not refill the removed corners. Cached polygons and fixed renderer scratch arrays avoid per-frame polygon allocations. Compared with the old single quad, each ribbon submits three quads; foreground performance remains to be measured.

[Day crossing](city-corners-day-2026-09-26.png) · [Snow crossing](city-corners-snow-2026-09-26.png) · [Rain](city-corners-rain-2026-09-26.png).

The native world-atlas UI audit passed all 33 map selections and 2–6-player starts, actual street-clearance checks, endpoints inside asphalt, sampled polygon edges inside reserved walkable terrain, crossing containment, office height ordering and unchanged world hashes. It captured city, center and highland views plus available crossings. Day map 13 and snow map 20 crossing screenshots were visually inspected.

The rain audit separately passed wet-road rendering, reduced motion, unchanged picking/hash, hidden-region pixel comparison, office scouting memory and bilingual settings. Its enabled-rain frame was visually inspected. Both audits exited zero without engine errors. The atlas run logged focus loss, so its draw submission timings do not qualify as foreground FPS evidence.

Debug build passed with zero errors and one NU1900 vulnerability-feed warning. All 138 preview images were freshly captured and imported; provenance and 96 changed preview inventory hashes were updated. Evidence paths and counts are in [the data record](city-corners-2026-09-26.json). This source increment is newer than the v4 app; the full visual/gameplay plan is still open.

Reproduction:

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --world-atlas-ui-audit
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --rain-weather-render --capture-dir=.build-cache/city-corners-rain
```
