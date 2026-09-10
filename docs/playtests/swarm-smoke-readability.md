# Dense destruction smoke — 2026-09-09

Wisp/Hornet destruction now has a smaller 14-unit radius, three smoke puffs rather than five, a 1.15-second smoke lifetime and lower smoke opacity. Kestrel smoke lasts 1.6 seconds; ground/building smoke keeps the original 2.4-second lifetime. Shock rings, flash and debris remain per event. Simulation damage, casualty handling and destruction event retention are unchanged.

Visible active smoke sources are counted in 2x2-world-tile sectors. Their smoke opacity is divided by `1 + 0.45 * (count - 1)` to avoid repeated casualties producing an opaque cloud. Hidden events and smoke that has already expired do not affect the count. This is local density moderation, not global effect deletion; neighboring sectors can still overlap visually.

Build passed with zero warnings/errors. The identical native Metal full-army scenario completed 1800 samples at 3456x2160 content, 128 initial mobiles, minimum 89, no model calls. `swarm-smoke-readability.log`: frame median 16.65 ms, P95 17.52 ms, maximum 20.37 ms; effects/fog phase mean 0.900 ms (previous 1.159 ms), total draw median 8.430 ms. This still does not prove sustained 60 FPS or other-platform performance.

Base/zoom/reset captures passed. The final zoom image `swarm-smoke-readability-native.png` was inspected against `interceptor-readability-native.png`: the central opaque grey cloud is reduced and aircraft colors remain visible through it. Gunfire, rings and health bars still produce clutter in the concentrated melee; full combat readability is not complete. No Windows execution, new full-match test or package refresh was performed.
