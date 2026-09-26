# Battlefield quality implementation record

[Fullscreen v10 sample](fullscreen-performance-v10-2026-09-26.md): 3840×2160,
384 units, 1800 measured frames, 100% sampled focus, mean 20.09 ms and P95 26.26 ms.
The 60 FPS gate remains open; another idle review menu was still running in the background.
[Post-v10 source work](siege-warning-buffer-2026-09-26.md) reuses warning-ring buffers
(15 native reference captures match) and fixes preview capture dimensions. These changes
are not yet packaged and have no validated FPS improvement claim.

[Current local review package v10](local-review-v10-2026-09-26.md) includes the larger
window and both fleet-refresh/shipyard-planning fixes. Source and standalone package
self-tests pass (5754); native UI/locale audits and extracted launch pass.
[240-second source validation](shipyard-planning-2026-09-26.md) retained all 384 units
and reduced the director peak from 743.4 to 28.7 ms. Concurrent work and focus changes
exclude an isolated FPS claim; foreground package performance remains to be checked.

[Fleet refresh stall fix](sea-approach-2026-09-26.md): building construction repeatedly
searched the entire sea for already legal ship destinations. The exact-water-cell
fast path reduces the observed short-fixture director peak from 330.2 to 6.65 ms;
5749 self-tests passed at that stage. The linked shipyard follow-up adds longer validation;
this is not a 60 FPS claim.

[Packaged v9 performance](packaged-performance-v9-2026-09-26.md) now covers native
4-seat ground, 4-seat mixed and 6-seat mixed fixtures with 100% sampled focus.
ExportRelease mean frame intervals are 16.30/15.23/17.03 ms, P95
19.74/18.61/22.38 ms. This configuration differs from the earlier Debug source
samples; the improvement cannot all be attributed to code changes. The strict
P95≤16.67 ms gate remains open. The [20-minute endurance check](endurance-v9-2026-09-26.md)
completed without a crash and retained 384 units, but exposed a 1.49-second stall
in world-system updates. Concurrent development and focus changes exclude this
run from isolated foreground frame-rate comparisons; the stall remains under investigation.

[Foreground performance samples](foreground-performance-2026-09-26.json): map 21,
256 protected-HP ground units at 1280×800. Five 1800-frame samples retained 100%
sampled focus and identical final world hashes. Initial mean frame time was about
24.8–25.0 ms (roughly 40 FPS); the 60 FPS target is not met. Crowding prefilter
and viewport-size cache experiments were removed because no stable end-to-end
benefit was established. These short fixed-update fixtures do not establish
natural-match or endurance performance.

Follow-up CPU optimization: AI boolean coverage checks now short-circuit on the
first valid enemy; full observation counts retain the same shared predicates.
Two instrumented baseline samples averaged 4.01/4.13 ms per hybrid AI step;
two optimized samples averaged 1.27/1.27 ms. All four final world hashes match.
These four runs lost focus (the native audit correctly exited 1), so this is
internal CPU evidence, not foreground FPS acceptance. Full self-test passed
5736 checks, including visibility, death, disabled defenses and targeting layers;
Debug/production builds and architecture checks passed. Production reported ten
existing warnings. This source change is included in v9.

The foreground follow-up now has two successful native runs (exit 0, 100% sampled
focus, 1800 measured frames each). Mean frame times were 22.47/23.22 ms (44.5/43.1
FPS), P95 28.92/30.01 ms and P99 31.07/31.77 ms. The earlier same-fixture baseline
was 24.88 ms mean and 33.39 ms P95. Mean process time fell from 6.16 to 4.44/4.47
ms while draw submission remained 11.45/11.82 ms; rendering is still a substantial
cost. Final world hashes matched the baseline. This comparison is against earlier
samples, not a new interleaved A/B/B/A; 60 FPS, mixed-layer load and long-duration
acceptance remain open. Raw summaries are in the linked performance JSON.

Static shoreline projection is now cached until topology or canvas origin changes.
The all-map native audit passed 33 maps and 45 exact full-image comparisons,
including camera changes and actual 1280×800 / 1360×900 window resizing. Cached
images are captured before direct-reference rebuilds to expose invalidation bugs.
Debug and production builds passed, and 138 previews were regenerated, imported
and verified with their inventory. Shoreline-stage samples decreased from roughly
0.8 ms to 0.40–0.41 ms; the two timing runs had 0% / 83.28% focus and correctly
failed the foreground gate, so no new FPS result is claimed for this cache.

2026-09-25, branch `codex/battlefield-quality`, starting commit
`c21ffe1fefc10dd1d319fbd81374cde9d1a27fd5`. This records incremental implementation
of the [full plan](../../BATTLEFIELD_QUALITY_PLAN.md), not completion of that plan.

Current playable candidate: [local review v9](local-review-v9-2026-09-26.md), with
5736 standalone checks, 165 native captures and extracted startup/exit verification.
It includes the newer office facades, office-task label, AI threat-query optimization
and shoreline projection cache, plus 138 synchronized map previews.
[Current packaged city view](city-batch-v9-2026-09-26.png) shows the exported assets.
The full visual, performance, physical-input, audio and balance plan remains open.
[v8](local-review-v8-2026-09-26.md) is retained unchanged.

[Native office input review](native-office-input-2026-09-26.md) verifies actual
v8 point selection, two-person entry, full-capacity rejection, evacuation, tank
destruction, rubble crossing and Tab selection. Native drag selection remains
unverified. The [task-label follow-up](office-task-input-2026-09-26.md) fixes the
office-attack display in newer source and traces the automation drag failure to
a motion event with no held-button mask; physical mouse acceptance remains open.

Newer source/assets: [city facade variation](city-facade-2026-09-26.md) adds graphite
vertical high-rises and warm mid-rises alongside the existing pale buildings,
with 84 native captures and refreshed map previews. It preserves office windows,
heights, footprints and rules; final city-art acceptance remains open.

Latest recording: [three-map continuous combat video](combat-video-2026-09-26.md),
90 simulation seconds / 92.53 seconds of silent native footage. This advances W0
without certifying performance, physical input, audio or full visual acceptance.

Production and movement evidence: [paid factory exits and complete mining deliveries](production-route-2026-09-26.md),
with a second silent three-map recording and fresh pedestrian/roadside rule checks.
Prepared infrastructure is not a validated player base layout.

Included in v5: [office silhouette distribution](office-variety-2026-09-26.md)
uses both authored roof/height variants independently of garrison eligibility.
Day/night picking and window checks pass; city-art expansion remains open.

Newer than v5: [shorelines beside obstructed land](shore-topology-2026-09-26.md)
restore 412 omitted atlas bank edges and keep water geometry independent of obstacle removal.

Latest street work: [beveled service-street corners](city-corners-2026-09-26.md),
with matching wet surfaces, all 33 map corridor checks and native day/snow/rain captures.

Latest terrain work: [flat/raised material continuity](terrain-continuity-2026-09-26.md)
unifies day/night compositing and adds default-zoom native captures. The overall
visual and gameplay plan remains open.
The following [shared shoreline vertex fix](coast-shared-2026-09-26.md) prevents
depth-sorted raised ground from painting grid corners back over smoothed water.
The [retail storefront pass](storefront-2026-09-26.md) gives a non-garrison building
variant shop glazing and awnings, with actual dry/snow/night map captures.
The [sidewalk continuity pass](city-sidewalk-2026-09-26.md) fills the already clear
street corridor and checks the actual paving bounds across all 33 atlas maps.
The [weather combat comparison](weather-combat-2026-09-26.md) adds same-state
day/night/rain captures during actual commanded fighting on three supported maps.

The [three-faction roster sheets](faction-roster-2026-09-26.md) cover 19 roles and
identified ground-contact misalignment in PhotonArray and Aegis. The following
[static ground-pivot fix](static-ground-2026-09-26.md) corrects 14 building variants
and aligns alpha picking. The v3 package predates this fix; overall acceptance remains open.

The [static defense weapon-anchor fix](static-weapon-2026-09-26.md) attaches photon,
anti-air and interception effects to authored emitters; 5037 checks and 24 native
effect captures pass, with natural combat and full roster acceptance still open.

The [static building health-bar fix](static-health-2026-09-26.md) removes the old
fixed-height gap using actual visible sprite bounds; native before/after captures
cover 14 variants in selected and damaged states.

The [actual defense combat audit](defense-combat-2026-09-26.md) verifies nine
fixed-step scenarios: photon charge/contributor volleys, anti-air fire and interception
of Atlas-launched missiles, with 30 native captures and no synthetic effects.

## First implementation: landscape asset pipeline

- Added original, editable Blender sources and deterministic generators for 18 tree
  frames and 64 city-building frames. The city library covers eight archetypes, four
  existing map footprints, and matching dry/snow materials.
- Runtime scenery now uses these atlases, baked ground anchors and the game's 21:12
  projection. Rectangular footprints account for Blender/game axis orientation.
  Existing map objects, collision cells and exploration checks remain authoritative.
- Existing legacy environment rendering is retained. No map topology, unit orders,
  economy, simulation timestep or saved-game fields were changed.
- Resources include mipmaps, transparent borders, source attribution and inventory
  records. A read-only verifier checks frame layout, projection, margins and identical
  dry/snow geometry bounds.

## Evidence obtained

- Debug build passed with zero warnings and errors after disabling the unrelated
  NuGet vulnerability network query for restore. Earlier sandbox restore attempts
  reported NU1900; they are not recorded as clean builds.
- `tools/verify_landscape_assets.py` passed using the bundled Python with Pillow:
  18 tree frames and 64 building frames, valid footprint ordering and climate pairs.
- Architecture text check, documentation check and `git diff --check` passed.
- The original, tree-only, and tree-plus-city builds each completed the native
  world atlas UI audit: 33 map selections and 99 real battlefield captures. Full logs
  remain in `.build-cache/battlefield-quality-baseline.log`,
  `.build-cache/battlefield-quality-trees-native.log`, and
  `.build-cache/battlefield-quality-city-native.log`.
- [Original city](13-city-before.png) and [first city implementation](13-city-initial.png)
  show the same Orbital Freightlands audit camera. Additional current samples:
  [Glacier Sound](20-city-initial.png), [Sunken Megalopolis](21-city-initial.png).

The audit uses paused, revealed-world scenes and its own camera zoom of 0.9. Captures
are 1600×1000 on this desktop. Window focus changed during the runs; phase timing
in these logs is not a controlled performance comparison or proof of stable 60 FPS.
These images prove loaded assets and visible presentation, not fog correctness,
natural combat, real-input usability or user aesthetic acceptance.

## Remaining scope after the first asset implementation

M0 is partial: static source baselines exist, but the specified moving/combat workloads,
scale board and controlled performance baseline remain. M1 is in progress: initial
tree/city assets are connected; road networks, ground transitions, city organisation,
waterfronts, military art consistency, occlusion selection and complete battlefield
samples remain. M2–M5 and W8 are not complete.

Current images still show repetitive ground geometry, sparse isolated buildings and
simple roads. The new archetypes need further facade/roof variation and district
context. Weather, combat traces, audio, interaction review, memory/endurance evidence,
natural-match observations and final packaging remain to be implemented or verified.

At this initial stage, map previews remained pending regeneration while the renderer was being
developed. Their source digest is stale after this change; do not overwrite the digest
without recapturing. Regenerate/import/record previews and update their image inventory
before a candidate package. No release or user acceptance is claimed by this record.

## Terrain and urban ground implementation

The next implementation replaces atlas highland flat-colour tiles with world-aligned
surface textures and shared-corner lighting. The ordered quad batch now supports UVs
and texture changes while preserving terrain/unit painter boundaries. Vertex colours
are cached on terrain invalidation; frame rendering does not allocate a colour array
for every tile or use simulation randomness.

Authored modern roads now use world-space ribbons, textured asphalt, continuous
shoulders and filled junctions. All shoulders are submitted before all carriageways,
so a crossing cannot paint a curb across an existing lane. Shared collinear approaches
receive one set of road markings; an initial implementation suppressed their markings
by treating an entire shared road as a junction, which was caught and fixed during
native screenshot inspection.

City-adjacent coasts have a narrow masonry cap and camera-facing retaining wall. The
water polygon and simulation water cells are unchanged. Inland city foundations are
merged into textured paving strips; the expansion skips water, high ground and unrelated
rocks. Natural shores remain separate, and water now uses the existing biome-specific
palette rather than one hardcoded blue for every map.

Current captures: [Orbital Freightlands city](13-city-terrain.png),
[its highland](13-highland-terrain.png), [Glacier Sound city](20-city-terrain.png),
[snow highland](20-highland-terrain.png), [Sunken Megalopolis city](21-city-terrain.png),
[its highland](21-highland-terrain.png). The earlier `*-initial` captures remain unchanged
for comparison. Roads and city paving are presentation-only; no new routes, collision
cells, building rules or map versions were introduced.

Validation in this batch:

- Debug builds passed with zero warnings/errors, final build log
  `.build-cache/battlefield-quality-paving-build.log`.
- Native atlas audit passed for 33 maps / 99 views, exit 0, no reported engine errors:
  `.build-cache/battlefield-quality-paving-native.log`.
- Full rules/diagnostics run passed `TESTS_OK 3501`, exit 0, no reported errors:
  `.build-cache/battlefield-quality-self-test.log`. It includes a long six-owner replay
  test; a silent interval there was actual simulation work, not a stopped process.
- Architecture text check, documentation check and diff whitespace check passed.

The native captures remain paused/revealed audit fixtures. Native phase timings were
not measured under controlled load/focus, and a headless self-test overlapped part of
the final screenshot run. They must not be used as a before/after FPS claim. Weather,
military art/state review, finer ground transitions, district details, occluded selection,
combat/audio/input validation and the remaining full-plan gates are still open.

## Occluded-unit presentation audit

The current implementation fades a neutral city building only when its opaque atlas
pixels cover a selected or hovered, visible friendly ground unit behind that building.
It draws a small focus ring below fog and combat overlays. Neither collision footprints
nor simulation vision change. Clearing focus restores the original building opacity.

Run the scripted native fixture with:

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --landscape-occlusion-render --capture-dir=.build-cache/landscape-occlusion
```

`--landscape-occlusion-render` searches existing towers and legal ground on maps 13,
20 and 21. At four zooms it captures unfocused, selected, hovered and hidden-enemy
states, and sends selection and movement events through the normal input handler.
It tests renderer/input integration, not OS-level manual play.

The final native run passed all three maps at zoom 0.4, 0.8, 1.2 and 2.5, producing
48 captures at 1280×800. Exit status was 0, with `LANDSCAPE_OCCLUSION_OK` and no
engine errors or exceptions. Log: `.build-cache/battlefield-quality-occlusion-native.log`.
Selected/unfocused comparisons were visually inspected; retained examples:

- Orbital Freightlands: [unfocused](occlusion-13-1.2-solid.png), [selected](occlusion-13-1.2-selected.png).
- Glacier Sound: [unfocused](occlusion-20-1.2-solid.png), [selected](occlusion-20-1.2-selected.png).
- Sunken Megalopolis: [unfocused](occlusion-21-1.2-solid.png), [selected](occlusion-21-1.2-selected.png).

The fixture initially used window-coordinate mouse warping, which did not reach the
intended viewport point on this desktop. It now uses viewport coordinates. Another
initial fixture target was an obstacle; destinations now require legal, reachable
ground. Neither fixture failure is counted as an application regression or a pass.

The expanded camera coverage also exposed a real terrain rendering fault: small
surface speckles at far-world coordinates could fail polygon triangulation. These
fixed convex outlines now use an explicit triangle fan, avoiding per-frame automatic
triangulation. The final native rerun includes the formerly failing city view with
no engine errors. Earlier error output remains in
`.build-cache/battlefield-quality-occlusion-before-decal-fix.log`.

The Debug build passed with zero warnings/errors. The diagnostics-free ExportRelease
build passed with zero errors and 9 CS0649 warnings for fields that have no assignment
in that configuration; it is not recorded as a warning-free build. Full output is in
`.build-cache/battlefield-quality-production-build.log`.
Semantic architecture checks passed for Debug (468 sources) and Production (287),
including 9 architecture-rule fixtures. Documentation, generated flag index and
whitespace checks passed. This does not establish manual input acceptance, 1920×1080
coverage, performance budgets or completion of M1–M5; those gates remain open.

## Shared streets, building variants and courtyard details

Added a presentation-owned `CityDistrictLayout` cache. Its distance field connects
existing plots to authored roads over flat cells with a clear 3×3 neighbourhood.
Later plots attach to neighbouring streets, preventing a separate parallel driveway
for every building. Road segments are merged before rendering. No route is invented
across water, raised ground or existing static obstacles. The original map collision
and construction rules remain unchanged; the decoration is ground paint.

Residential parking paint and industrial loading hatching occupy legal plot margins.
The Blender library now contains two silhouette/roof variants per archetype, four
footprints and matching dry/snow versions: 128 frames rather than 64. Recessed main
volumes leave room inside the original blocked footprint for original lamp posts,
fences, guardrails, cargo, pipework, parking stripes, civilian cars, small rocks,
shrubs, kerbs, loading frames and street plates. These are baked background details,
not extra targetable units or new collision obstacles. Roof pavilions, raised factory
monitors, two/three-tank arrangements and dome/antenna variants distinguish silhouettes.

Current city views: [Orbital Freightlands](13-city-district.png),
[Glacier Sound](20-city-district.png), [Sunken Megalopolis](21-city-district.png).
The earlier `*-city-roads.png` captures retain the intermediate independent-driveway
layout, which was replaced after visual inspection. New-art occlusion examples:
[solid city buildings](district-occlusion-21-solid.png),
[selected unit behind them](district-occlusion-21-selected.png).

Validation:

- Blender completed all 128 frames and retained the editable source. The read-only
  asset verifier passed footprints, both variants, climate geometry bounds, alpha
  margins, projection, anchor and mipmap settings.
- Final native atlas audit passed all 33 maps and 99 battlefield views, exit 0,
  with no engine errors. Every map checked that painted street clearance remains
  passable/flat and that rebuilding landscape leaves the simulation hash unchanged.
  Log: `.build-cache/battlefield-quality-district-final-native.log`.
- The new atlas passed the 48-frame occlusion/selection/hover/hidden-enemy/movement
  audit, exit 0 and no engine errors. Log:
  `.build-cache/battlefield-quality-courtyards-occlusion.log`.
- Debug build passed without warnings/errors. Semantic architecture checks passed
  9 fixtures and both Debug (469 sources) and Production (288 sources).

These remain static or scripted native fixtures. The larger atlas adds texture memory;
it must be included in the controlled performance/memory comparison before acceptance.
Complete combat scenes, natural input, audio, weather, endurance and user aesthetic
review remain open. New street geometry is cached, but that alone does not prove its
loading cost or frame budget acceptable.

## Preview and inventory refresh after district integration

The current renderer regenerated all 138 actual-battle preview images: three views
for 33 selectable atlas maps and 13 retained historical maps. The native capture run
returned `MAP_SCENIC_OK 138`, exit 0, without engine errors. The PNGs were then
reimported and only afterwards recorded in `Assets/Previews/MANIFEST.json`.
Log: `.build-cache/battlefield-quality-map-previews.log`.

Preview hashing now includes the district cache, terrain geometry cache, main drawing
entry point, coast/water presentation and landscape metadata. Scenic captures disable
pointer-driven scenery fading so the desktop cursor cannot change the saved image.
The inventory now includes all 138 previews and their current generator/loader paths.
An existing icon hash mismatch was proven to be only an added leading XML comment:
removing that comment reproduced the previously recorded byte count and SHA-256.
The record was reconciled without editing the icon artwork.

`verify_asset_inventory.py` now passes all 237 source assets and its nested preview
gate passes all 138 images. Documentation, generated flags and diff checks also pass.
The final diagnostics-free ExportRelease build has zero errors and the same 9 CS0649
warnings for unassigned fields in that configuration; it is not warning-free.

This resolves the earlier stale-preview/inventory state for this renderer version.
Later visual changes must regenerate previews again. It does not mark M4 complete:
military states, weather and the remaining visual groups still need their own work
and acceptance before their final full-map rollout.

## Building state presentation

Three faction factories now share construction reveal, active queue progress/work
lights, power/blackout indicators, funded repair and bounded damage smoke/heat.
Construction preserves the intended full alpha picking shape. Enemy queue progress
and repair funding are not exposed. The per-frame presentation snapshot does not
mutate simulation state; smoke is capped at 64 puffs per draw.

Examples: [early construction](building-state-1.2-construction-0.15.png),
[production](building-state-0.8-working.png), [low power](building-state-0.8-low-power.png),
[damage and repair](building-state-0.8-repair.png),
[blackout](building-state-1.2-blackout.png).

Native `--camera-render-audit --building-state-render` passed 11 states at zoom
0.8 and 1.2 (22 captures), including alpha selection, hidden enemies, private queue
data, repair funds and unchanged world hashes. Exit 0, no engine errors in
`.build-cache/battlefield-quality-building-states-native.log`. Debug build and
semantic architecture passed; ExportRelease built with zero errors and the same
9 CS0649 diagnostics-field warnings.

These are authored state fixtures, not naturally played production/combat or human
input acceptance. Special procedural defense turret bodies still use their separate
renderer, so the factory crop effect does not establish all-building coverage.

## Destruction visibility follows the viewer

Explosion, scar and optional destruction-pause presentation previously used seat 1's
historical witness bit regardless of the active viewer. They now use `ViewOwner`,
require both historical witness and current visibility, and allow full-map observers
to see every event. Stored events, simulation damage, timing and hashes are unchanged.

The native `--camera-render-audit --destruction-view-render` fixture passed all six
seat views, a witness whose location became hidden, full-map observation, newly
visible but unwitnessed history, scar-only rendering and pause agreement. Nine
captures; exit 0 with no engine errors. Every draw preserved its world hash.
Log: `.build-cache/battlefield-quality-destruction-view-native.log`.

Compare [seat 1 without witness](destruction-view-seat-1.png) and
[seat 5 with witness](destruction-view-seat-5.png), then
[current fog](destruction-view-witness-now-hidden.png) and
[full-map observer](destruction-view-full-map.png). These authored events isolate
visibility and do not establish natural-combat pacing or effects quality.

Debug build passed without warnings/errors. Semantic architecture passed 9 fixtures
and both configurations. The change adds no simulation state or new rendering asset.

After the building-state and destruction-view batch, all 138 previews were regenerated
again, imported successfully and then recorded. Capture/import logs are
`.build-cache/battlefield-quality-building-states-previews.log` and
`.build-cache/battlefield-quality-building-states-import.log`; both exited 0 with
no engine errors. The preview gate and 237-entry asset inventory pass. Final
ExportRelease build passed with the existing 9 CS0649 warnings and zero errors
(`.build-cache/battlefield-quality-destruction-view-production.log`).

Next unresolved delivery remains the complete three-faction military scene, actual
movement/rotation and sustained firefight at normal zoom, followed by controlled
performance, input/audio, weather, natural matches and candidate-package gates.

## Actual displacement, tracks and surface particles

Replaced path-presence dust (which also emitted for blocked vehicles) with a
presentation-owned displacement cache. Ground vehicles leave paired tracks; the
Resonance hover tank does not. Soil, snow and wetlands have separate particles;
paved streets suppress dust. Tracks draw below units and effects remain under fog.
World/viewer changes, backwards time and large time discontinuities reset the cache;
teleport-sized displacements cannot join a trail. The shared battle transition clears
it explicitly. No simulation writes, random draws, save fields or replay revisions.

There are at most 160 movement marks, plus the existing 96 destruction scars (256
ground marks total), and 40 movement puffs. Marks live 24 simulation seconds; puffs
1.2 seconds. This bounds movement effects, not the total budget of every existing
smoke/weapon system. Reduced environment motion disables/clears this decoration.
Sampling is draw-driven, so replays/seeks do not promise identical decorative trails.

Native `--camera-render-audit --movement-feedback-render` passed on maps 13, 20 and
21 with three faction tanks and harvesters: real commands, 30 seconds of simulation
per map, multiple route turns, normal 0.8 and close 1.2 zoom, 24 captures. Every
render preserved the world hash; every commanded vehicle travelled. Cache checks
covered blocked paths, bounded retention, teleport, rewind, viewer changes, hidden
units, hover vehicles, repair-vehicle wheel marks, wet/paved surfaces and expiration. Disabling environment
motion cleared both queues. Exit 0, no engine errors in
`.build-cache/battlefield-quality-movement-native.log`.

The first native run failed because the saved reduced-motion setting suppressed
effects; the fixture now explicitly enables them and restores the saved preference.
That failed run is retained as `.build-cache/battlefield-quality-movement-native-first-failure.log`.

Examples: [city turning route](movement-13-near.png), [snow movement](movement-20-05s.png),
[snow turn traces](movement-20-30s.png), [coastal route](movement-21-09s.png).
This is a movement fixture, not the outstanding 30-second continuous firefight or
natural-match acceptance. Wet particles were checked by authored cache inputs,
not a dedicated native wetland route. Dense-scene performance and the combined
secondary-effects budget remain open.

Debug build passed with zero warnings/errors; semantic architecture passed 9 fixtures
and Debug 471/Production 290 source boundaries. ExportRelease passed with zero
errors and the existing 9 CS0649 warnings.

The final movement renderer regenerated all 138 preview PNGs, then imported and
recorded them. Both native capture and editor import exited 0 without engine errors
(`.build-cache/battlefield-quality-movement-{previews,import}.log`). The 138-preview
gate, 237-asset inventory, documentation/flag index and diff checks passed.

## Sustained combat, shared secondary budget and raised-ground scars

Building damage smoke, destruction smoke/debris bundles and movement dust now share
a frame-local budget: 64 normally, 32 with reduced environment motion. Visible
destructions reserve up to three quarters of that budget; damaged buildings share
the remaining quota, then movement dust uses leftovers. Primary flashes, pressure
fronts, weapon impacts and danger indicators are not removed by this budget. Weapon
projectile trails retain their own existing rendering and are not counted as these
secondary particles. This supersedes the earlier independent building-smoke limit.

Destruction smoke uses the existing soft mask; pressure fronts are shorter, fainter
and projected onto the ground plane. The first dense screenshot exposed many bright
circles that looked like targeting markers, so their presentation was revised before
acceptance of this batch. Ground/air destruction origins now match surface/air unit
anchors. Raised ground previously covered ground scars despite correct coordinates;
raised scars and movement marks now merge into terrain depth order before units and
landscape. Their bounded queue clears at battle transitions.

The native `--camera-render-audit --sustained-combat-render` run passed all three
sample maps with three factions, normal health/damage, real commands and ticks:
30 simulation seconds per map with authored reinforcements at 0, 10 and 20 seconds.
Each ten-second interval contained new shots, all three factions fired and actual
casualties occurred. Rendering preserved world hashes and the secondary budget on
every sampled frame. This is controlled combat, not naturally produced reinforcements,
a balance result, a real-time movie or a controlled frame-rate benchmark.

A separate worst-case fixture combined 64 simultaneous destruction records, eight
damaged factories and 40 cached movement puffs. It exercised exactly 64/32 secondary
allocations in normal/reduced mode without suppressing primary feedback. Three
maps × twelve captures plus two raised-ground captures: 38 images, exit 0 without
engine errors. Log: `.build-cache/battlefield-quality-firefight-native.log`.

Examples: [snow firefight](firefight-20-07s.png), [coastal firefight](firefight-21-03s.png),
[dense initial impacts](firefight-21-dense-effects.png),
[dense smoke phase](firefight-21-dense-smoke.png),
[raised-ground scar](firefight-highland-scar.png).

The highland fixture initially assumed the final coastal map had traversable level-2
cells; it failed explicitly and was corrected to use real raised terrain in Glacier
Sound. Failure log: `.build-cache/battlefield-quality-firefight-highland-fixture-failure.log`.
The subsequent screenshot exposed and drove the terrain-ordering fix above.

Debug build passed with zero warnings/errors. Semantic architecture passed its nine
fixtures and both configurations (471 Debug / 290 Production sources). ExportRelease
passed with zero errors and the same nine CS0649 diagnostics-field warnings.
Observer recognition, dense six-seat frame-time/memory limits, real-time recordings,
20-minute endurance, audio, weather and natural matches remain open.

Observed combat counters (authored fixtures, not player/balance statistics):

| Map | Unique shots | Casualties | Shots in successive 10s windows | Peak secondary allocations |
| --- | ---: | ---: | --- | ---: |
| 13 | 322 | 42 | 95 / 107 / 120 | 30 |
| 20 | 331 | 41 | 101 / 107 / 123 | 30 |
| 21 | 322 | 42 | 95 / 107 / 120 | 37 |

After the depth-order change, the native landscape occlusion regression passed
three maps × four zooms × four image states (48 captures), plus scripted selection,
hover clearing, hidden-enemy exclusion and movement orders. Exit 0 and no engine
errors: `.build-cache/battlefield-quality-firefight-occlusion.log`.

The final firefight/depth-order renderer regenerated 138 map previews and imported
them before manifest recording. Capture and import both exited 0 without engine
errors (`.build-cache/battlefield-quality-firefight-{previews,import}.log`). The
138-preview gate, 237-asset inventory, documentation/flags and diff checks passed.

## Controlled performance preparation and texture payload audit

The current fixed-frame harness uses 300 warmup frames followed by 1800 measured
frames at identical 1/60-second input steps, retaining the existing 30 Hz simulation.
The original c21ffe1 baseline was exported to an isolated temporary directory with
only the same diagnostic harness overlaid. City map 21 uses four seats with 64
mobile units each; the mixed map 27 fixture is prepared but not yet measured.
These protected-unit fixtures do not represent natural combat or endurance.

The first baseline city sample was rejected with exit 1 because the window lacked
focus throughout; the computer tool reported a locked Mac. No frame-rate or A/B
acceptance follows from this run. Its summary and full trace are preserved as
`.build-cache/battlefield-profile/city-unfocused-baseline-{summary,frames}.json`.
The native log is `city-A1.log` in the same directory, despite that attempt being
invalid. Environment: Mac18,5, Apple M6, 32 GiB RAM, Godot 4.7.2 Mono, Metal 4.0
Forward Mobile. Refresh rate and a valid focused sample remain unverified.

A separate headless read of the actual imported landscape textures returned:

| Texture | Dimensions | Image format | Mipmaps | Image payload bytes |
| --- | --- | --- | --- | ---: |
| Trees | 1536 × 768 | RGBA8 | yes | 6,291,448 |
| Buildings | 2048 × 4096 | RGBA8 | yes | 44,739,244 |
| Total | | | | 51,030,692 |

The payload is approximately 48.67 MiB. Both atlases are loaded by
`LoadLandscapeArt`; their import mode is lossless, not GPU block compression.
The measurement used `Texture2D.GetImage()` and the returned image data size; it
is an imported image payload measurement, not total GPU allocation, process RSS
or an accepted baseline-relative increase. Log:
`.build-cache/battlefield-quality-landscape-memory.log` (exit 0, no engine errors).
Texture budget remains open. Compare compression and selective loading before
acceptance, with alpha edges, mipmaps, picking masks and image quality reviewed.

ExportRelease after the protected-HP damage-shading clamp passed: zero errors and
the existing nine CS0649 warnings. Log:
`.build-cache/battlefield-quality-profile-production.log`. This build does not
prove native visual acceptance. Preview regeneration after that source change
still remains to be done.

## Offline landscape compression comparison

`tools/audit_landscape_compression.gd` now reproduces an editor-only comparison
without changing game assets or import settings. Each candidate uses a deep copy
of the original imported image, avoiding sequential recompression through shared
headless image data. Run with the Godot editor binary, headless, using the project
path and script; decoded PNG candidates and `payloads.json` are written to
`.build-cache/landscape-compression/`. The checked run exited 0 with no errors:
`.build-cache/battlefield-quality-compression-audit.log`.

Both S3TC and BPTC yielded 1,572,928 bytes for trees and 11,184,848 bytes for
buildings, including mipmaps: 12,757,776 bytes combined (12.17 MiB), approximately
75% below the original image payload. This is not GPU residency or the required
whole-scene baseline-relative memory acceptance.

Offline top-level decoded-image comparison used RGBA8 alpha compositing against
RGB backgrounds 32, 128 and 224. Mean absolute channel errors below are measured
on the union of source/candidate nonzero-alpha pixels, in 0–255 channel units.

| Atlas / encoding | Dark / mid / light composite MAE | Pixels crossing alpha > 38 threshold |
| --- | --- | ---: |
| Trees / S3TC | 3.528 / 3.702 / 4.084 | 1,914 |
| Trees / BPTC | 1.081 / 1.136 / 1.335 | 824 |
| Buildings / S3TC | 4.422 / 4.388 / 4.539 | 7,336 |
| Buildings / BPTC | 1.542 / 1.485 / 1.582 | 3,935 |

Original alpha-threshold populations were 171,338 tree and 1,064,720 building
pixels. The integer threshold matches RGBA8 alpha > 0.15. These metrics select
BPTC for further investigation but do not establish perceptual quality. No
compression was enabled in production. Building occlusion currently constructs
a bitmap from the atlas alpha; compressed import also requires explicit image
decoding and validation or a separate original mask to preserve that contract.
Native Metal import compatibility, mip-level quality, selection/occlusion and
rendered comparisons remain required before integration.

## High-quality landscape compression integrated

The isolated native Metal trial successfully imported both BPTC and ASTC variants;
the tested Apple M6 renderer selected BPTC (format 22) for both atlases. Imported
payloads were 11,184,848 building bytes and 1,572,928 tree bytes. The
[six-module comparison](landscape-compression-comparison.png) uses a fixed
1536×620 SubViewport so desktop window clamping cannot crop sample columns.
Top row is original PNG, bottom row imported compressed artwork. Review found
no gross outline corruption or missing modules in these six samples; this is not
full zoom/platform/perceptual acceptance. The editor-only comparison emitted two
expected raw-PNG loading/export warnings; production does not use that code path.
Logs: `.build-cache/battlefield-quality-compressed-{import,native}-trial.log`.

Godot's [texture importer documentation](https://docs.godotengine.org/en/stable/classes/class_resourceimportertexture.html)
describes high-quality VRAM compression as BPTC/ASTC and warns about reduced
quality for 2D artwork. Accordingly the change is limited to scenery, preserves
lossless source assets and requires rendered review; UI and military atlases are
unchanged.

`buildings-mask.res` now stores original alpha > 0.15 as a CPU BitMap. The bake
tool checked all 8,388,608 bits after a save/reload round trip, with 1,064,720 set
bits. Compressed resource size is 44,948 bytes on disk; expanded bitmap bits
require approximately 1 MiB plus resource overhead. Do not mix this disk size
with GPU memory savings. Provenance records source and resource SHA-256 hashes.
The renderer loads the mask directly, avoiding full-colour texture readback and
preventing compression noise from changing the occlusion mask.

After separate validation of this mask, both scenery atlases were switched to
high-quality VRAM compression. The actual project import generated BPTC/ASTC
variants, exit 0. It reported 17 existing missing-UID cache reconstruction warnings
(no engine errors); unrelated generated UIDs were moved out of the working tree.
Both before/after-compression native occlusion runs passed three maps × four
zooms × four states, with scripted selection/movement and hidden-enemy checks:
`.build-cache/battlefield-quality-{mask,compressed}-occlusion.log`, exits 0.
[Integrated hover example](compressed-occlusion-hover.png). These fixtures do not
replace OS-level player input acceptance or valid focused frame-time samples.

Debug build passed with zero warnings/errors. Production build passed with the
existing nine CS0649 warnings and zero errors. Landscape contracts, mask hashes,
text architecture and documentation checks passed. Native frame-rate, total
texture budget and additional platforms remain open. All 138 map previews were regenerated and imported (both exit 0, no engine
errors); the manifest was then recorded. Their verifier now includes landscape import settings and the mask
resource in its source identity so compression-only changes invalidate old views.

## Native battlefield lifecycle regression

TransitionBattle now clears frame-local landscape focus references, occluded unit
IDs, building visual states, smoke density and secondary particle allocation
state immediately, alongside movement/ground decoration caches. Previously those
additional fields depended on a later battlefield draw to clear; returning to
the menu could retain that last frame indefinitely. Shared texture and BitMap
resources intentionally remain loaded for the next match.

`--camera-render-audit --battlefield-transition-render` now runs ten native
new-match → load → replay → menu cycles across maps 13, 20, 21 and 27. It seeds
transient presentation state before transitions, asserts cleanup synchronously
before a draw can hide stale state, waits complete frames before capture, checks
world hashes and validates shared resource identities. The fixture uses snapshots
and zero-command replays, not natural player matches.

The final run passed, exit 0 and no engine errors. All 29 weakly tracked retired
worlds were collected after explicit GC. The application deliberately retains its
most recent world while in the menu; that current world is excluded. Tree atlas,
building atlas and CPU mask instance identities stayed constant.
[Final snow capture](transition-snow.png); [memory samples](transition-memory.json).
Log: `.build-cache/battlefield-quality-transition-native.log`.

RSS rose from 626.67 to 778.64 MiB; after explicit GC it was 743.52 MiB. Managed memory after GC was 59.64 MiB. This proves the tested old-world references were released, not that
process/GPU memory has reached a steady plateau. Capture buffers, engine caches
and allocator retention are not distinguished by RSS; longer samples remain
required. Every sample was unfocused, so this run provides no accepted frame-rate
evidence. Twenty-minute continuous combat and OS-level player interaction remain
open.

Debug build passed without warnings/errors. Production passed with the existing
nine CS0649 warnings and zero errors. Text architecture passed; semantic checks
passed nine fixtures and 471 Debug / 290 Production sources. The semantic tool
also printed a host CSSM_ModuleLoad diagnostic and exited 0. Documentation,
285-flag index, diff and the unchanged 138-preview source identity passed.

## Military rotation coverage extension

The existing native rotation audit passed 19 roles × two teams, a 360-degree
sweep and 240 edge-on defense views across four zoom levels. Its 64-aircraft
formation fixture reached assigned destinations through actual movement and
rendered selection at two zooms. Exit 0, no engine errors:
`.build-cache/battlefield-quality-rotation-native.log`. It is not full three-faction
coverage and the full roster does not stay on-screen at every zoom.

The faction tank audit now adds an isolated three-tank fixture, all three factions
on-screen, with the hull held toward +X while the turret visits each of 16 atlas
directions at zoom 0.4 / 0.8 / 1.2 / 2.5. It checks viewport inclusion and unchanged
world hashes for all 64 captures. Authored firing records in the earlier sheet now
carry the actual source faction instead of silently defaulting to Legacy.

The extended run passed at 1600×1000 capture size, exit 0 and no engine errors:
`.build-cache/battlefield-quality-tank-native.log`. The existing 120-tick Veil
skirmish also passed snapshot-continuation hashes, actual backward movement and
damage. Tank atlas structural checks passed all 96 layer frames, three factions,
transparent gutters and distinct direction frames. Debug build passed with zero
warnings/errors; text architecture, docs, diff and unchanged previews passed.

[Normal-view tanks](tank-normal-directions.png) and
[near-view independent turrets](tank-near-independent-turrets.png) show all three
subjects within the review area. This extends renderer coverage, not final military
art acceptance: tank muzzle metadata/alignment, all-faction other-unit rotation,
actual command-driven continuous turret motion, recordings and observer recognition
still require review. The isolated rotation fixture directly sets headings and
paths and does not claim to exercise gameplay turning. No frame-rate acceptance
is inferred from these captures.

## Tank muzzle anchors derived from retained models

The atlas renderer previously used the same procedural 24-pixel/11-pixel muzzle
approximation for every faction and continuous aim directions, although the atlas
has discrete headings. Tank metadata now contains 16 projected muzzle offsets
per faction. These were projected with the saved Blender camera from the front
cap of each retained model's Bore (Bastion/Veil: 2.376, 0, 1.08) or Emitter lens
(Resonance: 2.288, 0, 1.05). The generator reproduces those anchors on rebuild;
source meshes and atlas PNG pixels were not changed. Original-model inspection
and projection logs are `.build-cache/battlefield-quality-tank-muzzle-{model,metadata}.log`.

Runtime muzzle feedback, ownership marks and recoil now use the atlas direction
frame. Resonance's half-pixel bob phase is shared by the body and launch anchor
and is reconstructible from shot position/time. It no longer depends on unit ID,
which a retained Shot does not contain. Shots use their recorded launch facts;
they do not track a subsequently moving/turning/destroyed shooter. Legacy and
procedural fallback shots retain the old offset. No simulation, Shot protocol,
save field, rule revision or fixed-step changes were made.

The asset check passed all 96 tank layer frames and checked that every projected
tip lies beside opaque turret pixels. The native faction audit passed its 64
direction/zoom views plus four firing views and off-center-direction checks.
It also verifies launch points remain unchanged after changing shooter position,
facing and current simulation time, then restores the fixture before hash checks.
The existing 120-tick Veil skirmish/save-continuation checks still passed.
Log: `.build-cache/battlefield-quality-muzzle-native.log`, exit 0 and no engine
errors. [Model-aligned firing view](tank-muzzle-model-aligned.png).

Debug build passed with zero warnings/errors. ExportRelease passed with zero
errors and the existing nine CS0649 warnings. Python syntax/atlas, text architecture
and docs checks passed. Preview identity now includes tank metadata and the tank/
weapon render sources; refreshed preview capture/import is recorded below.
This validates the static anchor and snapshot invariants, not complete weapon
feedback, sound timing, recordings or all-faction natural combat acceptance.

Final muzzle renderer preview refresh: 138 captures regenerated and imported,
both exit 0 with no engine errors. The import repeated the existing missing-UID
cache reconstruction warnings; unrelated generated UIDs were moved out of the
worktree. Manifest and 237-image inventory were then updated and verified.
Logs: `.build-cache/battlefield-quality-muzzle-previews.log` and
`.build-cache/battlefield-quality-muzzle-preview-import.log`.

## Viewer-aware audio and session cleanup

Destruction cues now use the same viewer witness/current-visibility predicate as
the rendered effect instead of hard-coding seat 1's bit. Direct-shot cues require
both endpoints to be visible, matching the visual shot gate; hidden firing origins
no longer emit a weapon-family cue merely because the target is visible. Existing
persistent-shell discovery warnings retain their separate source/target policy.

Switching observer seats stops old-view voices and seeds existing transient events
as heard, avoiding replaying the same blast while cycling seats. Hidden persistent
shells can still produce their warning on later discovery. A shared audio lifecycle
reset now stops voices and clears world references, deduplication state and cue
cooldowns on all battle transitions, including return to menu.

Result audio now follows the local human's alliance rather than a representative
winning seat being zero. A draw or pure observer receives neutral completion,
currently reusing the existing ready cue at result priority. This introduces no
new recorded voice or music asset and does not change outcome rules.

The new `--audio-feedback-audit` runs independently of the foreground input audit
and isolates its session settings in a temporary directory. On native Metal it
passed six-seat witness/current-fog tests, direct-shot endpoint visibility, full
observer behavior, view-switch silence, deduplication and menu cleanup. Existing
shell-discovery, role cues, burst coalescing, pressure/priority, mute and result-once
tests passed. Actual core deaths and a simulation tick additionally verified local
human seat 4's allied victory, defeat, simultaneous draw and neutral observer
completion. Log: `.build-cache/battlefield-quality-audio-native.log`, exit 0 with
no engine errors. Playback checks used effects gain 0.001 and actual player/stream
state; they verify dispatch, not headphone/speaker listening, clipping or mix quality.

Debug build passed with zero warnings/errors; documentation, text architecture,
286-flag index and unchanged 138-preview identity passed. Unit response variants,
new original music, final mix/listening and long-duration audio behavior remain open.

Audio batch ExportRelease also passed with zero errors and the existing nine
CS0649 warnings (`.build-cache/battlefield-quality-audio-production.log`). This
compile check does not replace native platform or listening acceptance.

## Critical alerts under saturated combat audio

A new priority regression first reproduced a real routing failure: with all ten
voices playing large explosions, the warning cue was discarded because both
shared priority 2. The failing native run exited 1 with
`Heavy explosions suppressed critical warning` in
`.build-cache/battlefield-quality-audio-pressure-red.log`. The fixture deliberately
bypasses the per-cue interval only while filling channels; ordinary burst limiting
is tested separately and remains unchanged in production.

Critical warnings now use priority 3, above combat's 0–2; match-result cues use
priority 4, including neutral draw/observer completion. Existing source visibility,
volume, mute, voice count, burst spacing and music-duck threshold are unchanged.
The regression checks actual playback: warning preempts a full heavy-combat pool,
new explosions cannot replace that warning, and result cues preempt a pool of
warnings.

The fixed native run passed all those checks plus six-seat/fog/view-change/menu
cleanup, shell discovery, repeated bursts, alliance results and mute. Exit 0 and
no engine errors: `.build-cache/battlefield-quality-audio-pressure-native.log`.
As before, gain 0.001 verifies voice routing; it does not certify final mix clarity
or clipping at player volume. Debug build passed with zero warnings/errors; text
architecture, flags, unchanged previews and diff checks passed.

Production build for the critical-alert fix also passed (nine existing CS0649
warnings, zero errors): `.build-cache/battlefield-quality-audio-pressure-production.log`.

## Neutral unit acknowledgements — first production coverage

Added original procedural PCM motifs for infantry/rocket troops, armor/other
surface vehicles, and aircraft. Each role has selection, movement, attack and
rejection motifs with two pitch variants (24 streams total). These are neutral
short tones, not localized spoken lines or a claim of final sound-design quality.

Normal click/box selection, same-type selection and group recall trigger one
representative response, selected by lowest living owned mobile-unit ID. Group
storage does not trigger a selection response. World-coordinate orders (including
minimap commands) acknowledge actual accepted counts; empty selection, full
queues and rejected orders use rejection feedback. Shared 280 ms wall-clock
cooldown coalesces rapid callbacks across roles/actions. Only audible playback
consumes that interval or advances variants. Priority 1 stays below critical
warnings/results. Session/view reset clears the cooldown and variant cursor.
No simulation, command protocol or replay data changed.

Native `--audio-feedback-audit` passed with exit 0 and no engine errors:
`.build-cache/battlefield-quality-ack-native.log`. Its new fixture covers all
24 role/action/variant streams, rapid repeat suppression, one multiselect voice,
mute, pause, full warning-channel pressure, observer silence, and actual shared
command-entry calls for empty selection, accepted movement, hostile-target
attack and a full eight-order queue. Existing visibility, shell discovery,
view/menu cleanup, settlement, alliance and pressure checks also passed.
Debug build passed with zero warnings/errors:
`.build-cache/battlefield-quality-ack-build.log`.

Scope limits: routing runs at gain 0.001, without foreground/OS-input or listening
acceptance. Transport operations and stop/guard/deploy/scatter shortcuts still
need dedicated acknowledgement integration. Real headphones/speakers, final mix,
localized speech and music remain open; this does not close W6.

Production build also passed with nine existing CS0649 warnings and zero errors:
`.build-cache/battlefield-quality-ack-production.log`. Text architecture, 286-flag
index, all 138 unchanged map previews and whitespace checks passed.


## Shortcut and transport acknowledgement extension

The preceding batch's open shortcut/transport integration is now implemented.
Stop, guard, scatter and valid artillery/Atlas deployment use a neutral accepted
order motif; no accepted units uses rejection. This adds two variants per role,
bringing generated PCM coverage to 30 streams. Successful load responds from the
newly selected lifter, unloading checks the command's actual return value, and
empty cargo/no lifter receives rejection. Successful transport changes consume
the corresponding generic Notice audio so the next frame does not double-play.
Failed load remains silent within the helper because existing right-click logic
falls back to ordinary movement; the final command owns its acknowledgement.
No boarding eligibility, simulation rules or fallback behavior changed.

Native `--audio-feedback-audit` exited 0 with no engine errors, including
`UNIT_SHORTCUT_TRANSPORT_AUDIO_OK` and all existing audio checks:
`.build-cache/battlefield-quality-shortcut-audio-native.log`. The extension invokes
production shortcut/transport helpers, checks accepted/rejected deploy, stop,
guard, scatter, cargo removal/return, empty unload, failed load fallback silence,
and exactly one voice after the subsequent audio update. It exercises all 30
role/action/variant streams. Debug build passed with zero warnings/errors:
`.build-cache/battlefield-quality-shortcut-audio-build.log`.
These are native game-thread calls at gain 0.001, not real OS keystrokes,
foreground performance samples or listening approval. Human input and final
headphone/speaker mix acceptance remain open.

Production build passed with nine existing CS0649 warnings and zero errors:
`.build-cache/battlefield-quality-shortcut-audio-production.log`. Text architecture,
286-flag documentation, all 138 unchanged previews and whitespace checks passed.


## Personal core warnings follow the local participant

The six-seat native regression first failed against the old production code with
`Eliminated player retained personal core warning` (exit 1):
`.build-cache/battlefield-quality-core-seat-red.log`. Inspection also found the
pre-damage threat query hard-coded to owner zero despite damage monitoring and
camera location already using the local player.

Threat queries now use the actual local human owner. Non-running, finished,
eliminated-player and participant-observer views clear the personal warning,
its timers and world references; their hidden locate button cannot move the
camera. The shared session transition explicitly clears both threat and damage
alert state. Existing 0.5-second threat sampling and 12-second warning cooldowns
remain unchanged, as do simulation hostility and visibility rules.

Native `--audio-feedback-audit` exited 0 with no engine errors and
`PARTICIPANT_CORE_ALERT_OK` in
`.build-cache/battlefield-quality-core-seat-native.log`. It checks all six local
human positions in a six-seat match, explicitly hidden/visible air threats,
allied aircraft exclusion, camera location at zoom 1.7, repeated-threat/damage
sound cooldown, own core damage, local surrender and full-observer suppression.
The existing unit-command/transport, visibility and audio-priority suite passed.

Native `--camera-render-audit --core-alert-render` also exited 0 with no engine
errors: `.build-cache/battlefield-quality-core-seat-render.log`. Six 1280×800
captures cover classic damage, English/Chinese pre-damage warning, English/Chinese
seat-four warning, and elimination clearing. Inspected the following retained
frames: the warning fits its top-left control in both languages and disappears
after local elimination. This is a focused core-warning fixture; it does not
certify complete observer HUD handoff or real mouse input.

- [Seat four, English](core-seat-four-en.png)
- [Seat four, Chinese](core-seat-four-zh.png)
- [Eliminated player, warning cleared](core-eliminated-clear.png)

Debug build passed with zero warnings/errors; production build passed with nine
existing CS0649 warnings and zero errors:
`.build-cache/battlefield-quality-core-seat-build.log` and
`.build-cache/battlefield-quality-core-seat-production.log`. Text architecture,
286-flag documentation, 138 unchanged previews and whitespace checks passed.
Audio routing uses gain 0.001 and does not replace listening acceptance.

## Local low-power audio

Added an original synthesized `power_low` cue, distinct from the existing core
warning and ready tone. Presentation state reads the local economy query and
tracks a sufficient-to-insufficient supply edge. A sustained outage sounds once;
renewed outages respect a 12-simulation-second interval. Restored supply cancels
pending playback. A saturated critical-voice pool retries when a voice becomes
available; muted/zero-volume events are consumed rather than replayed on unmute.
Opening/loading an already-underpowered world seeds a silent baseline. Pause
blocks observation until resume. Observers and replay playback receive no personal
power cue. World/view/session audio reset clears all tracking state. Priority 3
preempts heavy combat, matches core warnings, and remains below match results.
No simulation supply/demand rule, command or replay protocol changed.

The first diagnostic fixture failed because it had no consuming building: the
command core itself supplies 20 power, so destroying an extra power plant did not
create an outage. That invalid fixture log is retained as
`.build-cache/battlefield-quality-power-audio-initial-fixture.log`; it is not
production-failure evidence. The corrected fixture creates a factory (40 demand),
asserts an insufficient opening baseline, then adds/removes an 80-power plant.
It also gives the neighboring seat an actual load before testing foreign-power
isolation.

Corrected native `--audio-feedback-audit` exited 0 without engine errors:
`.build-cache/battlefield-quality-power-audio-native.log`, marker `POWER_AUDIO_OK`.
All six local seats passed silent baseline, real outage edges, other-seat isolation,
continuous-outage suppression, toggling cooldown, recovery cancellation,
pause/resume, mute/unmute, heavy-combat preemption, equal-priority saturation
retry and full-observer silence. The complete existing core/command/transport,
visibility, alliance-result and priority checks also passed. Routing gain is
0.001; final listening, perceived cue distinction and mix quality remain open.

Debug build passed with zero warnings/errors:
`.build-cache/battlefield-quality-power-audio-build.log`. Production code built
with nine existing CS0649 warnings and zero errors:
`.build-cache/battlefield-quality-power-audio-production.log` (only the excluded
diagnostic fixture changed afterward). Text architecture, flag index, 138 unchanged
map previews and whitespace checks passed. No visual acceptance is claimed for
this audio-only change.

## Original construction/combat score

Replaced the current 24-second industrial drone implementation with an original
16-bar score at 96 BPM (40 seconds). Construction carries D-minor/Bb/F/C harmony,
a sparse recurring bell motif and a second-half answer. The additive combat stem
uses a bass ostinato, kick/snare/hat, chord stabs and four-bar fills. Notes have
finite envelopes; tails crossing the loop end wrap into its beginning. Noise
seeds and score timing are presentation-only. Both buffers are generated before
either player starts, avoiding startup synthesis latency between musical stems.
Music still synthesizes once at setup, not per combat frame. No external
recordings, licensed samples or franchise melodies were used.

Each stereo 22,050 Hz PCM stem is 882,000 frames / 3,528,000 bytes. Two retained
streams total 7,056,000 PCM bytes, versus 4,233,600 for the previous two 24-second
loops (increase 2,822,400 bytes, about 2.69 MiB). This is PCM accounting, not a
process/GPU memory benchmark. Both stems normalize to a 0.4 signed-full-scale peak;
maximum authored music gains (.65/.6) retain at least 6 dB theoretical music-only
headroom. Effect voices are not included in this bound.

Native `--music-audit --capture-dir=.build-cache/battlefield-score-review` exited 0
with no engine errors: `.build-cache/battlefield-quality-score-native.log`.
The sampled playback-position difference was 0 seconds. Both stems peak at
13,106; RMS construction 2887.9, combat 1763.6. The maximum-gain combined review
peaks at 10,922. Master mute, independent music volume, warning ducking, visible
combat entry, pause fade, stereo stream setup and loop boundary checks passed.
The settings capture was inspected for readable, unclipped controls; diagnostic
field mutations are not evidence of real slider/input interaction.

Independent WAV inspection confirmed 40 seconds, stereo, 16-bit/22,050 Hz and
loop-boundary sample steps of 173/172 (construction), 0/0 (combat), and 112/112
(combined). Source and WAV hashes plus exact metrics are retained in
[score-review.json](score-review.json). Review WAVs remain local generated files:
`.build-cache/battlefield-score-review/ambient.wav`, `combat.wav`, `combined.wav`.
These are numerical/structural checks, not subjective approval of musical style,
headphone/speaker translation, long-session fatigue or the final effects mix.
The older music-review page is explicitly marked historical rather than reused
as evidence for this composition.

Debug build passed with zero warnings/errors; production build passed with nine
existing CS0649 warnings and zero errors:
`.build-cache/battlefield-quality-score-build.log` and
`.build-cache/battlefield-quality-score-production.log`. Architecture, 286-flag
documentation, all 138 unchanged previews and whitespace checks passed.

## Taller city buildings and office-garrison design follow-up

The explicit user follow-up prioritizes taller skylines, genuinely walkable gaps,
and selected windowed offices that can hold infantry and be destroyed by tanks.
[Office-garrison implementation contract](../../OFFICE_GARRISON_PLAN.md) records
capacity, ownership, entry/exit, firepower, collapse and compatibility work. The
gameplay additions remain pending; this batch completes only the first height pass.

Tower body height increased from 3.0 to 6.0 model units, the commercial body to
3.8, and silhouette variants use 1.15 height scale. Orthographic framing changed
to 10 units at Z=3, with matching logical size and projected ground anchor, so
footprints retain world scale. Blender regenerated all 128 frames and its source
library; the verifier passed transparent margins, dry/snow bounds, projection,
variant silhouettes and original-alpha CPU-mask provenance. The new mask contains
760,904 set bits. Bake log: `.build-cache/battlefield-quality-taller-buildings-bake.log`.

Native occlusion regression exited 0 without engine errors, covering maps 13/20/21,
zooms .4/.8/1.2/2.5, selection, hover, movement and hidden-enemy exclusion (48 PNGs).
Log: `.build-cache/battlefield-quality-taller-occlusion-native.log`. Inspected retained
captures [solid city](taller-city-solid.png) and
[selected unit behind tower](taller-city-selected.png) confirm taller skyline and
occluder fading. They also show the remaining dense plot placement, which has not
yet been fixed. Scripted input is not manual usability or focused-FPS evidence.

The initial sandboxed native launch exited 134; sandboxed editor/mask runs also
reported system log/certificate/socket restrictions. These are not clean native
acceptance runs. The subsequent authorized native regression and editor import
completed successfully. All 138 map previews were actually recaptured after the
height change before importing and recording new provenance.

## Connected pedestrian gaps — layout revision 2

New authored-atlas matches now use layout revision 2. Every retained city footprint
has a one-cell flat perimeter; subsequent trees/buildings cannot occupy it. Plots
whose perimeter is disconnected from the starting-road network are discarded.
Revision 1 remains available through explicit map selection for old saves and
snapshot-free historical replays. New atlas saves use version 8 and include
`AtlasLayoutRevision`; absent metadata defaults to 1. A new-layout hash marker is
conditional, leaving historical hashing unchanged. Combat-rule revision and tick
order were not changed.

`WorldAtlasAudit` independently floods all 33 final maps and checks every building
perimeter, strategic connectivity and minimum city density. On every map an actual
infantry unit traverses a sampled alley under normal simulation ticks. Version 8
round trips, historical snapshots with the layout field removed, historical rock
sets/hashes and rejection of unknown layout revisions passed. Existing atlas combat
replays and 180-second development checks also passed. Logs:
`.build-cache/battlefield-quality-pedestrian-integrated-audit.log` (exit 0) and
`.build-cache/battlefield-quality-pedestrian-self-test.log` (exit 0, `TESTS_OK 3501`).

The native 48-capture occlusion/selection/movement regression passed without engine
errors. Inspected [new city spacing](pedestrian-city-solid.png) and
[selected unit](pedestrian-city-selected.png) show the opened gaps and maintained
tower occlusion handling. These scripted interactions do not replace manual input
or performance acceptance. All 138 previews were recaptured, imported and recorded;
237-asset inventory, previews, 286-flag documentation and whitespace checks passed.

Debug and production builds passed. NuGet vulnerability-feed access was unavailable
(`NU1900`); production also has its nine existing CS0649 warnings. Text architecture
and Roslyn checks passed for 471 Debug / 290 production sources and nine rule fixtures.
Logs share `.build-cache/battlefield-quality-pedestrian-` prefix. Garrison actors,
entry/exit, occupant weapons, destructibility and their persistence remain pending.

## Office domain foundation (not yet a playable feature)

`OfficePlot` selects particular apartment/tower variants from layout 2 and derives
stable scenery IDs, 2/4/6 capacities and road-facing perimeter entrances. Historical
layouts and oil-storage-only maps yield no office targets. `OfficeGarrison` owns a
separate occupant collection: entering requires an eligible infantry/rocket unit at
the entrance and atomically removes that same unit from the supplied ground collection.
Capacity and ownership are enforced. Evacuation uses a simulation-supplied legal-exit
callback, preserving blocked occupants and deterministic ID order; nonlethal building
damage protects occupants, and collapse returns remaining casualties exactly once.

These aggregates are not yet instantiated by the running Simulation. Commands, Tick,
unit limits, fog/AI, save/replay adapters, firing, tank targeting and UI integration
remain required. The tests do not prove playable garrison support.

The first fixture incorrectly required offices on oil-storage-only maps; that assumption
was corrected. A second real-data check found the initial variant selection produced
only capacities 2/6 because variant and footprint generation are correlated. Selecting
variants 0/1/3 now supplies 2/4/6 on actual maps; the all-capacities assertion remains.
Failure evidence: `.build-cache/battlefield-quality-office-domain-tests.log` and
`office-capacity-diagnostic.log` with the same battlefield-quality prefix.

Final `--self-test --presence-only` exited 0, `TESTS_OK 1288`, without engine errors:
`.build-cache/battlefield-quality-office-domain-final.log`. This is the registered
office/domain, map and presence subset, not the complete regression suite. It checks
remote/foreign/vehicle/full entry rejection, missing-ground and duplicate prevention,
blocked/partial/final evacuation and one-time collapse casualties. Debug and production
builds passed; NuGet feed warning NU1900 remains and production also reports its nine
existing CS0649 warnings. Roslyn architecture passed 474 Debug / 292 production sources
and nine rule fixtures. Documentation, inventory/previews and whitespace checks passed.

## Office world, command and persistence integration

The office aggregates can now be instantiated by explicit
`Simulation(..., officeGarrisons: true)` on layout 2. Default openings remain disabled
until combat and UI integration are complete. `EnterOfficeCommand` plans movement
to the entrance, then the fixed-step simulation transfers the arrived soldier out
of the ground collection. `EvacuateOfficeCommand` returns the same IDs through legal
unoccupied perimeter cells. Garrison occupants count toward population and contribute
local vision; allied vision uses the existing sharing phase. Hidden ownership/fullness
is resolved on arrival rather than exposed by remote command rejection.

Save version 9 captures offices, deep-copied occupants and pending entry intents.
Validation checks the map-derived office roster, health/capacity/owner/identity and
normal unit state. Restore includes garrison IDs in the allocator. The world hash
includes the office state and pending intents, excluding the model-request bookkeeping
values deliberately rebased by restore. Typed ingress/egress commands are replayed
through the ordinary command gateway. Replacement orders, boarding transport and
death cancel pending entry; elimination removes occupants and leaves a neutral office.

Full `--self-test` exited 0 with `TESTS_OK 4463` and no engine errors:
`.build-cache/battlefield-quality-office-world-self-test.log`. New cases prove pending
entry save/continue, occupied roundtrip, snapshot isolation, unchanged population,
allocator uniqueness, blocked exits, duplicate-identity rejection, three cancellation
paths, and elimination. Classic replay and participant replays starting empty or already
occupied all matched their recorded hashes. Earlier focused subset passed 1301 checks.

Debug and production builds passed (NU1900 feed-access warning; production additionally
has the nine existing CS0649 warnings). Architecture checks passed 476 Debug / 294
production sources and nine fixtures. Locale validation exited 0 with six existing
stale-translation notices; the new office messages have Chinese translations. Source
navigation, 286 flags, asset/previews and whitespace checks passed. Logs share
`.build-cache/battlefield-quality-office-world-` prefix.

This is simulation/persistence evidence, not native UI acceptance. Window weapons,
tank targeting, collapse terrain invalidation, AI office tactics and player-facing
office selection/commands remain outstanding before default activation.

## Office combat revision 2 and passable rubble

Explicitly enabled office worlds now default to combat revision 2; missing revision
metadata restores revision 1 without firing, preserving the earlier office save/replay
behavior. Each occupant uses its own faction weapon, reload and target layer, applies
the provisional 1.25 damage multiplier and one-cell range bonus from a facing window.
Non-office obstacles still block surface fire. Tank/infantry/rocket commands address
office IDs separately from units; automatic fire targets hostile occupied offices and
never chooses neutral offices. Other siege/air/area weapons remain unimplemented.

Both ordinary units and occupants queue their volleys before direct damage and office
collapse are resolved. A same-tick duel proved tank and garrison can destroy each other.
Collapse removes exactly the office footprint from rocks (invalidating existing
count-based terrain/HPA caches), clears ingress/attack intents and returns dead crew
to the ordinary casualty roster. Restored rubble remains walkable; validation rejects
a destroyed office that retains its ghost collision. Attack intents are saved/hashed
and replayed; demolition replay matched 90 hashes over 2701 ticks.

Measured first-volley damage against the same tank type was 5/10/20 for 1/2/4 rifle
occupants. The 1400-HP test office collapsed at simulation time 69.399284. The attacking
tank had **100,000 HP to isolate demolition time**; this is not proof that a normal
tank survives or that balance is accepted. The first test's fixed 60-second limit was
too short for the six-seat office; it was replaced with a bound derived from HP,
structure damage and quantized reload plus movement allowance. Failure is retained in
`.build-cache/battlefield-quality-office-combat-subset.log`.

Full regression exited 0, `TESTS_OK 4481`, no engine errors:
`.build-cache/battlefield-quality-office-combat-self-test.log`. The earlier focused
subset passed 1325 checks. Debug/production builds passed (NU1900 feed warning;
production also retains nine existing CS0649 warnings). Roslyn checks passed 477
Debug / 295 production sources and nine rule fixtures.

Native `--building-state-render` now also captures four office states and checks that
drawing does not mutate the simulation. Final run exited 0 without engine errors:
`.build-cache/battlefield-quality-office-combat-native-final.log`. Inspected captures:
[volley](office-combat-volley.png), [damage tint](office-combat-damaged.png),
[rubble](office-combat-rubble.png). Initial regular rubble tiles were replaced with
irregular low fragments; damaged buildings darken with health. Muzzle-height/detail,
smoke/collapse animation, hidden-building memory and player-facing affordances still
need work. These captures do not certify real input or foreground performance.

All 138 previews were recaptured/imported before recording provenance; inventory,
previews, documentation/286 flags, locale and whitespace checks passed. Locale retains
the same six historical stale-key notices. Default openings remain office-disabled
pending UI, fog memory, AI tactics and broader weapon/balance coverage.


### Office reconnaissance memory and value queries (rules revision 3)

The opt-in office world now remembers each viewer's last observed owner, health and
permitted occupant count. Exact foreign counts remain unknown. A visible entrance
or footprint cell identifies the office; merely explored scenery without an
observation exposes no dynamic state. Read-only `IBattleQueries.Office` returns
immutable values and never updates observations or the world hash.

Hidden occupation, damage and collapse preserve old intelligence. Remote enter and
attack commands use that intelligence, and marching intents stay pending until the
unit can observe the target. Regression fixtures compare identical knowledge with
an intact versus already collapsed hidden building; both accept the same commands.
Actual-world pathfinding still uses existing collision rules; this phase does not
claim every terrain, route preview or minimap information channel is repaired.

Revision 3 snapshots preserve independent observation lists, a packed visibility
bitmap and the next refresh time. Loading between vision updates preserves the
hash and continued simulation rather than granting an extra vision refresh. The
validator rejects invalid counts, health, viewers, duplicate observations,
unexplored memories, cache dimensions, visibility outside exploration and invalid
refresh times. Revisions 1/2 omit the optional fields and retain their old hash
inputs and refresh behavior. Defaults still leave office garrisons disabled.

Validation of the final source:

- Full Godot self-test exited 0, **TESTS_OK 4513**, with no engine errors:
  `.build-cache/battlefield-quality-office-memory-self-test.log`.
- Debug build passed with the existing NU1900 vulnerability-feed warning:
  `.build-cache/battlefield-quality-office-memory-build.log`.
- Production build passed, zero errors, NU1900 plus nine existing CS0649 warnings:
  `.build-cache/battlefield-quality-office-memory-production.log`.
- Pure rules: **15 passed**; semantic architecture: **9 fixtures**, **477 Debug /
  295 production sources**. Logs use the same prefix with `-pure.log` and
  `-architecture.log`. The .NET CLI printed the existing CSSM environment notice.
- Text architecture, documentation / 286 flags and whitespace checks passed.

No presentation source or asset changed in this phase. Existing landscape drawing
still needs to consume the new query; UI, minimap and terrain memory, office
markers, real input, AI tactics and additional siege weapons remain unfinished.
These results are simulation/persistence evidence, not native visual acceptance.


### Office memory in landscape, minimap and decorative terrain

Landscape health tint and rubble now consume `IBattleQueries.Office` for the active
viewer. The renderer caches static plot IDs only; switching viewers cannot reuse
another seat's dynamic information. An observed footprint edge can reveal a
building even when its origin remains unexplored. Minimap collision colors use
remembered office state, including the unknown/intact fallback and full-observer
current rubble. The office index is cleared at battle transitions.

Decorative terrain retains original office foundations while physical collision
continues to use the simulation's live rock set. District streets, parking paint,
paving and natural detail therefore do not regenerate when an unseen office is
destroyed. This presentation-only terrain must not be used for navigation or
construction; actual collapsed footprints remain walkable.

The native `--camera-render-audit --building-state-render` fixture now also checks
four office-memory frames. It revealed an office, withdrew the scout, then occupied,
damaged and collapsed the office outside that viewer's sight. The battlefield
viewport pixel arrays were **exactly identical** across those hidden changes. A
returning scout revealed the rubble. The fixture also checks unchanged world hash
while drawing, remembered minimap state, full-observer rubble, real passable
collision, and unchanged street endpoints/paving vertices. Native process exited 0
without engine errors; marker: **OFFICE_MEMORY_RENDER_OK**. Log:
`.build-cache/battlefield-quality-office-memory-view-native.log`.

Inspected and retained native frames:
[remembered intact building](office-memory-remembered-intact.png),
[actual hidden collapse still shown as remembered building](office-memory-hidden-collapse.png),
[scouted rubble](office-memory-scouted-rubble.png).

Final full self-test exited 0 with **TESTS_OK 4513**, no engine errors. Debug and
production builds passed; Debug retains NU1900, production retains NU1900 plus nine
existing CS0649 warnings. Semantic architecture passed 9 fixtures and 477 Debug /
295 production sources. Logs use `.build-cache/battlefield-quality-office-memory-view-`
with `self-test.log`, `build.log`, `production.log` and `architecture.log` suffixes.

All **138** previews were genuinely recaptured, imported and then recorded. Their
PNG digests were unchanged, while the provenance now binds the updated renderer
sources. Capture/import processes exited 0 without engine errors. Asset inventory
(237 source assets), previews, text architecture, docs/286 flags and whitespace
checks passed. Unrelated generated UID files were moved back to the build cache.

This closes the tested landscape/minimap/decoration disclosure path; it is not a
claim that all office UI is finished. Selection, hover, occupancy markers,
enter/evacuate input, AI tactics, broad weapon support, natural matches and manual
input acceptance remain open. Default openings remain office-disabled.


### Office selection, capacity markers and player commands

`OfficeUI` now handles office picking and commands through value queries and the
command gateway. Body picking uses the original-alpha atlas mask in screen space
and respects foreground scenery. Static capacity flags distinguish eligible offices;
known ownership colors, health and occupant labels follow the active viewer's
intelligence. Selected-office entrances obscured by a taller neighbour fade that
foreground building. Unknown dynamic state is labelled unscouted; old intelligence
is labelled last seen. Exact foreign headcounts remain hidden.

Left-click selects an office in a separate ID domain. Rifle/rocket right-clicks
enter neutral/own offices; mixed ingress leaves vehicles outside. Tank right-clicks
and explicit attack intent attack offices. The owned-office sidebar offers an
Evacuate garrison button, disabled for empty/foreign/hidden offices, pause, observer
or finished states. Blocked soldiers stay inside. Switching to army, control group,
transport, production building or another world clears the office target. Shift
queueing is explicitly rejected without replacing current tasks; it is not yet
supported for office orders.

Native scripted input and captures passed: `OFFICE_UI_RENDER_OK`. The fixture uses
actual `_UnhandledInput` left/right press/release events, two camera zooms (0.8/1.2),
and the real evacuation button signal. It verifies entry removes the ground unit,
visible full offices reject excess soldiers, blocked/paused evacuation preserves
occupants, successful evacuation returns both soldiers, queued-office rejection
preserves the task, tank right-click causes actual damage, and army selection
clears stale office controls. Chinese/English sidebar bindings and read-only
world hashes are checked. The native process exited 0 without engine errors;
previous office combat and fog-pixel checks also still passed. Final log:
`.build-cache/battlefield-quality-office-ui-native-final.log`.

Inspected final frames: [neutral](office-ui-neutral.png),
[English occupied](office-ui-occupied-en.png),
[Chinese occupied](office-ui-occupied-zh.png), [full](office-ui-full.png),
[evacuated](office-ui-evacuated.png). These are authored native fixtures, not manual
OS mouse/trackpad input, natural games, balanced combat or foreground FPS proof.

Full self-test passed **4513 checks** before the final presentation-only foreground
fade/unknown-label refinement; final native audit and Debug/production builds cover
that refinement. Debug has one NU1900 warning; production has NU1900 plus nine
existing CS0649 warnings, zero errors. Semantic architecture passed **9 fixtures,
478 Debug / 296 production sources**; source index now lists **481 C# files**.
Logs: `.build-cache/battlefield-quality-office-ui-self-test.log`,
`-build-final.log`, `-production-final.log`, `-architecture.log` with that same
`battlefield-quality-office-ui` prefix.

Locale cleanup removed **13** unreachable retired-settings keys. The earlier
verifier output displayed only the first six, so prior references to “six stale
keys” were a truncated diagnostic, not the full count. Current locale validation
passes **1134 entries, zero pending literals**, but reports `glyphs=unchecked`
because fontTools is absent; do not treat its generic table-success wording as
font coverage evidence. The new Chinese office controls were visually inspected.
Locale log: `.build-cache/battlefield-quality-office-ui-locale.log`.

Normal openings remain office-disabled until AI tactics, other siege weapons and
balance are ready. This phase completes the first player command path in the
development world; it does not close the overall garrison or battlefield-quality
acceptance plan.


Final UI preview maintenance: 138 actual captures were regenerated after the last
renderer refinement, imported successfully, then recorded. PNG hashes remained
unchanged; source provenance was updated. Capture/import logs are
`.build-cache/battlefield-quality-office-ui-previews-final.log` and
`.build-cache/battlefield-quality-office-ui-import.log`; both processes exited 0.
Inventory/237 assets, previews, text architecture, docs/286 flags and whitespace
checks passed. The new OfficeUI UID is retained; 17 unrelated generated UIDs were
moved to the build cache.


### Office artillery and cruise missiles (office rules revision 4)

Artillery and Atlas now accept office targets. Their approach searches reachable
firing positions outside minimum range, preserves deployment time, and uses the
existing projectile list, travel times and interception phase. Ordinary artillery
lands after 1.2 seconds; Atlas after 3 seconds. Veil precision siege still deploys
and then delivers its direct single-target shot. Launch itself never subtracts
office health. Impact applies faction-specific structure damage to neutral or
hostile office footprints within the ordinary blast radius; allied occupied
buildings are excluded. Existing shell impacts also use this office damage path.
Warheads/radiation and other powers remain on their existing, not-yet-integrated
paths.

Office revision 4 has a separate world-hash marker and validated attacker roster.
Revision 3 still rejects these attackers and its projectiles do not acquire new
office damage. Projectile state already belongs to the snapshot/replay contract;
no second office-only projectile mechanism was introduced. Garrison projectile
impacts resolve in the existing shell phase, while direct volleys retain their
existing delayed-damage phase.

Final full regression exited 0 with **TESTS_OK 4536** and no engine errors:
`.build-cache/battlefield-quality-office-siege-self-test.log`. New coverage includes
minimum range, deployment, no damage at launch, actual impact damage, in-flight
validated save and deterministic continuation, precision artillery, missile
interception, allied blast protection, historical rules and a **900-tick / 31-hash**
office missile replay. The interception assertion passed with full office health,
260/30 power and a 4.5-range Aegis.

Two preliminary interception fixtures failed to observe interception while office
health stayed intact. They had placed the defense on the launcher's starting
entrance and did not separately assert a launch. The corrected fixture first
asserts the office order and launched missile, then places powered defensive test
objects with missile vision to isolate actual interception. This is not evidence
of legal construction placement or a natural defense layout. Failed logs are kept
as `battlefield-quality-office-siege-subset.log` and `-subset-final.log` in the build
cache; neither is counted as a pass.

Native office combat, fog memory and UI checks still passed, and the added
**OFFICE_SIEGE_RENDER_OK** captured artillery/Atlas flight and impact with unchanged
draw-time world hashes. Native process exited 0 without engine errors:
`.build-cache/battlefield-quality-office-siege-native.log`. Inspected examples:
[artillery flight](office-siege-Artillery-flight.png),
[artillery impact](office-siege-Artillery-impact.png),
[cruise flight](office-siege-Atlas-flight.png),
[cruise impact](office-siege-Atlas-impact.png). These verify the current projectile
presentation, not final explosion polish, real input or balanced army strength.

Debug/production builds passed with the known NU1900 warning; production also has
nine existing CS0649 warnings. Semantic architecture passed 9 fixtures and
478 Debug / 296 production sources. Logs use the same prefix with
`-build-final.log`, `-production.log`, `-architecture.log`. Text architecture,
documentation/286 flags and whitespace checks passed. All 138 previews were
actually recaptured and imported, then recorded; their current PNG digests were
updated in the 237-asset inventory, which now passes. Capture/import logs use
`-previews.log` and `-import.log` suffixes. Unrelated generated UIDs were moved to
the build cache.

Air attackers, naval/prism weapons, powers, AI garrison/siege choices, natural
combat balance and default-opening activation remain unfinished. The broad
battlefield-quality goal remains active.

### Office air attacks (office rules revision 5)

The development office feature now accepts Hornet, Marauder and Skyhammer attacks while rejecting Wisp, Kestrel and Lifter. Aircraft select in-bounds firing positions without ground path or ground-wall restrictions; visibility, minimum range, reload, allied ownership and active service still constrain firing. Skyhammer retains the original 1.6-second pass steering and returns to its mission goal for another run. Bastion window impacts reuse the queued fragmentation rule; Veil explicit office attacks reuse orbit movement. Revision 1–4 attacker eligibility remains unchanged, and revision 5 has its own hash marker and validated save roster. Ordinary matches still leave the office feature disabled.

Native command: `Godot --path . -- --camera-render-audit --building-state-render --capture-dir=.build-cache/office-air-review`. The native process exited 0 with `OFFICE_AIR_RENDER_OK`, and no engine errors. Four retained 1280×800 captures show three aircraft strikes and a later bomber pass; the fixture checks actual displacement, no repeated pass damage and unchanged simulation hashes during drawing. Images were individually inspected. This proves rendering integration, not final art quality: tall-building/aircraft height relationships and readable window impacts remain unfinished. Existing office combat, fog, UI and siege audits also ran in that process. These are scripted engine inputs, not manual mouse/trackpad acceptance.

- [Hornet strike](office-air-Hornet-strike.png)
- [Marauder strike](office-air-Marauder-strike.png)
- [Skyhammer strike](office-air-Skyhammer-strike.png)
- [Skyhammer pass](office-air-Skyhammer-pass.png)

Fixture corrections are preserved in temporary logs: the first air subset incorrectly expected a bomber inside minimum range to hit on the first tick; it now waits for a real first strike. The initial fragmentation fixture included unrelated friendly infantry fire. Infantry disable timers do not suppress their ordinary fire in the historical rules, so the isolated test gives ground participants a long weapon cooldown instead. No historical infantry behavior was changed to accommodate the fixture. Failed logs are not counted as passing evidence.

Build and static checks for this phase: Debug build 0 errors (one NU1900 vulnerability-feed warning); ExportRelease with diagnostics disabled 0 errors (NU1900 plus nine existing CS0649 warnings). Semantic architecture checks passed all nine fixtures and both 478-source Debug / 296-source Production compilations. PureRules passed 15 checks. Documentation, flag index, whitespace and asset inventory checks passed; all 138 existing preview captures still match their authored visual sources, so no preview recapture was needed for this simulation-only change.

Final full game self-test: `.build-cache/office-air-full-isolated.log`, exit 0, `TESTS_OK 4594`, no engine errors. New checks cover all three ground-attack aircraft across three factions, the air-only/unarmed exclusions, actual first-strike structure damage, air visual source, Veil orbit, three saved bomber passes and deterministic continuation, repeated bombing runs, ground-enclosed departure, disabled/service restrictions, isolated Bastion fragmentation, automatic hostile-office acquisition and allied protection. The 600-tick bombing replay matched 21 recorded hashes and one typed office attack command. The earlier subset passed 1433 checks before the additional fragmentation/automatic-target fixtures; final evidence is the complete 4594-check run.

### Office coastal bombardment (office rules revision 6)

Tidebreaker now accepts office attack commands. It enumerates in-range water firing positions and confirms a sea route before replacing its current mission. Its ordinary sea movement, surface line of fire, faction structure damage and reload remain in use. Offices without reachable offshore firing positions reject the command. Revision 1–5 still reject naval office attackers; versioned save validation and a separate `office-naval-v6` hash marker cover the new behavior. This is development-only while remaining weapon families, AI, balance and final visual work continue.

The fixture uses unmodified authored water and offices on map 21, searches for an office attack that the actual command accepts, and starts the frigate beyond weapon range. Three faction checks verify displacement, water occupancy on every simulated tick, first-hit structure damage, weapon range and save/restore continuation. An inland office rejects the command while preserving the prior naval mission. The 600-tick coastal replay matched 20 hashes and one typed attack command. Subset: `.build-cache/office-naval-subset.log`, exit 0, `TESTS_OK 1459`.

Native command: `Godot --path . -- --camera-render-audit --building-state-render --capture-dir=.build-cache/office-naval-review`. Exit 0, `OFFICE_NAVAL_RENDER_OK`, no engine errors. Both 1280×800 captures were inspected: the ship approaches along existing water and changes position before the office takes damage. Drawing leaves the world hash unchanged. Previous office combat, fog, UI, siege and air audits also pass in the same process. These captures establish integration; muzzle/window impact clarity and final combat effects remain unfinished.

- [Coastal approach](office-naval-approach.png)
- [Coastal first strike](office-naval-strike.png)

Debug and ExportRelease builds passed with 0 errors (one NU1900 warning in Debug; NU1900 and nine existing CS0649 warnings in production). Semantic architecture passed nine fixtures and both Debug / Production source boundaries. Documentation, 286-flag index, whitespace, 237-asset inventory and existing 138-preview hashes pass; this simulation change does not require regenerating map previews.

Final full game self-test: `.build-cache/office-naval-full.log`, exit 0, `TESTS_OK 4614`, no engine errors. This includes the new coastal checks and all existing air, siege, garrison, fog, save/replay and historical rule tests. The natural coast fixture and native images do not replace fleet balance, manual play or long-duration performance acceptance.

### Office prism wind-up and links (office rules revision 7)

Prism tanks now charge for 0.85 seconds before explicit office attacks or automatic hostile-garrison attacks. The existing charge and target fields persist a separate office target namespace (`-(officeId + 1)`); validation permits it only for revision 7 prism units referencing a registered office. New movement orders, loss of the visible firing position or target replacement clear the office charge. Reload prevents immediate repeat damage. Revision 1–6 retain the prior attacker roster and prism link rules.

Office-primary and ordinary-unit-primary beams share a two-link budget across nearby visible hostile units and occupied offices, at half of the corresponding unit/structure damage. Distance, category and stable ID resolve ties. Neutral scenery and allied garrisons are not incidental link targets. The new checks verify partial-charge save/restore and continued hashes, no early damage, discharge/reload, movement cancellation, automatic acquisition, exactly two half-damage links with friendly exclusion, reverse unit-to-office linking, historical exclusion and a 300-tick replay (10 hashes, one typed office command).

Two preliminary link fixtures failed because mobile targets spread during charging and some lost clear lines to the impact; those logs are not counted as passing. The final tie/budget fixture uses coincident stationary power plants, with target selection checked immediately before firing. This isolates link budget and ID tie-breaking; it does not represent legal building placement or natural combat balance. The reverse link check still uses an ordinary mobile primary target and an actual occupied office.

Native command: `Godot --path . -- --camera-render-audit --building-state-render --capture-dir=.build-cache/office-prism-review`. The process exited 0 with `OFFICE_PRISM_RENDER_OK`, no engine errors, and the existing office combat/fog/UI/siege/air/naval audits also passed. Two 1280×800 captures were inspected; wind-up has no office damage, the later beam has real damage, and rendering preserves the simulation hash. The visual remains preliminary: the beam and impact sit near the building base, and window-height alignment and impact readability still need refinement. This is not manual operation or final visual acceptance.

- [Prism charge](office-prism-charge.png)
- [Prism beam](office-prism-beam.png)

Debug and diagnostics-disabled production builds passed with 0 errors (Debug one NU1900 warning; production NU1900 plus nine existing CS0649 warnings). Semantic architecture passed nine fixtures and both 478-source Debug / 296-source Production checks. Existing map preview sources remain unchanged; all 138 preview hashes still validate.

Final full game self-test: `.build-cache/office-prism-full.log`, exit 0, `TESTS_OK 4628`, no engine errors. Documentation, flag index, architecture text checks, asset inventory and whitespace checks also pass. The development feature remains disabled in ordinary matches pending special powers, defensive weapon coverage, AI, balance and final visual/manual acceptance.

### Office area powers and protection (office rules revision 8)

Warhead blasts now damage offices, including friendly offices, using the existing 600–120 radial falloff measured to the footprint. Storm pulses use 60 structure damage on neutral offices and hostile garrisons, preserving allied occupied offices. Every office damage source now checks an active field belonging to the garrison owner and covering the building centre. Removing the field restores damage. Ground radiation neither erodes intact buildings nor reaches their sheltered occupants; collapse retains the existing occupant casualty rule. Chrono still operates only on the ground unit roster and requires terrain for arrival.

Warhead, storm and field commands accept a currently revealed office footprint directly, without requiring its centre cell to be visible through its own walls. Hidden offices remain invalid new targets. The change is gated at office revision 8, with historical revision 1–7 behavior retained. Other faction suppression/EMP effects, defensive towers, AI, balance and final visual acceptance remain open; ordinary matches still do not enable offices by default.

Checks cover centre blast damage for both owners, fielded blast/direct fire, real field command on an office footprint, protected save/restore continuation, restored damage after field removal, hostile/allied storm pulses, radiation shelter, old-revision immunity and a real typed warhead launch directly at an office centre. The 360-tick launch/flight/impact/radiation replay matched 12 hashes and one command. Initial subset before the footprint command extension: exit 0, `TESTS_OK 1485`. The protected direct-fire fixture gives the test tank extra HP to isolate field behavior, not to represent natural combat balance.

Native command: `Godot --path . -- --camera-render-audit --building-state-render --capture-dir=.build-cache/office-powers-review`. Exit 0 and `OFFICE_POWERS_RENDER_OK`; all earlier office native audits also pass. Both 1280×800 captures were individually inspected: the occupied tower shows 1400/1400 HP under a field and 800/1400 after an unprotected centre blast. Rendering does not change the world hash. Field/blast/radiation visuals are existing prototype effects and need later visual refinement. The native fixture installs a field and invokes impact directly to isolate the before/after state; command authorization, flight and replay are exercised by the simulation tests, not this capture.

- [Protected office blast](office-powers-protected.png)
- [Unprotected office blast](office-powers-damaged.png)

Final Debug and ExportRelease builds passed with 0 errors (one NU1900 warning in Debug; NU1900 and nine existing CS0649 warnings in production). Semantic architecture passed nine fixtures and both Debug/Production boundaries. Documentation, 286-flag index, whitespace, 237 source assets and 138 preview hashes validate; no map preview regeneration was needed.

Final full game regression: `.build-cache/office-powers-full.log`, exit 0, `TESTS_OK 4641`; no engine errors in full regression or native captures. This completes the area-damage/field integration slice, not the remaining faction effects, defensive weapon coverage, AI, natural balance or final visual acceptance.

### Garrison signal recovery (office rules revision 9)

The garrison weapon loop previously tested suppression at each infantry unit's retained doorway position. Revision 9 evaluates support coverage at the office centre instead and does not carry a ground-impact artillery pulse into sheltered garrison fire. Ground units still use their actual position and original pulse rules. Existing support records determine the half/quarter recovery rate, enemy ownership, source power/disable state, activation and expiry; no additional timer is stored. Evacuated units immediately return to ground recovery rules. Resonance support and signal-storm commands accept currently revealed office footprints at revision 9; older revisions preserve their prior target legality and doorway geometry.

Checks compare actual cooldown reduction for ordinary suppression and a signal storm, save/restore continuation, source disable, centre-versus-doorway boundary geometry in revisions 8 and 9, ordinary evacuation, recovery after leaving the field, friendly exclusion, telegraph delay and a typed support replay across activation and expiry. The signal-storm rate fixture installs a support record directly to isolate its multiplier; the replay uses the regular support command. The first command fixture correctly failed the normal initial 90-second support cooldown; the final fixture explicitly makes support ready before testing office target acceptance. This does not change the production cooldown rule. The failed log is not passing evidence.

This phase changes simulation and command validation, not rendering. It has no new native image acceptance and does not claim a dedicated garrison suppression indicator is complete. Veil EMP, defensive towers, AI, natural balance and final presentation remain open.

Final full regression: `.build-cache/office-signal-full-final.log`, exit 0, `TESTS_OK 4657`, no engine errors. The 360-tick support replay matched 12 hashes and one command. Debug and diagnostics-disabled production builds passed with 0 errors (one NU1900 warning in Debug; NU1900 plus nine existing CS0649 warnings in production). Semantic architecture passed nine fixtures and both 478-source Debug / 296-source Production boundaries. Documentation, flag index, whitespace and asset inventory pass, including the existing 138 map-preview hashes. This remains development-only until the remaining integration and acceptance work is complete.

### Office EMP timer and observed status (office rules revision 10)

Veil support now accepts visible office targets and disables hostile occupied offices for ten seconds after its existing 2.5-second telegraph. The timer belongs to the building: cooldown recovery continues but occupant fire is blocked; evacuation is allowed, departing infantry does not carry the building timer, and re-entry cannot reset it. Unoccupied neutral offices are not newly acquired as hostile EMP targets. Existing building timers persist if a garrison leaves or changes.

Snapshots, office hashes and observed-memory records carry an optional expiry only for revision 10. The persistence boundary rejects absent, negative, nonfinite and implausibly future timers. Historical revisions omit the new fields and retain their prior behavior. Visible queries expose the actual expiry; hidden queries retain the last observed value. The English/Chinese selection panel shows `EMP` / `电磁干扰` while the known effect remains active. No enemy occupant count is revealed.

The subset exited 0 with `TESTS_OK 1521`, covering telegraph timing, ten-second activation, actual fire suppression and resumption, in-effect save/restore continuation, rejected timers, evacuation and re-entry, hidden-state query isolation, revision-nine immunity/field omission and a 450-tick typed support replay. The naval history fixture is now explicitly pinned to revision 6 so its deliberate downgrade-to-revision-5 check does not accidentally carry future revision fields.

Native command: `Godot --path . -- --camera-render-audit --building-state-render --capture-dir=.build-cache/office-emp-review`. Exit 0, `OFFICE_EMP_RENDER_OK`, with all prior office native audits also passing. Both 1280×800 captures were individually inspected: the selected hostile office shows the localized EMP label beside HP and does not expose occupant count. The fixture invokes the actual support command and waits for activation, then checks that drawing preserves the world hash. This is scripted native UI evidence, not manual mouse/trackpad acceptance or final interference art. A durable casualty target in the simulation fixture uses elevated HP to isolate firing behavior rather than balance.

- [English EMP status](office-emp-en.png)
- [Chinese EMP status](office-emp-zh.png)

Debug and ExportRelease builds passed with 0 errors (Debug one NU1900 warning; production NU1900 and nine existing CS0649 warnings). Semantic architecture passed nine fixtures and both 478-source Debug / 296-source Production boundaries. Localization reports 1135 entries with no pending/stale keys; fontTools is unavailable, so automated glyph coverage remains unchecked. The new Chinese label was visually inspected in the native capture. Existing 138 preview hashes remain valid without recapture.

Final full regression: `.build-cache/office-emp-full.log`, exit 0, `TESTS_OK 4676`, no engine errors in full regression or native audit. Documentation, flag index, whitespace and asset inventory checks pass. Office features remain disabled in ordinary matches pending defensive weapon coverage, AI, balance and final presentation/manual acceptance.

### Defensive tower office attacks (office rules revision 11)

Defense turrets and Photon arrays now accept in-range visible office commands and automatically acquire hostile garrisons when their ordinary unit-target path has no target. Tower commands hold position; out-of-range targets are rejected without a movement mission. Sentinel and Aegis remain air/missile-only. The selected-office command adapter now includes eligible selected defensive buildings alongside mobile units.

Turrets retain the existing low-power reload penalty. Photon arrays require full power and one second of charge, with no premature beam/visual-shot event. Ordinary-unit and office Photon volleys share the same maximum two helpers, 50% bonus per helper and helper cooldown consumption. The existing charge/target fields save office focus separately; revision 11 includes tower focus/charge in the world hash. Older office revisions retain their previous targeting and hash behavior.

Subset: `.build-cache/office-defense-subset.log`, exit 0, `TESTS_OK 1543`. Checks cover explicit/automatic attacks, immobility, out-of-range rejection, disabled towers, anti-air/anti-missile exclusions, charge save/restore continuation, a double-strength two-helper volley, low-power Photon blocking, low-power turret reload and revision-ten exclusion. The 300-tick typed Photon-office replay matched. Weapon fixtures spawn towers directly at the office entrance; helper towers coincide to isolate shared firing behavior. These are not legal-placement or natural-balance demonstrations.

Native command: `Godot --path . -- --camera-render-audit --building-state-render --capture-dir=.build-cache/office-defense-review`. Exit 0 and `OFFICE_DEFENSE_RENDER_OK`; previous office audits also pass. The native fixture selects the tower, calls the office-order input adapter, verifies the recorded intent, waits for actual damage, verifies the tower never moved and checks drawing leaves the hash unchanged. This does not exercise the entire OS mouse event/picking path. Both 1280×800 captures were inspected: turret and Photon array fire toward the office and HP changes. Window-height alignment and impact readability remain visual follow-up work.

- [Defense turret strike](office-defense-Turret.png)
- [Photon array strike](office-defense-PhotonArray.png)

Debug and ExportRelease builds passed with 0 errors (Debug one NU1900 warning; production NU1900 and nine existing CS0649 warnings). Semantic architecture passed nine fixtures and both 478-source Debug / 296-source Production boundaries. Existing 138 map-preview hashes remain valid; no recapture was needed.

Final full regression: `.build-cache/office-defense-full.log`, exit 0, `TESTS_OK 4698`; no engine errors in full regression or native audit. The 300-tick tower replay matched 10 hashes and one command. Documentation, flag index, whitespace and asset inventory pass. Defensive weapon integration is complete for the current roster, while AI, natural balance, default enablement and final visual/manual acceptance remain open.


## Local computer office missions — 2026-09-26 (office revision 12)

The existing director now assigns visible nearby office garrisons, reserves inbound capacity, preserves a mobile infantry budget, evacuates its own crew from badly damaged buildings through safe legal exits, and assigns up to two heavy ground weapons to nearby visible hostile garrisons. Player/model missions retain ownership. Autonomous office orders use local-rule ownership and do not emit duplicate external replay entries. Completed missions return to the standing-order pool. Office revisions 1–11 retain their prior director behavior.

Subset `.build-cache/office-computer-subset.log` exited 0 with `TESTS_OK 1560`. New checks exercise actual ingress, shared manual/AI occupancy, selective evacuation, manual and model priority, hidden-office exclusion, inbound reservation, save/restore continuation, actual computer-directed tank damage, mission release and historical revision exclusion. The hybrid-enabled 300-tick replay matched 10 hashes with zero external entries. Fixtures place troops directly at the entrance to isolate command ownership and state transitions; they do not prove natural path selection, dangerous-exit behavior, multi-seat balance or native interaction quality.

Debug and ExportRelease builds passed with 0 errors: Debug has two NU1900 restore/audit warnings; production has those plus nine existing CS0649 warnings. Semantic architecture passes nine rule fixtures and both 479-source Debug / 297-source Production boundaries. No rendering or asset changes were made in this phase, and prior native captures are not presented as AI acceptance evidence. Model-office observations/candidates, natural matches, default enablement and final visual/manual acceptance remain outstanding.

Final full regression: `.build-cache/office-computer-full.log` exited 0 with `TESTS_OK 4715`; neither the full nor subset log contains engine errors, failures or exceptions. Documentation, flag index, text architecture and whitespace checks pass. This completes the initial local-rule office mission integration, not the broader AI/model, natural-match or product acceptance scope.


## External-agent office observations and commands — 2026-09-26

AgentSession now reports known offices with explicit visibility, remembered health/ownership/EMP state, own inbound counts and own indoor crew identities/revisions. Foreign crew identity and count stay private. Visible hostile garrisons and visible enemies near own offices participate in urgent-threat detection. Hidden damage cannot change observation payloads or the decision-state key.

Direct external-agent seats receive bounded entry, evacuation and attack candidates. Entry capacity accounts for inbound troops; only nearby reachable infantry are offered. Attack candidates use the existing versioned weapon roster and require visible hostile ownership at application. Entry/attack revalidate each unit revision and skip changed units. Whole-office evacuation rejects any changed crew membership or revision, including replacement at the same headcount. Commands pass through IBattleCommands and reuse the existing typed replay entries. RuleBaseline seats continue to expose only high-level strategy; their local director handles office missions.

Initial subset `.build-cache/office-agent-subset.log` exited 0 with `TESTS_OK 1574`. Two subsequent checks add crew replacement and neutral-to-hostile capture during request latency. The final full run includes both; see the final result below. The external-agent 120-tick replay matches five hashes and three inputs (two entry orders, one evacuation). These are locally selected candidates, not claims that a live Jev/Laya service selected good tactics. Fixtures place infantry at the door and do not prove natural-map positioning, multi-seat balance or visual/input quality.

Debug and ExportRelease builds pass with zero errors; Debug reports two NU1900 network audit warnings, production those plus nine existing CS0649 warnings. Semantic architecture passes nine fixtures and 480-source Debug / 298-source Production boundaries. No visual resources or rendering code changed. Broader natural matches, balance, default activation, performance and final presentation acceptance remain incomplete.

Final full regression: `.build-cache/office-agent-full.log` exited 0 with `TESTS_OK 4731`; full and subset logs contain no engine errors, failures or exceptions. Documentation, flag-index, text architecture and whitespace checks pass. All sixteen new office-agent checks are included in this full run.


## Ordinary-health office playtests, window vision and precise ingress — 2026-09-26

[Detailed conditions, results, versioned JSON and limitations](office-playtest-2026-09-26.md). Thirty controlled three-tank engagements and six normal-opening match samples exposed self-occluded office sight and area-rally early settling at office doors. Revisions 13/14 fix those separately while preserving history. The final six-seat sample observed 22 actual indoor soldiers and no entry task spanning consecutive 60-second samples. Two- and four-seat samples never scouted any office; this is an outstanding layout/route coverage issue, not a passed garrison match. Several samples remain unfinished at the 900 simulated-second cutoff.

Final regression exits 0 with `TESTS_OK 4745`; Debug/ExportRelease builds and semantic architecture pass. Raw results and exact scope are in the linked report. No native frame-pacing, human-input or final-art acceptance is claimed by this headless work.


## Full-garrison counter samples — 2026-09-26

[Conditions, 24 results and limits](office-counter-playtest-2026-09-26.md) with [raw JSON](office-counter-playtest-r14.json). Normal-health artillery, Atlas missiles, Hornet drones and Skyhammer aircraft all completed actual demolition against six infantry or rockets across the three factions. No scenario reached the 180 simulated-second cutoff. No health/damage/range change was made; the defense has no air or missile support, so these results do not prove combined-arms or cost balance.

Correct command: `Godot --headless --path . -- --office-counter-playtest`. `.build-cache/office-counter-playtest.log` exits 0 with `OFFICE_PLAYTEST_COMPLETE results=24`, no engine error/failure/exception. Debug and incremental ExportRelease builds pass with 0 errors and two NU1900 network-audit warnings. Semantic architecture passes nine fixtures and Debug 481 / Production 298 source boundaries. Documentation, 288-flag index, text architecture and whitespace checks pass. This diagnostic-only extension does not supersede the prior 4745-check complete regression for the unchanged production rules.

Roadside coverage now has a concrete cause to address: current scenery origins/footprints are excluded within roughly 9/8 cells of main-road centers, beyond ordinary infantry's 5.5-cell sight. A versioned limited roadside-office layout, preview refresh and natural-match recheck remain to implement. Default office activation and final native/manual/visual acceptance remain incomplete.

- [路边布局 3 实测](office-roadside-layout3-2026-09-26.md)：正常开局的发现/进驻/摧毁与当前预览验证；不代替真人输入或最终平衡验收。

- [普通开局默认驻军](office-default-opening-2026-09-26.md)：真实大厅入口与当前存档验证，保留城市外观截图；不代替操作系统鼠标验收。

- [驻军窗口射击](office-window-fire-2026-09-26.md)：真实事件的窗户落点、背面遮挡与原生截图；明确区分人工构造射击夹具和自然战斗。

- [驻军楼外观与损坏阶段](office-facade-2026-09-26.md)：五阶段真实渲染与迷雾保护，不替代自然对局平衡或真人操作。

- [驻军系统鼠标操作](office-system-input-2026-09-26.md)：实际系统左右键、滚动、两种窗口尺寸下的进入/撤离与拆楼，证据为本任务的 Computer Use 截图。

- [当前城市密集性能采样](office-city-stress-2026-09-26.md)：四方 256 单位、1800 帧、焦点完整；平均 35.37 ms，未达到稳定 30 FPS，仍需优化和重复对比。

- [小地图批量优化](minimap-batch-2026-09-26.md)：相同四方场景小地图 3.26→0.33 ms，逐格情报一致性与原生审计通过；整体长帧尚未达标。

- [模拟选敌与避让优化](simulation-costs-2026-09-26.md)：完整自检 4982 项通过，四方模拟步 15.97→9.45 ms，世界哈希一致；补六方 384 单位混合采样，严格性能目标仍未达标。

- [六方选敌 A/B/B/A 对照](target-filter-abba-2026-09-26.md)：选敌均值约 8.66→4.98 ms/步，四轮世界哈希一致；4982 项回归通过，严格帧率目标仍需验证。

- [驻军楼压力场景](office-stress-fixture-2026-09-26.md)：2/4/6 人满员、三档伤损、逐楼射击和兵力守恒；无头检查与引擎截图已取得，锁屏导致前台性能样本作废。

- [景观资源包隔离加载](landscape-export-2026-09-26.md)：实际 macOS 预设 PCK 在空白项目加载 JSON、图集和遮挡掩码通过；不代表完整应用或 Windows 运行验收。

- [空间选敌 CPU 对照](target-buckets-2026-09-26.md)：4984 项回归通过；相同索引维护下切换全扫描/空间查询，六方两档负载平均 CPU 成本约降 20%，世界哈希相同；不代表实际帧率达标。

- [中英文驻军手册](office-manual-2026-09-26.md)：实际引擎双语、字形、分页与截图通过；补齐进驻、撤离、伤害和倒塌说明，更新随包游玩文档。

- [本地应用候选包](local-review-package-2026-09-26.md)：隔离导出，包内 4984 项回归、双语与建筑/驻军渲染通过；ZIP 解压字节一致、正常退出通过，保留强制早退警告与平台限制。

- [20 分钟六方后台耐久](office-endurance-2026-09-26.md)：384 人与 12 驻军保持完整，持续交火、退出无警告，采样内存未持续上涨；全程锁屏且有并行开发负载，不作为帧率或自然对局验收。

- [满员驻军跨会话生命周期](office-transitions-2026-09-26.md)：补满员受损楼的十轮新局/读档/回放/菜单检查，修复悬停 ID 延迟清理；29 个退休世界显式 GC 后释放，已有评审 ZIP 尚未包含该修复。

## 城市过街标线（2026-09-26）

[实现与原生验收](city-crossings-2026-09-26.md)：33 张图检查通过，32 张图共 360 处路口标线；隐藏办公楼变化不改变路面几何或战场像素。完整环境美术与前台性能仍未全部验收。

## 驻军容量与楼体轮廓（2026-09-26）

[实现与原生验收](office-scale-2026-09-26.md)：可驻军楼按 2/4/6 人选用低楼、中楼、高楼，33 图高度关系、窗口/迷雾渲染与 4,984 项规则自检通过。

## 可选雨景（2026-09-26）

[实现、失败修正与验收边界](rain-2026-09-26.md)：三张沿海城市图可选雨线、水面落点和已探索道路湿润层；默认关闭，支持减少动态。已通过未知区域像素及驻军侦察记忆检查，前台性能和自然交战可读性仍未认证。

## 可选夜景基础（2026-09-26）

[实现、原生对照与剩余验证](night-2026-09-26.md)：三张沿海城市图接入冷色环境、暖窗和前院灯，默认关闭、与雨景互斥；未知灯光和办公楼侦察记忆检查通过，最终美术及前台性能未认证。

## Night unit lighting follow-up

[2026-09-26: six unit body paths across three factions](night-units-2026-09-26.md) records fixed-state day/night render checks and their limits.

## Office mobile reserve follow-up

[2026-09-26: rebalance AI garrisons after infantry losses](office-mobile-reserve-2026-09-26.md) records the reproduced bug, six regressions and a fresh 36-scenario combat matrix.

## Office evacuation threat follow-up

[2026-09-26: avoid visible hostile window fire during automatic evacuation](office-exit-threats-2026-09-26.md) records an actual-fire regression and preserves hidden crew information.

## Long matches and dynamic route repair

[2026-09-26: longer natural matches expose a reached-waypoint deadlock](office-long-paths-2026-09-26.md) records motion candidates, the dynamic building obstruction fix and movement/queue contracts.

## Current playable candidate v2

[2026-09-26: current macOS local test package](local-review-v2-2026-09-26.md) includes weather, office improvements and route fixes; the exported app passed 5,008 checks, with archive/extracted identity and normal exit verified.

## Post-package recovery fix

[2026-09-26: repaired units release crowded home retreat routes](recovery-traffic-2026-09-26.md) records the failed-before regression, safety boundaries and natural match comparison. This source change is newer than the v2 ZIP.

[2026-09-26: replan when crowd displacement leaves a blocked wall approach](displaced-corner-2026-09-26.md) includes preserved live scenes and distinguishes static corner blockage from vehicle traffic.

[2026-09-26: bound automatic office assignments by walking distance](office-route-budget-2026-09-26.md) records a long detour behind an entry-duration warning and preserves manual orders.

[2026-09-26: queued redirection and hold cancellation](path-replacement-2026-09-26.md) fixes old routes surviving new goals and dormant paths being created for stationary units.

## Full visual completion audit

[2026-09-26: current day/night screenshots and remaining work by package](visual-completion-audit-2026-09-26.md) confirms visible ground patch boundaries, distinguishes implemented asset counts from visual acceptance, and sets the next rendering work.
