# Environment and HUD polish

Scope: [visual plan](../../ENVIRONMENT_UI_POLISH_PLAN.md), full-bleed battlefield scenery,
and larger completed-building construction influence. Baseline: `db3f39d`.

## Delivered changes

- Original Blender kit: 8 rock/snow pairs, 6 low vegetation modules, four periodic ground
  materials, feathered blend mask and retained editable source. Grass has broad color
  variation and clustered tufts; snow has capped rock silhouettes; soil has warmer road
  and foundation transitions. Art does not change collision, navigation or fog visibility.
- Ground, edge-connected water and fog continue outside map bounds to the screen edge.
  Removed the internal operational outline. Input, minimap and simulation retain map bounds.
- Completed non-core buildings project 14 tiles instead of 9 (about 2.4 times the area).
  New and resumed games use the larger radius; old replay snapshots retain the original
  rule. Core and relay radii stay unchanged. Forward sites still require scouting.
- Dark blue-gray HUD selected after same-scene paper/dark comparison; larger production
  icons, distinct prices/status/progress. Bilingual native review also checks icon-region pixels rather than relying on downscaled
  screenshot previews.
- Gentle vegetation sway, visible-ground snow and bounded vehicle dust. A localized,
  persisted setting reduces environment motion, including water animation.

## Visual evidence

PNG captures remain local under this directory, following the repository capture policy.
`review-final/` contains actual authored Basin, Snow and Desert maps at 1600 × 1000,
paid mature-base construction, natural-fog opening views and matched English/Chinese HUDs.
The close views deliberately reveal the terrain for art review and keep simulation hashes
unchanged. They are controlled fixtures, not evidence of an organically played match.
`review-paper/` is the paper-HUD candidate; `review-legacy/` uses old environment art and
paper HUD with the same fixture and framing. `baseline/` is the original-source capture.

`terrain-final/` covers eight environments at two zoom levels, with front/behind pixel
occlusion checks at 4K and 1600 × 1000. `full-bleed-final/` covers opening and camera
zoom extremes without the old internal wire. `fog/`, `ui/`, `locale/`, and `glyphs/`
contain camera/minimap, layout, translation and font render evidence.

`video.log` records a 24-second 1080p/30 fps moving-combat clip, retained locally at
`.build-cache/environment-combat.mp4`. It uses the protected 384-unit fixture and is
an art review, not natural-play or performance evidence. The final frame was visually
checked for readable factions, effects and uncropped UI. A temporary 1080p project
override was removed after recording.

## Verification

- Rules suite: `TESTS_OK 2460`, including actual paid placement twelve tiles from a
  completed building, scouting requirements, destruction, snapshot roundtrip and old radius.
- Native review, eight-environment terrain audit, pixel occlusion, fog/camera, map extent,
  UI captures, Chinese locale and glyph checks passed (`native-checks.json`).
- Source UI layout audit passed, including camera inputs, placement, selection, save recovery,
  minimum-window geometry and contrast. Packaged checks also exercise the motion preference.
- Original environment atlas has safe alpha margins, matching bare/snow footprints,
  periodic materials and mipmaps. Inventory: 87 assets with retained provenance.
- Strict localization: 931 entries, zero pending. Documentation references pass.

## Performance and limits

`performance-summary.json` retains the admissible measurements and the exclusion method.
Three attempted ABBA blocks had at least one focus or resolution mismatch; no complete
block is represented as passed. The comparison uses all fully focused 4K baseline runs
and the two fully focused final-source runs, with 384 protected units and optimized builds.
Round quantiles are averaged. This is a short controlled-load comparison.

| Metric | Baseline | New | Change |
|---|---:|---:|---:|
| Sampled draw calls | 1908 | 1901 | −0.4% |
| P95 frame interval | 21.13 ms | 20.96 ms | −0.8% |
| Post-warmup texture memory | 250.5 MB | 262.3 MB | +4.7% |
| Warm-cache Load Game | 205.9 ms | 209.0 ms | +1.5% |
| Warm-cache Main::Start | 233.2 ms | 247.8 ms | +6.3% |

Relative frame/texture budgets are met in those samples. Stable 60 fps is **not** achieved.
Startup uses a separate four-run ABBA; its two engine phases overlap and must not be added.
Process lifetime includes shutdown, so it is not time-to-interactive. See
`performance-final/startup-comparison.json`. Raw attempts are preserved for transparency.

## Normal-match regression

`natural-match.log`: native Frontier Expanse/Bastion, standard rules-only opponent,
scripted ordinary player orders, no protected health, resets or simulation acceleration.
The match ended by destroying the enemy command core after 330.34 simulated seconds
(333.94 wall seconds), with up to 59 living mobile units. The real debrief button started
a fresh playable world. This run overlapped export work and other capture windows; its
frame timings are **not** used as performance evidence.

## Candidate delivery

Final candidate exports clean implementation revision `1422072`; standalone package rules
suite: 2460 passed. The earlier candidate passed the full existing archive verifier
(`archive-initial.log`). After replacing the unnecessary language repaint with a pixel
assertion, the final archive passed checksum/CRC, signature, source-independent runtime,
layout/settings, localization and the native three-environment bilingual icon check
(`archive-final.log`, `package-ui.log`, `package-locale.log`, `package-review.log`).
The final archive's application was extracted to a temporary directory and launched with
system-only PATH and external DOTNET/COREHOST variables removed.

Local deliverables:

- `dist/Signal Front-macOS-local.zip` and `dist/Signal Front.app`.
- `.build-cache/environment-combat.mp4`: 24-second art review clip.
- This directory's `review-final/` and `.build-cache/environment-package-review/`: screenshots.

Archive SHA-256: `ef3cd636c516b0160ce9ad8cd9c1936d470c4d5e92ff48398baec55958da5b74`.
The package is a local development candidate, not a notarized public release.
No GitHub Actions workflow exists; the local engine and archive checks are the gate.
Later commits only record verification evidence and do not change the candidate runtime.
