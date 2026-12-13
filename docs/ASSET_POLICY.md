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

Project content includes generated textures with retained prompts, procedural C# drawing, synthesized
audio and hand-authored maps. The project also bundles four CC0 recordings and the OFL-licensed
Noto Sans CJK SC font. The [asset inventory](licenses/ASSET_INVENTORY.json) and
[provenance notes](licenses/PROJECT_ASSETS.md) record the artwork. The [third-party register](../THIRD_PARTY.md)
identifies external dependencies, media and design references.

No Command & Conquer or Red Alert asset, brand or audio file is included. Command & Conquer™ and
Command & Conquer: Red Alert™ are trademarks or registered trademarks of Electronic Arts Inc.; this is an
independent project that is not affiliated with, endorsed by or supported by Electronic Arts Inc.

The project licenses its game code under GPL-3.0-only. Project artwork, branding and standalone map data have separate terms. The four CC0 tracks and OFL font retain their own licenses. See the [license scope](../LICENSE), [third-party notices](../THIRD_PARTY.md) and [source review](SOURCE_LICENSE_REVIEW.md).
