# Map preview provenance

All `map-NN-{spawn,center,landmark}.png` files are captures of this project's actual Godot battle renderer. `Scripts/Diagnostics/Audits/MapPreviewCapture.cs` selects the authored map, reveals it for capture only, points the normal battle camera at the base, center, or landmark, and saves an 800×450 crop. `Scripts/Presentation/Lobby/MapScenicPreviews.cs` loads them in the map picker. They are not paintings or third-party screenshots; buildings, rocks, wetland, water, plateaus, and roads use the same assets and map data as play.

Regenerate after a visual or map change with `./run -- --generate-map-previews`, which captures all views and reimports the changed PNGs into Godot's texture cache. Then run `python3 tools/verify_map_previews.py --record` and update the changed PNG records in `docs/licenses/ASSET_INVENTORY.json`. The checked-in `MANIFEST.json` binds every image to its digest and to the map, rendering, and source-art digests. `tools/verify_asset_inventory.py --release` validates this manifest for packaging. A visual source change without new captures fails the release gate. The verifier also rejects an existing local Godot import whose source hash still points to an older PNG.

The images include initial real match units and buildings. Other unit positions, fog, time of day, and player construction vary during play. The tactical and height views are drawn live from the same `MapDefinition` and `Simulation` elevation data.

The capture tool establishes a 1600×1000 window and stops automatic processing before
framing each view. Desktop aspect ratio and the player's window-size preference must
not determine the crop. Images remain actual renderer output; the manifest records
the produced bytes rather than promising cross-run GPU pixel identity.
