# Effects

Original explosion flipbook authored in `tools/render_effects.py` and rendered locally with Blender Cycles; no
downloaded textures, simulations or game-extracted art.

- `explosion-v1.png`: sixteen 128-pixel frames (4 x 4, left to right, top to bottom) of noise-displaced blobs that
  expand and rise while their emission cools from white to orange and the surface darkens into thinning smoke.
- `explosion-v1.json`: loading contract (`frames`, `columns`, `framePixels`, `duration`, `groundPivot`) used by
  `ExplosionFlipbook` in `Scripts/Presentation/Shared/DestructionDrawing.cs`.
- `Source/effects-source-v1.blend`: editable scene (excluded from import).

Reproduce with `/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python tools/render_effects.py`.
