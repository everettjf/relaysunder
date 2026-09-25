# Shift route readability, Mac native sample

At 1280×800, `--camera-render-audit --queued-route-render` renders the same four-leg tank plan with one unit selected and with a two-tank selection. [Single selection](queued-route-single.png) shows the active destination as 1 and the three queued destinations as 2–4. [Formation selection](queued-route-formation.png) leaves the existing faint route lines but removes the number badges, which would overlap across units. A plain order is also checked to clear the old plan. The audit exited with `QUEUED_ROUTE_RENDER_OK` on Mac Godot 4.7.2.

The rules self-test and headless UI layout audit exited successfully after this change; the UI audit printed `UI_LAYOUT_OK`. This verifies the route's rendering and order reset, but human mouse and trackpad timing and in-battle readability still need playtesting.
