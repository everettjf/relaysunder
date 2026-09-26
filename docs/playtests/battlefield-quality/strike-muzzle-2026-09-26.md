# Hornet anchors and strike-run presentation — 2026-09-26

Hornet no longer approximates its gun position with a generic forward offset; its three model cameras supply per-frame muzzle anchors. Skyhammer now starts from its actual belly ordnance nose, rail launcher or energy aperture. The renderer distinguishes Bastion's short falling payload, Veil's bright trail and Resonance's brief energy lance, with impact feedback separated from release. These are visual phases over existing instant damage; weapon timing and simulation rules are unchanged.

The retained Blender models yielded 192 anchors across the two roles. Per-frame structural/pixel checks passed. One explicit exception is documented: Resonance Skyhammer's 0.02-model-unit aperture has a side-on alpha peak of 85/255 in frame 12. Only that model uses a 64/255 coverage threshold, while other weapons retain 128/255. Coordinates were confirmed against the retained model rather than moved to satisfy pixels. Thin aperture appearance remains a potential art refinement.

Native `--camera-render-audit --strike-muzzle-render` covers 48 actual attacks: three factions, two roles, eight headings. The 24 strike-run cases also capture impact and exit, totaling 96 screenshots. Targets take damage, body heading and launch anchors agree, and post-launch pose changes do not drag the shot. Each strike aircraft enters its pass and moves more than one tile from release by 1.7 seconds. These isolated fixtures are not continuous full-match or foreground-performance acceptance. Representative Bastion impact and Resonance energy-release screenshots were inspected.

Build passed with zero errors and NU1900 network warning; native run exited 0. Logs: `.build-cache/strike-muzzles-bake.log`, `.build-cache/strike-muzzle-build.log`, `.build-cache/strike-muzzle-native-final.log`. Architecture and Python syntax checks passed. Source changes are newer than the v5 package; environment finish, complete mixed-force combat, physical inputs/audio and balance remain open.

![strike-impact-Bastion-3](strike-impact-Bastion-3.png)

![strike-muzzle-Resonance-Skyhammer-3](strike-muzzle-Resonance-Skyhammer-3.png)

Final build/native validation confirmed 48 fixtures and 96 captures. All 138 previews were freshly generated/imported; source manifest, 237-asset inventory, documentation/310 flags and whitespace checks passed. No new application package was produced in this increment.
