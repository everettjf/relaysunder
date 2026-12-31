# Third-party notices and influences

This file records what the project depends on, what informed its design, and what it deliberately does
**not** contain. It is shipped with every packaged build.

## Game code and content

AtomSprout licenses the current project-authored game code under GPL-3.0-only. The root [LICENSE](LICENSE) gives the grant, its scope and the full GPL text. Game artwork, branding and standalone game data have separate terms. Bundled external components and media keep the licenses below.

## Bundled with every build

| Component | Version | License | What we do |
|---|---|---|---|
| [Godot Engine](https://github.com/godotengine/godot) (.NET) | 4.7.2 | MIT | The packager copies the MIT notice and copyright into `Licenses/` (`Godot-LICENSE.txt`, `Godot-COPYRIGHT.txt`). |
| [.NET runtime](https://github.com/dotnet/runtime) | 8.0.25 (arm64 and x86_64) | MIT | The packager copies each bundled runtime's own `LICENSE.TXT` and `THIRD-PARTY-NOTICES.TXT`. |
| Godot.NET.Sdk / .NET SDK | build-time only | MIT | Not redistributed; notices kept anyway. |
| [Noto Sans CJK SC](https://github.com/googlefonts/noto-cjk) | 2.004 | SIL OFL 1.1 | `Assets/Fonts/NotoSansCJKsc-Regular.otf` is bundled unmodified as the interface font so Simplified Chinese can be drawn; the license text ships in `Licenses/OFL-NotoSansCJK.txt` and the file's hash and provenance are recorded in `Assets/Fonts/PROVENANCE.md`. |

### CC0 music

Four soundtrack files in `Assets/Audio/Music/` are public-domain (CC0 1.0) works from OpenGameArt.org, shipped
unmodified: *Experiment G* and *Space Collisions* by tricksntraps (T & T Free Cyberpunk Pack), *Friendly Talk On a
Robotic Battlefield* by illin, and *Technological Messup* by Centurion_of_war. CC0 asks for no attribution; they are
credited anyway. Sources, dates and hashes: `Assets/Audio/Music/PROVENANCE.md`.

There are no NuGet runtime dependencies: `RS.csproj` references only `Godot.NET.Sdk`. A package added
later must be listed here, with its license, before it is merged.

## No Command & Conquer assets, and no affiliation

No Command & Conquer or Red Alert asset, artwork, brand, audio file, map or game data is included in
this project. All terrain, buildings, units, effects, audio and map data were created for this project
(generated raster textures with retained prompts, procedural C# drawing, synthesized audio, hand-authored
maps), except the four CC0 music files listed above; see `docs/licenses/PROJECT_ASSETS.md` and `ASSET_INVENTORY.json`.

Command & Conquer™ and Command & Conquer: Red Alert™ are trademarks or registered trademarks of
Electronic Arts Inc. This is an independent work: it is not affiliated with, endorsed by or supported by
Electronic Arts Inc.

## Influences: ideas only, no code

The projects below were read for design. **No source code, data or asset from any of them is included**,
and none may be copied in without an explicit licensing decision recorded here first.

| Project | License | What we took from it |
|---|---|---|
| [OpenRA](https://github.com/OpenRA/OpenRA) | GPLv3 | Reviewed only; see `docs/OPENRA_REFERENCE.md` for the subsystem-by-subsystem assessment (terrain height and ramps, hierarchical pathfinding, order queues, replays with sync hashes, bot decomposition). |
| [Chrono Divide](https://chronodivide.com) | Proprietary, unlicensed | Player-facing behaviour and interface conventions of Red Alert 2 in a browser; nothing was read from its code. |

### Clean-room rule

Reading GPL code for ideas is fine; copying its expression is not. When implementing something inspired
by one of these projects:

1. read the design — or better, the original paper or specification the design comes from;
2. close the file and implement it in this project's own structure, naming and style;
3. do not copy comments, identifiers or code blocks;
4. record the influence here and in the commit message, naming the subsystem, so provenance is never a
   surprise later.

### Placeholder artwork

Reference artwork from another game may be evaluated locally, but it must be declared and is refused by
the release path: see `docs/licenses/PLACEHOLDER_ASSETS.md`. Nothing is registered today, so no
third-party artwork is present in this repository. Prefer keeping reference material outside the
repository entirely.

### Influence register

| Subsystem | Source of the idea | Implemented in |
|---|---|---|
| Cell terrain height and sloped cliff feet | Our own map-data design; the RA2-family engine generation was confirmed by reading OpenRA's *Tiberian Sun* mod metadata (`MaximumTerrainHeight`, sub-cell offsets) — no code was taken | `Scripts/Presentation/Rendering/BattleTerrain.cs` (`BuildTerrainHeight`, `DrawTerrainRamps`), `docs/NEXT_STEP_PLAN.md` phase T2.5 |
| Red Alert 2 skirmish map import | Format references from [EA's FinalAlert 2 source](https://github.com/electronicarts/CNC_TS_and_RA2_Mission_Editor/tree/6abf0f557469baea73079c6bf6550709e2e3584e), [VERA20K playfield research](https://github.com/YuriPlanet/vera20k/blob/main/src/map/playfield.rs), [overlay identifiers](https://modenc.renegadeprojects.com/OverlayTypes), and the [Linux LZO format description](https://www.kernel.org/doc/html/latest/staging/lzo.html). The converter and test maps were written for RelaySunder. | `Scripts/Infrastructure/Maps/RedAlert2MapImport.cs`, `WestwoodMapCompression.cs` |

Chosen sources for the planned items, so that none of them depends on a single implementation: terrain
height and ramps (our own map-data design, described in `docs/OPENRA_REFERENCE.md`), hierarchical
pathfinding (HPA*, Botea et al., 2004 — a published algorithm), determinism hashes and replays (standard
lockstep design), and order queues (a bounded per-unit list).
