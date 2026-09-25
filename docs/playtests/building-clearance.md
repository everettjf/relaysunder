# Building clearance candidate

Compared 2, 2.5 and 3 tile center spacing using six Standard combined-arms scripted matches per spacing. All 18 completed by core destruction with ordinary funds, actual building APIs and population/credit invariants. The clearance override is diagnostic and affects both teams. Art size and navigation occupancy were unchanged.

| Clearance | Player wins | Duration range | Player missile-launch matches |
| --- | ---: | --- | ---: |
| 2 | 6/6 | 335–444 s | 6/6 |
| 2.5 | 4/6 | 192–444 s | 4/6 |
| 3 | 1/6 | 196–421 s | 2/6 |

The 4K layout comparison reconstructs early building choices from the Tidal/Veil runs. It uses first occurrences (up to three power plants and two refineries, one of other kinds), completes those structures for display, and keeps original art size and identical camera. It is a placement illustration, not an exact simultaneous live-world snapshot: structures may have been destroyed or under construction during the real runs. The 3-tile case had repeated drone-bay replacements, which are deliberately not overlaid in this visualization.

Visual judgment favors 2.5: silhouettes separate materially compared with the dense 2-tile block without shrinking the detailed art. Three tiles drives more production to the base edge and sacrifices five of six scripted technology buildouts before missile launch. The 2.5 candidate still loses both Split cases early; no universal balance improvement is claimed. Basic power/refinery/barracks/factory/drone-bay construction occurred in all cases; failed tech progression is not the same as inability to fit a factory.

Source now proposes 2.5 as the normal construction clearance. Existing structure positions in saves are retained; future builds use the new spacing. This only changes the placement exclusion radius, not the occupied pathfinding cells or damage/cost stats. Full unit/UI/tutorial/save validation is in progress and the macOS package is unchanged. The first rule run exposed an old defense fixture whose northern site is now too close to the core; its site was moved outward while preserving the opposite-direction coverage test.

Evidence: building-clearance-2.log, building-clearance-2.5.log, building-clearance-3.log, building-clearance-results.json, clearance-layouts.json, building-clearance-native.log, clearance-2.png, clearance-2.5.png and clearance-3.png.


## Refinement after rule validation

The initial uniform candidate failed the existing missile-defense construction regression: a legacy dense base could no longer place an Aegis close enough to protect its core. This is a real defensive-deployment concern, not merely a test coordinate issue. The candidate was refined so two large infrastructure buildings require 2.5 tiles, while any pair involving Turret, Sentinel, Aegis or PhotonArray retains the former 2-tile separation. Large production silhouettes gain room while small static defenses can protect existing bases. The earlier 18-match matrix used uniform spacing and does not validate this refined rule; its full regression and tutorial verification remain pending.

Added explicit checks for rejecting a crowded build without charging, permitting a paid diagonal build, retaining completed structures through an old-spacing save round trip, and applying new spacing only to subsequent construction. The macOS package has not been replaced by this candidate.


## Refined-rule verification

The large/compact distinction passes all 664 source rule checks and the complete source UI audit. Twelve Standard full matches completed: baseline player lost all six at 196/226/216/252/213/214 seconds; combined-arms results were 385 win, 529 loss, 228 loss, 220 loss, 294 loss and 376 win. This is a material difficulty/tempo shift, not a cosmetic-only change. A full difficulty comparison is pending before deciding package promotion. Cost/damage remain unchanged. The English field manual and occupied-building response now explain construction clearance.


The refined-rule full difficulty run completed all 18 cases: baseline wins 6/6 Relaxed, 0/6 Standard and 0/6 Veteran. This preserves a forgiving scripted entry difficulty but is not human balance certification. The six Standard cases duplicate the preceding baseline run; there are 24 unique refined policy/map/faction/difficulty cases across the runs, not 30 independent matchups. Raw evidence: building-clearance-final-difficulties.log. Final export and independently extracted tutorial/save/UI checks are in progress.


## Packaged candidate

The macOS package built at 2026-09-10T00:25:24.881309+00:00 includes the refined large-building clearance and compact-defense exception. Independent extraction passed 664 rule checks, UI/lifecycle, all six map/faction tutorials, naval training and integrity/signature checks. Saved dense structures are preserved by the explicit round-trip regression. This is a verified local development build, not final human balance or native-full-match acceptance of the new spacing. Evidence: building-clearance-export.log, building-clearance-archive.log and building-clearance-archive-ui.log. Earlier pending/source-only statements above describe intermediate checkpoints.
