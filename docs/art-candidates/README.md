# Barracks candidate — not approved for runtime

Generated with built-in imagegen using the existing fusion plant as a style reference. Prompt: `barracks-v1.prompt.txt`. Original generation: `exec-e5e73042-5ae4-4520-ace1-bcca7cb1dbe4.png`; copied unchanged as `barracks-v1-rejected.png`.

The 1254×1254 image contains a painted transparency checkerboard and has **no alpha channel**. A built-in background-extraction follow-up (`exec-518fe55e-fb4c-45f6-b7b6-716b9f58ac24.png`) also lacks alpha. Neither image is referenced by runtime code. The existing barracks rendering remains in place. Do not promote this candidate without a correct cutout and native visual inspection.

`python3 tools/verify_sprite_assets.py` checks current building assets using Pillow. All four existing sprites pass; explicitly passing this candidate exits 1 with “missing alpha channel”. Checks cover minimum 1024-pixel dimensions, PNG, alpha range and transparent corners; they do not certify clean interior edges, style, licensing, or gameplay readability. Candidate documents are excluded by the current export preset's docs filter.

Update: a later built-in extraction, `exec-769696ee-2c4a-46a1-86d6-1344b9b41822.png`, passed alpha checks and native visual review and is now installed as `Assets/Buildings/barracks-v1.png`. The two rejected images described above remain rejected and unreferenced by runtime. See `docs/ART_DIRECTION.md` and the production asset's prompt file for the current evidence.

# Defense turret faction heads — approved, and how to re-check them

`faction-turret-compare.png` and `faction-turret-gameplay-size.png` are the rendered evidence for the faction turret heads in `Scripts/DefenseTurretDrawing.cs` (plan appendix A.20). The top row of the comparison is the shipped build; the bottom row is the variant. The turret is the one building whose faction could be shown without new art, because its pad is a painted sprite but the head that turns to aim is drawn every frame.

Regenerate both with a window, then crop around the turret — the three solo frames are pixel-aligned, so the crop box comes from the difference bounding box rather than from hand-tuned coordinates:

    /Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --native-resolution --faction-turret-render --capture-dir=.build-cache/faction-turret

`FACTION_TURRET_RENDER_OK` means eight headings per faction rendered, and the barrel-picking fixture still holds:

    /Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --defense-turret-render

`DEFENSE_TURRET_RENDER_OK` is the gate that keeps the picture and `TurretGunHit` agreeing: it fails if the drawn barrel can no longer be selected. The PNGs here are not committed — `docs/**/*.png` is ignored on purpose, so the fixture is the evidence, not the image.

# macOS app icon — the grid, and why the old icon was too big

`app-icon-dock-comparison.png` is the reported defect: at Dock size, left is a system icon, middle is the shipped full-bleed artwork (visibly larger, with a corner radius the painted artwork happened to leave behind) and right is the composed grid. `app-icon-shipped-vs-system.png` compares the frames inside the packed application's own `icon.icns` against a system icon at 32/64/128/256.

macOS does not mask app icons, so the artwork has to be the rounded shape, inset, with the shadow baked in. `tools/prepare_app_icon.py` composes that from the alpha-extracted artwork; it measures the grid from an installed system icon rather than assuming it, and that measurement is re-runnable:

    python3 tools/prepare_app_icon.py --measure /System/Applications/Notes.app/Contents/Resources/AppIcon.icns

`--verify` checks any icon against the same numbers, and the packaged archive gate calls it on the `CFBundleIconFile` inside the exported `.app`, so full-bleed artwork cannot reach a build again. The old full-bleed file is worth keeping as a known-bad input: `--verify Assets/Brand/drone-sunset-v2.png` fails with `face is 0.9880 of the canvas inset 0.0056`, which is the defect stated as a number.

# Battlefield boundary — terrain to the screen edge

`map-extent-before-after.png` is the reported defect and the fix at the opening view and at 0.5x zoom. On the left the map reads as a bright diamond floating on empty page; on the right the same ground continues to all four screen edges and the operational limit is a drawn line.

macOS-style pixel evidence is not enough on its own here, because the mistake that cost the most time in this change was a fixture that lied: it captured the battlefield without revealing the map, so every cell sat under the warm unexplored fog and the map looked warm brown while the ground beyond it looked teal. They were the same surface. The fixture now reveals the map and asserts on the rendered frame:

    /Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --native-resolution --map-extent-render --capture-dir=.build-cache/map-extent

`MAP_EXTENT_EDGE_OK` reports the out-of-bounds ground colour and how many samples along the boundary's own projected path found the wire. Both halves were checked in both directions: removing the out-of-bounds fill raises the block from 0.086 to 0.122 and fails the first assertion, and removing the boundary line drops the wire hits from 69/75 to 2/75 and fails the second. This runs as the `map extent` gate in the release sweep.

# Battlefield briefing map — mountains and rivers

`map-preview-before-after.png` is the reported defect and the fix for three maps. On the left every map was one flat ground colour with ridges as flat grey bars and a sea drawn as a filled rectangle; on the right the same map data is charted: ridges are drawn as peaks with a lit face, a shadowed face and a crest, water carries a shelf, a depth gradient, a shore line and wave dashes, and a legend reports how much sea and ridge the map actually carries.

The data never changed. Canyon Pass always had two ridgelines with three crossings each, Glacier Strait always had its strait, and Ashfall Atoll always had its crater ring; the old renderer drew all of it as rectangles on a flat fill, which is why the previews read as unfinished sketches.

    /Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --native-resolution --map-picker-render --capture-dir=.build-cache/map-picker

The fixture asserts on each rendered preview, against the same palette the preview draws with, that the ground is drawn, that a map with water shows water, and that a map with raised tiles shows crests. Both halves were checked in both directions: rendering the preview as a flat fill fails with `Map 1 preview hides its 24 raised tiles: 0 crest pixels`, and switching the water fill off fails with `Map 2 preview hides its 480 water tiles: 123 water pixels`. It runs as the `map picker` gate in the release sweep.

# Build catalog — one list per faction

`build-catalog-per-faction.png` shows the build list for Bastion, Veil and Resonance. Each ends with the superweapons that faction actually owns; the other factions' are not listed at all, and the rows above close up rather than leaving the gap they used to occupy.

A locked row is not something the player can work toward. "Needs Veil tech" invited the question of how to unlock it, and the honest answer - that it belongs to a faction you did not pick this match - is not a build-order decision. The check order made it worse: `Simulation.BuildRequirement` tests the faction lock before credits and prerequisites, so the row could never light up during that match.

    /Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --native-resolution --sidebar-render --capture-dir=.build-cache/sidebar

The capture now runs once per faction. The gate that guards this was strengthened rather than relaxed: it used to assert only that the storm conduit was present in the catalog dictionary, which stayed true after the change and therefore proved nothing. It now asserts per faction, on the built catalog, that the owned superweapon is visible and the rival's is not, and the simulation still refuses the foreign building so the rules and the interface cannot drift apart.
