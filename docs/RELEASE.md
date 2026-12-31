# Release gate — Orbifract 1.0

This is a 1.0 release objective, not a relabeling of the prototype. Completion requires evidence for every gate. The 2026-12-26 request authorizes a public GitHub source release and macOS and Windows previews; it supersedes the earlier Windows deferral for this preview. Steam distribution remains part of the intended 1.0 scope. Local packaging alone does not close those gates.

## Orbifract 0.21.0 public preview preparation

The owner requested public GitHub source and separate macOS and Windows preview downloads on 2026-12-26. The public title changes from Orbiraze／诸星裂境 to Orbifract／星环裂境; the old name remains in historical reports and data migration. The [name screen](GAME_NAME_REVIEW_2026-12-26.md) is preliminary. GPL-3.0-only continues to cover project code, with the existing separate content terms.

The macOS candidate must be rebuilt from the committed rename, checked outside the repository and described as an Apple silicon preview with ad-hoc signing and no notarization. The Windows cross-export and archive checks on macOS establish structure only; native Windows launch, import, UI and game checks must be recorded on Windows before calling that package Windows-verified. Neither preview closes the 1.0 gates below.

## Distributing builds of the GPL-licensed code

For versions covered by GPL-3.0-only, distribute the license and applicable dependency notices with the build. When offering a binary download, provide its complete corresponding source, including the scripts used to build and install it, with equivalent access from the same place under GPLv3 section 6(d). Identify the exact source revision for each build. Independently check the rights to the content included in the package. See the [code license](../LICENSE) and [asset notices](../THIRD_PARTY.md).

## macOS waterfront previews 0.18.0 through 0.20.0 — 2026-12-08

The three local arm64 archives were exported from the clean source commits below on an Apple M6 running macOS 27.2. Each extracted package passed SHA-256, ZIP CRC, ad-hoc signature and runtime checks, 7,169 self-test assertions, all 168 map/faction training cases and naval training.

| Preview | Source | ZIP SHA-256 |
|---|---|---|
| 0.18.0 | `daeccf5` | `b9f1f8b0ba71265dbad5c1a1d4227ba17dc81f3a5ed2f835a0d50acdece3b456` |
| 0.19.0 | `fe0d0cc` | `e11e84e3bc65a2c1a8750cc505adbd02be2b1ae5ad62410153c6d739b994a093` |
| 0.20.0 | `daab9d7` | `0d2bd442f3505411fc0a90f9c0114387d44912ca3df719c26d36123616e6ca46` |

The extracted 0.18 game drove a tank through the market junction and sailed a gunboat along the quay. The 0.19 game box-selected two obscured tanks, delivered 480 mining credits and verified all 30 replay checkpoints. The 0.20 game repeated both original-map trips. Its native editor imported, saved, reopened and played the six-player RA2 low bridge and the YR high bridge from the original external fixtures. In both games a tank crossed the deck and a boat passed underneath.

[Matched views, recorded combat, native 4K timings and map coordinates](playtests/waterfront/README.md) · [0.18 notes](RELEASE_NOTES_0.18.0.md) · [0.19 notes](RELEASE_NOTES_0.19.0.md) · [0.20 notes](RELEASE_NOTES_0.20.0.md)

The 4K replay comparison met the relative frame-time and file-texture budgets. The new-build mean P95 was 16.741 ms against the 16.67 ms target. At default zoom the player recognized the vehicle lane and quay, and reported that the foreground buildings hid the market entrance. [0.20.1 addresses the entrance](RELEASE_NOTES_0.20.1.md). The reference images remain an art direction target. These packages cover Apple silicon local playtesting.

## macOS preview 0.17.0 — 2026-12-07

The campaign tab can author escort objectives and pick areas for triggers and reinforcements. It shows the relevant
fields for each selected condition and action, using the same editing principle as EA's remastered mission editor.
[Release notes](RELEASE_NOTES_0.17.0.md) ·
[EA trigger editor, f1f0d42](https://github.com/electronicarts/CnC_Remastered_Collection/blob/f1f0d42bc2dcd06d5d1df943c6150ab34bf307ae/CnCTDRAMapEditor/Dialogs/TriggersDialog.cs)

The Apple silicon package came from clean source at `877b7ac`. Its ZIP SHA-256 is
`df99a39d29287febfdd666969fbe49d4f5bf2012a4720a32fadef1911cb9ebcc`.
The package passed 7,169 exported self-tests. The independently extracted package passed checksum and CRC checks.
Its ad-hoc signature verified before and after the native campaign editor audit, and its replay verifier matched
all 34 world hashes of the regression fixture stored in the repository. The full public distribution gates remain
outside this preview.

The native editor exported the original *Supply Run at Elm Crossing* mission and loaded it back with the same
trigger settings. The bridge checkpoint spawned two infantry. Saving there and loading preserved their IDs,
the separate timer fired after the load, and the cargo reached the delivery area without another reinforcement
wave. The recorded victory took 990 ticks and included two movement commands. The normal map-editor audit also
passed, including import and native 720p layout. [Authored mission, map and replay](../tests/fixtures/campaign-editor/elm-crossing/README.md)

### Extended Apple silicon regression sweep

This follow-up ran on Godot 4.7.2 .NET against source commit `5cb4095` and the 0.17.0 archive identified above.
Source and archive self-tests each passed 7,169 assertions. Debug and ExportRelease built successfully with
4 and 10 warnings respectively. Architecture, documentation, asset inventory, localisation, pure-rules and
Python tool checks passed. All four local preview archives from 0.14.0 through 0.17.0 passed ZIP checksum,
CRC, arm64 and ad-hoc signature checks. The executables verified their corresponding replay fixtures at
587, 21, 21 and 34 world-hash checkpoints respectively, with 0.15.0 and 0.16.0 sharing the convoy fixture.

| Check | Result |
| --- | --- |
| Red Alert 2 and Yuri’s Revenge map import | All six fixtures passed. The high-bridge match ended at tick 24,358, with 46 units crossing and 813 replay hashes verified. |
| Ground traffic and production | The 0.15 traffic scenarios, factory exit, ore delivery and convoy replay passed. In the 64-unit stress case, 20 crossed the bottleneck and 12 reached their destination within 40 seconds, matching the [0.15 baseline](playtests/ground-traffic-0.15.md). |
| Balanced ground strikes | All six land and bridge cases passed across three factions, including regrouping, paid replacements and resumed attacks. |
| Native editor, display and save/replay | The packaged and source campaign editors completed the escort workflow. Source checks also passed map selection on 56 battlefields, simplified Chinese editor layout at 720p, camera and terrain rendering, save recovery and the 23-case quick unit-range audit. |
| Guided training | All 168 map/faction cases passed. A temporary diagnostic copy selected the same nearest reachable tile with fewer path queries. The 78 completed cases shared with the original entry point had identical result lines. |
| Automated playtest suite | All 87 scenarios ended and met the suite's thresholds. The first spawn won 52% of the cross-faction and mirror duels. The original aggregate checks ran on sharded results, and all 38 cases shared with the original sequential run matched. |
| Scripted skirmish determinism | Two independent Standard runs each covered 112 matches across 56 maps and produced 695 byte-identical JSON records. In each run 104 matches finished within 900 seconds and eight reached the benchmark cap. |

**Road geometry remains a release gate failure.** The original 0.14.0 archive and the current archive both fail
with `Road segment crosses rock or water`. Sampling 972 road segments across 56 maps found 10 with water
cells. Existing bridge decks covered all sampled water cells on three segments. The other seven have
uncovered water cells on Cinder Boulevard (four), Sunwell Oasis (one) and Ironjaw Strait (two). Two road
vertices on Cinder Boulevard also sit on water. The remaining native layout checks passed in a temporary
diagnostic copy that allowed the affected hand-authored road checks to continue.

**Campaign menu audit needs updating.** The audit expects three missions and the catalog has six. With the
expected count adjusted locally, mission entry, victory and unlocking the next mission completed. The native
audit still emitted Metal texture cleanup errors on exit.

**Replay across versions.** The archived 0.14.0 high-bridge recording verifies in its original package and
diverges at tick 30 on 0.17.0. The separate 0.15.0 convoy and 0.17.0 escort recordings both verify on 0.17.0.

To reproduce with the standard entry points from the repository root, use an imported Debug build. The
commands below use the default editor location described in the [local build guide](LOCAL_BUILD.md).

```sh
ra7_godot="/Applications/Godot_mono.app/Contents/MacOS/Godot"
ra7_diagnostic_scene="res://Scripts/Diagnostics/DiagnosticHost.tscn"
"$ra7_godot" --headless --path . "$ra7_diagnostic_scene" -- --self-test --collect-failures
"$ra7_godot" --headless --path . "$ra7_diagnostic_scene" -- --ra2-compatibility-audit
"$ra7_godot" --headless --path . "$ra7_diagnostic_scene" -- --ground-traffic-audit
"$ra7_godot" --headless --path . "$ra7_diagnostic_scene" -- --ground-strike-audit
"$ra7_godot" --headless --path . -- --tutorial-flow-audit
"$ra7_godot" --headless --path . -- --playtest-suite
"$ra7_godot" --headless --path . -- --skirmish-benchmark
"$ra7_godot" --path . -- --ui-layout-audit
"$ra7_godot" --path . -- --campaign-capture
```

For the extracted preview's native campaign editor audit, point `RA7_MAP_EDITOR_RA2_FIXTURE` to the absolute
path of [the original river fixture](../tests/fixtures/ra2-import/yr-river-high) and run the app executable
with `-- --campaign-editor-audit --capture-dir=<absolute-output-directory>`. The sweep covers one Apple silicon
Mac. Human play, other hardware and public distribution gates remain open.

### 0.17.0 audit fixes

The build from `2e4fa80` moves the road approaches on Willowbend Valley, Cinder Boulevard, Sunwell Oasis and
Ironjaw Strait to the dry bridge banks. The bridges retain their measured endpoints and draw their own decks.
The hand-authored map audit checks both banks of every bridge and passed on all ten maps. Native and headless
layout audits each checked 982 dry road segments on 56 maps and passed. The previews for the four affected maps
were recaptured with the live renderer and the inventory verified all 168 images.

The campaign audit checks the complete built-in catalog and its initial unlock state, then enters the first
mission, verifies victory and opens the second mission. Restoring the system cursor before tearing down battle
textures cleared the Metal shutdown errors. Three native source runs exited cleanly. The original escort editor,
six Red Alert 2 and Yuri’s Revenge fixtures, ground traffic and six ground-strike scenarios passed their
regression checks. Source and exported build self-tests each passed 7,169 assertions.

The rebuilt local Apple silicon ZIP has SHA-256
`bebbdea79f67e163f21b92c65b13025ad886635c16d55d82aa39bad98f2e2ef3`.
The app extracted outside the repository passed the native campaign menu and escort editor audits and verified
all 34 hashes of the escort replay. Its ad-hoc signature verified before and after those runs.
The full `python3 tools/verify_macos_archive.py --native` run passed with `ARCHIVE_OK`, including the archived
layout audit, all 168 map/faction tutorial cases, native drone and rotation checks, and the 56-map picker.

The 64-unit bottleneck remains a stress limit. The standard 40-second run again measured 20 crossings and 12
arrivals. Extending the same setup to 180 seconds produced 33 crossings and 27 arrivals in two matching
runs. Local steering, parking-yield and route-refresh experiments still left queues at the choke.

### 64-unit convoy source fix

Rolling vehicles can close the braking gap slightly during a merge. The collision solver still separates
the hulls using their existing radii. The convoy fixture now starts outside the command-core footprint
and checks that every start and destination is on open ground. With this correction alone, the old
movement code still stalled at 32 of 64 crossings on the four-way route and 6 of 64 on the diagonal route.

| 64-unit route | All units across at 30 Hz | Reached original destinations within 240 s |
| --- | ---: | ---: |
| Four-way, forward | 157.4 s | 50/64 |
| Eight-way, forward | 74.7 s | 50/64 |
| Four-way, reverse | 226.8 s | 54/64 |
| Eight-way, reverse | 84.7 s | 57/64 |

Each case matched its crossing tick and final world hash after saving and reloading at 45 seconds.
The small formation, passing, bridge, factory exit and mining checks also passed, along with the
21-checkpoint bridge replay. The overlap audit sampled two minutes each of four- and six-seat play and a
90-second 288-unit brawl. Friendly hull overlap stayed below 25% in every sample, before and after the
change. The timings measure source runs on Apple silicon.

## macOS preview 0.16.0 — 2026-12-07

The Balanced rules opponent can replace missing front-line and siege roles through paid recruitment and resume
an attack after regrouping. All six controlled land and bridge scenarios passed for Bastion, Veil and Resonance.
Five of the six original defenders remained near the core in each case. All three bridge scenarios had a
new front-line unit reach the other bank. [Regroup comparison](playtests/ground-strike-0.16.md) ·
[Release notes](RELEASE_NOTES_0.16.0.md)

The Apple silicon build came from clean source at `70895ec`. Its ZIP SHA-256 is
`b4a411627de399fe5ebf7d058a2749d4a444310e8ecde0c5070401a43057a00b`.
The package passed the 7,166 exported self-tests, checksum, CRC and the extracted app's ad-hoc signature.
The optional headless layout audit hit a road-geometry assertion reproduced on the 0.15 package.
The full release sweep and human play remain outside this preview verification.

## macOS preview 0.15.0 — 2026-12-07

This preview improves following distance, parked friendly vehicle clearance, factory exits and mining routes.
The six fixed traffic runs include the original 0.14 bridge, and the 64-unit run informed the decision to retain
the existing search budget. [Traffic measurements](playtests/ground-traffic-0.15.md) ·
[Release notes](RELEASE_NOTES_0.15.0.md)

The Apple silicon package was built from clean source at `0af166c`. Its ZIP SHA-256 is
`390ad57b48cd30c83d81c5e40803abff9a25e4a62942e6bdc9751cd9e6ad64d0`.
The export passed 7,166 standalone checks and verified 168 map previews. The extracted app passed SHA-256 and
CRC checks, verified the convoy replay's 21 world hashes, and retained a valid ad-hoc signature. Public
distribution, the full release sweep and human input acceptance remain outside this preview.

## macOS preview 0.14.0 — 2026-12-07

The first 0.14 milestone preview (`0.14.0-preview.1`) ships as version 0.14.0 for Apple silicon. It imports
Red Alert 2 and Yuri’s Revenge skirmish maps into the map editor, with optional theater metadata for shorelines and
ramps. Supported straight bridges keep their endpoints and connectivity. [Release notes](RELEASE_NOTES_0.14.0.md)

`dist/Orbiraze-macOS-local.zip` was exported from `089692e` with a clean source tree, Godot 4.7.2 .NET,
and the arm64 .NET 8.0.31 runtime. The ZIP SHA-256 is
`38d9ea173300d6ea02c14f0bf42abb2da108be35a330f4de715a6f930b5f2a16`.
The export passed signature verification, all 7,166 game self-tests, and the inventory and 168 map-preview checks.
After extraction outside the repository, the app verified the recorded replay and passed the native map editor audit
with the external river fixture, including import, save, and a playable bridge. The archive passed checksum and CRC
checks, and the app’s ad-hoc signature verified before and after the native audit. The full release sweep, human
play, Intel, Windows and notarization remain outside this verification.

The six-fixture audit covered 2, 4 and 6 starts in both games and checked starting cells, ore, shoreline subtiles,
ramp routes, bridge routes, and the saved and reopened maps before starting each in the simulation.
The input maps were packed by a harness using the published FinalAlert 2 export functions. The Windows editor UI
was outside the run. [Fixture provenance and audit command](../tests/fixtures/ra2-import/README.md)

The `yr-river-high` fixture translates raw cells by subtracting `(7, 7)`.

| Feature | Yuri’s Revenge grid | Orbiraze grid |
| --- | --- | --- |
| Starts | `(31, 45)`, `(60, 45)` | `(24, 38)`, `(53, 38)` |
| Ore | `(36, 45)`, `(55, 45)` | `(29, 38)`, `(48, 38)` |
| Bridge banks | `(41, 52)`, `(47, 52)` | `(34, 45)`, `(40, 45)` |
| Cross-river route probe | `(39, 52)` to `(49, 52)` | `(32, 45)` to `(42, 45)` |

The bridge admitted a route between the two probe cells. Removing the authored bridge closed the route.
Two rules-only opponents played 17,563 ticks until a command core fell. The audit observed 31 ground units
reach the far bank after starting on their own bank. The archived replay matched all 587 world hashes and can be
checked independently. [0.15 regression map](../tests/fixtures/ra2-import/yr-river-high/battlefield.yrm) ·
[Recorded match](playtests/ra2-yr-river-high-0.14.0.replay.json)

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . -- --replay-verify=docs/playtests/ra2-yr-river-high-0.14.0.replay.json
```

## macOS preview 0.13.0 — 2026-11-11

Version 0.13.0 is a macOS preview for hands-on testing on Apple silicon Macs, not a public release ([release
notes](RELEASE_NOTES_0.13.0.md)): rule revision 35 (infantry crush, army limits by number of sides, harvester right of
way, Resonance weapons at 95%, the Corsair gunboat, Air/Naval/Fortress computer styles, seat handicaps), patrol,
rebindable keys, a colour grade with bloom, a water sheen, event-driven battle lights with normal-mapped
units, campaign missions 4–6. What was built and measured:
[experience pass record](playtests/experience-pass-2026-11-11.md). No person has played it.

**Package.** `./export-macos.command` on the committed tree produced `dist/Orbiraze.app` and
`dist/Orbiraze-macOS-local.zip`, version 0.13.0, arm64 only, ad-hoc signed, zip SHA-256
`b9677e337f01f07b9914609f09e21a3810e7ca63dbffb3ba2c773cbf541444ef` (284 MB; the app is 864 MB installed).
`BUILD.json` records revision `0d210bb` with `dirty=false` and source files SHA-256
`dfda64fca03abd38c0b5c85efc4f7202fbcae68eea8dd3616008aba8439e660f`. The export's self-test passed `TESTS_OK 6681`.
The 0.12.0 package that was in `dist/` is kept at `.build-cache/dist-0.12.0-efc512d/` on this Mac. (Earlier 0.13.0
exports from `60c9132`, `59d6bb1` and `d73aac6` were replaced by this one after the base-layout change, the water
sheen and the battle lights with their normal atlases.)

**Sweep.** `tools/verify_release.py --native --determinism` on this Mac (Godot 4.7.2 .NET, with a display), on `main`
at `25866fe` against that package: `RELEASE_SWEEP_FAILED 27/28 gates`. Passing: the 87-match playtest suite, the
tutorial flow across 138 map/faction cases, the packaged archive with its native checks, and 571 scripted benchmark
lines byte-identical across two runs. The one failure is the *review panels* gate (`--camera-render-audit
--review-ui-render`): the audit printed `REVIEW_UI_RENDER_OK` and the process then died on exit with `libc++abi:
terminating due to uncaught exception of type std::__1::system_error: mutex lock failed`. Run on its own afterwards
the same gate exited cleanly ten times out of ten, so this is an intermittent crash during engine shutdown, seen
once in eleven runs and only under the sweep's load; its cause was not found. It did not occur in the 28/28 sweep
on `d73aac6`, which predates the battle lights; whether the lights or the water-sheen viewport are involved is not
known. Gate lines: [release-sweep-0.13.0-2026-11-11.txt](playtests/release-sweep-0.13.0-2026-11-11.txt). Out of
scope as before: Developer ID signing, notarisation, a clean second Mac, Intel, Windows and Steam.

**Before a public release:** human play of everything new, the items listed as not done in the experience pass
record, and the open items in [TODO](../TODO.md).

## macOS preview 0.12.0 — 2026-11-07

Version 0.12.0 is a macOS preview for hands-on testing on Apple silicon Macs, not a public release ([release
notes](RELEASE_NOTES_0.12.0.md), [manual test checklist](PREVIEW_MANUAL_TEST.md#第二轮补充0120-的单位与建筑美术)): every
unit atlas at 384 px with 32 headings, footprint-true Blender art for the core, defences and superweapons (the gun
turret with a 32-heading rotating head), and rule revision 34 (stopped ground combat vehicles keep 2.1 cells, moving
ones still pass at 1.7). Measurements: [render performance](RENDER_PERFORMANCE.md#384-px-32-heading-units-and-footprint-true-structures-0120-preview)
and the [vehicle spacing comparison](playtests/vehicle-spacing-2026-11-07.md).

**Package.** `./export-macos.command` on the committed tree produced `dist/Orbiraze.app` and
`dist/Orbiraze-macOS-local.zip`, version 0.12.0, arm64 only (an arm64 template is derived from the official
universal one with `lipo`), ad-hoc signed, zip SHA-256
`95afe5c5af2e013c8a636b5d2c14b0acc5c8e6d709c9490fd3498fc0b7a03298` (269 MB; the app is 769 MB installed).
`BUILD.json` records revision `efc512d` with `dirty=false` and source files SHA-256
`0ed69195660418d898c0f590eaa758790f0c1aed868b22a92f07181501894a90`. The packaged self-test passed `TESTS_OK 6589`
and the archive gate printed `ARCHIVE_OK`, including its native rotation, drone and map-picker checks against the
ASTC textures.

**Sweep.** `tools/verify_release.py --native --determinism` on this Mac (Apple M6, Godot 4.7.2 .NET, windowed),
against that package: `RELEASE_SWEEP_OK 28/28 gates`, including the 87-match playtest suite (87/87 finished, 0 errors,
spawn-slot 0 win share 54%), the tutorial flow across 138 map/faction cases, the packaged archive and 571 scripted
benchmark lines byte-identical across two runs. A first export of this preview passed its headless self-test but the
native archive check found `get_pixel()` on compressed images: the arm64 build carries ASTC, which the runtime cannot
decompress, so picking now reads shipped one-bit masks. Out of scope: Developer ID signing, notarisation, a clean
second Mac, Intel (unsupported by this build), Windows and Steam. Gate lines:
[release-sweep-0.12.0-2026-11-07.txt](playtests/release-sweep-0.12.0-2026-11-07.txt).

**Before a public release:** the human checks in the manual checklist (unit sharpness and turning, readability of the
new structures, turret aim, superweapon anchors, the feel of the new vehicle spacing at ramps and lanes) and the open
items in [TODO](../TODO.md); another clean Mac; Intel support; Developer ID signing and notarization
([signing runbook](SIGNING.md)).

## macOS preview 0.11.0 — 2026-11-07

Version 0.11.0 is a macOS preview for hands-on testing, not a public release ([release notes](RELEASE_NOTES_0.11.0.md),
[manual test checklist](PREVIEW_MANUAL_TEST.md#第二轮补充0110-的基地布局与画质)): shaped building footprints with lanes
between structures, footprint-true Blender art for five building types, wider factory parking, a Graphics quality
setting and mipmapped sprites, plus rule revision 33 (no core repairs during relay overtime). What changed and the
measurements behind it: [the local experience plan](LOCAL_EXPERIENCE_PLAN.md#2026-11-07-0110-基地布局与画质).

**Package.** `./export-macos.command` on the committed tree produced `dist/Orbiraze.app` and
`dist/Orbiraze-macOS-local.zip`, version 0.11.0, ad-hoc signed, zip SHA-256
`2f453bc74a7a77c71aebc649c04655cb1bc0a84852a586c551fd8d56b6edcf60`. `BUILD.json` records revision `f0129ea` with
`dirty=false` and source files SHA-256 `780ec8d239fb16e7f23f456320930768d5b4e563f8ec973185e70782d9e50ca6`. The
packaged self-test passed `TESTS_OK 6473` and the archive gate printed `ARCHIVE_OK` with its standalone checks.

**Sweep.** `tools/verify_release.py --native --determinism` on this Mac (Apple silicon, Godot 4.7.2 .NET, windowed),
against that package: `RELEASE_SWEEP_OK 28/28 gates`, including the 87-match playtest suite (87/87 finished, 0 errors,
spawn-slot 0 win share 46%), the tutorial flow across 138 map/faction cases, the packaged archive and 571 scripted
benchmark lines byte-identical across two runs. The first sweep of this preview (from `d22096b`) failed three gates:
packaging refused map previews recorded before the last renderer edits, and one Relaxed playtest match reached the
1800 s cap because core repairs outran the overtime bombardment. Both are fixed in `f0129ea` (previews regenerated;
revision 33). Out of scope as before: Developer ID signing, notarisation, a clean second Mac, Intel, Windows and
Steam. Gate lines: [release-sweep-0.11.0-2026-11-07.txt](playtests/release-sweep-0.11.0-2026-11-07.txt).

**Before a public release:** the human checks in the manual checklist (building readability, lane width, High
quality on older Macs, overtime ending) and the open items in [TODO](../TODO.md); another clean Mac and real Intel
hardware; Developer ID signing and notarization ([signing runbook](SIGNING.md)).

## macOS preview 0.10.0 — 2026-11-05

Version 0.10.0 is a macOS preview for hands-on testing, not a public release ([release notes](RELEASE_NOTES_0.10.0.md),
[manual test checklist](PREVIEW_MANUAL_TEST.md)). What changed and the measurements behind it are recorded in
[the local experience plan](LOCAL_EXPERIENCE_PLAN.md#2026-11-05-预览版进展).

**Package.** `./export-macos.command` on the committed tree produced `dist/Orbiraze.app` and
`dist/Orbiraze-macOS-local.zip`, version 0.10.0, ad-hoc signed, zip SHA-256
`fba54fa245322e2e7f7a9fcd83da7963a97e101e44fdd8c34c8896c90955f255`; the packaged self-test passed `TESTS_OK 6409`
and `tools/verify_macos_archive.py --native` printed `ARCHIVE_OK` with its rotation and map-picker native checks.
`BUILD.json` records revision `cb39151` with `dirty=false` and source files SHA-256
`198e0fd7aac59b392e9d709980d37b414c9608ca60ecfffccdf2379716e51f1c`. This package's `READ_ME.md` is the player guide
[PLAYER_README.md](PLAYER_README.md) (install, the System Settings "Open Anyway" first launch, F6 replays, where
saves and logs live). The sweep below ran against an earlier uncommitted export of the same game code (zip
`965a6e03…`); since then only documentation and the archive's `READ_ME.md` changed.

**Sweep.** `tools/verify_release.py --native --determinism` on this Mac (Apple silicon, Godot 4.7.2 .NET, windowed):
`RELEASE_SWEEP_OK 28/28 gates`, including the 87-match playtest suite (all finished, 0 errors, spawn-slot 0 win share
44%), the tutorial flow across 138 map/faction cases, the new unit-range gate, the packaged archive with its
standalone checks, and 571 scripted benchmark lines byte-identical across two runs. Out of scope as before: Developer
ID signing, notarisation, a clean second Mac, Intel, Windows and Steam. Gate lines:
[release-sweep-0.10.0-2026-11-05.txt](playtests/release-sweep-0.10.0-2026-11-05.txt).

**Before a public release:** the human checks in the manual checklist and the open items in [TODO](../TODO.md);
another clean Mac and real Intel hardware; Developer ID signing and notarization ([signing runbook](SIGNING.md)).
Windows and Steam follow the macOS work ([Steam roadmap](STEAM_ROADMAP.md)).

## Release candidate 0.9.0 — 2026-10-01

Version 0.9.0 is the first public-release candidate: classic controls and systems (radar, engineers and tech sites,
icon sidebar, crates, walls, bridges), building animation, a three-mission campaign with map-editor mission export, and
an eight-track soundtrack ([release notes](RELEASE_NOTES_0.9.0.md)). Package: `dist/Orbiraze-macOS-local.zip`,
exported from a clean tree, universal, ad-hoc signed.

**Release sweep** (`verify_release.py --native --determinism`, 2026-10-04, Pillow and fontTools in
`.build-cache/venv`): **all 27 gates pass** ([summary](playtests/release-sweep-0.9.0.log)). Twenty-six passed in the
final sweep — rules `TESTS_OK 6108`, asset inventory, sprite assets, faction art, localization with glyph coverage
verified, documentation and flag index, participant saves, replay benchmark, native UI layout, superweapons, strike
aircraft, terrain, camera, menu, review panels, debrief, manual, map extent and picker renders, the 87-match playtest
suite (spawn-slot share 56%, [fairness notes](playtests/suite/20261003-212551/fairness-notes.md)), naval training,
music, quit flow, the packaged archive (`ARCHIVE_OK`, including all 138 tutorial cases inside the extracted app, the
native drone and rotation audits and the icon grid) and two byte-identical determinism runs (571 lines). The native
tutorial gate was ended from outside after 117/138 cases (no crash report; its window is the "Godot_mono" Dock
entry); rerun headless it passed all 138 cases, as the native gate had in both earlier sweeps of this candidate.
Package: ZIP SHA-256 `8a932623cf6abf81a979e85c31725ce2e58a07daac9774c42800bc081a433619`.

Earlier sweeps on this candidate failed gates that had gone stale, all fixed: the review-panel audit
banned the colour that the dark UI now uses for secondary text (it now checks WCAG AA contrast); the tutorial gate's
40-minute limit predated the 46-map atlas (138 cases, about 90 minutes; a timed-out gate now fails instead of
crashing the sweep); and the spawn-fairness row was measured on 12 duels, too few to tell a fair game from a biased
one (now 48 duels on four battlefields; bisection showed no shift from this week's rule revisions); the packaged
archive ran its 138-case tutorial in one process under a 15-minute limit (now four parallel ranges whose union must
cover every case) and read the troop roster with a pattern that no longer matched the source.

Also verified: the extracted package's own building-animation, campaign and music audits (the effect flipbooks,
mission files and soundtrack now ship — earlier packages silently lacked the effect and animation JSON); distribution
preflight: bundle signature valid, Developer ID / hardened runtime / notarization / Gatekeeper pending credentials;
app icon carries all sizes 16–1024 px.

**Before a public release:** human acceptance (INPUT-01, PLAY-01, MOVE-01, PRESENT-01,
SESSION-01 in [TODO](../TODO.md)); another clean Mac and real Intel hardware (MAC-01); Developer ID signing and
notarization ([signing runbook](SIGNING.md)). A Developer ID Application certificate is present on the build Mac; the
`notarytool` keychain profile is not, and signing was deferred at the owner's request on 2026-10-04. When ready: store
the profile (`xcrun notarytool store-credentials`), then run `tools/sign_and_notarize_macos.py` and
`tools/check_macos_release.py`. Steam and Windows delivery remain deferred.

## Latest local candidate — 2026-09-24

The Orbiraze macOS test package now includes the 2–6 seat custom battle lobby with Human, Jev, Laya and three rules difficulties. Its packaged `TESTS_OK 2739`, independent `ARCHIVE_OK`, bilingual checks and native lobby audit pass. [The candidate record](PLAYTEST_CANDIDATE.md) gives the ZIP checksum and precise pre-commit source identity. Real Jev/Laya matches, manual sessions, performance, clean-machine and public distribution gates remain open.

## Earlier candidate — 2026-09-13

The defense/counterplay candidate passed the full native/determinism sweep **22/22**, with **1348** rules and independently extracted archive verification at that checkpoint. [Optimization evidence](playtests/defense-optimization-2026-09-13.md) records the controlled matches and remaining limits. The newer package identity is above; public distribution and M1–M4 human/hardware acceptance remain open.

## Historical checkpoints

**Verified here, with evidence in this file and `playtests/`**

- Source and packaged builds: `TESTS_OK 1044`, plus UI, music, quit, tutorial (twenty map/faction cases),
  naval training, terrain, camera, replay and routing audits. The packaged macOS app runs its own suite from
  inside its verified archive (`ARCHIVE_OK`).
- **Two superweapons**: the Storm Conduit (lightning storm) and the Missile Silo (tactical warhead). The
  warhead launches a real missile that flies for eight seconds, is visible to both sides and can be shot down
  by Aegis or Sentinel fire; if it lands it does 600 damage at the centre falling to 120 at seven tiles,
  halves it for aircraft, damages everyone including the launcher's own units, and leaves radiation for 15 s.
  39 rule checks bring the suite to `TESTS_OK 1259`, and `--superweapon-audit` now plays both powers -
  including a real interception by the opposing team - inside the sweep and the packaged archive.
- **Four superweapons**: the Storm Conduit (lightning storm), the Missile Silo (interceptable tactical
  warhead), the Chrono Chamber (six nearest ground units shifted after a two-second marked build-up) and the
  Field Emitter (a four-tile dome of total immunity for 12 s, which is the one place `ApplyDamage` refuses to
  apply). Each has an unlock building, a charge owned by that building and paused by a blackout, a targeting
  mode with a key and a button, a telegraph, a counter and computer use. 45 more rule checks bring the suite
  to `TESTS_OK 1259`, and `--superweapon-audit` plays all four through the real interface inside the sweep and
  the packaged archive.
- **Lifter transport**: 300 credits behind a barracks, it carries four infantry over water, cliffs and walls.
  Carried units are removed from `Units` rather than flagged, so nothing in the world - vision, targeting,
  damage, pathfinding, the AI - can see them until they are unloaded; they keep their ids, health and orders,
  and are lost with the aircraft. Right-click to load, `U` or the sidebar button to unload onto clear ground.
  12 rule checks (`TESTS_OK 1259`) and the lifter section of `--strike-air-audit`.
- **Strike aircraft**: the drone bay gains two roles the Hornet cannot express. The Skyhammer (400, needs a
  factory) releases one heavy bomb on a pass: a 1.2-tile minimum range and a 14 s reload mean firing commits
  it to flying through, and it cannot fight air. The Marauder (340, needs a barracks) is a slow, tough gunship
  that loiters and keeps firing in 0.55 s bursts. 26 rule checks (`TESTS_OK 1259`) and `--strike-air-audit`
  (`STRIKE_AIR_AUDIT_OK`), which is also run from inside the packaged archive.
- **Localisation coverage audit**: `--locale-audit` now opens every overlay a player can open (AI monitor,
  replay browser and its four panels, model provider dialog, save panel), starts both training drills and the
  tutorial, opens the debrief, and selects one of every kind in both catalogs, so any lookup that falls back
  fails the audit. Widening it found a real crash: the artillery drill built its fixture with
  `expandedMap: false` from the selected map index, which threw on any of the large battlefields; the drill now
  forces a legacy map and the audit starts it with the largest map selected. The table is 688 entries and
  the worklist is **empty**: `tools/verify_locale.py --strict` reports `pending=0` and now gates the sweep, so
  a new English string in the interface fails the build.
- **Faction superweapons**: the four powers are now faction technology. Bastion owns the storm conduit and the
  field emitter, Veil the missile silo and the chrono chamber. `Definition.Owner` drives the refusal (answered
  before credits or prerequisites), the catalog card and the computer's build and cast decisions, and the rule
  suite asserts that each playable faction owns exactly two while the independent faction used by fixtures
  owns none. 5 more rule checks (`TESTS_OK 1259`) and `--superweapon-audit` covers both sides of the gate.
- **Bilingual interface**: English and Simplified Chinese, switchable live from the F10 settings row and
  remembered in `settings.cfg`. `--locale-audit` presses the language control, proves all 110 bound controls
  return to English byte for byte and back, requires the menu, briefing, settings and manual chrome to be fully
  translated, checks the bundled CJK face through the engine, then starts a live match: `LOCALE_AUDIT_OK
  language=zh_Hans translated=442 bound=110`. `tools/verify_locale.py` fails on duplicate, empty, stale or
  non-Chinese entries and on any character the shipped face cannot draw (`LOCALE_OK table=442 glyphs=44810
  pending=143`), and the 143 in-match readout strings still to translate are counted rather than claimed;
  `LocalizationTests` adds 20 rule checks to the suite (`TESTS_OK 1099`). See `docs/LOCALIZATION.md`.
- macOS package: re-exported and repackaged this session — universal `arm64` + `x86_64`, .NET 8.0.25 runtimes
- The current macOS package has also been verified with its native branch (`verify_macos_archive.py --native`):
  drone cached and direct, rotation cached and direct (15 roles, two teams, 360 headings, 240 critical views),
  ten battlefield previews, then `ARCHIVE_OK`.
  bundled, ad-hoc signed, archive checksummed and independently extracted.
- Windows package: re-exported this session and structurally verified (`WINDOWS_PACKAGE_STRUCTURE_OK`, `WINDOWS_ARCHIVE_OK`) — cross-export only, unsigned, native execution untested. `dist/windows/` must exist before exporting; the exporter does not create it.
  (`WINDOWS_PACKAGE_STRUCTURE_OK`, `WINDOWS_ARCHIVE_OK`) — cross-export only.
- Determinism: two consecutive `--skirmish-benchmark` runs are byte-identical, and the twenty scripted
- **Eleven battlefields**: Mesa Shelf (80 × 60, `Highland`) is the first shipped map with authored elevation —
  two mirrored level-2 mesas with two-cell ramp staircases, four deposits, mirrored rock cover. `TESTS_OK 1077`
  (fifteen authoring checks plus the large-map invariants), `TERRAIN_GEOMETRY_OK 11 maps`, `MAP_PICKER_OK 11
  actual maps`, and the scripted baseline extended to 22 matches with **no existing result changed**
  (`removed_result_lines=0`). Its balance is untuned: the scripted player loses both new matches.
- Documentation consistency: `tools/verify_docs.py` reads every markdown document and fails if a documented
- **One sweep, one answer (with a display caveat)**: `RELEASE_SWEEP_OK 15/15 gates (skipped without a
  display: terrain audit, camera render audit)` from `tools/verify_release.py --determinism --no-display`
  (`playtests/release-sweep-nodisplay.log`): the window server became unavailable mid-session, so the sweep
  gained a documented headless mode that runs every non-pixel gate — including the new superweapon audit and
  the packaged archive with its own locale and superweapon audits — and reports the two pixel gates as
  skipped instead of counting them as passes. A windowed sweep must be re-run before a release call; the last
  fully-windowed sweep passed 16/16 for the previous revision.
- **One sweep, one answer**: `tools/verify_release.py --determinism` runs every gate in order — asset
  inventory, sprite assets, documentation, localization, flag index, `TESTS_OK 1099`, replay benchmark, UI
  layout, terrain, camera render, twenty tutorial cases, naval training, music, quit flow, the packaged archive
  (`ARCHIVE_OK`) and the two-run byte-identical check — and prints `RELEASE_SWEEP_OK 16/16`. Its first run failed on a stale
  packaged `READ_ME.md` after two rounds of documentation edits without repackaging, which is exactly the class
  of drift it exists to catch (`playtests/release-sweep-caught-stale-archive.log`).
- Every developer flag is indexed: `docs/DEVELOPER_FLAGS.md` is generated from the source (184 flags with the
  files that handle them and the documentation that describes them) and `tools/verify_docs.py
  --require-flag-index` fails when it is out of date, so a new or retired flag cannot go unnoticed.
- Documentation reconciled where prose contradicted the code: the OpenRA reference no longer says replays do
  not exist, the plan no longer presents an old check count as current, and four open TODO items carry a
  "since then" line with the measurement or build that closed part of them.
  tool path is missing or a documented flag is handled nowhere in the source (`DOCS_OK`, 101 paths and 63
  flags across 24 documents), with retired flags named as history in the tool itself.
  matches are unchanged against the recorded baseline (`--skirmish-compare ... same 20`).

**Open, and why it is not done here**

| Gate | What is missing | Who can close it |
| --- | --- | --- |
| Developer ID signature | A certificate and notary profile | Account holder — runbook in `docs/SIGNING.md` |
| Notarization | `notarytool` submission and stapling | Account holder — `tools/sign_and_notarize_macos.py` |
| Clean-machine install | A second Mac that has never run the app | Account holder |
| Intel execution | An Intel Mac or Rosetta run | Account holder |
| Native Windows execution | A Windows machine | Account holder |
| Steam | A depot and wrapper | Account holder |
| Human acceptance | Feel, balance, art/audio mix | Account holder |

Everything below this section is the historical record, newest first.

## Current acceptance status

The user has resumed the full macOS release-readiness objective. Remaining release gates are active; provider support and the preceding checkpoint do not establish whole-game acceptance. See [TODO.md](../TODO.md) and [EVIDENCE_INDEX.md](EVIDENCE_INDEX.md). This handoff is not public-release acceptance.

The authoritative package identity is `dist/BUILD.json`; `docs/BUILD_CHECKPOINT.json` retains the latest independently verified local package identity. Version remains 0.1.0, with bundled arm64/x86_64 runtimes and local ad-hoc signing. Notarization is deferred. The current work adds tank armor/turret detail and a further default tile reduction to 0.2 zoom. See `playtests/tank-armor.md` for the package verification scope and `playtests/half-size-tiles.md` for all six maps’ native 4K opening/base/overview/minimap/camera checks.

Native macOS menu Quit and Cmd+Q confirmation/cancellation were separately verified through actual UI input. The preceding gameplay-identical package’s repaired Tempest hybrid full-match rerun completes at 368.70 seconds with 118 applied model decisions, clean rendering/shutdown and real debrief replay; see `playtests/tempest-repaired-hybrid.md`. That earlier match does not validate readability or performance at every newer camera/art configuration.

Playable match flow and packaging are implemented. Release acceptance remains incomplete: human play and balance, coherent final art/audio, hybrid decision quality and latency, sustained performance, clean-machine and Intel execution, and intended Steam distribution. Scripted completion and automated checks do not close these gates.

Performance accounting is now complete and its result is recorded here rather than left as an open gap. On the source dense native 4K fixture (128 initial mobiles, 36 buildings, quiet live audio, focused window) the ordinary frame interval is median **16.66–16.67 ms** with P95 **17.07–17.55 ms**, maximum 21.85–24.20 ms and **no frame above 33.3 ms** in any measured run. The residual tail is attributed: the slow frames are the 30 Hz accumulator running two simulation steps (≈2% of frames, mean interval 19.4–19.8 ms) and their own `_Process` (~8–9 ms) plus `_Draw` (~8 ms) explain 16.2–17.3 ms of a 21.4–21.8 ms interval; everyday cost is `_Draw` 7.7 ms (5.1 ms unit drawing) plus `_Process` 1.1 ms. Garbage collection is a bounded sub-millisecond cost on ~20 of 1791 frames and is not the tail. With a **local** 7B model the P95 rises to ~32–35 ms and 5.9% of frames are slow; a controlled comparison with no model and with qwen2.5:1.5B holds P95 16.99–17.04 ms while the game process uses 0.478–0.534 cores in all three configurations, so that penalty is external local-inference contention rather than game CPU. Stable 60 fps under a local 7B model is **not** achieved; whole-army long-range orders, whole-theater pathfinding and per-frame allocation were all reduced as recorded below. Remaining performance work is unit-drawing CPU, the two-step frames and other maps/models/hardware. See `playtests/dense-endurance.md`, `playtests/large-map-routing.md` and `playtests/model-concurrency.md`.

## Development evidence — newest first

Signing and notarization now has a runbook and a tool rather than only a list of open gates: `docs/SIGNING.md` covers the prerequisites (Developer ID Application certificate, an app-specific password stored as a keychain profile), the exact commands, what "done" looks like in `tools/check_macos_release.py`, and what the runbook does **not** cover (clean-machine install, Intel execution, Windows, Steam). `tools/sign_and_notarize_macos.py` signs the bundled dylibs and .NET host binaries before the bundle — a `--deep` signature is rejected by notarization — signs with `--options runtime --timestamp`, verifies, submits via `notarytool --wait`, staples, and re-runs the preflight; it refuses to run without credentials with a message naming what is missing, and `--dry-run` prints every command without using anything. An empty `tools/macos_entitlements.plist` keeps a future entitlement a deliberate change. Evidence for the refusal and the command plan: `playtests/signing-dry-run.log`. The credentials themselves remain with the account holder.

First-run polish, verified through the real startup path: the game remembers the last setup (map, faction, difficulty, model, unit AI level, request gap) in `user://session.cfg` and restores it at start-up — the model by **name**, because the dropdown is filled asynchronously and an index would point at nothing — and the quick start hint carries a one-time tip pointing at the manual's *Replays & review* page until that page has been opened. Developer audits neither read nor write the player's file (they run with command-line arguments); the audit points `SessionPath` at a fixture to exercise the real save/load code and asserts both states of the tip. Evidence from an actual launch with a prepared session file: `SESSION_RESTORED map=5 faction=1 difficulty=0 model=qwen2.5:7b manualTipSeen=True`, plus an unquoted fixture correctly falling back to defaults with a logged parse error.

The field manual gained a sixth page, **Replays & review**, collecting recording, timeline navigation, the diagnostics/compare/diff panels and the command-line equivalents in one place, with the audit asserting its sections, the keys it names and that the wider panel stays inside the window at every swept aspect ratio. Writing that audit uncovered a real data-loss bug that had been making it flaky since the replay browser landed: recordings (and comparisons, diagnostics and diffs) were named by timestamp with **second** resolution, so a manual stop and an automatic save in the same second produced the same name and the second silently overwrote the first. All four writers now append a numeric suffix when a name exists, and a new rule check proves two saves in the same second produce two files (`TESTS_OK 1044`).

A second attack on the remaining first-frame cost was measured and **reverted**: drawing one battle frame behind the still-visible menu (`--battle-warmup`) produced `frame=0 intervalMs=57.71 processMs=12.96 drawMs=22.21 restMs=22.54 gen0CollectionsInsideFrame=2` — worse than the 39–43 ms it targeted, because hiding the menu, revealing the sidebar and drawing the first battle frame land in the same interval. With the experiment removed, a third clean run of the same build recorded `maxMs=29.43` with **no frame over the 33.3 ms budget**, so the honest range for this build is a first-frame interval of 29.4–42.7 ms against 52.0 ms before the terrain cache moved to match setup.

The first frame of a 4K match was attributed and halved. The native match audit now reports `processMs`, `drawMs` and the remainder for each slow frame, and `--draw-phases` breaks the draw callback into sections for the first three frames: `frame=1 intervalMs=52.03 processMs=13.93 drawMs=32.28` with `battleTerrain 18.47 ms` as the largest section. The terrain pass was not expensive but *late* — `RefreshTerrainStyle()` (height field, merged plateau runs, shorelines, roads, decals) was built lazily from the first battle draw — so it now runs when the match is set up, and in the tutorial, naval drill and siege drill which replace the world afterwards. The worst frame of the match fell from **52.0 ms** to **39.3–42.7 ms** over two clean runs, with the remaining cost attributed to first-use unit sprite uploads (~8.5 ms) and the first `_Process` tick (~12–14 ms).

Replay retention is editable in game and never surprising: the replay list carries option buttons for how many recordings to keep (20/50/100/200/500) and for a size limit (none/250/1000/4000 MB), changing one writes `user://replay-storage.cfg` immediately and the storage line reports what the next cleanup *would* remove — `next cleanup removes nothing`, or the file count and megabytes it would free. The benchmark's recording directory follows the same policy through a `keep_benchmark` field (default 200 files) instead of a hard-coded number. A new check proves the preview removes nothing while reporting the same figures a real cleanup would (`TESTS_OK 1043`), and `REPLAY_PLAYBACK_OK` ends with `.../comparison/diff/storage`, driving the editor through the real option button and asserting the policy file and the storage line both change.

Replay storage is visible and configurable: `--replay-storage` prints, and the replay list shows, what each folder holds and the current retention policy (`keep_replays`, `keep_sidecars`, `max_megabytes`) from `user://replay-storage.cfg`, which `--prune-recordings=<dir>[,keep[,maxMB]]` and the list's **Clean up old files** button apply — measured as `pruned 18 file(s), freed 2.8 MB, 0.4 MB kept` on a benchmark recording directory. The replay comparison also reports the tick-level verdict for the pair it compared (`sample diff: identical for 10 samples (00:10)`, or the first differing tick), so the one-line answer covers whether two runs were the same as well as how their orders and outcome differed. Three new checks bring the suite to `TESTS_OK 1042`; one fixture defect was caught by the check itself (a byte-valued field passed as 64 for "64 MB", which the round-trip then reported as "no size limit").

The tick-level diff is reachable in game: `Y` during playback (or **Diff newest two** in the replay list) diffs the two newest recordings, names the first differing tick with both hashes and the orders around that moment on each side, and **Jump to divergence** starts the newer recording and seeks to it; identical recordings are reported as identical. Two rough edges were fixed on the way, both found by the audit rather than by inspection: the viewer keys only worked *during* playback, so pressing `Y` after a jump (which stops playback) did nothing — they now work from the menu too, which is what a player wants — and the audit's own fixture pair was not deterministic because file timestamps only have second resolution, so the fixtures now pin their modification times. `REPLAY_PLAYBACK_OK` ends with `.../comparison/diff` and drives the whole path through real keys, including a prepared divergent pair whose later hash samples differ (a stand-in for two different builds).

Two recordings of the same match can be compared tick by tick: `--replay-diff=<a>,<b>` reports the first sample whose world hash differs, how many samples were identical before it, both hashes and the recorded orders around that moment on each side, exiting 0 for identical and 2 for divergent so scripts can branch on it. Measured: two real benchmark runs give `identical for 214 samples (03:34)`, and a synthetic divergent copy gives `first difference at 00:06 after 5 identical samples` with the orders around the split on both sides — a *hand-edited* recording cannot demonstrate this, because dropping a recorded order leaves the recorded hashes untouched (which is what the input digest is for). Storage is bounded explicitly rather than silently: `--prune-recordings=<dir>[,keep[,maxMB]]` and the replay list's **Clean up old files** keep the newest files (the benchmark prunes its own recording directory to the newest 200 after each run), and nothing else is deleted without the player asking. Seven new checks bring the suite to `TESTS_OK 1039`.

Benchmark runs can now record themselves: `--skirmish-benchmark --record-replays=<dir>` writes one recording per match (twenty for a default run, named by map/faction/difficulty) with the same snapshot, inputs, hashes, outcome fields and digest as any recording, and the run proves that recording is non-invasive — the benchmark's printed JSON is byte-identical to the committed baseline with recording enabled. `--skirmish-compare=<old>,<new> --skirmish-replays=<old dir>,<new dir>` then adds order counts and action mixes to every row and counts matches whose order count changed: two recorded runs of the same build report `same 20, order counts changed 0`, and dropping one of Ashen Crossing Bastion's 66 recorded orders reports `orders 66->65 / old [advance:24 build:8 recruit:34] / new [advance:24 build:7 recruit:34]` with `order counts changed 1` — a difference that changed neither winner nor length, which the table could not see before. Wiring it up reintroduced a counting bug (the new line sat inside the else-if chain, so missing rows were counted as missing-in-new and the fixture check failed with `missing 1+4`); the counting is now a switch and two more checks cover the recordings path (`TESTS_OK 1032`).

Whole benchmark runs can now be compared: `--skirmish-compare=<old log>,<new log>` reads two `--skirmish-benchmark` logs and classifies every match as same, timeline moved, outcome changed or missing, printing a row per change, the largest shift and a JSON report. Three recorded runs show its use: two runs of the same build give `same 20` (the determinism gate as a change table), this build against the committed baseline gives `same 20` (the no-drift check), and comparing before and after burst smoothing reproduces the baseline change quantified — `timeline moved 20, outcome changed 0, largest shift -381.0s (Ashfall Atoll Veil)`, with no winner changed in any of the twenty matches. Four new checks (`TESTS_OK 1030`) pin the classification, the missing-row handling, the largest shift and the report round-trip; the benchmark's own output is untouched.

Recordings can be compared, which is the fastest answer to "did that model or rules change alter how a match was played?": `J` in game, **Compare newest two** in the replay list, or `--replay-compare` from the shell compares the two newest recordings by map, factions, model, length, **orders per minute**, action mix, first order, longest gap between orders, digest status and **outcome** — the last of which required writing the result into the log (finished flag, winner, end reason, final tick), with older recordings falling back to their last hash sample rather than claiming "00:00". Differences are listed as notes, including the ones that invalidate a comparison (different maps, factions or model), and the report is written to `replays/comparisons/`. Writing this caught a serialization trap: the comparison type exposes fields, and `System.Text.Json` serializes properties by default, so the first report round-tripped as an empty object — the write-and-re-read check failed with exactly that and the writer now sets `IncludeFields`. Four new checks bring the suite to `TESTS_OK 1026`.

Replay diagnostics can now be read inside the game: `K` during playback, or **Diagnostics** in the replay list, opens a panel showing which recording the bundle belongs to, whether it reproduced or where it split, both hashes with the order that preceded the split, the recorded orders before and after it, both teams' credits/earnings/production/living counts and the unit mix per team, with **Copy summary** (a one-line description plus the file name on the clipboard) and **Open file**. The reader and writer are separate types in one file with case-insensitive JSON matching and a check that reads a written bundle back, so the display cannot silently disagree with what was recorded. A new check brings the suite to `TESTS_OK 1022`, and `REPLAY_PLAYBACK_OK` ends with `.../orders/filter/diagnostics+viewer`, driving `K` both ways and asserting the panel names the split and the teams, stays inside the window, reports the copy and closes.

A replay that stops reproducing now produces a handover artifact: a ~5.6 KB JSON diagnostics bundle (written by `--replay-verify` on failure, automatically on the first in-game divergence, or on demand with `D`) containing the reason, the recording's identity, file checksum and digest status, how many inputs were applied, the **first** divergent tick with both hashes and the preceding order, the recorded orders around the split, and a snapshot of both teams and every living unit. Two tamper measurements of the same recording explain why both mechanisms are needed: editing a late, superseded input stayed invisible to the hash comparison until the last sample (`tick=2700`), while editing an early input was caught at the next sample (`tick=120`, bundle naming both hashes). One inconsistency was fixed while writing this: the status message reported the last mismatching sample while the bundle reported the first, so `REPLAY_DIVERGED` now names the first divergence. Five new rule checks (`TESTS_OK 1021`).

Recordings are shareable and self-proving: each carries a **SHA-256 digest over its starting snapshot, inputs and hash samples**, written on save and checked on load, with a mismatch marking the file `DAMAGED` in the list instead of refusing to open it. The replay list gained **Export selected** (copies to `Desktop/Signal Front replays` and reveals the folder, skipped during audits) and **Copy details** (summary plus input digest and file checksum on the clipboard), and `--replay-verify` divergence messages now name the recorded order that preceded the split. Measured on the 2700-tick benchmark recording: an intact copy reports `REPLAY_FILE OK … REPLAY_MATCH_OK`, while a hand-edited input reports `DIVERGED … after 00:09 hold unit 0 -> (7,38)`. That edit stayed invisible to the hash comparison until the **last** sample because the scripted player re-orders constantly and the tampered order was superseded — which is precisely why the digest exists rather than trusting the hash comparison alone. Four new rule checks (`TESTS_OK 1016`).

The recorded-order list is now navigable: `F` cycles the kind of order (all, move, attack, build/recruit, other) and `U` cycles by unit, with the summary naming both filters and the row count; up and down move a selection and Enter seeks to it, with the selection and the playhead highlight drawn at different strengths. While the list is open the arrow keys belong to the list rather than seeking the view, which is the one place those two meanings collided. `REPLAY_PLAYBACK_OK` extends to `.../autosave/seek/scrub/zoom/orders/filter`, checking each filter cycle against the row count computed from the recording, that cycling round returns to every order, that the unit filter lists exactly its unit's rows, and that Down/Enter/Up land on the selected order with the hash comparison still verified.

Replays gained a recorded-order list: `L` during playback lists every external order with its time, action, queued marker, unit and destination, clicking a row seeks to it through the same verified replay path, and the row nearest the playhead is highlighted and scrolled into view, following seeks including a jump back to the start. Its audit first failed with "The highlighted order row is 0, expected 2", which was a defect in the fixture rather than the feature — the audit had issued all three orders in the same tick, so the nearest order was legitimately the first row; the fixture now spaces orders two seconds apart, which is what makes the highlight, list and order-stepping assertions meaningful. `REPLAY_PLAYBACK_OK` ends with `.../autosave/seek/scrub/zoom/orders`.

The replay timeline zooms: `+`/`-` or the wheel narrow the view to a window around the playhead, a thin strip under the track shows the whole recording with a bracket around the visible window, marks outside it are skipped, and the canvas label reports the nearest order with the visible range. The zoom steps are derived from the recording (halving, plus half-minute to ten-minute windows when shorter than the recording) because a fixed ladder made the feature dead on short recordings — the audit caught exactly that ("Wheel zoom did not narrow the timeline (180 of 180)") and then caught the zoom directions being inverted as well, both by asserting behaviour rather than key presses. `REPLAY_PLAYBACK_OK` ends with `.../autosave/seek/scrub/zoom`.

The replay timeline is mouse-driven as well as keyboard-driven: hovering it names the nearest recorded order in the event feed and draws a taller notch there, clicking the track seeks, and dragging previews the position while held (fill, playhead and pause follow the pointer) and replays to the point on release — previewing rather than seeking per motion event because a seek is a re-simulation and would stutter. A click away from the timeline does not seek, and playback still consumes its own input so a stray click cannot order units in a recorded match. `REPLAY_PLAYBACK_OK` ends with `.../autosave/seek/scrub` and asserts all of it through real events, including that a released drag lands within two ticks of the requested quarter of the recording with the hash comparison still verified.

Replay seeking and a visible timeline: because a recording is a starting snapshot plus inputs, seeking rebuilds the world and replays to the requested tick — exact rather than approximated, with the hash comparison still active so a jump cannot hide a divergence, and a seek onto a broken recording reporting `HASH MISMATCH` on screen. Playback draws a thin timeline across the bottom of the battlefield with progress, a playhead and a mark for **every recorded order**; arrows seek five seconds (Shift thirty), comma and period step between orders, Home and End jump to either end, Space pauses, 1–4 set speed and Escape leaves, with the HUD reading `REPLAY / map / mm:ss of mm:ss / n% / xN`. Seeking to the end of the 2700-tick benchmark recording costs **1.57 s** including engine start-up. Verified by five new rule checks (`TESTS_OK 1012`) and by `REPLAY_PLAYBACK_OK` driving the real keys (`.../autosave/seek`) in the UI audit.

Layout verified across aspect ratios: `--ui-layout-audit` now sweeps the window through five sizes and checks the sidebar, bottom HUD, resource strip, build and train tabs, queue readout, selection text, army and policy buttons, plus the map picker and replay browser, against the content rectangle — and re-verifies mouse-to-world click mapping at each step. Writing it established two facts worth keeping: the project stretches with `canvas_items`/`expand`, so the layout lives in content coordinates and only changes when the *aspect ratio* differs from the 16:10 base (a sweep over pixel sizes alone proves nothing, so the audit now requires at least three distinct content sizes and fails as meaningless otherwise), and the game starts fullscreen, so leaving the fullscreen space needs a timer-backed retry on macOS. Measured content sizes: ultra-wide `2560x1080 -> 2275x960` and tall `1280x1024 -> 1536x1228`, both with every panel inside the window and the click mapping intact. Headless runs, which the packaged archive verification uses, cannot resize a window at all, so they verify the panels and click mapping at their single content size and say so in the marker.

Native render verification, and a fourth stale expectation found by running it: `verify_macos_archive.py --native` passed the drone audits in both cached and direct modes and the rotation audit in both modes (15 roles, two teams, 360 headings, 240 critical views, signature intact after each capture) and then failed asking for the removed `--map-briefing-render` audit and its `MAP_BRIEFING_OK six actual maps` marker. That step now runs the current list-driven map-picker render, takes the battlefield count from the marker rather than hard-coding six, and requires one captured preview per battlefield, so adding or removing a map cannot invalidate it. Documentation consistency was cleaned up in the same pass: the roadmap now reports the current 1007 checks and lists what the session added, the replay entry in `TODO.md` no longer lists landed work as open, and `docs/EVIDENCE_INDEX.md` registers the routing, replay, native-match, determinism and release-gate logs.

The packaged archive verifies end to end for the first time: `tools/verify_macos_archive.py` now prints `ARCHIVE_OK` after the extracted app runs its own `TESTS_OK 1007`, the UI, music and quit audits, **all twenty** map/faction training cases (`ARCHIVE_TRAINING_OK`) and the naval training lifecycle (`ARCHIVE_NAVAL_TRAINING_OK`). Getting there required fixing the verifier and the two defects it exposed: it crashed on a missing `json` import, capped the training audit at 60 s when it needs minutes, and still expected the twelve cases from when the game shipped six battlefields (the expected count is now read from the audit's own summary); the RA2 control audit used a hard-coded drag point that fell outside the smaller headless battlefield of the packaged run; and `AuditNavalTraining` looked for the naval drill among the menu's direct children, which broke when the home screen gained pages — the home-screen audit now proves each mode entry appears exactly once and is visible on the page that offers it. The drone bay's one-pixel alpha-1 corner residual is also cleared, so both asset gates are green. `tools/check_macos_release.py` inspects a real bundle and reports `bundle_signature_valid` true with `developer_id_signature`, `hardened_runtime`, `notarization_ticket_stapled` and `gatekeeper_accepts` still false — the documented state of an ad-hoc-signed 0.1.0 development build. Evidence: `playtests/macos-archive-verification.log`, `playtests/release-asset-gates.log`.

Fresh local macOS package and a repaired archive verifier: the 4.7.2 .NET export templates were reinstalled here (they had been removed, so `dist/` could not be rebuilt before) and `Signal Front.app` was re-exported, packaged by `tools/package_macos.py` and archived as `dist/Signal Front-macOS-local.zip` (144 MB, universal arm64 + x86_64, .NET 8.0.25 runtimes bundled, ad-hoc signed). `tools/verify_macos_archive.py` could never have passed: it crashed on `NameError: json` at its manifest check, which is fixed. `tools/check_macos_release.py` now inspects a real bundle and reports the distribution checks that remain open and are the documented ones — `developer_id_signature`, `hardened_runtime`, `notarization_ticket_stapled`, `gatekeeper_accepts` — while `bundle_signature_valid` passes. The package is still a 0.1.0 development test build: public signing/notarization, clean-machine install, Intel execution and native Windows execution remain unverified. The drone bay source also lost its documented one-pixel alpha-1 corner residual, so both asset gates are green.

Slow-frame attribution: the native full match now keeps its slowest frames with the collection count observed inside each one, which resolved the two frames over budget reported earlier. In a rules-only 4K match (12893 frames, 100% focused, median 16.67 ms, P95 16.82 ms) the only frame over 33.3 ms is **frame 1** at 41.39 ms with **zero generation-0 collections** — startup warm-up, not a gameplay stall. In a hybrid match with `qwen2.5:7b` (19998 frames, 100% focused, median 16.67 ms, P95 32.07 ms) splitting frames by whether a model request was in flight explains the tail: `inferenceInFlight n=17100 P95 33.53 ms, 876 over budget` against `idle n=2898 P95 17.14 ms, 1 over budget`, with the process using 11.185 ms of CPU per 16.67 ms frame and model latency at median 6.72 s / P95 14.53 s. The game holds its cadence; the hybrid tail is local inference competing for the same machine. Both replays verified after the debrief.

Hierarchical pathfinder audited and corrected: it is off by default, so it had never been exercised, and writing checks for it found two real defects — entrance sampling kept only one side of a cluster boundary (leaving many clusters with no entrances, so the abstract graph was disconnected) and the start cell was missing from the abstract chain (so every route failed validation and fell back to the flat search). Both are fixed and twelve checks now cover it (`TESTS_OK 1007`), including route legality, a length bound of 1.5× the optimal flat route, determinism, routing around buildings, crossing a plateau only at its ramp, and short hops staying with the flat search. The corrected measurement still favours the flat search on these maps (64-unit cold drain 50–130 ms against 12–32 ms; worst sustained tick 23.8 ms against 7.5 ms), so the default is unchanged, but the earlier numbers were partly measuring a path that fell back every time — that is now recorded honestly in `docs/NEXT_STEP_PLAN.md` workstream D and `playtests/routing-hierarchical-fixed.log`.

Terrain height is now a rule rather than decoration, and map data can author it: `MapDefinition.Plateaus` (rectangles of walkable high ground with a level) and `MapDefinition.Ramps` (cells joining two levels), applied at construction so elevation is map data that a save does not carry. `HeightStep` allows equal heights, allows a one-level step only through a ramp cell and refuses anything larger, enforced in the flat A* neighbour loop, the hierarchical local search and `CanMoveTo` (so crowding cannot push a unit off a cliff); ground units a level above the plain see one tile further; and the renderer takes the higher of the rock-derived level and the map elevation with ramp corners raised towards any higher neighbour. **All ten shipped battlefields stay flat**, so no rule, path, cost or balance value changes for them — the geometry audit reports the same 96 merged runs and 56 scree ramps, and the scripted matches remain byte-identical. Verified by fifteen new rule checks (`TESTS_OK 995`) plus `UI_LAYOUT_OK`, `TERRAIN_GEOMETRY_OK` and `TERRAIN_RENDER_OK`. Authoring elevation onto real battlefields and the balance evidence it needs remain the owner's design call.

Replay list and measurement clean-up: F7 now opens a **replay list** instead of playing the newest recording blindly — each row shows the map, local recording time, input count and hash-sample count, with arrow-key and click selection, Enter or click to play, Delete to remove the file and Escape to close, refreshing after a deletion and skipping unreadable files. `REPLAY_PLAYBACK_OK` drives the whole path through the real keys, including the delete step. Two measurements from the previous round were revisited with evidence rather than left as caveats: the 17.6 ms sustained-tick outlier **did not reproduce** in clean runs (worst ticks 4.3–6.9 ms at the 64-unit cap, spread over tick indices 20–1556, so it is attributed to concurrent load), and the native full-match audit, which had lost focus and been stopped at 210 simulated seconds, now takes and re-asserts window focus itself and reports `focused=True` in its samples.

Replays are now a player feature rather than an audit tool. **F6** records the current match — the exact starting world as a snapshot, every external input (player and shift-queued orders, model decisions, scripted-player orders, external recruitment and construction) and a world-state hash every thirty ticks — and writes a small JSON file to the player data directory when pressed again. **F7** rebuilds the newest recording from its starting snapshot and plays it through the normal renderer, applying each recorded input on the tick it was captured and running the same rule layer; Space pauses, 1–4 set 1×/2×/4×/8×, Escape leaves, and a hash mismatch is reported on screen. A recording that begins mid-match carries its starting snapshot, so a game resumed from a save can be replayed. `--replay-verify=<file>` performs the same verification headlessly. Verified by `TESTS_OK 980` (five new file checks: round-trip, loaded reproduction, mid-match snapshot reproduction), `REPLAY_PLAYBACK_OK` inside `--ui-layout-audit` driving the real keys end to end, and `--replay-verify` on a benchmark recording (`REPLAY_FILE OK … entries=47 hashes=90 ticks=2700`).

Pathfinding pacing: at the 64-unit cap a whole-army order on the largest map cost a 33.7 ms burst inside one tick — 101% of a 30 Hz step — while a single path costs only 0.15–0.53 ms, so the burst and not the search was the problem. Ground orders now run through a planner with a per-tick budget of eight path computations (single orders, short hops and sea movement stay immediate), waiting units keep one queue place and only their newest goal, and a movement order with no path re-requests instead of completing, which also makes a save taken mid-request safe. The worst single tick fell to **5.9–11.6 ms** cold and 4.3–7.5 ms sustained (one 17.6 ms outlier), so the worst step anywhere is **17.6 ms, 53% of the budget**. A faithful HPA* implementation (Botea et al. 2004) was also written and measured first: it is correct — the routing benchmark validates every route — but 1.5–3x **worse** per burst on these mostly-open maps, so it stays off by default with the reasoning and numbers recorded. The flat search separately reuses its priority queue (allocation 14 KB → 2.3 KB per order, routes proven identical). Verified by `TESTS_OK 975` (eight new burst checks), `UI_LAYOUT_OK`, two consecutive byte-identical scripted runs, and the recorded new baseline where all twenty matches shifted timeline with **every winner unchanged (20/20)**.

Replay and divergence tooling: the simulation now exposes a stable `WorldHash()` and records every input that comes from outside it — player orders, model decisions, scripted-player orders, external recruitment and external construction — while rule AI is re-derived by re-simulation. `ReplayRunner` records a match, replays it against a freshly built world and compares the hash stream every 30 ticks; the first differing tick is printed with both hashes, so "these runs disagree" becomes a location. Verified by seven new rule checks (`TESTS_OK 967`: equal worlds hash equally, a restored world hashes like the live one, moving a unit changes the hash, a 45-second scripted fixture replays to `REPLAY_MATCH_OK` with 18 applied inputs, and a deliberately dropped input is reported as `REPLAY_DIVERGED tick=60`) and by `--replay-benchmark`, which does the same on three maps with the scripted combined-arms player for 90 seconds each (`REPLAY_BENCHMARK_OK`). Replays are an audit tool today: they are not yet written to disk or exposed in the UI.

Terrain height and shift-queued orders: rocks are no longer raised by a constant. A per-cell height field derived from each map's rock set gives a ridge spine one level above its rim, deepens the cliff wall and cast shadow to match, and draws scree faces on walkable land at the foot of long cliffs — 96 merged runs (60 rim cells, 250 interior cells) and 56 scree cells across the ten maps, where the old uniform raise produced 44 flat runs. The simulation does not read the field: **no rule, path, cost or balance value changed**, so `TESTS_OK 949` and the scripted matches stay byte-identical for the terrain slice. Separately, units now hold up to eight **shift-queued** player orders that run in sequence, draw as a fainter chain on the selected unit and survive save/restore; a plain order or Q replaces the plan, an unreachable leg is skipped instead of wedging it, and capture/mining loops stay direct orders. Verified by `TESTS_OK 960` (eleven new queue checks), `RA2_CONTROLS_OK` driving a real shift-click, `TERRAIN_GEOMETRY_OK` asserting the height field is a pure function of the rock set, `TERRAIN_OCCLUSION_OK` plus a new two-level review capture, `EXPANDED_MAP_RENDER_OK 10 maps` re-rendered, and `UI_LAYOUT_OK`.

Home screen: the setup menu is a single narrow vertical panel (440 x 648, two thirds of the earlier width) docked to the right edge, so the menu art stays visible, with two pages inside it. The first page answers "how do I start" with one battlefield entry that opens a full map-picker page (list on the left, live briefing on the right, confirm to apply), opponent pressure, guided training, Continue and one large **START SKIRMISH** button; a summary line under that button names the map, faction, opponent and AI mode it will launch and the first three buildings to place. Faction, unit-AI level, the optional local model (selector, refresh, API settings, request gap) and the artillery and naval drills with the AI monitor sit behind **Advanced settings >**, which becomes **< Quick start** to return. **Settings [F10]**, **Manual [F1]** and a new **Quit game** button are visible on both pages, closing the previously missing exit path from the home screen (Cmd+Q and closing the window already asked for confirmation). The start button, its summary line and the utility row are outside both pages, so switching pages cannot move or hide the primary action. Verified by 949 self-tests, `MAIN_MENU_OK quickPageControls=5 advancedPageControls=8 panel=(1060, 156) size=(440, 648) quit=visible` inside `--ui-layout-audit` (every control inside the panel, no two interactive controls overlapping, no page control running into the start/summary/utility rows, measured menu text fitting its box — including re-flowed wrapping text — no advanced-only control leaking onto the first page, exactly one page visible after a switch, the panel centre verified right of the screen centre and the panel verified narrower than it is tall), a new `--camera-render-audit --menu-render` capture path that also presses the quit button and confirms the confirmation dialog and cancel-to-home-screen path, plus `UI_LAYOUT_OK`, `QUIT_CONFIRM_SENT`, `TUTORIAL_FLOW_OK` (20 cases), `CAMERA_RENDER_OK` and the map-picker capture path (`MAP_PICKER_OK`, ten maps) re-run after the layout change.

Terrain relief and ground detail: rocks are no longer flat paint but merged plateaus with a raised top face, three shaded side steps, a lit rim and a two-pass cast shadow, submitted inside the unit pass in depth order, so a structure behind a plateau is partly hidden by its raised edge while a unit in front keeps drawing over it. The ground gained dirt trails from each core to the relay and its nearest deposits (176 segments across the ten maps, every cell checked on land), deterministic per-style surface decals and zoom-gated fine speckle that only draws at 1.2× or closer. Units and buildings gained size-aware contact shadows drawn from their own cell. Verified by 949 self-tests, `TERRAIN_GEOMETRY_OK` (ten maps: merged runs cover the rock set exactly, roads and decals stay on land and stay spread), a new `--terrain-audit` that compares real pixels of a structure behind a plateau with a soldier in front of it (`TERRAIN_OCCLUSION_OK behind=2775/5740 front=0`), `UI_LAYOUT_OK`, `CAMERA_RENDER_OK` and native opening/base/overview captures for all ten maps. Measured cost on the dense focused 4K fixture: ordinary frame interval median 16.67 ms / P95 16.82 ms / max 17.15 ms with no frame above 33.3 ms, and a `Main._Draw` callback of 4.15 ms median / 4.62 ms P95. Two consecutive `--skirmish-benchmark` runs are byte-identical (20 matches, zero differing lines). See `RENDER_PERFORMANCE.md`, `playtests/terrain-occlusion.log` and `playtests/skirmish-determinism.log`.

Audio pass: the melodic bed was replaced by a hum-only industrial drone (detuned root stack, frequencies snapped to exact loop multiples so the seam is inaudible, quieter combat layer when fighting is visible) and its default volume dropped from 0.3 to 0.18 with a one-time migration for players who never moved the slider. Weapon fire selects a cue per class (cannon, rifle, rocket, drone gun, anti-air, point defence, naval, siege, missile), shells report a launch, an incoming whistle at the target and an impact on landing, and unit or building destruction plays a distinct explosion. Rapid weapon cues are rate-limited, priority evicts the quietest voice, and the playback pool grew from six to ten voices. Verified by `TESTS_OK 949`, `MUSIC_LAYER_OK` ambient/combat plus `MUSIC_AUDIT_OK`, and `ROLE_AUDIO_OK` / `AUDIO_VISIBILITY_OK` / `AUDIO_SETTLEMENT_OK` / `AUDIO_PRIORITY_OK` inside the UI audit. Final subjective mix judgement remains yours.

Match opening view: every battlefield now centres on the player's own command core and opens at a scale showing about fifty tiles across (about 0.93× on a 96 × 72 theater, 1.0× on the compact 48 × 36 maps), instead of one fixed 0.35× factor that made buildings read as a plan. Home restores that view and the wheel still zooms out to the whole map. Verified by 947 self-tests, three consecutive UI/camera audit runs and native opening captures for all ten maps; the UI audit's popup-timing and focus expectations were made deterministic in the same pass.

The map catalog grew from six to ten battlefields: Glacier Strait (96 × 72 snow and a frozen sea channel with two land bridges), Canyon Pass (80 × 60 desert ridgelines with three crossings), Bitumen Flats (80 × 60 open oil plain with eight deposits) and Ashfall Atoll (96 × 72 volcanic crater island inside a landlocked sea). Each map carries its own terrain style and palette, so ice, sand, bitumen and basalt no longer render with the same ground; shorelines are merged into at most 76 polygons per frame on the ring map. New maps are appended at indices 6–9 and existing indices never move, so old saves stay loadable. Verified by 947 passing rule checks (up from 846, with new per-map cover/water symmetry, home-economy parity, buildable home sector, shipyard shore and cross-map sea-route checks), 20 guided-training cases, 20 completed scripted matches (all ten maps × two factions, 242–788 game seconds), the mining benchmark and native 10-map briefing and expanded-map captures. Human balance and fun remain yours to judge. See `NEXT_STEP_PLAN.md`.

Controls now follow Red Alert 2: the right mouse button orders units on a click and scrolls the view on a drag (4 px threshold, order issued on release), the battlefield edge scrolls while the pointer rests against it, Space jumps to the last witnessed event, Pause toggles pause, Escape opens the suspending battle menu, S/G/D/X stop, guard, deploy and scatter, control groups run 0–9, a double click selects every unit of that type on screen, and Ctrl/Cmd + right-click forces fire. The large-map default zoom moved from 0.2× to 0.35× and the zoom step from ×1.15 to ×1.3. Verified by 846 self-tests, byte-identical deterministic scripted matches, the twelve guided-training cases, the native camera audits and a new `RA2_CONTROLS_OK` audit that drives the real input handlers; the manual, sidebar hint and README text were updated in the same pass. See `NEXT_STEP_PLAN.md`.

Performance measurement and game-side simulation, drawing and UI cost were reworked and are now fully attributed; the numbers are in the acceptance paragraph above. In summary: complete successive-`FramePostDraw` interval accounting with fixture restore/report separated from gameplay and per-frame collection/allocation accounting; large-theater routing validated and measured by a new `--routing-benchmark`, with three simulation fixes (building occupancy collected once per path request, target acquisition in one ordered pass, A* without per-expansion allocation) that cut a 48-unit long-range order from 23–104 ms to 6.8 ms median and a long path from 131 KB to 8 KB of allocation; drawing and UI scratch-array reuse verified pixel-identical against the previous build, taking an ordinary frame from 136.3 KB to 81.4 KB of main-thread allocation; and two live-model matches plus a no-model/1.5B/7B control that separates the local-inference frame penalty from game cost. 846 self-tests pass and the twelve deterministic scripted matches are byte-identical after every change. See `playtests/dense-endurance.md`, `playtests/large-map-routing.md`, `playtests/model-concurrency.md` and `RENDER_PERFORMANCE.md`; a reproduced 900-second hybrid stall and the blocked-waypoint movement loop remain open.

A source-native five-minute dense sea/air/land workload (128 initial mobiles, 36 buildings, quiet audio) completes 18,000 samples without renderer errors or progressive latency/memory degradation. The packaged short baseline and source Debug endurance run have different configurations; their timing scope excludes snapshot restoration and is not full presentation interval measurement. See `playtests/dense-endurance.md`. Full performance acceptance remains open.

The normal debrief now compares both economies, units built, surviving combat units and remaining credits, with model counts explicitly labeled as both sides. Training keeps its compact report and graduation action. Final package, native 4K layouts and archive checks pass; see `playtests/debrief-summary.md`. This is feedback polish, not a balance change.

At checkpoint a203331, the macOS package passed the complete extracted archive/native suite forced to x86_64 under Rosetta: 846 rules, UI/quit/music, all tutorials, cached/direct geometry and six map previews. Live loaded-library inspection confirms the packaged x86_64 .NET host/runtime. See `playtests/intel-runtime.md`. Physical Intel hardware and older-system compatibility remain unverified.

The native Tempest/Bastion/Standard rules-only stall now completes at 416.99 seconds with paid repairs and actual debrief replay. Need-based repair-rover procurement and safe completed-retreat support remove the observed wounded-army deadlock. See `playtests/tempest-native-stall.md`.

The main menu has an original coastal-war background and adaptive synthesized music with separate volume, master mute and warning ducking. Native menu aspect ratios, real audio streams and clean audio shutdown were checked. See `playtests/menu-release-review.md` and `playtests/music-review.md`; final subjective art/mix acceptance remains open.

Water topology caching, viewport culling and batched animated ripples reduce the Tempest source fixture water draw phase from 16.511 to 0.554 ms. A 1800-frame normal-runtime 4K test reports median/P95 16.66/16.81 ms with UI and quiet audio, versus 18.86/22.63 ms before ripple batching. See `playtests/tempest-water-performance.md`. This is one repeated workload, not all-map/hardware/model performance certification.

Three new large maps bring selection to six, with up to 6912 cells and 75-tile base separation. Default zoom halves world tile size while UI stays unchanged. Source 835 checks, twelve guided cases, six-map native 4K camera/render checks and twelve completed Standard scripted matches pass. Large-map sustained performance and human balance remain open. See `playtests/large-maps.md`.

The post-standby-recovery Tidal/Veil real-model packaged match now completes naturally at 363.83 seconds and replays through the debrief. This resolves one rerun of the earlier timeout scenario, not all stochastic hybrid acceptance. See `playtests/release-hybrid-validation.md`. The user has explicitly deferred notarization execution; continue gameplay, art and performance work without treating that deferral as a technical pass.

Optional Ollama and OpenAI-compatible providers now share local-rule fallback and validated model order application. Menu configuration supports base URL, model, a session-only API key and a JSON-mode toggle. Native UI and real local qwen2.5:7b calls pass for both protocols. Unresolved requests leave local squads moving; stale non-engaged model holds return to the rules commander after 20 seconds, including after save/load, while explicit player orders remain intact. The full suite passes 800 checks. Complete late-game model strategy acceptance remains open. See `playtests/model-providers.md`.

The source tactical trace was stopped at the user-requested handoff. Healthy computer units retaining model `hold` orders are a concrete lead for the hybrid stall; no recovery fix is implemented. Source-only diagnostic logging is compiled but is newer than the accepted package. See `playtests/hybrid-tactical-handoff.md`.

A current-package real qwen2.5:7b Tidal/Veil/Standard native match reached the 900-second diagnostic limit with both cores intact, 33 mobiles, 279 applied orders and no transport/rendering errors. This fails hybrid late-game acceptance; the counterpart rules-only case completed. Source-only per-order and late tactical-state logging has been added to locate the task loop; it is not a gameplay fix or a new accepted package. See `playtests/current-hybrid-stall.md`.

The repaired package completed the same full native Tidal/Veil/Standard match with zero renderer errors and successful actual debrief replay. At native 4K, 22,410 frame intervals had median/P95 16.67/16.84 ms with peak 51 mobiles. Synchronous diagnostic screenshot work is included in timing; this single rules-only run does not establish dense-army/model-concurrency or overall performance acceptance. It closes the observed continuous-rotation regression. See `playtests/utility-rotation-full-match.md`.

The resumed full native packaged match completed and replayed but exposed 48 utility-vehicle triangulation errors at intermediate headings. Remaining convex faces now use explicit triangles. Source and final packaged native 360-heading sweeps pass with zero engine errors; the native runner now fails on logged ERROR entries even after a zero process exit. Independent 777-rule archive/UI/tutorial/naval validation passes. The repaired-package full-match rerun is recorded above; broader performance acceptance remains pending. See `playtests/utility-rotation.md`.

Harvesters and repair rovers now have articulated tread detail, sloped glazing, armor seams, lights and role-specific cargo/tool details. Native 4K inspection covers eight headings, both teams, three cargo states and normal game zoom, with zero renderer errors after planar-cabin and edge-on box fixes. Independent macOS archive validation retains 777 rules plus UI/tutorial/naval checks. Final art coherence and sustained performance remain open. See `playtests/utility-detail.md`.

Legal construction sites covered by visible enemy ground weapons now show an amber exposure hint while remaining buildable. Hidden enemies, air-only weapons, direct-fire terrain obstruction and missile minimum range are covered. Six new rule checks, 777 full packaged checks, native 4K hint/visibility inspection and independent archive/UI/tutorial verification passed. This is tactical feedback, not automatic construction prevention or a prediction of immediate fire. See `playtests/placement-threat.md`.

Post-mining full-match review completed all 18 map/faction/difficulty cases. The Standard baseline remains unchanged. A diagnostic-only construction policy that avoids observed hostile fire wins both coastal Standard cases, exposing repeated unsafe rebuilding as a confound in earlier all-loss results. Six paired policy cases complete; gameplay numbers and the exported 771-check package remain unchanged. See `playtests/post-mining-pacing.md`.

Automatic mineral selection now filters unreachable deposits; manual assignments explain blocked routes and model proposals are rejected before replacing orders. Standing cycles retry blocked fields, switch to known reachable alternatives and clear stale paths when exhausted. Five focused behavior checks and 771 full packaged checks pass, with independent archive/UI/tutorial validation. This is simulation reliability evidence, not visual, balance or sustained performance acceptance. See `playtests/ore-routing.md`.

Loaded harvesters now bypass a sealed nearest refinery for a reachable alternative, preserve cargo when no service route exists, and retry after terrain clears. Four movement/accounting/ownership checks and 766 full packaged checks pass, alongside independent archive, UI and tutorial validation. This repairs a source-identified return-routing failure without claiming whole-match balance or performance acceptance. See `playtests/delivery-routing.md`.

A depleted home economy can now recover through a scouted, reachable forward deposit using legal relay construction and actual salvage refunds. The director validates a viable site and sufficient funds before selling structures, preserves existing cargo/productive fields and waits for construction across save/resume. Twelve focused checks, 762 packaged checks, native 4K construction/mining inspection and independent Mac archive/UI/guided/naval validation passed. The fixture delivers 1120 in 80 elapsed seconds and later restores vehicle production. Six short Standard scripted match outcomes remain unchanged; human pacing and balance remain open. See `playtests/expansion-recovery.md`.

Friendly moving surface units now pass opposing traffic without replacing their assignments. Intermediate path nodes allow steering within the tile while final destinations remain precise; stopped firing batteries are excluded from movement avoidance. The original coastal mining deadlock is reproduced before the fix and now produces $4000 rather than $320 by 150 seconds. Nineteen focused traffic checks, 750 full checks, native 4K mining inspection and independent rebuilt Mac archive/UI/guided/naval checks passed. All six final Standard fortified diagnostics finish, but the scripted player loses every case and pacing is faster; balance remains open. See `playtests/surface-traffic.md`.

New skirmishes now use 48 × 36 battlefields with 33-tile core separation, compared with the previous 24 × 20 / 19 tiles. Runtime map dimensions drive navigation, fog, relay and minimap behavior; version 1/2 saves retain compact geometry. Continuous terrain scenery replaces empty perimeter grid, fog keeps terrain contours visible without exposing enemy entities, and the opening camera returns to the home sector. Native 4K views of all three maps, 731 checks, six complete paid-economy matches, and independent rebuilt Mac archive/UI/guided/naval validation passed. Initial coastal mining congestion was addressed in the layout; general crowd avoidance and human balance remain open. See `playtests/expanded-maps.md`.

Siege crawlers produced at factory rallies now deploy after arrival and can fire without a second order. Paid production, movement, save/restore, deployment delay and actual target damage are covered. A native compact Split Basin match recorded six player siege launches, core destruction and real debrief replay. The player still lost; this was a deployment fix rather than a balance claim. See `playtests/artillery-rally.md`.

Turret/photon placement and selection now expose explored ground coverage and terrain-blocked cells, with inactive-state feedback. Native 4K states and independent rebuilt 699-check macOS archive/UI/tutorial/naval validation passed. Eighteen paid-defense diagnostic matches exposed ineffective ridge-side tower placement; coverage-based placement improved weapon access, but short Split Basin defeats and overall pacing remain unresolved. Relay objectives stay disabled. See `playtests/defense-coverage.md` and `playtests/fortified-player.md`.

A source-only ground-relay objective experiment passed 695 checks and 12 full Standard combined-arms matches across two variants. Both variants secured the relay, but garrison results were mixed, both Split Basin cases still ended before four minutes and no computer cruise missiles launched. The candidate stays disabled and the exported infantry-art package is unchanged. See `playtests/relay-objective.md`.

Infantry now has equipment/armor detail and shared recruit art, barrel-aligned tracers and rocket health-bar clearance. Native 4K eight-heading/two-team/two-role before/after and wounded firing were inspected, with three-zoom helmet selection. A short mixed-army render sample measured frame P95 16.85 ms; this is not sustained or comparative performance acceptance. Rebuilt macOS archive passed 688 checks plus UI/tutorial/naval verification. See `playtests/infantry-art.md`.

Cursor construction guidance now shows the actual build validation reason or name/price beside the pointer, with battlefield clamping and HUD exclusion. Source native 4K valid/occupied/range renders were inspected; independent rebuilt macOS archive passed 688 standalone checks and UI/tutorial/naval validation. This improves placement feedback without claiming human balance or release acceptance. See `playtests/placement-hint.md`.

A bounded actual UI opening review identified construction hints requesting buildings already underway. Sidebar guidance now acknowledges pending power/refinery/barracks and low-power recovery with remaining time. Source 4K states and independent 688-check Mac archive with explicit countdown/UI/tutorial/naval verification passed. Interactive review was limited by tool timing and did not complete a match; no human-balance acceptance is claimed. See `playtests/construction-guidance.md` and `playtests/interactive-opening/notes.md`.

Aegis now has a shaded armored base and recessed energy emitter, shared catalog art, power/construction lighting and architecture-based picking that includes its formerly unselectable crown. Final packaged 4K interception/state/picking review caught and fixed a health-bar overlap. Independent 688-check Mac archive/UI/tutorial/naval validation passed. Broader art coherence and performance acceptance remain open. See `playtests/aegis-art.md`.

Sentinel catalog now shares its battlefield isometric structure instead of reusing the generic Aegis-like antenna symbol. Native 4K sidebar inspection, exported world rendering/three-zoom picking and independent 688-check Mac archive/UI/tutorial/naval verification passed. This fixes catalog consistency; final material/art coherence remains open. See `playtests/sentinel-catalog.md`.

Factory and shipyard rally validation now checks connectivity from launch exits; completed combat units prefer a currently available exit connected to their rally. A reproduced isolated-tile acceptance bug, paid tank arrival, actual UI rejection/preservation and naval connectivity checks passed among 688 rules. Six Standard combined-arms cases retained winners and durations; independent Mac archive/UI/tutorial/naval verification passed. See `playtests/production-rally.md`.

Refinery right-click ore assignments now direct actual newly produced harvesters, with reachable known-field validation, automatic reset, optional backward-compatible saved state, clear English guidance and an empty-queue marker. Final packaged native 4K input/rendering and independent 684-check archive/UI/tutorial/naval verification passed. See `playtests/refinery-rally.md`.

Automatic harvester recruitment now favors reachable underworked fields, counting queued workers and preserving explicit refinery selection and existing orders. Actual paid UI button checks, 675 standalone rule checks, six finished Standard combined-arms cases and independent Mac archive/tutorial/naval verification passed. Winners were unchanged; some progression timings changed substantially, so balance and native performance remain open. See `playtests/mining-production.md`.

The latest packaged Tidal/Veil Standard rules-only combined-arms native match completed at 223.35 seconds through core destruction and actual debrief replay. Native 4K frame P95 was 17.88 ms in this single non-isolated run. No ships appeared; forward mining became active late, while player income led before defeat. This narrows the next review toward early defense/deployment and worker allocation rather than proving balance or full combined-arms acceptance. See `playtests/player-defense-native.md`.

These entries are historical checkpoints. References to “current”, “pending”, or an unchanged package apply to the entry's checkpoint, not necessarily today's package. Use the acceptance status above and `dist/BUILD.json` for the latest build.

Idle player Tactical rifle/rocket/tank reserves now intercept visible ground raids near the core while preserving Basic/manual/model control and stopping pursuit after contact loss. A related Relaxed expansion-worker population overshoot is fixed. All 669 rule checks, 24 full scripted cases and independent rebuilt macOS archive/lifecycle/training verification passed. Overall scripted win rates did not improve; balance remains open. See playtests/player-defense.md.

Large infrastructure now requires 2.5-tile separation; pairs involving compact defenses retain 2 tiles. The 4K comparison favors clearer silhouettes over sprite shrinking. Existing dense saves retain their buildings. Refined-rule runs cover 24 unique policy/map/faction/difficulty cases (30 runs), and independent rebuilt macOS verification passed 664 checks plus tutorial/UI/naval coverage. Standard scripted difficulty became harsher, so balance and native full-match acceptance remain open. See playtests/building-clearance.md.

Alt/Option-click now cycles overlapping friendly structures, with English guide/manual text and named feedback. Three-zoom actual-input checks, native 4K rear-factory/sidebar inspection and independent rebuilt archive UI validation passed; standalone rules remain 660 checks. This improves access to occluded buildings without closing the dense-base visual issue. See playtests/building-cycle.md.

Revised core/front air-defense placement passed six ordinary-attack matches with unchanged winners, complementing the combined-arms/native coverage, and is now packaged. Independent macOS verification passed 660 checks and UI/lifecycle/training coverage. Dense-base 4K comparison rejected simple 0.82 sprite shrinking; normal art size remains unchanged, with shared drawing/picking bounds. Building occlusion remains open. See playtests/air-placement-rush.md and playtests/dense-base.md.

The source-native 4K Tidal/Veil combined-arms match completed in 426.25 game seconds and replayed via the actual debrief. Economy checkpoints show ongoing mining and full efficiency rather than a persistent path/power failure; player expansion income leads. Checkpoint images expose crowded building silhouettes. Native frame P95 was 18.09 ms, but PNG capture affects timing and this is not isolated performance acceptance. Package remains unchanged pending ordinary-rush comparison. See playtests/air-native.md.

Controlled Sentinel placement comparison exposed a rear Tidal/Bastion site with zero shots. Adding frontal approach coverage restored 61 observed shots in that case; all 660 source checks and six combined-arms matches passed. Tidal/Veil remains worse by winner outcome than the legacy policy, so native combat review remains necessary and the candidate is not packaged. See playtests/air-placement-front.md.

A source-only Sentinel placement candidate prioritizes core, observed-aircraft and building coverage using actual range and rock-line constraints. All 659 checks and six combined-arms matches completed, but Tidal/Veil changed from computer victory to defeat; the candidate is not claimed stronger and needs combat review before package promotion. Current macOS package remains the 655-check funding version. See playtests/air-placement.md.

A reproduced Sentinel funding failure is fixed: routine recruitment now preserves planned air-defense construction funds when a legal site exists. Actual ore delivery completes the defense; independent rebuilt macOS archive verification passed 655 checks and lifecycle/training coverage. Twelve full scripted Standard matches retained their winners, so this is procurement reliability rather than proven swarm-defense balance. See playtests/air-defense-budget.md.

Computer mining now supports four workers after completed refineries cover two distinct known live reachable fields. Actual paid production/delivery and independent rebuilt macOS archive checks passed among 652 tests. Twelve Standard baseline/combined-arms matches retained their previous outcomes; they do not demonstrate stronger computer expansion. See playtests/expansion-mining.md. The current package also includes the preceding combined-arms diagnostic policy.

A source-only economy/combined-arms player policy completed six Standard matches using ordinary funds and expansion. All six launched cruise missiles, five reached eight live Hornets, and Tidal/Bastion fielded player and computer frigates. Five player wins and 317–389-second matches leave AI response and pacing open. The exported package is unchanged; see playtests/combined-arms.md.

The latest exported build completed 36 rules-only baseline/defensive difficulty matches, all through core destruction in 198–584 seconds. No Atlas was produced, only seven matches included ships, and neither script exercises expansion or large air investment. This strengthens completion coverage but leaves the intended longer combined-arms pacing unproven; no balance values were changed. See playtests/current-pacing.md.

Loading a save now clears previous-world command feedback, preventing a future expiry from persisting after the clock moves backward. The extracted app passed the explicit restore assertion and independent 646-check archive/lifecycle suite. See playtests/load-feedback.md.

Successful right-click orders now provide a brief world-target pulse; rejected mining no longer counts as accepted feedback. Exported native 4K actual-input/expiry/depleted-mine checks and independent 646-check archive verification passed. See playtests/command-feedback.md.

The current exported app completed a native 4K Split Basin / Bastion / Standard rules-only match in 251.49 game seconds and replayed through the actual debrief. Frame median/P95 were 16.67/18.28 ms with prior apps still open; peak mobile count was 57. This adds native map coverage without claiming universal balance or performance acceptance. See playtests/split-native.md.

Large troop selections now use lighter corner markers and omit full-health bars while preserving wounded-unit bars and small-selection detail. Exported native 4K 64-aircraft healthy/wounded/single-selection checks and independent 646-check archive validation passed. See playtests/large-selection.md.

Aircraft group moves now allocate distinct bounded destinations with reduced crossing assignments, preserve exact single-aircraft clicks and protect settled player formations from passing aircraft. Opposite-corner/mixed-speed/64-drone production checks and exported native 4K formation rendering passed; independent archive verification passed 646 checks. Dense selection overlays remain busy. See playtests/air-formations.md.

The field manual and recruitment tooltip explain siege deployment, firing band, building priority and explicit targeting. Native 4K chapter inspection and rebuilt independent 638-check archive validation passed; see playtests/siege-guide.md.

Automatic artillery fire now prioritizes visible in-range buildings while retaining explicit targets and weapon constraints. Twelve full scripted map/faction/policy matches ended by core destruction; rebuilt independent archive verification passed 638 checks and lifecycle/training coverage. Shared input remains disabled after mixed-role and siege-objective gaps; diagnostic code is included. See playtests/siege-targeting.md.

Factoring identical static unit attributes preserved full input and reduced eight-Infantry prompts by about 16%, with matching ordinary and mixed-health/AI-level decisions and rollouts. Mixed roles gained no token benefit and changed one action. The candidate remains diagnostic-only; cache effects prevent a gameplay latency claim. Source 633 checks passed; see playtests/shared-facts.md.

A source-native Tidal Reach / Veil / Standard hybrid match with normal model settings completed naturally in 466.97 game seconds and replayed. Two ships were present, 178 orders applied, no request failures, and 323 combined-rule repair pulses recorded. Median/max response times were 9.25/17.2 seconds and frame P95 was 25.92 ms in a non-isolated environment; performance and tactical acceptance remain open. See playtests/tidal-native.md.

Medic model review now ignores unserviceable airborne patients while retaining ground-patient changes and local repair/stale-reply protection. Independent rebuilt archive validation passed 631 checks and lifecycle/training verification. Full-match model latency remains open; see playtests/repair-review.md.

The defense turret catalog thumbnail now shares battlefield geometry and materials. Source native 4K visual inspection and the rebuilt independent 628-check archive verification passed; see playtests/defense-turret-art.md and turret-catalog-archive.log.

Defense turrets now use a transparent armored foundation, shaded rotating gun and barrel-aligned tracer/flash. Exported native 4K eight-heading picking/construction checks and independent 628-check archive validation passed. Overall material consistency remains open; see playtests/defense-turret-art.md.

The opt-in support-cohort integration completed a source-native 4K match and actual debrief replay: 209.28 game seconds, 74 applied decisions, zero model errors, three accepted Medic decisions and 71 combined-rule repair pulses. P95 frame time was 27.43 ms and the slowest successful model reply was 20.4 seconds, so performance acceptance remains open. The candidate is disabled by default; opt-in diagnostic code is included in the latest package. See playtests/support-integration.md.

Separating wounded and healthy escort candidates improved support decisions: packed output passed eight single-unit cases and eight cohort priorities, while normal output still failed healthy escort. Both cohort formats completed a 30-second combined-rule rollout with 32 paid repairs and all eight rovers surviving. This remains source-only; dedicated support scheduling and native match latency require verification before promotion. See playtests/support-model-quality.md and support-task-results.json.

An isolated repair-role prompt passed 16 single-unit outcome checks, but a stronger eight-Medic cohort review found four rovers per format selecting healthy escorts despite known wounded candidates. The original legality-only cohort check was insufficient and has been corrected; the candidate remains disabled in normal gameplay. See playtests/support-model-quality.md and support-cohort-review.log.

Dedicated source-only support-model checks exposed unreliable repair/escort choices. Adding candidate health facts improved ordinary support but regressed critical retreat in normal output; a numbered-priority revision repaired retreat but regressed ordinary support. Both remain unpromoted. Existing local rules restored wounded allies and protected critical Medics, while healthy escort remains an observed model-quality gap. See playtests/support-model-quality.md. The macOS package is unchanged by these experiments.

Tank tracers now originate at the barrel tip using immutable firing facts, with a brief muzzle flash. Native source 4K eight-heading rendering was inspected, and the updated macOS archive passed 625 checks and lifecycle/training verification. See playtests/tank-fire.md.

Siege shells now have barrel-aligned launch flashes and visible arcing flight, retaining current fog visibility and existing impact timing. Exported native 4K rendering and independent 625-check archive validation passed. See playtests/siege-projectiles.md; this is a visual readability change, not a full-battle performance claim.

Local support now acquires nearby repair targets during model standby while retaining manual orders and explicit model positioning/escort. Actual paid healing and stale-reply protection passed among 625 checks, including in the independently extracted macOS archive. See playtests/repair-model-standby.md.

The packed ground-reply experiment also completed four alternating 24-unit runs, with all 96 orders accepted and identical decisions/rollouts. Candidate output used 199 versus 417 tokens; repeat timings vary substantially. Medic hold exposed a separate local support issue fixed above. Dedicated economy/role quality remains incomplete, so the candidate is disabled in normal play. See playtests/packed-ground.md.

Hybrid status now distinguishes delayed tactics (10-second pending request or 30-second queued work) from offline fallback, while explaining that local rules remain available. Exported native and independent 619-test archive checks passed. This improves feedback, not measured inference performance; see playtests/ai-delay-feedback.md.

AI-monitor context scans are now capped at 4 Hz between important events, including when the panel is hidden; actual model scheduling remains unchanged. Independent 619-test archive and monitor/recovery interaction checks passed. The native hybrid rerun completed and replayed; P95 24.73 ms versus prior 24.99 ms does not demonstrate a material FPS gain under differing battle/load conditions. See playtests/ai-monitor-cadence.md.

A real qwen2.5:7b native 4K match now completed naturally and replayed successfully: 32 responses, 148 applied orders, 0 request failures, 16 safeguarded rejections. Response median/P95 were 10.85/15.9 seconds and frame P95 was 24.99 ms; request ages reached 103.5 seconds. This closes one observed runtime lifecycle case, not hybrid performance or tactical-quality acceptance. See playtests/hybrid-native-match.md.

Hybrid model failures now use capped 5/10/20/30-game-second retry backoff with explicit local-rule fallback status and automatic recovery. Exported native injected-response checks and independent 619-test archive validation passed. Real-server concurrency remains unverified by this fixture; see playtests/ai-recovery.md.

An uninterrupted exported 4K native match completed naturally after 365.80 game seconds with normal rendering, HUD, quiet audio and the _Process accumulator; actual debrief replay created a fresh live world. One scripted rules-only case, with another game instance present, does not establish human acceptance or isolated performance. See playtests/native-match.md for measurements and the corrected interpretation of an earlier interrupted run.

The current exported package completed 54 deterministic headless full skirmishes (three scripted policies × three maps × two factions × three difficulties), all by core destruction within 194–810 game seconds, with no negative-credit or population-cap failure. This broadens simulation coverage; it does not certify human balance or native full-match performance. See playtests/release-match-matrix.md.

Compact catalog conditions now identify missing producers, terrain and power constraints without ellipsis. Exported native 4K inspection, measured text-width checks and independent 619-test archive validation passed; see playtests/catalog-conditions.md.

The interface now uses compact two-column illustrated cards, smaller type and a slate tactical backdrop. Exported native 4K and 16:10, 16:9 and ultrawide display-fit checks passed, as did card-boundary/interaction checks and independent 619-test archive validation. See playtests/interface-refresh.md.

Photon, repair and airborne firing now use distinct synthesized cues; cooperative photon links do not duplicate beam audio. Final native stream/priority/settlement checks and independent 619-test archive validation passed. Subjective mastering remains open; see playtests/role-audio.md.

Modal opening and loss of focus now clear interrupted pointer drags, including when auto-pause is disabled. Native exported focus/modal checks and independent 614-test archive validation passed. See playtests/modal-drag.md.

Added normal _Process performance coverage with wall delta, the 30 Hz accumulator, full UI and active quiet audio. Removing immediately overwritten legacy HUD assignments reduced measured update median from 2.510 to 2.321 ms; native 4K frame median/P95 were 16.66/17.65 ms across 1800 frames. Final exported runtime smoke and independent archive checks passed. No model concurrency or full uninterrupted human match is claimed; see playtests/runtime-cadence.md.

Double-tapping a stored control group within 400 ms centers the camera on surviving members while preserving zoom; empty/storage feedback is explicit. Final exported native input checks and independent 614-test archive validation passed. See playtests/group-focus.md.

Siege crawlers now have dedicated heavy chassis, cooling deck and long rail-barrel art. Final exported both-team/four-heading native rendering and independent 614-test archive checks passed. See playtests/crawler-detail.md.

Harvesters and repair rovers now have distinct heading-aware industrial silhouettes and cargo/service details. Native exported empty/full, both-team rendering and independent 614-test archive checks passed. See playtests/utility-detail.md.

Mineral deposits now use faceted amber clusters and low gray remnants on confirmed depletion, driven by player ore knowledge. Final exported native 4K captures and independent 614-test archive validation passed. See playtests/ore-detail.md.

Relay now has a faceted communications-tower model, ownership/capture/contest signals, visible-body capture picking and a correctly placed fixed minimap marker. Final exported native five-state/three-zoom checks and independent 614-test archive validation passed. See playtests/relay-detail.md.

Shipyard block faces now batch three surfaces per submission. Native fixed-frame RGB output is unchanged; isolated shipyard drawing fell from 0.2833 to 0.1934 ms while overall frame pacing remained close. Final native naval rendering and independent 614-test archive validation passed. See playtests/shipyard-batching.md.

A single-pass SeaApproach experiment preserved 160 differential cases and pixel-identical native output but did not improve shipyard/frame timing. Implementation and temporary tests were reverted; package unchanged. See playtests/sea-scan.md for rejected results and next investigation target.

Current UI/map presentation was remeasured at native 4K with 1800 dense combined-arms samples: median 16.66 ms, P95 17.52 ms, max 23.79 ms. Results are close to the prior baseline, with audio/model/full-runtime and active-route limitations explicitly retained. See playtests/current-ui-performance.md for current metrics and next profiling targets; older performance figures below remain historical.

Opaque slate unexplored terrain and a subtle public map outline distinguish the battlefield from off-map background. Native source/exported 4K checks and independent archive validation passed. See playtests/map-boundary.md.

Construction placement now keeps the active catalog card highlighted with persistent named placement/cancel guidance. Native source/exported selection and Escape checks and independent archive validation passed. See playtests/placement-selection.md.

Finished matches now isolate a once-only result cue and stop residual combat audio; new simulations clear previous playback. Actual-player assertions passed in headless and native exported UI runs, and independent archive verification requires the settlement marker. See playtests/audio-settlement.md.

Audio now prioritizes production/interface cues, missile warnings and results above combat/healing within the existing six-voice cap. Native exported-app and headless actual-player pressure assertions passed, as did the independent archive suite. See playtests/audio-priority.md; subjective audio quality and full-match mixing remain open.

Field manual chapter buttons now retain exclusive blue selection and reset scrolling on navigation. Source and exported native five-page checks passed, with the independent 614-test archive suite. See playtests/manual-tabs.md.

Current package includes the denser full-width UI (1440 × 900 base) and unified settings/manual typography, slider styling and borderless dimmers. Exported native 4K settings/manual/debrief captures and independent archive checks passed. See playtests/ui-polish.md and playtests/dialog-polish.md.

Current archive additionally passed explicit direct-rendering drone coverage in the --native verifier, including three-zoom selection/orders and post-run signature verification. Cached and direct body details were visually compared at native 4K/max zoom. This does not certify an 8K device or uncached performance; see playtests/drone-fallback.md and drone-fallback-archive.log.

Drone art now includes layered armor, sensor bay, rotor housings/fans, team lights and Hornet twin weapons. Shared cached/direct body definition keeps fallback visuals aligned. Native 4K interaction/visual checks and the exported --native suite passed, including 614 self-tests. See playtests/drone-art.md and drone-art-archive.log.

Player sidebar now explains missing/queued miners, absent local ore and confirmed map-wide depletion using player knowledge, with cargo-aware priority. Packaged ECONOMY_GUIDANCE_OK and the full --native archive suite passed (614 rules tests, UI, tutorials, naval training and native drone controls). See playtests/economy-guidance.md and economy-guidance-archive.log.

Computer economic recovery now respects confirmed depletion without consulting hidden ore amounts, preserving combat assets and still rebuilding delivery capacity for carried cargo. Current archive passed 614 self-tests, UI/tutorial/naval checks and native drone interaction/signature validation. Six support-enabled Standard scripted map/faction matches all ended in 250–373 simulation seconds. See playtests/exhausted-economy.md; universal endgame/stalemate and human balance acceptance remain open.

Independent archive verification now supports --native. The exported app passed actual renderer/cache initialization, rotor-area selection and manual moves at three zoom levels, max-zoom capture, and post-run signature verification, alongside 609 self-tests and existing UI/tutorial/naval checks. See playtests/drone-input.md and drone-input-archive.log.

Drone bodies now reuse high-density startup textures with corrected alpha, live weapon direction and direct-geometry fallback. Native 4K max-zoom cache hits/visual comparison, final matched performance and actual exported-app startup passed. Independent archive verification passed 609 tests and all existing UI/tutorial/naval checks. See playtests/drone-body-cache.md and drone-cache-archive.log.

Menu model timing controls now follow the selected mode, preserving the value while hidden/disabled in rules-only play. Mode-switch UI assertions, native 4K menu review and independent package verification passed; see playtests/menu-ai-controls.md and menu-ai-archive.log.

Main-menu save entry now previews validated match time/map/mode and explicitly distinguishes backup recovery, absent and unreadable saves. Temporary-file checks, native 4K menu rendering and independent archive/UI/tutorial/naval verification passed; see playtests/save-entry.md and save-entry-archive.log.

Trackpad pan/pinch events now navigate the battlefield with cursor anchoring and HUD isolation. Packaged event-level checks and the existing UI/tutorial/naval suite passed. Physical trackpad acceptance remains open; see playtests/trackpad-camera.md and trackpad-archive.log.

Catalog build/recruit cards now display thin actual-work progress meters with waiting-state color. Native 4K rendering and packaged UI/609 self-tests/tutorial/naval checks passed; see playtests/production-bars.md and production-bars-archive.log.

Paused unit command controls now match keyboard behavior: Hold/Auto and AI/retreat settings are disabled and callback-guarded during suspension, then re-enable on resume. Independent packaged UI, 609 self-tests and tutorial/naval checks passed; see playtests/paused-commands.md and paused-commands-archive.log.

Pause presentation now follows the full battlefield dimensions and centers its keyboard guidance. Pause/focus loss cancel active drags, and Escape resumes before cancelling a pending attack command. Native full-screen rendering and independent packaged UI/tutorial/naval checks passed; see playtests/pause-responsive.md and playtests/pause-archive.log.

The interface refinement adds consistent button/menu/tooltip states, smaller resource typography and taller-screen sidebar expansion (playtests/ui-refinement.md). Independent archive checks passed again; see playtests/ui-refinement-archive.log.

The current Mac archive was built at 2026-09-09T23:19:55.301854+00:00. It includes the graphite contextual sidebar, full-width responsive canvas, Blackout power-grid behavior, computer support funding/targeting, temporary battle-menu suspension with native popup focus handling, and previous-quicksave backup/recovery. Independent extraction passed 646 self-tests, UI lifecycle/camera/minimap/menu/save-recovery/core-alert checks, six complete tutorial map/faction cases including direct graduation to a fresh skirmish, complete naval training/service/retry/graduation, checksum/CRC and signature verification. The debrief now separates results and statistics and offers direct graduation from successful training to a normal skirmish. The package also includes validated source-asset inventory and project asset notes. Core damage now raises a timed, rate-limited clickable locate warning. Training graduation now explicitly preserves the current map and AI mode. Frigate hull drawing now batches four planar faces in one submission. See playtests/frigate-batching.md and frigate-batch-macos-archive.log; naval graduation evidence remains in playtests/naval-graduation.md; core-alert evidence remains in playtests/core-alert.md; asset evidence remains in playtests/asset-inventory.md and UI evidence remains in playtests/debrief.md and tutorial evidence in playtests/tutorial-flow.md. The prior 18 support-enabled scripted matches finished; the computer used support in three Standard cases (playtests/support-budget.md). This is not human balance certification. It remains an ad-hoc signed development build, not notarized.

Current native dense-defense benchmark after drone body caching at actual 3840 x 2160: 1,800 instrumented samples, frame median 16.66 ms / P95 17.21 ms after the drone art pass, unit draw phase mean 3.723 ms. Hornet/Wisp mean CPU drawing fell about 48%/71% against the retained direct-body baseline. This single-machine synthetic sample excludes audio/model concurrency and does not establish sustained 60 FPS. See playtests/drone-art.md and drone-art-performance.log for current measurement, and drone-body-cache.md for the preceding optimization; earlier measurements and the rejected rotor-polyline experiment remain historical evidence. Full human-played match acceptance, coherent final art, balance, clean-machine/Intel execution, distribution signing and Steam validation remain incomplete.

The dated progression notes below are historical evidence. Their references to "current" packages and "archives predate" describe the state at that earlier checkpoint, not the package above.

## Release requirements

- [ ] Complete fair tactical skirmish: independent fog, minimap, scouting, line of fire, counter roles, neutral objectives and useful expansion.
- [ ] Distinct playable factions and selectable maps with validated starts/navigation.
- [ ] Reliable individual hybrid AI (local reactions plus Ollama tactics), player control/stances, bounded prompts, reconnect/error UX and measured latency.
- [ ] Balanced computer economy, difficulty options, recovery, no indefinite unresolvable match.
- [ ] Onboarding tutorial, tooltips, coherent English interface and objective feedback.
- [ ] Persistent settings, pause menu, versioned safe save/load, resume and restart.
- [ ] Cohesive art, animations, impacts, destruction, audio, accessibility/volume options.
- [ ] Rule, AI contract, save compatibility, UI, complete live-match and performance tests.
- [ ] Standalone Mac application, packaged local-inference setup instructions, license/asset provenance, version and release notes.
- [ ] Clean-machine-equivalent launch/export test; signing/notarization constraints documented and resolved where necessary for intended distribution.

Evidence lives in PLAYTEST.md and test output. The playable development build has not yet satisfied all release acceptance gates.

Packaging progress: version 0.1.0 now exports as a universal macOS app with bundled .NET runtimes, player setup instructions, dependency notices and a checksummed archive. The latest extracted archive passes 314 checks outside the repository; earlier standalone Apple Silicon native checks also resumed real-model gameplay. Public signing/notarization, clean-machine setup and Intel execution are not yet verified, so the distribution gates remain open. See LOCAL_BUILD.md.

Latest local package refresh includes default fullscreen, screen-fitted window mode, camera zoom/pan/reset, minimap navigation, fixed-size world labels and current hybrid AI. The final ZIP was extracted outside the repository and passed 314 rule checks plus the actual UI/camera input audit, signature and integrity validation (`playtests/camera-archive-verification.log`). The verifier now requires the UI/camera audit for future archives. This does not close native input, Windows, clean-machine or complete-match release gates.

## Future-war local package refresh

The Mac app and ZIP now contain cooperative photon arrays, economics-aware computer construction, ground standing missions and the fusion-plant art pass. Extracted outside the repository: 347 self-tests, sidebar/settings/camera/minimap UI audit, checksum/CRC and ad-hoc signature verification passed. The archive verifier now rejects runtime ERROR output even when success markers are present. Evidence: `playtests/future-war-archive.log`. This remains a local development build: Windows, clean-machine compatibility, notarization, full-match balance, naval gameplay and the remaining art/content gates are not complete.

## Rules-only package refresh

The current local Mac app/ZIP now includes optional-model entry, 2.4-second mining batches, tactical shell evasion, miner/ground mission recovery and result-sidebar isolation. Independent extraction passed 358 rules checks and UI checks including required MATCH_FLOW_OK and TUTORIAL_MODES_OK markers, plus checksum/CRC/signature verification. Evidence: `playtests/rules-release-archive.log`, `playtests/rules-release-ui.log`. README and bundled instructions describe optional model setup. This is not release completion: native offline/tutorial play, clean-machine distribution, Windows, naval/future-aircraft content, remaining art and full-match balance remain open.

Windows packaging progress: official 4.7.2 .NET templates were downloaded and the project cross-exported as x64 on Mac. The ZIP includes the game, PCK, bundled .NET runtime, notices, build status and a PowerShell diagnostic script. PE architecture, required files, ZIP CRC and SHA256 passed (`playtests/windows-package-structure.log`). Neither the executable nor the diagnostic script has been executed on Windows. This is structural evidence only; Windows display/input/audio/save/full-match validation and public distribution remain open. See WINDOWS_BUILD.md.

Windows packaging follow-up: exports now start from an empty output directory and preserve the previous generated folder in `.build-cache`, preventing stale runtime files from entering a new package. The refreshed ZIP passed independent temporary-directory extraction, checksum/CRC, safe member and duplicate checks, x64 PE validation, required notices/runtime files, runtime-version consistency and diagnostic-script freshness. The runtime script now also requires tutorial, Atlas/Aegis and camera audit markers. Evidence: `playtests/windows-archive-verification.log`. This still does not prove Windows execution or public release readiness; neither the PowerShell script nor the game has been executed on Windows here.

Movement reliability follow-up: building approach selection now checks reachability of free adjacent tiles in distance order. Previously the nearest free tile could be isolated by rocks, stranding a unit despite an accessible alternative side. A regression fixture verifies the isolated-neighbor case, actual repair-AI assignment, movement around the obstruction and restored building health, plus a fully enclosed target with no fabricated route. Build passed and all 492 simulation checks passed (`playtests/building-approach-tests.log`). This fixes one routing failure, not all crowding/chokepoint behavior. Existing distribution archives predate this movement fix.

Repair-cover consistency: repair rovers now require a clear terrain line before restoring health or charging credits. Local repair reachability uses the same condition for in-range targets, while accessible routes around cover remain valid. The manual-order regression verifies no through-rock healing/billing, followed by an actual detour and successful repair from clear terrain. Build passed and all 494 checks passed (`playtests/repair-cover-tests.log`). This uses the existing rock line-of-sight model; it does not add building occlusion. Local distribution archives still predate this and the preceding approach fix.

In-game role guidance now explains shipyard shoreline placement/water rally/repair, Drone bay aircraft roles and paid service, Sentinel air-only targeting and Photon cooperation/full-power requirements in Build tooltips. Recruit tooltips explain local scout/interceptor/coastal-guard behavior and terrain-limited repair; the training entry message points players to these controls. All text remains English. Build passed with zero warnings/errors. This is contextual help, not completion of an advanced combined-arms tutorial or native tooltip-layout review; those remain pending. Archives predate this text update.

## Current development package refresh — 2026-09-09

Both local Mac and Windows archives were rebuilt after the factory, barracks and drone bay art pass and the latest naval AI, repair routing and rendering changes. Mac export completed its standalone 513-check run. The final ZIP was independently extracted outside the repository; checksum, CRC, signature, simulation and UI/lifecycle checks passed (`playtests/current-macos-archive.log`, `current-macos-ui.log`). These are automated fixtures on the development Mac, not a clean-machine or full-match acceptance test.

Windows was freshly cross-exported from the same worktree; package structure and archive checks passed (`playtests/current-windows-package.log`). Native Windows execution is still unverified. Both remain 0.1.0 development builds, not public release candidates. Mac remains ad-hoc signed and not notarized; Windows remains unsigned. Drone bay source retains the documented alpha-1 corner residual. Art, full-match acceptance, balance, performance, clean-machine/platform testing and Steam work remain open.

Field manual added to source: five English pages reachable via F1 or a visible button. UI audit passed modal input blocking, page switching and restoration of live/paused state; existing building-picking, naval and match lifecycle checks also passed (`playtests/field-manual-ui.log`). Native render audit captured all five pages at 3456×2160 (`playtests/field-manual-render.log`); the air/sea page was visually inspected for legibility, scroll affordance and modal layout (`playtests/field-manual-air-sea.png`). This is reference guidance, not proof of full human onboarding. Current archives predate this change.

Quit flow: Settings now exposes Quit game, with an English confirmation warning for unsaved live matches. Cancel restores the previous pause state; game camera and commands are blocked while the dialog is open. Opening the game's own dialog is distinguished from switching to another application, avoiding a reproduced false focus-pause on cancel. The existing OS close action is unchanged. Build passed, complete UI audit passed (`playtests/quit-flow-ui.log`, QUIT_CANCEL_OK), and a separate process emitted the real confirmation signal and exited normally with status 0 (`playtests/quit-confirm.log`). This verifies confirmation wiring and cancellation behavior, not a full native mouse interaction or cross-platform dialog appearance. Archives predate the change.

Leaving a live match via the sidebar now opens the same protected confirmation flow as quitting. Cancel retains the current simulation, credits, unit count and prior pause state. Confirm invokes the existing menu transition, which cancels the session and clears tracked inference. The result-screen menu action stays direct because the match is already finished. Build and complete UI audit passed (`playtests/leave-match-ui.log`, LEAVE_MATCH_OK). The audit activated the actual sidebar button, canceled once, then confirmed and verified menu/sidebar/inference state. It did not exercise an actual in-flight HTTP request; cancellation under load remains covered only by the separate inference audits. Archives predate this change.

Naval drill added: the main menu now offers a five-step rules-only exercise on Tidal Reach with a provided support base and $2600 training budget. Players build a coastal shipyard, produce a frigate, manually sail at least two tiles, fight a damaged hostile frigate, then return to a shipyard for paid repairs. Loss of the training ship produces defeat and Play again restarts the naval exercise. QuickSave and support powers are disabled for this scenario; normal match/load initialization clears training state.

Build passed; `playtests/naval-training-flow.log` verifies the actual menu-button signal, real construction/production, manual sailing criterion, real combat damage, paid full repair, victory UI, retry and reset to ordinary skirmish. Initial testing exposed insufficient prebuilt power, which was corrected with a second power plant. Existing UI/lifecycle suite passed (`playtests/naval-training-ui.log`). This is a simulation-backed automated lesson walkthrough, not yet a native mouse-driven playthrough or validated difficulty/accessibility experience. Native lesson layout and complete human interaction remain to check. Current archives predate this lesson.

Naval audit shutdown note: immediate exit after driving the victory UI initially emitted ObjectDB warnings. The audit now awaits audio settlement. One subsequent run still reported two retained objects; a verbose diagnostic and the next normal run exited cleanly. This was intermittent and is not claimed conclusively fixed; retain it as a shutdown observation for longer lifecycle testing.
