# Map preview provenance

All `map-NN-{spawn,center,landmark}.png` files are captures of this project's actual Godot battle renderer. `Scripts/MapScenicPreviews.cs` selects the authored map, reveals it for capture only, points the normal battle camera at the base, center, or landmark, and saves an 800×450 crop. They are not paintings or third-party screenshots; buildings, rocks, wetland, water, plateaus, and roads use the same assets and map data as play.

Regenerate after a visual or map change with `./run -- --generate-map-previews`, which captures all views and reimports the changed PNGs into Godot's texture cache. Then run `python3 tools/verify_map_previews.py --record` and update the changed PNG records in `docs/licenses/ASSET_INVENTORY.json`. The checked-in `MANIFEST.json` binds every image to its digest and to the map, rendering, and source-art digests. `tools/verify_asset_inventory.py --release` validates this manifest for packaging. A visual source change without new captures fails the release gate. The verifier also rejects an existing local Godot import whose source hash still points to an older PNG.

The images include initial real match units and buildings. Other unit positions, fog, time of day, and player construction vary during play. The tactical and height views are drawn live from the same `MapDefinition` and `Simulation` elevation data.
