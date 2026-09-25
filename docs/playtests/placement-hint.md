# Cursor construction guidance

Building placement now displays the same `CanBuild` result used by construction beside the pointer. Valid sites show the building, price and click action; invalid sites show the full reason. The compact screen-space panel remains readable while zooming and is clamped inside the battlefield, avoiding the minimap and visible HUD controls. It disappears outside the battlefield, during suspended play, or after cancellation. Rendering does not intercept input or change resources.

Source build passed with zero warnings/errors. Native 3840 × 2160 renders were inspected for valid placement, occupied core and out-of-range construction. The fixture also verified minimap/sidebar suppression and cancelled placement. This is a controlled render fixture, not a full human playthrough or broad performance acceptance.

Evidence: `placement-hint-build.log`, `placement-hint-render.log`, `placement-valid.png`, `placement-occupied.png`, `placement-range.png`.

The rebuilt macOS archive passed independent extraction, 688 standalone checks, UI/lifecycle, all six map/faction tutorial cases, naval training and signature/integrity verification. See `placement-hint-archive.log` and `placement-hint-archive-ui.log`. Public release gates remain open.
