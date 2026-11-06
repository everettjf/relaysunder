# Environment kit

Original procedural assets for Signal Front, authored in `tools/render_environment.py`.
No third-party geometry, textures or photographs are used. Blender renders 8 irregular
rock modules and their snow variants, plus 6 low vegetation modules. The editable
library is retained in `Source/environment-source.blend`. `modules.json` records the
frame grid, ground anchor and projection ratio. `blend-mask.png` provides feathered ground
transitions and contact shadows.

The six ground surfaces (`grass.png`, `snow.png`, `soil.png`, `gravel.png`, and since 2026-11-05 `sand.png` for desert
maps and `ash.png` for volcanic maps) are 512 px tiles of
seeded periodic value noise written by `tools/render_terrain_surfaces.py` (standard-library Python,
no dependencies): `python3 tools/render_terrain_surfaces.py`. They replaced 256 px versions from
the Blender script whose hard-thresholded gravel grain read as blocky squares at 4K.

Reproduce with:

```
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python tools/render_environment.py
```

Projection matches the game's 21:12 dimetric tiles. Sources are excluded from Godot
import; PNG runtime assets must be imported before a source launch or export.
