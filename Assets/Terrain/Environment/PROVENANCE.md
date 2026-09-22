# Environment kit

Original procedural assets for Signal Front, authored in `tools/render_environment.py`.
No third-party geometry, textures or photographs are used. Blender renders 8 irregular
rock modules and their snow variants, plus 6 low vegetation modules. The editable
library is retained in `Source/environment-source.blend`. `modules.json` records the
frame grid, ground anchor and projection ratio. Surface images use seeded periodic
noise; `blend-mask.png` provides feathered ground transitions and contact shadows.

Reproduce with:

```
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python tools/render_environment.py
```

Projection matches the game's 21:12 dimetric tiles. Sources are excluded from Godot
import; PNG runtime assets must be imported before a source launch or export.
