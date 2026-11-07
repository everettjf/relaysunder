# Resonance Base (footprint-true)

Original meshes and materials authored in tools/render_faction_buildings.py (`--faction Resonance --kind Base --samples 64 --scale 4 --device GPU`).
Rendered locally with Blender Cycles (Metal); no downloaded or game-extracted models. A three-by-three command podium with the faction's command keep, spire or resonance dome, a main battery on the front corner, a landing pad and sensor masts.
One Blender unit is one game cell, so the structure stands on exactly the cells its footprint blocks; a shadow
catcher keeps the cast shadow in the transparent sprite. Editable source: Source/shaped-source-v1.blend.
`shaped-v1.json` records the logical size, the ground pivot of the footprint centre and the anchors the game draws
live state at. Older files in this folder (`*-v1.png` with `sprite-v1.json`) are the previous static render, kept
for comparison.
