# Frigate material and bridge orientation

The preceding renderer always submitted the same two local bridge walls. When heading rotated to the opposite quadrant, camera-facing walls could be absent. The bridge now considers all four walls and submits only the faces whose transformed outward normals point toward the camera. Forward glazing is similarly hidden when its wall faces away. The existing batch capacity remains three: at most two walls plus the roof.

Hull armor now uses warm ivory and muted champagne trim, consistent with the ground-vehicle material pass, while dark decks, team stripes, launch cells, radar and propulsion retain their separate roles. Continuous heading, turret aim and simulation behavior are unchanged.

Build passed with zero errors. Native 3840×2160 rotation audit completed 360 headings and 240 critical views, process exit 0; no engine ERROR entries in the log. The diagonal screenshot was inspected for the bridge roof, hull silhouette and both team markers. Screenshots remain local under /private/tmp/ra7-ship-material and are not committed. This bounded fix does not close the remaining roster-wide artwork or final dense performance gates.

Evidence: `ship-material-rotation.log`.
