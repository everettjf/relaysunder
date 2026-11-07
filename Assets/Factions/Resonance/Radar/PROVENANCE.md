# Resonance Radar station

Original meshes and materials authored in tools/render_faction_tanks.py (`--unit Radar --static --size 320 --aspect 80:92`).
Rendered locally with Blender Cycles; no downloaded or game-extracted models. An equipment block on an armoured plinth
carries a parabolic search dish with a three-strut feed on a mast; the dish and block details differ by faction.
Editable source: Source/radar-source-v1.blend. `sprite-v1.json` keeps the projected ground pivot.

## Footprint-true render (0.12.0)

Original meshes and materials authored in tools/render_faction_buildings.py (`--faction Resonance --kind Radar --samples 64 --scale 4 --device GPU`),
rendered with Blender Cycles (Metal): a two-by-two station with the equipment block on the rear row and a search dish on
a mast. It stands on exactly the two-by-two shaped footprint and is drawn in worlds that use shaped footprints;
archived worlds, where the radar blocks a cross, keep the static render above. Editable source:
Source/shaped-source-v1.blend; `shaped-v1.json` records the logical size, ground pivot and the beacon anchor.
