# Red Alert 2 import compatibility fixtures

These six maps, their theater lists, and their plain test tile files were authored for Orbiraze. Grid coordinates, player starts, ore, and terrain patterns are original fixtures. The tile files carry only authored test pixels and metadata.

The payloads were exported outside this repository using the FinalAlert 2 source release at [6abf0f5](https://github.com/electronicarts/CNC_TS_and_RA2_Mission_Editor/tree/6abf0f557469baea73079c6bf6550709e2e3584e). A portable harness invokes FinalAlert's actual `EncodeIsoMapPack5`, `EncodeF80`, and `EncodeBase64` functions, with a portable replacement for the XCC x86 match search and liblzo2 for LZO1X. The harness exported all six maps, and its files matched the fixtures byte for byte. The enclosing loose INI uses the editor's 70-column numbering convention. The Windows editor UI was outside this run.

| Fixture | Format | Seats | Exercise |
|---|---|---|---|
| `ra2-open` | Red Alert 2 MPR | 2 | Temperate ground, ore, shoreline subtiles, and one rock |
| `ra2-snow-ramp` | Red Alert 2 MPR | 4 | Snow ramp crossing with a separate flat subtile in the same template |
| `ra2-urban-low` | Red Alert 2 MPR | 6 | Urban low bridge across a water channel, using the centre overlay lane |
| `yr-river-high` | Yuri's Revenge YRM | 2 | High concrete bridge across a channel with elevated banks |
| `yr-desert-ramp` | Yuri's Revenge YRM | 4 | Desert slope on the other raw map axis and an inset playfield |
| `yr-wetlands` | Yuri's Revenge YRM | 6 | High wood bridge on the other raw map axis and an inset playfield |

`expected.json` records the source-grid points chosen when constructing the fixtures. The audit compares them with translated map coordinates, checks route connectivity, and drives a rules-only match on the imported river map.

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . res://Scripts/Diagnostics/DiagnosticHost.tscn -- --ra2-compatibility-audit
```

The audit writes converted maps and the verified replay to `.build-cache/ra2-compatibility/`.
