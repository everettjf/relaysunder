# Shipyard visual pass — 2026-09-09

The procedural shipyard now has a recessed deck, inset guide rails, segmented navigation lighting, a raised command roof, window mullions, a rotating scanner and a braced gantry with moving service carriage. Scanner and carriage motion use simulation time, so pause freezes them. Construction or zero building efficiency disables motion and dims active lighting. This is decorative machinery, not an indication that a ship is actually being repaired.

The shipyard now supplies conservative silhouette bounds to building label routing. The initial native screenshot exposed its name covering the gantry; the revised screenshot moves the label above it and routes the neighboring factory label below the base. Picking geometry and combat/economy rules are unchanged.

Validation: final C# build succeeded with the existing NU1900 vulnerability-metadata network warning. Native Metal render audit passed at base, 2.011 zoom and reset, using a 3840x2160 fullscreen window and 3456x2160 aspect-fitted content. The final zoom image was visually inspected. Evidence: `shipyard-detail-render.log` and `shipyard-detail-native.png`.

Reproduce with Godot .NET: `--path . -- --camera-render-audit --naval-render --shipyard-render --native-resolution`.

This improves detail and label readability but does not close the art gate: the procedural shipyard and frigates still have a visibly flatter material treatment than the textured land buildings. No new Windows runtime, full-match performance, blackout render or packaging validation was performed in this pass. Existing distribution archives have not been refreshed.
