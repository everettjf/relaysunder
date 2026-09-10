# Relay label clearance

2026-09-09. Native rendering exposed the relay caption being pushed upward over the adjacent Sentinel. Ownerless captions previously resolved only text-to-text collisions; they did not use structure avoidance. Relay captions now use the existing owner-aware placement system, including structure and HUD exclusion and leader lines when displaced.

The procedural Sentinel now contributes a conservative visual bounding rectangle to label placement. Its label owner uses the same bounds. Picking and combat footprints remain unchanged. Other procedural defenses still require explicit visual bounds in future art passes.

Build passed with zero warnings/errors. The native Metal scout-route camera audit exited 0, with 3456×2160 rendered content in a 3840×2160 window. Visual comparison against `sentinel-native.png` confirms the relay caption below the relay and the anti-air caption above the tower, with neither text crossing the Sentinel. Evidence: `relay-label-native.png`, `relay-label-native-render.log`. This covers the observed normal-zoom overlap; arbitrary dense views and performance have not been revalidated. Distribution archives are not refreshed by this change.
