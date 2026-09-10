# Scout route smoothing and native check

Added `--scout-route-render` to the camera audit: a provided Wisp spotter reveals a powered hostile Sentinel, while a selected Tactical scout replans a rules-controlled patrol around its coverage. It uses normal vision rather than forced visibility. This is a setup fixture, not a production/economy playthrough.

The initial native screenshot exposed a stair-step route with 22 waypoints. Scout BFS results now collapse consecutive reachable waypoints into straight flight segments using the same observed-threat segment safety check. The fixture now has two waypoints, retaining its destination and detour. Aircraft can fly straight between them; ground movement is unchanged.

Build passed with zero warnings/errors. Full simulation suite remains TESTS_OK 564 (`scout-route-smoothing-tests.log`, exit 0), including checking every returned detour segment against known AA coverage. Native Metal base/zoom/reset captures passed at 3456×2160 content in a 3840×2160 window before and after. Both `scout-route-native.png` and `scout-route-smoothed-native.png` were visually inspected; the visible section loses the repeated zigzag. Logs: `scout-route-native-render.log`, `scout-route-smoothed-render.log`.

The current path overlay is drawn before fog, so the portion over unexplored terrain disappears beneath fog. These screenshots do not show the complete detour or establish flight completion. That presentation limitation remains, as do updated full-match/performance checks for smoothing and export refresh. No stable-FPS or release-completion claim is made.
