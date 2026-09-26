# Warhead flight and elevated effects — 2026-09-26

Warheads were drawn both by each surviving friendly silo and by the cruise-missile pass, with different paths. Flight now has one owner: the cruise-missile renderer. It starts 61 local drawing pixels above the source surface, arcs toward the target surface and remains visible without its silo. Its public threat presentation follows the existing warhead description. Generic small missile warnings no longer duplicate the dedicated warhead warning. Target rings and labels follow terrain surfaces.

Ground-effect centers now use the local terrain surface while their ellipse basis remains the flat projection, avoiding distortion from neighboring cliffs. This also aligns blasts and radiation at elevated targets. Wide effect ellipses remain local-plane approximations rather than fully terrain-conforming meshes.

Native verification passed 12 artillery/Atlas fixtures (24 captures) plus six three-faction warhead fixtures (36 captures), using elevated sources and elevated targets at 0.8/1.5 zoom. Warhead phases cover launch with two silos, mid-flight after fixture removal of both silos, and ordinary fixed-step blast resolution. Prepared charge bypasses the seven-minute wait; this does not test charging or physical destruction of the silo. Normal power commands create the missile, all six targets take 600 damage, and rendering preserves the world hash. Three representative phase images were visually inspected.

Build passed with zero errors and one NU1900 network warning. Native run exited 0. Logs: `.build-cache/warhead-alignment-build.log`, `.build-cache/warhead-alignment-native.log`. This source is newer than the v5 package.

All 138 previews were freshly rendered and imported; source manifest, 237-asset inventory, architecture, documentation/306 flags and whitespace checks passed.

Outstanding: anti-missile interception events still store the old flight-height approximation and need launch/trajectory facts to align their impact effect. Full sea/air weapon coverage, continuous-flight visual review, detailed silo artwork and foreground performance remain unverified. Fixture hills are isolated test geometry, not finished terrain artwork.

![warhead-Bastion-source-launch-1.5](warhead-Bastion-source-launch-1.5.png)

![warhead-Veil-target-flight-without-silos-1.5](warhead-Veil-target-flight-without-silos-1.5.png)

![warhead-Resonance-target-impact-1.5](warhead-Resonance-target-impact-1.5.png)
