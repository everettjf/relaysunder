# Landscape library

Original procedural scenery for Orbiraze. `tools/render_landscape_trees.py` constructs
all geometry and materials locally in Blender; no downloaded models, photos or reference
image pixels are incorporated. The complete editable tree library is retained in
`Source/trees.blend`; the source directory is excluded from Godot import.

`trees.png` contains 18 RGBA frames: pine, broadleaf and palm, each with three forms and
dry/snow pairs. `trees.json` records the frame grid and projected ground anchor. Projection
uses the game's 21:12 dimetric ratio. Runtime scaling changes only scenery presentation;
the existing map object remains responsible for its collision footprint and visibility.

Rebuild with Blender in background mode using `tools/render_landscape_trees.py`, then
import with Godot and run `python3 tools/verify_landscape_assets.py`. The old procedural
tree drawing remains available through the existing legacy environment option.

These are working assets for the battlefield quality plan. Asset generation and structural
checks do not constitute visual acceptance of the full city/terrain upgrade.

`tools/render_landscape_buildings.py` generates eight building archetypes (residential,
commercial, civic, warehouse, factory, tower, storage tanks, observatory), each with exact
2×2, 2×3, 3×2 and 3×3 footprint variants and matching snow materials. Each archetype
now has two silhouette/roof variants. `buildings.json` schema 2 records the 128-frame
layout (2048×4096), ground pivot and world-derived logical size. Blender X/Y
axes are exchanged relative to game world X/Y so rectangular footprints agree with the
game projection. The complete source library is `Source/buildings.blend`.

The second civic variant (archetype 2, variant 1) has a corner retail frontage:
broad display glazing, recessed doors, terracotta fascia and striped awnings.
The narrow side awning stays inside even a 2-cell footprint. This variant is used
by non-garrison plots; eligible offices retain archetypes 0/1/5 and their blue
facade markers. Night window overlays skip this variant's replaced ground floor.
Use `--camera-render-audit --storefront-render` for three-zoom captures of actual
plots on maps 13/20/21/14/38, reporting absent variants explicitly rather than substituting
an artificial shop into the authored map.

Eligible offices choose between the two authored silhouette variants with a stable
coordinate hash in `LandscapeBuildingVariant`. Gameplay eligibility/capacity no longer
forces every roadside office of one size to use the same roof. Body-height, night-window
and weapon projection share this selection; it uses no live state or simulation RNG.
Other scenery keeps its authored variant, including the non-garrison retail frontage.

The height pass uses body heights 2.0/3.8/2.6/1.1/1.8/6.0/1.5/2.1 in the
archetype order above, with the second variant scaled by 1.15. Tower bodies were
previously 3.0 units. The orthographic camera now spans 10 units and targets Z=3;
metadata derives both logical size and ground anchor from this framing. Thus
the footprint retains its world scale while taller geometry gains real floors,
instead of stretching a rendered sprite. All 128 frames retain transparent margins.
These remain scenery assets; height does not imply garrison or destructibility.

Buildings use neutral concrete, masonry and industrial metal so military faction colour
remains distinct. Recessed main volumes leave a forecourt inside the existing collision
footprint. Original lamp posts, fence/guardrail sections, crates, pipework, parking paint,
civilian cars, small rocks, shrubs, kerbs, loading frames and street plates are baked into
the building modules. They never add solid-looking objects on newly passable ground.
These are background details rather than selectable units or additional collision bodies.
The source retains both dry and snow geometry with matching anchors.

The second high-rise variant uses graphite panels and continuous vertical fins,
while the first retains pale horizontal floor bands. The second mid-rise office
uses warm sandstone. These differences span the facade so adjacent office blocks
remain distinct at battle zoom. Window centers and dimensions, body heights,
footprints and anchors remain shared with the runtime night-light and garrison
projection contract. Fins stay inside the existing trim envelope; they do not
reach walkable lot margins. Snow changes roof/ground materials rather than facade
geometry.

Service-street endpoints have beveled caps contained inside the existing clear
corridor. Shared endpoints remain covered; dry and rainy asphalt use identical
convex faces and world UVs. The geometry is cached with the district, with no
per-frame polygon allocation.

CityDistrictLayout derives service streets only from existing flat ground with a 3×3
clearance, and adds separate parking/loading paint to existing lot margins. It does not
change map topology or the simulation's construction rules. Night emissive layers,
full combat integration and performance acceptance still require subsequent work.

The CPU occlusion mask is retained as `buildings-mask.res`, a compressed Godot
BitMap derived from original PNG alpha > 0.15. It is independent of GPU texture
encoding. `buildings-mask.json` records source/resource hashes, dimensions and
opaque-pixel count. After regenerating buildings, run the Godot editor binary with
`--headless --path . --script tools/bake_landscape_mask.gd`; it rewrites these two
files and verifies every bit after resource reload. Then run the landscape verifier.
The renderer loads this CPU resource instead of reading the colour texture back.

Landscape colour atlases now use high-quality VRAM compression with mipmaps:
Godot imports BPTC and ASTC variants, with the tested Mac Metal renderer selecting
BPTC. Original PNGs and editable Blender sources remain lossless. Compression is
limited to these scenery atlases; it does not change military/UI resources. The
CPU BitMap remains based on original alpha. Recheck all zooms and occlusion after
import-setting changes; whole-scene performance acceptance remains separate.

## Waterfront landmarks

The market hall, copper-roof residence and harbourmaster's office share the
existing Blender library's camera, light rig and ground pivot. The bake adds
pitched roofs, dormers, balconies, a glazed lookout and street canopies to
three civilian modules. The fourth frame gives the Sunken Megalopolis market a
striped entrance porch and steps opening onto the paved quay-side forecourt.
Verdant Coast uses the original market frame. The simulation footprints are shared
with the original lots.

Run Blender on `Source/buildings.blend` with `--background --python
tools/render_waterfront.py -- OUTPUT_DIRECTORY` from the repository root
(using the full project-relative path to the blend file). The script writes
both 256 and 512 pixel frames and a 2×2 atlas at each size. The shipped
`waterfront.png` uses the 512 pixel bake. After copying it, bake the landscape
masks and reimport. Original alpha supplies the picking mask for all zooms.
