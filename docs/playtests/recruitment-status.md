# Recruitment availability and status — 2026-09-09

Recruit rows now display the unit/price and a second line explaining availability: missing completed producer, exact additional credits required, full five-unit queue, population reserved by queued units, pause, or nominal build time and the selected producer's queue count. Recruitment is disabled consistently during pause, after match completion, or when the production rules reject the purchase. Rows are 42 logical pixels high with 44-pixel spacing and the existing scrolling list.

`Simulation.RecruitmentRequirement` is shared by UI status and actual `Enqueue`, retaining prior validation order and rejection strings. No cost, queue limit, population limit, duration or producer-selection preference changed. Explicitly selecting a full production building still targets that building rather than silently using another.

Verification: 544 simulation checks passed in recruitment-simulation.log. The UI audit exercised missing producer, $70 shortfall, actual five-button-click queue fill, cancellation and re-enabling, queued-unit population reservation, no debit on rejected cap purchase, and pause. Recruitment/lifecycle/layout audits passed with --settle-audio in recruitment-ui.log.

Native Godot render used a 3840x2160 window and 3456x2160 aspect-fitted content, at zoom 1 and 2.011. recruitment-status-native.png was visually inspected: disabled prerequisite lines remain readable and the last Atlas and Tidebreaker rows are fully visible after scrolling; no text overflow was observed. Render evidence: recruitment-render.log. This is a render fixture rather than a new human full-match playthrough.

Build succeeded with no compiler errors; NU1900 reports unavailable NuGet vulnerability metadata. Existing distribution archives predate this change. Broader visual polish, balance, platform validation and release acceptance remain open.
