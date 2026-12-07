# Orbiraze 0.14.0 — macOS preview

The map editor can bring loose Red Alert 2 and Yuri’s Revenge skirmish maps into Orbiraze as editable drafts. Open **Advanced settings → Map editor → Import Red Alert 2 map** and choose a `.map`, `.mpr`, or `.yrm` file with two to six starts.

Select the matching theater INI and any matching loose terrain tile files with the map to refine its water, shoreline, and ramps. Playable bounds, starts, ore fields, and terrain levels are converted into Orbiraze data. Recognized straight bridges keep their endpoints and use Orbiraze’s damage and repair rules. Use the validation list to locate cells that need a closer look, then save the draft as `.orbmap` and choose **Test map**.

## Compatibility

- A map imported on its own keeps the layout and height data. The editor flags the missing theater information for review. Some shoreline subtiles and unsupported bridges need manual adjustment.
- The game uses its own art and rules. Units, scenery, and mission scripts from the source map are outside this terrain import.
- MIX archives need to be extracted before import. The converted bounds must fit within 320 by 320 cells. Use a map you authored or have permission to use.
- This local preview targets Apple silicon Macs. The normal local archive uses an ad-hoc signature and has no notarisation.

Six original fixtures cover both map formats, two to six player starts, mixed shore subtiles, ramp routes, and low, high, and wood bridge crossings. A rules-only match on the imported high-bridge map completed with 31 ground units crossing the river and a verified replay.
