# Release gate — Signal Front 1.0

This is a release objective, not a relabeling of the prototype. Completion requires evidence for every gate. macOS is the current delivery priority; Windows work is deferred per the user's September 9 direction (see MACOS_PRIORITY.md). Steam distribution remains part of the intended delivery scope. Local packaging alone does not close those gates. Do not publish/upload without an explicit destination request.

## Current acceptance status

The user requested a wrap-up, TODO handoff and source commit/push. Development is paused at the playable checkpoint; remaining release gates are deferred. See [TODO.md](../TODO.md) and [EVIDENCE_INDEX.md](EVIDENCE_INDEX.md). This handoff is not public-release acceptance.

The authoritative package identity is `dist/BUILD.json`: version 0.1.0, built at 2026-09-10T05:49:22.165149+00:00. It is a local ad-hoc signed macOS development build with bundled arm64 and x86_64 runtimes; it is not notarized. Independent extraction passed 777 standalone rule checks, UI/lifecycle checks, all six map/faction tutorial cases and naval training. See `playtests/utility-rotation-archive.log`.

Playable match flow and packaging are implemented. Release acceptance remains incomplete: human play and balance, coherent final art/audio, hybrid decision quality and latency, sustained performance, clean-machine and Intel execution, and intended Steam distribution. Scripted completion and automated checks do not close these gates.

## Development evidence — newest first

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
