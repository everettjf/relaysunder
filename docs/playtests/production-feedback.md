# Production feedback — 2026-09-09

Queue ETA now divides remaining work by the selected building's actual production efficiency. Low power therefore shows the real longer wait at 35% speed. Pause and Blackout show remaining work rather than implying an active countdown; Blackout includes the remaining disable duration. Ready-but-blocked production explains that the launch area must be cleared. State priority is pause, blackout, blocked launch, low power, normal production. Recruit buttons also disclose low power and blackout while still allowing paid future orders.

The UI regression uses real production ticks: a six-second infantry order falls to 5.65 work seconds after one second at 35%, displaying 16.1 seconds left. A disabled building makes no progress. Four blocked exits keep a completed unit queued; clearing them releases the unit and restores Queue empty. Paused queues and blackout-versus-blockage priority are also checked. Full UI/layout/lifecycle audit passed with --settle-audio, exit 0 (production-feedback-ui.log).

Native render captured both conditions at 3456x2160 content inside a 3840x2160 window. Both production-low-power.png and production-blackout.png were visually inspected: the three-line queue status fits above cancellation controls, and the final recruit row remains fully visible. Production timing, damage and economy rules were not changed. No new full-match or Windows runtime verification was performed in this pass.

Build passed with no compile errors; NU1900 still reports unavailable NuGet vulnerability metadata. Existing distribution packages predate these changes. Visual completeness, full-match pacing, Windows execution and Steam release acceptance remain outstanding.
