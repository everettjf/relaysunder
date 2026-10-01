# Effects

Original explosion flipbook authored in `tools/render_effects.py` and rendered locally with Blender Cycles; no
downloaded textures, simulations or game-extracted art.

- `explosion-v1.png`: sixteen 128-pixel frames (4 x 4, left to right, top to bottom) of noise-displaced blobs that
  expand and rise while their emission cools from white to orange and the surface darkens into thinning smoke.
- `explosion-v1.json`: loading contract (`frames`, `columns`, `framePixels`, `duration`, `groundPivot`) used by
  `ExplosionFlipbook` in `Scripts/Presentation/Shared/DestructionDrawing.cs`.
- `Source/effects-source-v1.blend`: editable scene (excluded from import).

Reproduce with `/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python tools/render_effects.py`.

- `mushroom-v1.png` / `mushroom-v1.json`: the warhead's mushroom cloud, 24 frames of 256 pixels (6 x 4) from
  `tools/render_nuke.py`: a white-hot fireball rises and rolls into a cap on a turbulent stem while a dust skirt
  spreads; emission cools to a red glow in dark smoke that thins out. Source: `Source/mushroom-source-v1.blend`.

- `flame-v1.png` / `steam-v1.png` (+ `.json`): seamless ambient loops from `tools/render_ambient_effects.py`, twelve
  96-pixel frames each (4 x 3). Volumetric blobs with noise density that fades at each rim rise on staggered phases
  that wrap, so the last frame leads straight back into the first: flames glow yellow at the root and orange at the
  tips (burning structures), steam swells pale grey and thins (power-plant stacks, refinery intake). Source:
  `Source/ambient-source-v1.blend`.
