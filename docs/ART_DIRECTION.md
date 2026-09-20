# Visual overhaul — first pass

> Historical implementation log. The active direction is now [the colorful visual overhaul](COLORFUL_VISUAL_OVERHAUL_PLAN.md): Bastion red/gold, Veil blue/white, Resonance violet/jade and shared yellow/ivory industrial structures, with cool terrain/fog and coordinated UI. The warm-gray-only direction below is superseded. Current implementation and outstanding validation are tracked in [the overhaul evidence](playtests/colorful-overhaul/README.md); this log is not a claim that the new pass is complete.

The current geometric prototype is not visually release-ready. User feedback prioritizes replacing its placeholder appearance.

Direction: grounded military science fiction, warm gray armor and charcoal machinery, limited teal/coral team identifiers, readable isometric silhouettes, restrained directional light and weathered terrain. Avoid solid neon-colored toy geometry and large flat checkerboard tiles.

First asset: Assets/Buildings/command-hub-v1.png, generated original transparent headquarters sprite. Integrated into actual Base rendering with team marker and adjusted health-bar anchor. Native base/zoom capture succeeded; see playtests/command-hub-in-game-v1.png. The new detailed headquarters and remaining geometric buildings currently mismatch; this is a transition, not approved finished art. Downsampling quality also needs attention.

Next: mobile-unit and defense artwork, restrained HUD hierarchy with fewer simultaneous labels. Review assets in-game at normal and zoomed view, not only at source resolution. Preserve gameplay and input correctness throughout.

## Terrain relief, roads and decals

Obstacles now read as volume instead of paint. Each rock mass is merged into vertical runs once per
map and drawn as a ground footprint, a middle step and a raised top face 12 px high, with a lit rim on
the two edges facing the light, a darker edge on the other two, and a two-pass cast shadow on the
ground. The bodies are submitted inside the unit pass in depth order (a plateau is drawn once every
shallower unit is on the canvas), so a structure standing behind a plateau is partly hidden by its
raised top edge and a unit in front of the same plateau keeps drawing over it. Contact shadows under
units and buildings are size-aware and anchored to the unit's own cell rather than to its sprite
offset. `--terrain-audit` verifies the ordering with real pixels: the structure behind loses part of
its body and keeps the rest, the soldier in front is pixel-identical.

The ground gained material detail on top of the continuous texture: dirt trails from each core to the
relay and its nearest deposits (land-only search, so a road never depends on where a building stands),
deterministic per-style surface decals derived from a tile hash, and fine speckle gated behind a 1.2×
zoom threshold so a zoomed-out camera cannot shimmer. Every layer is vector geometry with no baked
4K texture, so the map stays sharp at 2.5× and memory stays low. Native opening, developed-base and
overview captures for all ten maps are in `.build-cache/terrain-review` when the audit is run with
`--capture-dir`; `TERRAIN_GEOMETRY_OK` asserts the merged runs cover the rock set exactly and that
roads and decals stay on land. Still open: plateau-side detail (strata, rubble), scorch and crater
decals after combat, and per-map road shapes that follow authored routes rather than the shortest land
path.

## Continuous terrain pass

Added original earth-v1 texture rendered as one isometric ground polygon with continuous UV coordinates, replacing alternating per-tile ground colors. Ashen/Split use cool/warm modulation respectively. Gameplay cells, collision and fog retain their existing logic. Enabled mipmap import for terrain/headquarters and linear mipmap sampling to reduce small-scale aliasing. Native render audit and build passed; normal/2.011× Ashen fixture frames inspected (`playtests/terrain-v1-base.png`, `playtests/terrain-v1-zoom.png`). No checkerboard remains in revealed ground, and the headquarters downsampling is visibly smoother. The geometric secondary buildings now stand out as inconsistent. Split map appearance, broad terrain repetition and moving-camera shimmer still require review.

## Fusion power station

`Assets/Buildings/fusion-plant-v1.png` replaces the procedural PowerPlant cylinders. Built-in imagegen used the existing command hub as a material/camera reference; full prompt is stored alongside the asset. The transparent original is preserved, with mipmaps enabled. A 92×92 world-space sprite keeps its square aspect, with a team marker and raised health bar. Statistics, construction and power mechanics are unchanged. Native GPU inspection is recorded in `playtests/fusion-render.log` and `fusion-plant-base.png` / `fusion-plant-zoom.png`. Other production structures and vehicles still require the same art pass; this does not constitute a completed visual overhaul.

## Refinery art pass

`Assets/Buildings/refinery-v1.png` replaces the refinery's procedural geometry. Built-in imagegen used the fusion plant as a style reference; full prompt is `Assets/Buildings/refinery-v1.prompt.txt`. Original alpha retained, mipmaps enabled, square 100×100 drawing preserves aspect. Amber ore, separator, silos and conveyor provide an economic silhouette distinct from cyan reactor machinery. Build passed; native GPU render reviewed at 2.011× zoom (`playtests/refinery-zoom.png`, `refinery-render.log`). Close neighboring structures can occlude world labels because labels are currently interleaved with sprite drawing; overlay ordering remains to address. Distribution predates this art pass.

World label overlay: label requests are now collected during world drawing and rendered after units/effects/fog, before fixed HUD panels. Existing visibility checks remain at call sites. This prevents later building sprites from cutting through earlier building names while retaining fixed screen-size text. Native comparison at 2.011× zoom confirms PHOTON ARRAY remains readable over the refinery (`playtests/label-overlay-zoom.png`, `label-overlay-render.log`). Build passed. This does not yet resolve label-to-label collisions or reposition labels around tall neighboring structures.

High-resolution preference: explicit hiDPI enabled, window override raised to 1600×1000, fullscreen remains default. The 1280×800 dimensions are logical layout coordinates; canvas_items renders at actual content pixel resolution. Native GPU audit on the attached 3840×2160 display verified 3456×2160 content (16:10 aspect preserved, side letterboxing), at normal/2.011×/reset zoom. Screenshot and evidence: `playtests/native-resolution-zoom.png`, `native-resolution-render.log`. This verifies current Mac rendering, not Windows or performance at all resolutions. Original 1280px building assets remain available at full resolution; no new low-resolution raster intermediate was introduced.


## Contextual health overlays

Living, visible units now show health bars when damaged or selected. Full-health unselected units no longer obscure drone formations with overlapping bars. Requests are collected during world rendering and flushed after geometry/effects/fog so adjacent structures cannot paint over them; existing unit visibility filtering is preserved. Building team-color ground markers remain visible and are not health bars.

Build passed with no warnings/errors. Native 3456×2160 audits were visually inspected: `playtests/health-overlay-swarm.png` shows the healthy formation without bar clutter; `health-overlay-selected.png` shows a selected full-health Photon array; `health-overlay-damaged.png` shows the damaged enemy tank's partial bar. Logs: `health-overlay-swarm.log`, `health-overlay-photon.log`. This does not address overlap among many selected/damaged units, labels, or bars outside the camera view. Distribution has not been refreshed with this change.

## Vehicle factory sprite

`Assets/Buildings/vehicle-factory-v1.png` now replaces the generic production-building geometry for Factory. Built-in imagegen produced the design and a background-extraction edit supplied real alpha; the original RGB checkerboard candidate was rejected. The selected 1254×1254 RGBA output is preserved unchanged, with mipmaps enabled and square 108×108 world rendering. The prompt and provenance are stored in `Assets/Buildings/vehicle-factory-v1.prompt.txt`. The requested horizontal transparent margin was not delivered, but the installed image has transparent corners and no visible checkerboard in the reviewed runtime render.

The selected factory health overlay was raised above its antenna instead of crossing its roof. Build passed with zero warnings/errors. `--camera-render-audit --factory-render --native-resolution` passed normal, 2.011× and reset captures at 3456×2160 content on a 3840×2160 Mac display. Final screenshots: `playtests/factory-art-base.png`, `factory-art-zoom.png`; log: `factory-art-render.log`. Friendly and enemy color variants are visible, and the sprite matches the existing power/refinery materials. This fixture is a visual inspection, not a balance or full-match test. Other structures, units, relay and ore still need coherent artwork; close-building label placement remains imperfect. Distribution archives have not yet been refreshed with this change.

## Barracks sprite

`Assets/Buildings/barracks-v1.png` replaces the generic Barracks geometry. A new built-in imagegen background-extraction edit of the retained candidate successfully delivered real alpha; the old rejected images remain unused. Prompt/provenance: `Assets/Buildings/barracks-v1.prompt.txt`. The unchanged high-resolution PNG uses mipmaps, square 92×92 world rendering, team tint and a ground marker. Its selected health bar sits above the antenna.

Build passed with zero warnings/errors. All six building PNGs passed the source-resolution/alpha checker. Native `--camera-render-audit --barracks-render --native-resolution` passed normal, 2.011× and reset captures at 3456×2160 content. Reviewed `playtests/barracks-art-zoom.png`: transparent edges read cleanly at gameplay scale and friendly/enemy variants are distinct. Evidence: `playtests/barracks-art-render.log`, `barracks-art-base.png`, `barracks-art-zoom.png`. These are render fixtures, not evidence of complete gameplay or release readiness. Drone bay, defenses, mobile units, relay and ore still need a coherent art pass; release archives still predate these changes.

## Drone aviation bay

`Assets/Buildings/drone-bay-v1.png` replaces the simple DroneBay polygon with a landing deck, control booth and repair arms. Built-in imagegen generation plus two extraction attempts; final source and prompts are recorded in `Assets/Buildings/drone-bay-v1.prompt.txt` and `docs/art-candidates/drone-bay-prompts.txt`. Original 1254×1254 RGBA retained unchanged; mipmaps enabled, 102×102 square rendering, team tint and elevated health overlay.

Important validation exception: the strict sprite checker flags the lower-left corner, whose black pixel has alpha 1/255 instead of zero. Other corners are zero; image has real transparency. The checker was not weakened. Native visual review found no visible rectangular background or checkerboard, so this near-transparent residual is accepted for the current source build, with final asset cleanup still outstanding.

Build passed, zero warnings/errors. Native normal, 2.011× and reset render captures passed at 3456×2160 content on a 3840×2160 Mac display. Reviewed zoom capture for both team variants, silhouette and transparency. Evidence: `playtests/drone-bay-art-render.log`, `drone-bay-art-base.png`, `drone-bay-art-zoom.png`. No mechanics changed; service UI still reports 8 HP/sec at full power. Release archives have not been refreshed; defenses and mobile-unit artwork remain unfinished.

## Building silhouette input

High-resolution building sprites now accept clicks on opaque parts, including roofs outside the previous 30-pixel anchor radius. The same picker resolves right-click hostile building targets, with visibility filtering preserved. Transparent areas and alpha below 0.15 do not consume clicks. CPU texture images are cached lazily and disposed at exit. Mobile units retain the existing nearest-anchor priority around buildings so production sprites do not make nearby troops unselectable; among building hits the frontmost depth wins. Drag selection remains troop-only. Procedural structures retain their existing circular hit area.

Build passed with zero warnings/errors. The UI audit exercises actual roof selection, rejection of a transparent corner and right-click roof attack at 0.75, 1 and 2.5 zoom. An initial regression where buildings stole nearby troop clicks was reproduced and fixed; the final complete UI suite passed without errors (`playtests/building-picking-ui.log`, BUILDING_PICK_OK and CAMERA_INPUT_OK). Validation uses factory geometry as the interaction fixture; other sprites share the code but have not each received an individual mouse fixture. Packaged binaries predate this input fix.

## Building label placement

Building names now search nearby screen-space positions that avoid the high-resolution building rectangles, previously placed labels, minimap and main viewport edges. Displaced labels receive a dark backing and a thin leader anchored to the upper building body. This prevents the former POWER label from being painted directly on the adjacent refinery in the crowded base fixture. Candidate search is bounded; exceptionally dense scenes can still fall back to the existing label separation, and leaders can overlap when buildings share a screen X coordinate. Procedural structure bodies are not yet avoidance obstacles.

Build passed with no warnings/errors. Native normal, 2.011× and reset captures passed; the final dense-base zoom was inspected (`playtests/building-label-placement.png`, `building-label-placement.log`). The text sits clear of the sprites and leader endpoints identify the intended structures. This is a readability improvement, not proof that every crowding case is resolved. Current distribution archives predate the change.

## Construction visibility

Native training showed that unfinished buildings looked ready apart from small progress indicators. The structure renderer now dims unfinished sprite buildings, draws amber assembly uprights and a progress-dependent rail, and appends BUILDING plus percentage to the name. The existing progress bar remains. Completed buildings revert to their original tint and label and lose the assembly overlay; no gameplay timings or costs were changed. Procedural structures get the overlay and label but retain some fixed-color components.

Build passed. Native render fixture at half completion was visually compared with the same building after 20 seconds of actual simulation ticks. The scaffold, amber percentage and dimming disappeared when Construction reached zero. Evidence: `playtests/construction-half.png`, `construction-complete.png`, `construction-render.log` (CONSTRUCTION_RENDER_OK), 3456×2160 content. The fixture starts a factory halfway through construction; this is visual transition validation, not another complete UI build walkthrough. Current archives predate this change.

## Drone bay corner alpha cleared

`Assets/Buildings/drone-bay-v1.png` shipped with one pixel of its bottom-left canvas corner at alpha 1
instead of 0, which the sprite gate reports as `canvas corners must be transparent`. The pixel is now
fully transparent; the change is one pixel of alpha on an otherwise identical RGBA canvas, the recorded
inventory hash and byte count were updated to match, and `tools/verify_sprite_assets.py` and
`tools/verify_asset_inventory.py --release` both pass. Evidence: `playtests/release-asset-gates.log`.

## Effect layer: ground below the units, air above them

The area and superweapon effects used to be painted in one place, after the units. That is why a lightning
storm read as a white range indicator: its radius was one semi-transparent polygon drawn over the troops
standing inside it, with three plain white sticks for the bolts. The effects are now split by height.

- `DrawEffectGround()` runs directly after the terrain and battle scars, before the unit pass, and owns every
  ground-level layer: the charged storm field, the Aegis footprint, radiation, the warhead's ground flash, the
  signal and support target fields and the chrono arrival mark. A radius therefore tints and shades the
  battlefield underneath the troops instead of covering them.
- Each effect's own draw call, which still runs after the units, owns the air half: bolts, clouds, impact
  flashes, shock rings, the dome shell, shells, tracers and labels.
- `EffectArt` holds the shared painters. The dimetric projection is affine, so a world circle is passed as a
  centre plus the projected world basis and drawn as one ellipse — the same shape the old ring code sampled
  point by point, with 40–65 fewer projections per ring. Every shape is a pure function of its arguments and
  of simulation time; nothing reads a random source, so a replay and a capture reproduce the same picture.

What the storm is now: a shaded, banded field with charge rings and twinkling sparks, a dashed boundary that
rotates, a telegraph that tightens and gathers, and — on every pulse — a charged cloud that a sharply kinked,
forked bolt drops out of, with an impact flash and a scorched plate where it lands. The same vocabulary covers
the warhead (hot flash, shock rings, rising dust column), the Aegis field (a hemisphere shell over the troops),
radiation (a contaminated field with drifting motes) and the signal storm (a violet suppression field).

`--effects-audit` renders eighteen states through the real drawing code and saves one capture each, and prints
the draw-callback cost of the captured frame (`EFFECT_COST <state> at <time> drawMs=<n>`). Measured at
3840×2160 on the current Mac: a frame with no area effect costs 2.23 ms of `Main._Draw` submission, a
lightning-strike frame 3.2–4.0 ms and the warhead blast 3.05 ms, against the 16.67 ms draw budget. Two runs
over one tree produce identical frames, which is what makes the captures comparable across a change. The
captures themselves follow the repository's screenshot policy and stay local (`--capture-dir`), like every
other native diagnostic frame; the audit is the committed part.

## Direct fire: a round crosses the gap and leaves a mark

Every weapon that resolves on the tick it fires — tank, turret, core gun, rifle, rocket team, Hornet, Marauder,
Kestrel, Sentinel — used to share one mark: a single 1.2 px pale line from the muzzle to the target that lived
for 0.14 s, plus two small flash circles for the tank and turret only. At playing zoom that line read as part
of the tank's own barrel, and nothing at all happened where the round landed, so a firefight had no visual
answer to "who is hitting whom".

Delayed ordnance already had a flight model and is unchanged: artillery and Atlas shells arc in `Shells`,
cruise missiles and the superweapon warhead have their own renderers. What changed is the direct-fire layer,
which now has the same three beats for every family and differs in colour, weight and speed between them.

- **Muzzle flash.** A short convex kite along the barrel plus a hot core, gone in 80 ms. Every family gets one,
  so a rifle and a rail shot are told apart at the muzzle as well as at the target.
- **Travelling head with a trail.** The round crosses the gap over part of the shot's 0.24-second life rather
  than appearing at the target instantly: a bright head, a white core, a coloured trail, and for rockets and
  air-to-air missiles a few smoke puffs that outlive the head. Speed is per family, so an AP shell arrives in
  the first third of the life and a rocket in the last third.
- **Impact burst.** Once the round has arrived, sparks are thrown back along the surface it came in on — with
  lengths that differ spark by spark, derived from the hit position rather than a random source — under a flash
  and an expanding ring. A rocket or gunship hit is heavier, a drone's chin gun lands two extra small strikes,
  and Bastion's fragmentation spray and the delayed-shell hit keep the even star that a burst without a
  direction should have.
- **Flak.** The Sentinel does not fire a tracer to the aircraft: its shell climbs about three quarters of the
  way and bursts into a grey puff cloud where the target is, which is what makes anti-air read differently from
  anti-tank.

`--effects-audit` grew to thirty-nine states: a flight frame and a hit frame for each weapon family, the
delayed ordnance in mid-flight, and a firefight at the zoom the game is actually played at, where the families
have to stay distinguishable side by side. Two runs over one tree produce identical frames, verified 39/39 by
hash. Measured at 3840×2160 the direct-fire layer is cheap: a shot frame costs 1.4–2.3 ms of `Main._Draw`
submission and the play-zoom firefight 1.56 ms, against the 16.67 ms budget and the 2.1–2.6 ms an area effect
already costs.

## One palette per surface, and a card that reads as a card

`--ui-capture` renders the real interface in each state the player meets and saves one capture per state, so a
visual pass on the interface can be judged on pixels the way the effects were. It deliberately does not call
`SetProcess(false)`: the sidebar is filled in by `UpdateEconomyUI` inside `_Process`, and an audit that stops the
process captures an *uninitialised* sidebar - empty catalog cards, unstyled tabs - which is easy to mistake for a
design fault. The first pass here did exactly that, and the correction is the reason the harness is written the
way it is. The simulation is frozen with `paused` instead, and `terrainComparisonCapture` suppresses the pause
overlay.

What the captures showed, and what changed:

- **The sidebar column had two palettes.** The root `ui` carries the dark shell theme while the sidebar and the
  bottom HUD carry the paper theme. `AI monitor [F8]` and `Field manual [F1]` are parented to the root but sit
  visually inside the paper column, so they rendered dark brown next to cream `Repair`, `Salvage` and
  `SELECT ARMY`. They now get the paper surface explicitly through `StyleSidebarAction`; parentage is unchanged,
  so no position or hit box moved.
- **The paper controls had no depth.** Button fills sit within a few percent of the panel colour, so a control
  read as an outline rather than something pressable. Paper buttons, the sidebar panel and the catalog cards now
  carry a soft shadow, and the sidebar casts a soft edge onto the battlefield instead of ending in a hard line.
- **The catalog card now has a hierarchy.** The icon sits top-left, the price top-right, the name on its own
  line and the build time or refusal reason along the bottom, with the name and price raised to 11 px. Before
  this the three labels were the same size and weight, which is what made a full card look like an empty box.
- The active tab was already unmistakable (orange fill, ink text) and is unchanged.

Verified: `UI_LAYOUT_OK` (bounds, intersections, disabled states), `LOCALE_AUDIT_OK` at 925 translated keys with
118 bound, `TESTS_OK 2347`, `DOCS_OK`. Captures are local, like every other diagnostic frame; the harness is the
committed part.

## Catalog icons: grounded, unclipped, and measured

The unit icons on the recruit cards read as pale floating models rather than vehicles. Three separate causes,
all fixed:

- **They were clipped.** A `CatalogGlyph` is a 34 x 25 control but its atlas path drew into a 38 x 28 box, so
  the hull lost roughly two pixels on each side. The control is now 38 x 30 and the art is fitted inside it
  with a two-pixel margin on every side.
- **They floated.** Rendered art placed straight onto a paper card has nothing to sit on. Every icon now gets a
  soft elliptical ground plate - the same idea as the battlefield's contact shadow - and a dark offset copy of
  the silhouette, which separates a light hull from the card without recolouring the art.
- **Two silhouettes were genuinely outside their boxes.** The chrono chamber's ring sat at y=20 with radius 11,
  putting its lower edge at y=31 in a 30-tall control, and the storm conduit's spark head reached y=-2. Both
  were drawn partly outside the icon; the audit below found them on its first run.

Typography was refined rather than enlarged. The catalog name and price came back down to 10 px with a darker
ink, and the bundled face now renders with light hinting, subpixel positioning, forced autohinting and mipmaps.
That matters because the interface is authored in a 1536 x 960 design space and stretched to the window, up to
2.5x at 4K: at that canvas scale the small labels are what soften first, and hinting is what keeps them crisp.

`--ui-glyph-audit` is the automated test. It lays every building and unit out as a card, captures the real
renderer once and measures each icon box from the pixels: **ink** (share of the box the icon covers; too little
means a missing atlas or sprite, too much means it flooded the box), **contrast** (mean luminance difference
from the card fill, i.e. whether the icon reads at all) and **edgeInk** (icon pixels on the box border, i.e.
clipped). The clip check applies to the vector glyphs only, because a rendered sprite is fitted inside its box
by the `TextureRect`, where ink on the edge is the art's own margin rather than a defect.

All 29 catalog icons pass: ink 15-63%, contrast 89-153, no glyph touching its border.

## Catalog icons come from a thumbnail, not the world sprite

Every building card was drawing the world sprite into a 38 x 31 box: a 1254 x 1254 texture, about six megabytes
of RGBA, downscaled by the GPU at draw time for every icon on screen. The card drew a soft version of the art
and the whole texture stayed resident. `CatalogThumbnail` now keeps one cached 128 x 128 thumbnail per kind and
faction, resized once with a Lanczos filter and mipmapped, and the catalog draws that. The world renderer keeps
using the full-resolution sprite, so battle art is untouched, and an icon costs about 64 KB instead of 6 MB.

The three-faction UI audit asserted the old implementation - the card's texture had to be *identical* to the
full-resolution faction texture - so it failed the moment the catalog stopped using it. The assertion now checks
the intent instead, and checks more of it: the card's artwork must be the current faction's, and no two factions
may resolve to the same artwork. All three factions still refresh across forward and reverse switches, and the
audit's nine-distinct-textures and native alpha-picking checks are unchanged.

## The right column is compact, and now measured as a column

The sidebar had generous margins for no reason: an 18 px inset, 32 px tabs, 90 px cards on a 96 px row step and
30 px command buttons, spread down the window with the command block floating well above the bottom. It is now
built from a 12 px margin and one set of compact metrics - a 268 px content width, 26 px tabs, 114 x 78 cards on
a 118 x 84 step, 24 px command rows - and every position in the column is measured from the bottom edge, so the
commands stay by the player's hand at any window height. The catalog takes the height that this frees: seven rows
of cards fit above the command block where five fitted before, so fourteen buildings are readable without
scrolling. The AI monitor and the field manual are no longer floating over the column; they are two slots in the
command grid they belong to.

That compaction exposed a gap in the layout audit. It compared overlapping buttons only within one parent, and
the right column mixes parents: the sidebar's chrome belongs to the sidebar panel while the AI monitor, the
field manual and the message feed hang off the root and are placed into the same column by hand. The audit now
builds the column from global rects - sidebar chrome plus those three - and asserts that no two visible controls
intersect. It found four real overlaps on its first runs, only one of which the compacting pass had introduced:

- the title box overlapped the three-line resource readout by twelve pixels;
- the title box reached three pixels into the Menu button;
- the resource readout overlapped the Menu button, which had been true in every earlier layout and was never
  visible to a per-panel check;
- the selection caption overlapped the help line by three pixels, because both take their height from their text
  rather than from the box they are given.

None of the four was visible in a screenshot; all four were one edit away from becoming a visual defect. That is
the argument for measuring overlap across the column instead of trusting a picture.

## Field powers are a panel, not six buttons across the map

Support, storm, warhead, chrono, field emitter and transport unload were six 300-pixel buttons lying across the
top of the battlefield from x=205, unaligned with anything and covering the map they are aimed at. They are now
one compact panel under the minimap: the same x origin, the same width and the same slate colour as the minimap
panel, with a `FIELD POWERS` header and one 20 px left-aligned row per ability, in the dark theme the battlefield
already uses. The core-under-attack banner moved onto the same 156 px column above the minimap, so the left edge
of the screen is one grid instead of three.

Slots are fixed per ability rather than packed, so a row never moves when another ability becomes available, and
the panel is only as tall as the last available slot.

Two automated checks earned their place in this pass. The layout audit grew a left-column check in the same
spirit as the right-column one: the alert, the panel title and every visible ability row must not intersect each
other or the minimap panel. It immediately caught the panel title - whose box takes its height from the font, 23
px at 9 px type - pressing four pixels into the first row. Then the locale audit failed the build outright on the
new `FIELD POWERS` string having no Chinese translation, which is the check doing exactly what it exists for; the
table now carries it, and `LOCALE_OK` reports 926 entries with no stale keys.

UI_LAYOUT_OK, THREE_FACTION_UI_OK, UI_GLYPH_AUDIT_OK (29 icons), TESTS_OK 2347, LOCALE_AUDIT_OK (926 translated,
119 bound), DOCS_OK.

## The menu and the modals get the same discipline as the sidebar

The main menu had rows on three different rhythms - 22 px, 34 px and 66 px gaps - inside a 648-tall panel whose
content stopped at 624, and the settings dialog had the same problem in the dark palette: uneven group spacing, a
flat panel over the battlefield, and three identical buttons at the bottom with no primary action. Both are now
laid out on one rhythm and share the language the sidebar already uses.

- **Main menu.** A section label is 14 tall, a full row 30, a half row 26, and every step is 34, so the gaps are
  even instead of depending on the block. Both pages were retimed onto it; the panel is 600 tall instead of 648.
  The title box is 44 tall because a 28 px label grows past the 34 it was given, and the start hint is 44 because
  it holds two lines - both were found by the new audit rather than by eye.
- **Primary action.** `START SKIRMISH` and `Save and close` keep a primary fill when they are unavailable or
  dark-themed. The theme's disabled surface is the same paper as every other row, so the start button used to
  look like a list entry until a battlefield was chosen; it now has a dusty-orange disabled state, and the
  settings dialog's save button is orange while "Close unsaved" and "Quit game" stay neutral.
- **Settings dialog.** Rows retimed to the same rhythm and the panel shortened from 484 to 420 tall. Modals also
  get a shadow in the dark palette now, not only on paper: a panel sitting on the battlefield reads as a surface
  when it casts one.

The menu gained the third automated overlap check, in the same form as the sidebar column and the field-powers
panel: every visible control on the menu panel is compared by global rect, whichever page it belongs to. It
needs `IsVisibleInTree` rather than `Visible`, because a hidden page leaves its children's own flag set - the
first run reported the two pages' rows as overlapping each other for exactly that reason.

UI_LAYOUT_OK, THREE_FACTION_UI_OK, UI_GLYPH_AUDIT_OK (29 icons), TESTS_OK 2347, LOCALE_AUDIT_OK (926 translated,
119 bound), DOCS_OK.

## Every dialog is measured too, and the harness sees all of them

`--ui-capture` now renders twelve states instead of seven: the main menu, the battle with nothing, a building and
troops selected, both catalog tabs, the settings dialog, the field manual, the map picker, the AI monitor, the
custom-battle lobby, the replay browser and the post-match report. The map picker had to move into the pre-match
part of the harness, because `ShowMapPicker` only opens from the home page - the first capture of it was an empty
battlefield, which is the kind of thing a harness should make obvious rather than hide.

The dialog row check is the same shape as the sidebar column, the field-powers panel and the menu: no two visible
rows on a panel may intersect, compared by global rect. Each dialog is opened in turn, because a panel that is
not on screen would make the check a silent no-op, and the row count is printed so a pass can be told apart from
a skip. It reports 14 rows for the settings dialog, 9 for the manual, 3 for the AI monitor, 23 for the replay
browser and 13 for the report.

Its first runs found two more real overlaps, both the same class as the menu's - a box that grows past the height
or the width its author gave it:

- the field manual's title box was 900 wide and the Unit encyclopedia button starts at x=920 in the same row, so
  the two boxes overlapped by ten pixels even though the short title text never reached the button;
- the replay browser's title grew to 39 px at 26 px type and its subtitle sat at y=58, so they overlapped by
  three.

Not covered yet, and named so it is not mistaken for coverage: the map picker and the custom-battle lobby are not
in the dialog check. The picker is only reachable before a match, and the lobby is a `ConfirmationDialog` whose
rows live inside a subwindow rather than the panel tree.

UI_LAYOUT_OK, THREE_FACTION_UI_OK, UI_GLYPH_AUDIT_OK (29 icons), TESTS_OK 2347, LOCALE_AUDIT_OK (926 translated,
119 bound), DOCS_OK.

## Text contrast is measured now, not assumed

Every other check in this file measures geometry. The interface plan states its own target - body text at 4.5:1
against its surface, necessary boundaries at 3:1 - and nothing verified it. The layout audit now does, on the
live tree: for every visible Label, Button, OptionButton, CheckButton and RichTextLabel it resolves the colour the
control actually gets through the theme, resolves the surface actually behind it, and applies the plan's floors
(4.5:1 body, 3:1 at 18 px and above, and 2.4:1 for disabled text, which the guideline exempts but which still has
to read as text). It reports how many texts it measured per surface, so a pass can be told apart from a skip.

One hundred and thirty texts across seven surfaces pass: the home page 18, the sidebar 54, the settings dialog
11, the field manual 9, the AI monitor 3, the replay browser 23 and the after-action report 12.

Two things had to be got right for the measurement to be honest:

- A catalog card sets its *own* button text fully transparent and draws the name, price and status as child
  labels. The first run reported the invisible string at 1.08:1; text with alpha below 0.1 is now skipped, and
  the child labels it draws instead are measured normally.
- Contrast is measured **while each dialog is on screen**. The first version collected the panels after closing
  them, which measured only the two surfaces that happened to be visible and silently skipped the rest.

A gate that never fails is worth nothing, so it was checked against a deliberate regression: lightening the muted
paper colour made it fail immediately and name the offenders - `"8s / +80 power" 1.29:1 at 9 px, floor 4.5` in
the sidebar and `"Pick a battlefield, then press" 1.29:1 at 10 px` in the menu. The colour was then restored.

What is still not measured: canvas-drawn text - world labels, the top resource readout line, warnings - which is
not a Control and has no theme colour to resolve. That is named here so a later pass knows the boundary.

## The procedural buildings are drawn like the rendered ones

Half the build catalog showed rendered sprites - power plant, refinery, barracks, factory, drone bay, turret
platform, sentinel, photon array - and the other half showed 1.5 px outlines: the Aegis, the shipyard, the field
emitter, the missile silo, the chrono chamber and the signal spire. Next to a rendered building the outlines read
as a different and rougher icon set, which is the same complaint the unit icons had.

Those six are now filled silhouettes in the same steel palette as the sprites - a plinth, a body with a lit top
edge and a dark underside, and one accent band - built from three shared helpers (`Fill`, `Block`, `Plinth`)
rather than hand-placed lines. The Aegis became a turret with two elevated launcher pods instead of the world art
scaled to 0.38, the shipyard a slipway with a hull in it and a gantry over the top, the field emitter a dome with
a lit rim, the silo blast doors with a rail and a nose cone, the chrono chamber a ring platform with an aperture
and a chevron column, and the spire a tapered mast with rungs and a beacon.

The glyph audit carried the change: ink coverage for the field emitter rose from 17% to 27% - the outline was
mostly empty box - while every icon stayed inside its 4-70% window, above the contrast floor and clear of the box
border. It also caught one thing while the art was being written: the old storm conduit reached above its control
and reported eight clipped pixels, which the redrawn mast does not.

UI_LAYOUT_OK, THREE_FACTION_UI_OK, UI_GLYPH_AUDIT_OK (29 icons), TESTS_OK 2347, LOCALE_AUDIT_OK (926 translated,
119 bound), DOCS_OK.

## Canvas text is measured too, against the outline it is drawn on

World labels - ore amounts, building captions, warnings - are drawn straight onto the terrain rather than as
Controls, so the theme-colour check could not see them. They do have a surface, though: every world label is
drawn with a 3 px dark outline (`#0b141c`) behind it, and that outline, not the terrain, is what the text has to
be legible on. The audit now takes every label submitted during a drawn frame and checks its colour against that
outline at the same floors as the rest of the interface.

It found one on its first run: a remembered ore field - explored but not currently visible, shown as `?` because
its amount is unknown - was drawn at `#877b62`, which measures 4.46:1 against the outline at 12 px, four
hundredths under the floor. It is now `#8d8168` at 4.84:1, still plainly dimmer than the `#e7b967` of a visible
field, which is the distinction the dim tone exists to make.

Two things about this check are stated rather than hidden. It prints how many labels it measured and names them,
because a frame can legitimately submit only one - the current fixture submits the remembered-ore label - and a
pass with thin coverage should not read as a pass with broad coverage. And it is measured in a headless-safe way:
the audit runs without a renderer, so it waits on `ProcessFrame` and only awaits `FramePostDraw` when there is a
display, which is the same trap that hung an earlier harness.

UI_LAYOUT_OK, THREE_FACTION_UI_OK, UI_GLYPH_AUDIT_OK (29 icons), TESTS_OK 2347, LOCALE_AUDIT_OK (926 translated,
119 bound), DOCS_OK.

## The last two dialogs join the checks, and the canvas fixture labels a building

Two coverage gaps were named in the previous pass and are now closed.

- **The map picker and the custom-battle lobby are measured.** The picker is only reachable from the home page, so
  it is checked in the part of the audit that is already back at the menu; its rows are hand-placed and get both
  the row check and the contrast check. The lobby lays its rows out with Godot containers, so overlap there is
  structural rather than checked - it is measured for contrast, which is the part a container cannot guarantee.
  The picker's own rows found three real overlaps on the first runs: its title grew to 39 px over a subtitle at
  y=56, its hint sat at a fixed y=470 while eleven map rows reach 480, and its title grew to 33 px over the
  description by one pixel. All three were the same class as every other one in this file - a box that grows past
  the height its author gave it - and all three are now placed from the content above them.
- **Canvas labels now include a building caption.** A caption is submitted only for a building that is under
  construction, selected or hovered, and a fresh match has none, so the fixture raises a barracks and selects it.
  The measurement went from one label to two, and the second one is the caption a player actually reads.

Current coverage, printed by the audit itself: 84 dialog rows across six panels, 181 themed text strings across
nine surfaces, and the world labels submitted in a drawn frame. The sidebar's catalog is a scrolling grid, so the
band between its last row and the command block is the remainder of a partial row rather than reclaimable space -
worth stating because an earlier note here called it unused.

UI_LAYOUT_OK, THREE_FACTION_UI_OK, UI_GLYPH_AUDIT_OK (29 icons), TESTS_OK 2347, LOCALE_AUDIT_OK (926 translated,
119 bound), DOCS_OK.
