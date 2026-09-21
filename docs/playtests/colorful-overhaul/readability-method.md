# Visual readability review

The optional `--visual-lineup-review` route of `--faction-aircraft-audit` captures the three-faction lineup and real combat states without repeating the full alpha-picking suite. It uses the normal renderer and does not modify source PNGs.

`--visual-filter=grayscale|protan|deutan|tritan` adds an audit-only screen shader. The color-vision modes use the Machado 2009/2010 severity-1 row coefficients, checked against the [Colour project's published numerical dataset](https://raw.githubusercontent.com/colour-science/colour/develop/colour/blindness/datasets/machado2010.py). Grayscale uses linear-light luminance weights 0.2126, 0.7152 and 0.0722.

The shader linearizes an ordinary sRGB canvas, applies its matrix, clamps to the display gamut and re-encodes sRGB. When the viewport already uses linear HDR 2D, it skips the two transfer functions. The input mode is recorded in the log. This follows Godot's distinction between [ordinary and HDR 2D framebuffers](https://docs.godotengine.org/en/stable/classes/class_viewport.html#class-viewport-property-use-hdr-2d) and its [screen-reading shader mechanism](https://docs.godotengine.org/en/stable/tutorials/shaders/screen-reading_shaders.html).

These are approximate display simulations for inspecting silhouettes, labels, warnings and selection cues. They do not prove accessibility for every observer or replace user review. No shader is installed during normal gameplay or the performance benchmarks.

Example, after building the project:

```sh
Godot --path . -- --faction-aircraft-audit --visual-lineup-review --visual-filter=grayscale --capture-dir=docs/playtests/colorful-overhaul/readability/grayscale
```

Run once without `--visual-filter` for the matching unfiltered reference. The review and any shortcomings must be recorded after actual captures; merely adding the filter is not acceptance.

## Review findings (2026-09-20)

The native shader rendered successfully at 1280×800. All six grayscale captures had identical R, G and B channels at every pixel. The three color-vision transforms were also inspected in native captures. Each run exercises the same three-faction lineup and 450 real simulation ticks with save/render hash comparisons.

Large building silhouettes, tank-versus-aircraft shapes and interface text remain visible in the inspected scenes. However, red/green ownership bars become similar under the deutan transform, and the minimap's owner colors lose separation in grayscale. This is an open non-color identification requirement; the captures must not be reported as an accessibility pass. Selected-unit and warning behavior, dense six-player overlap, all zoom extremes and human review are not established by this fixture.

The compact review camera was shifted right to keep the lineup outside the spectator panel. This affects only `--visual-lineup-review`; production camera positioning is unchanged. Source images were not modified for the filter or framing corrections.

The subsequent ownership pass adds six distinct map shapes, a numbered legend and seat-number health badges. `ownership-grayscale.log` passed and its six-seat screenshot was reviewed. This addresses reliance on hue in the inspected fixture; dense overlaps and normal/other-filter review remain follow-up checks.
