# Scout service lifecycle and hold orders

Verified 2026-09-09 against the current source with Godot 4.7.2 .NET.

A saved Wisp repair journey whose original bay was salvaged reaches the replacement bay, completes paid repairs, and resumes a rules-owned scout route. A stale model response cannot override the resumed mission. A subsequent player hold remains authoritative across three seconds of simulation updates.

The added player-hold regression initially failed: `Order` called `Destination` for hold orders, leaving an airborne waypoint even though movement ignores held units. Hold now resets its goal to its current position and clears the path, preventing selected-order rendering from showing a residual route. This applies to player, model, and rules orders through the shared command entry point.

Validation: `dotnet build --nologo` succeeded with zero warnings/errors. The full headless suite exited 0 with `TESTS_OK 573`; see `scout-service-lifecycle-tests.log`. The new assertions cover actual repair/save recovery, stale response rejection, and player control persistence. No user save or settings were modified.

Native follow-up: the camera audit now invokes the H shortcut through `_UnhandledInput` after capturing the selected scout's two-waypoint anti-air detour, asserts Player/hold/empty path, and captures the resulting frame. On the Apple M3 Pro Metal renderer, both captures were 3456×2160 inside the aspect-fitted 3840×2160 fullscreen window. The process exited 0 with `SCOUT_HOLD_RENDER_OK`; see `scout-hold-native-render.log` and `scout-hold-native.png`. Visual inspection confirmed the route disappears, the selection remains, and the English status panel shows Player: hold with readable text. This is a controlled rendering fixture, not a full match or physical keyboard-event test.

Updated distribution archives remain pending. This evidence does not establish overall release readiness or Windows runtime compatibility. The native frame still exposes a visual-style gap between textured buildings and flat procedural units/defenses; high pixel resolution alone does not resolve that remaining art work.
