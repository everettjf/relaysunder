# Sentinel renderer states and blackout details

2026-09-09. OpenGL Compatibility on this Apple M3 Pro passed selected/construction rendering and geometric picking checks at 1280×800; log `sentinel-batched-compatibility.log`, inspected screenshot `sentinel-batched-construction-compatibility.png`. This is macOS OpenGL, not Windows runtime evidence.

Extended the native contextual-label audit with a disabled selected tower. Its first rendered frame exposed contradictory information: the world warning showed BLACKOUT but the detail panel said Operational. Building details now prioritize an active blackout and its remaining seconds over the ordinary repair/operational state. The audit asserts `Blackout: 20s` and rejects `Operational` while disabled.

Build passed with zero warnings/errors. Native Metal rerun exited 0 with selected, 50% construction and disabled frames at 3456×2160 in a 3840×2160 window, plus contextual-label and picking checks. Log: `sentinel-batched-states-native.log`. Screenshot: `sentinel-batched-disabled-native.png`. Construction and initial blackout geometry were visually inspected; the corrected countdown is additionally asserted against the actual detail label. No gameplay combat values changed. Packages remain older than contextual labels, batching and this detail fix.
