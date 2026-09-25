# Shipyard picking — 2026-09-09

Shipyard mouse picking now follows the projected solid deck, piers, control buildings and gantry beams, replacing the previous 30-unit circle around its anchor. Rendering and picking share the shoreline direction and isometric projection. Empty space between structures is not treated as a solid bounding rectangle; normal troop selection priority is retained.

The UI audit sends left-button press/release events to the command roof, both pier ends and the gantry crossbeam at four cardinal shoreline orientations and zooms 0.75, 1 and 2.5. All 48 solid-point selection checks passed, as did open-channel and empty-bound-corner rejection at all 12 configurations. The full UI audit then passed, including naval placement, rally, recruitment and launch. Evidence: `shipyard-picking-ui.log`, `SHIPYARD_PICK_OK`, `UI_LAYOUT_OK`, exit 0. Final C# build passed with the existing NU1900 network warning.

An initial open-water fixture used a point visually occluded by the raised gantry pillar. The implementation correctly selected that pillar; the negative test was moved to an unobstructed channel point. The original failed run is retained in `shipyard-picking-occluded-fixture.log`.

These are automated input-path checks, not a fresh human playthrough. Tiny antenna and animated carriage details are not separate hit targets. Combat and economy are unchanged. Distribution archives remain older than this source change.
