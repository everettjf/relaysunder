# Asset policy and provenance

## Assets, provenance and trade marks

Terrain has cell height. A height field derived from each map's rock set raises the spine of a ridge one
level above its rim, deepens the cliff wall to match and draws sloped scree at the foot of long cliffs;
map data can also author walkable high ground (`Plateaus` rectangles with a level) and the `Ramps` cells
that join two levels. Height is a rule as well as a look: a unit steps between equal heights freely, steps
one level only through a ramp cell, and refuses a cliff, while ground standing a level above the plain
sees one tile further. Mesa Shelf, Mire Delta and Frost Summit use authored elevation; previously
shipped map definitions remain unchanged. Wetlands are walkable ground, not navigable sea, and do not
currently slow units. See `docs/PLANETARY_TERRAIN_AND_PREVIEW_PLAN.md` for the terrain goals.

All artwork, audio and map data in this project were created for it: raster textures by image generation
with retained prompts, units and effects by procedural C# drawing, sound and music by runtime synthesis,
and hand-authored map data. `docs/licenses/PROJECT_ASSETS.md` and `ASSET_INVENTORY.json` record the
per-asset provenance, and `THIRD_PARTY.md` lists the engine and runtime notices plus the reference
projects that informed the design without contributing any code.

No Command & Conquer or Red Alert asset, brand or audio file is included. Command & Conquer™ and
Command & Conquer: Red Alert™ are trademarks or registered trademarks of Electronic Arts Inc.; this is an
independent project that is not affiliated with, endorsed by or supported by Electronic Arts Inc.

The root [`LICENSE`](../LICENSE) records the project's rights-retained policy. The historical GPL-related notices on 33 source files were removed on 2026-09-16 and restored verbatim on 2026-12-08. The [source review](SOURCE_LICENSE_REVIEW.md) and [history table](playtests/license-header-history.json) record the affected files, notices and upstream screen. Public distribution clearance remains open.
