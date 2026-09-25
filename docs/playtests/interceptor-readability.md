# Interceptor readability — 2026-09-09

Kestrel drawing now uses an 85% overall scale and narrower swept wings (local half-span 14 instead of 19), producing a visible total wingspan of 23.8 rather than 38 logical units. Broad paired team-color wing markings replace the small nose identification strip, and a dark canopy keeps the center silhouette readable. The existing forgiving click radius, health, targeting, movement and combat rules are unchanged.

The final dense-combat zoom screenshot was inspected: the aircraft occupy less screen area and cyan/orange wing markings distinguish the two formations. Evidence: `interceptor-readability-native.png`. Smoke, health bars and overlapping units still obscure the central melee; this is a partial readability improvement, not final art quality.

Build passed with zero warnings/errors. The same 1800-frame native M3 Pro / Metal full-army workload completed with 128 initial mobiles, 89 minimum surviving mobiles, 12 buildings and no model calls. `interceptor-readability.log` reports frame median 16.64 ms, P95 18.26 ms, maximum 20.37 ms; unit drawing mean 4.509 ms and total draw median 8.700 ms. These are close to the preceding water-batched run (16.63 / 18.02 ms frame median/P95), not evidence of an additional speedup. Sustained 60 FPS is still not established.

Base/zoom/reset native-resolution checks passed at 3456x2160 content inside a 3840x2160 fullscreen window. No Windows runtime, native complete-match or distribution refresh was performed.
