# Building constraints in selected details

2026-09-09. Added shared building status text for construction, timed blackout, reduced production speed, enabled repairs, full-health repair standby and repairs waiting for credits. Drone bay and shipyard details include this status alongside service efficiency, so their specialized detail text no longer replaces blackout information entirely. Photon power status now reads the selected tower's team rather than always team zero.

The native audit selects a damaged factory under low power with repair enabled and zero credits. It verifies the actual detail label contains both `Low power: 35% speed` and `Repairs waiting for credits`. After providing power/funds and restoring health it verifies `Operational / Repair standby`. Existing construction and blackout assertions also pass. No economy or combat rules changed.

Build: zero warnings/errors. Native Metal audit: exit 0, `BUILDING_STATUS_OK` and `CONTEXT_LABELS_OK`; 3456×2160 rendered content in a 3840×2160 fullscreen window. Screenshot `building-status-low-power-native.png` was visually inspected: the entire combined status line is readable within the detail panel. Log: `building-status-native.log`. Specialized naval/air service detail wrapping and actual enemy photon inspection remain unverified follow-ups. Distribution archives predate this change.
