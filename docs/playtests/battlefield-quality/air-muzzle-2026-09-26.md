# Gunship and interceptor weapon anchors — 2026-09-26

Marauder and Kestrel previously used the generic aircraft center for their firing effects. Their six faction atlases now provide model-derived muzzle offsets for each direction, evaluated using the same quantized heading as the body. Marauder uses its authored forward gun (Veil: right-side rail gun); Kestrel uses its right-side missile/rail tip. Existing model and image geometry is unchanged. Future renders write the same metadata through `render_faction_tanks.py`; procedural art has nose/gun fallback offsets.

Retained Blender sources and actual cameras produced 192 offsets. `verify_tank_atlases.py --unit Marauder` and `--unit Kestrel` passed all frames, including finite/bounded coordinates and nearby nontransparent weapon pixels. Native `--camera-render-audit --air-muzzle-render` passed 48 normal-attack fixtures: three factions, two roles, eight headings. Each target took damage; firing heading and muzzle matched the body frame; moving/turning the shooter afterward did not move the shot origin; capture preserved the world hash. Representative Veil gunship and Bastion interceptor screenshots were visually inspected.

Build passed with zero errors and one NU1900 network warning. Native run exited 0 with `AIR_MUZZLE_RENDER_OK fixtures=48 captures=48`. Logs: `.build-cache/air-muzzles-bake.log`, `.build-cache/air-muzzle-build.log`, `.build-cache/air-muzzle-native.log`. Architecture and Python syntax checks passed. Prepared flat-terrain fixtures do not prove full aircraft combat, continuous motion, performance or human-input acceptance. Hornet, strike runs and broader battle readability still need their remaining review. This source is newer than the v5 package.

![air-muzzle-Veil-Marauder-3](air-muzzle-Veil-Marauder-3.png)

![air-muzzle-Bastion-Kestrel-0](air-muzzle-Bastion-Kestrel-0.png)

All 138 map previews were freshly captured/imported, then the source manifest and 237-asset inventory passed. Documentation includes 309 flags; diff whitespace checks passed. No new application package was produced.
