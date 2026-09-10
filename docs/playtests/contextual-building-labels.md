# Contextual building labels

2026-09-09. Building captions now appear for selected, hovered, or under-construction structures. Completed unselected buildings retain their silhouettes, team colors and health overlays; relay, resource and combat warnings remain available. Hover uses visible-unit picking with existing troop-first priority, before the battle drawing transform. Building obstacles remain registered so the remaining labels still avoid architecture.

Build passed with zero warnings/errors. Repeated the same native Metal dense-defense benchmark (128 initial mobile units, 36 buildings including 16 Sentinels, 12 initially visible, 1,800 samples, periodic fixture resets, no model calls). Minimum mobile survivors remained 93 and final living entities 132. No concurrent CPU tool workload ran during measurement.

| Measurement | Previous | Contextual labels |
| --- | ---: | ---: |
| Mean label phase, ms | 4.386 | 0.250 |
| Median draw submission, ms | 15.644 | 11.715 |
| Median frame, ms | 25.94 | 22.00 |
| P95 frame, ms | 29.17 | 25.38 |
| Maximum frame, ms | 34.95 | 30.37 |

Simulation median/P95 remained similar at 3.051/6.481 ms (previous 2.991/6.445). These local sequential measurements show a reduction concentrated in label work, but do not establish stable 60 FPS. Native content remains 3456×2160 inside the aspect-fitted 3840×2160 window.

Visual inspection of `context-label-native.png` confirms removal of repeated names and long leader lines across the dense unselected base. Evidence: `context-label-performance.log` (exit 0, base/zoom/reset captures passed). Selected/hover/construction interactions need dedicated follow-up validation; this performance fixture selects nothing. The remaining map view is still visually crowded by units and needs further art/readability work. Distribution archives predate this change.

Follow-up interaction audit: extracted the hover lookup into the production `HoveredBuildingLabel` method and excluded the AI-monitor/manual button regions as well as sidebar/minimap. This prevents captions activating through those HUD regions. Native `--context-label-render` verifies idle suppression, tower-top hover owner and eligibility, four HUD positions, selected caption submission, and construction percentage submission. The process exited 0 with `CONTEXT_LABELS_OK`; see `context-label-interaction.log`. Selected and construction frames were visually inspected at 3456×2160: names remain legible and the 50% construction caption appears above the scaffold without covering the relay. Preserved screenshot: `context-label-construction-native.png`. Hover checks invoke the production lookup directly; OS mouse motion and popup/modal occlusion remain separate interaction checks.
