# Elevated ground projectile alignment — 2026-09-26

Ground artillery and cruise missiles previously projected their launch and impact positions onto the flat map plane. They now interpolate between the two terrain surfaces, preserve the ballistic arc and end at the target surface. Artillery launches from its faction muzzle; Veil direct-fire artillery uses the same muzzle. Incoming-fire markers follow elevated ground as well.

The native current-rule diagnostic passed 12 prepared combat fixtures: three factions, artillery/Atlas, elevated source/elevated target. Each was captured at 0.8 and 1.5 zoom (24 captures). Normal attack commands generated the effects; all targets took damage, and screenshot rendering preserved the world hash. Launch and impact coordinate checks passed. These are launch screenshots and endpoint assertions, not a continuous-flight visual review. The two initial fixture failures (old rule selection, then a null shell on direct fire) were fixed before the successful run.

Build passed with zero errors and NU1900 network warnings. Native run exited 0; log: `.build-cache/elevated-projectiles-native.log`. Representative direct-fire muzzle and elevated target-marker images were visually inspected. Prepared isolated hills are diagnostic geometry, not finished terrain art. This covers ground artillery and Atlas; full naval/air weapons, warhead presentation, human input and foreground performance remain open. This source change is newer than the v5 application package.

All 138 map previews were freshly captured and imported; no preview pixels changed, and their source manifest was refreshed. Asset inventory (237 assets), architecture, documentation/306 flags and diff whitespace checks passed.

![Veil artillery on elevated source](elevated-Veil-Artillery-source-1.5.png)

![Atlas target on elevated ground](elevated-Bastion-Atlas-target-1.5.png)
