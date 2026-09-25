# Water surface pass — 2026-09-09

Replaced flat shallow/deep tile fills with shared world-space corner colors: proximity to land produces a coastal shelf transition, while two low-amplitude waves vary the surface slowly with simulation time. Neighboring tile corners evaluate the same color. Sparse curved highlights fade independently; coast foam stays subdued so team colors, hulls and weapon effects remain readable. Pause freezes this simulation-time animation.

Final build passed with zero warnings/errors. Native Metal camera render passed at base, zoom 2.011 and reset using a 3840x2160 window and 3456x2160 content. The zoom screenshot was inspected: no obvious tile gaps, clear hull outlines and gunfire, softer shoreline transition than the previous flat fill. Evidence: `water-surface-render.log`, `water-surface-native.png`.

This remains stylized procedural water; it does not add reflections, physical waves or new gameplay. No naval performance comparison or Windows runtime was measured in this pass. The current Mac and Windows distribution archives predate this visual change.
