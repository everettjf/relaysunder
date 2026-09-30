# Context cursors

Original cursor set for Orbiraze, modelled and rendered by `tools/render_cursors.py` in Blender. No third-party
geometry, fonts beyond Blender's bundled default face (used for the `$` glyph), textures or photographs are used.

- `cursors-v1.png`: 64 px cells, six columns; each icon is a bevelled plate lit from the top left with a
  two-pixel dark rim for legibility on any terrain.
- `cursors-v1.json`: loading contract (`cell`, `columns`, and per-cursor `name`, `cell`, `hotspot` in cell
  pixels). `Scripts/Presentation/Input/ContextCursor.cs` resolves names; do not rename entries without the code.
- `Source/cursors-source-v1.blend`: the editable scene (excluded from import by `Source/.gdignore`).

Reproduce with:

```
/Applications/Blender.app/Contents/MacOS/Blender --background --python tools/render_cursors.py
```
