# Unit presence and Bastion prism tank

This batch addresses vehicle overlap, infantry equipment detail, visible walkable elevation and a Bastion-only mobile prism weapon.

## Behavior

- Armored vehicles have 0.85-tile body radii (ships 0.75), steering and deterministic separation. Infantry, medics and harvesters retain soft crowd separation for service-area access. Formation slots expand with army size. Shared AI rally/recovery areas allow arrival beside parked allies.
- New Blender infantry and rocket infantry models for all three factions: helmet/visor, armor plates, equipment packs, weapon silhouettes and 16 headings. Six source scenes and their provenance are retained. These remain rendered sprites with a movement bob, not skeletal walk cycles.
- Walkable map elevation raises bodies, shadows and ground weapon effects by 18 pixels per level. Click inversion and picking use the raised surface. Ramps share the same interpolated height; cliff front faces are continuous.
- Bastion alone produces the Prism tank after completing a Photon array: $650, 28 seconds, 160 HP, 6.2 range, 0.85-second charge and 3.2-second recovery. One primary plus at most two nearby visible hostile ground targets; branches deal half damage. Moving or losing the target interrupts charge. Original Blender source and 16-heading atlas retained.
- Saved rule flags preserve old recording movement and technology. Normal saved-game loading upgrades to current gameplay.

## Evidence

Native captures are local ignored artifacts under `review/`, produced with `--unit-presence-review --capture-dir=docs/playtests/unit-presence/review`. They cover procedural/Blender infantry comparison, normal zoom, charge, two branches and high-ground picking.

Asset checks: 112 new directional frames have transparent gutters and unique headings; 94 source assets pass inventory hashes; all 81 faction/kind art pairs load; 936 Chinese strings pass strict checks. UI layout, locale and camera render audits passed.

The 384-unit native stress run at 3840×2160, three factions, 15 measured seconds after warmup, retained all 384 units and 100% focus: P95 21.41 ms, P99 22.79 ms, maximum 29.01 ms. No interval exceeded 33 ms. This short sample does not establish stable 60 FPS or long-session performance.

Full rules suite: `TESTS_OK 2479`, including a complete six-owner natural-elimination battle and its deterministic replay. Focused collision, base-defense routing and mining/technology regressions: `TESTS_OK 32`. The repository has no GitHub Actions workflows; local rule, render, localization, asset and standalone package checks are the delivery gates.
