# Compact catalog condition readability

Build: 2026-09-09T20:12:38.501715+00:00.

Compact card status now names the missing producer directly (Needs Factory, Needs Drone bay, Needs Shipyard), and uses concise terrain, capacity and power conditions. Unavailable or impaired conditions use amber. Full condition text remains in the button accessibility description and tooltip. No recruitment prerequisites, costs, timers or queue rules changed.

The UI audit measures the rendered font width of twelve representative blocked conditions against the actual 98-pixel label, and checks that full descriptions are retained. Native exported 3840 × 2160 captures were inspected. Independent archive checks passed 619 simulation tests, UI lifecycle including CATALOG_CONDITIONS_OK, six tutorial cases, naval training, checksum and signature. Logs and screenshot are adjacent.

This addresses compact HUD readability, not full-match or distribution acceptance.
