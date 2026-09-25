# Playtest record — 2026-09-08

This file is a historical playtest archive. Use the current release gates in [TODO.md](../TODO.md), [RELEASE.md](RELEASE.md), and [EVIDENCE_INDEX.md](EVIDENCE_INDEX.md) to determine today’s blockers.

## Standalone macOS development package

- Exported version 0.1.0 using the matching official Godot 4.7.2 .NET template. The app contains arm64 and x86_64 binaries and .NET 8.0.25 runtimes; native execution was verified only on Apple Silicon.
- Added a reproducible export command, correct ExportRelease solution configuration, ARM texture import and native ad-hoc signing. Export validation checks logged errors as well as exit status: an early failed C# export returned exit code zero. The initial built-in signature also failed at launch; the final native signature verifies and launches.
- The final app passed 134 built-in checks outside the repository working directory. The final ZIP was then extracted to a fresh temporary directory: deep/strict signature verification and all 134 checks passed again, exit code zero. ZIP CRC and SHA-256 verification passed.
- The archive contains player instructions, BUILD.json with runtime versions, Godot notices and both .NET runtime notice sets. It is approximately 126 MB. Ollama and model weights are separate prerequisites.
- Native standalone UI loaded the existing forward-mining save and resumed real qwen2.5:7b calls. At the defeat settlement at 3:45, cumulative accepted orders had risen from 34 to 69. The monitor recorded ten calls, median 9.2 seconds, P95 13.7 seconds, zero failed calls and zero rejected orders. Longest due wait reached 57.8 simulation seconds. This unattended player-base loss verifies the runtime path and settlement, not competitive balance.
- This is an ad-hoc-signed local test package, not a notarized public release. Clean-machine setup, Intel execution, full-match balance and acceptable model turnaround remain unverified or unfinished.

Environment: macOS, Apple M3 Pro, Godot 4.7.2 .NET, .NET SDK 10.0.201, local Ollama `qwen2.5:7b`.

## Verified directly in the game window

- English menu renders correctly with built-in font; model discovery finds qwen2.5:7b.
- Deploy creates the map, both cores and 7 mobile units on each side.
- Drag selection selects the friendly squad; right-click moves it through the central passage.
- Sidebar reports Player control after an explicit order and real Ollama decision counts afterward.
- Q restores autonomous control; pause overlay freezes battle and resume continues it.
- AI level toggle changes selected units from TACTICAL to BASIC.
- Observed the completed match: **VICTORY**, command core destroyed, 96 seconds, 37 applied Ollama decisions, 2 friendly survivors.
- Play again restores both cores to 650 HP, resets decision/request counts and selection, and supports pause.
- Returning to the menu, refreshing models, redeploying and attack-moving were verified after cancellation-lifetime repair.
- An earlier live match also reached a logged defeat after 137.7 seconds and 35 applied decisions.

## Automated evidence

Build: zero warnings, zero errors.

Headless rule + live Ollama suite: **18 checks passed**. One actual four-unit request returned four valid applied decisions in 8.42 seconds (final rerun: 5.11 seconds). This is an integration measurement, not an FPS benchmark or a guarantee for other models.

## Issues found and addressed

- Missing Chinese glyphs: user selected English-only UI; removed system font dependency and translated UI/model rationales.
- Infinite production-less standoffs: added armed-squad elimination and 240-second core-health tiebreak; nearby core recovery supports retreat behavior.
- Deceased selection entries: remove them from selection.
- Pending-response revisions protect manual orders and AI-level changes.
- Model discovery uses an application-lifetime token, independent of cancelled matches.
- Final status now says Match complete instead of leaving an inference-in-progress label.

## Current boundaries

This is the first battle slice, not the full economic RTS. There is no production, fog, save/load, sound, model benchmarking screen or Steam integration. Collision avoidance is basic; walls block movement but not firing. LLM decisions take seconds; units execute existing intents between requests. All map information is available to both teams in this slice. Presentation uses code-drawn original shapes.

# Milestone A — economy playtest (2026-09-08)

The earlier record above is historical and describes the pre-economy prototype.

## Actual window interactions

- Started with $1200, one core, two guards and a harvester.
- Built a power plant, refinery, barracks and vehicle factory by clicking map tiles. Observed funds deducted, construction progress, prerequisite unlocks and power supply/demand.
- Observed harvester cargo fill and unload; credited income funded further buildings and infantry/tanks.
- Opened RECRUIT, queued infantry, then tanks and a repair rover. Watched queue countdowns and produced units on the battlefield. Set a rally point by right-clicking with the producer selected.
- Used selection and manual attack orders to bring produced tanks into combat.
- Observed refinery/barracks destruction disable their production options while the surviving factory continued completing paid orders.
- Completed an actual economic game: **DEFEAT at 254 seconds**, core destroyed with mobile units still alive, **59 applied Ollama decisions**. This demonstrates removal of the previous army-loss and four-minute end rules. Pacing remains fast and unbalanced; this is not yet the targeted 12–18 minute demo.

## Findings addressed

- Contradictory model prompt caused premature attacks: AI guard mission now rejects long-range attack/advance for the first 150 seconds. Manual player attacks remain available.
- Faraway harvest targets disrupted economy: each miner has a work radius and receives a preferred eligible ore target; out-of-sector commands are rejected.
- Menu hid its battle HUD after returning from play.
- Settlement migrated from fixed seven-unit statistics to income and production totals.

## Automated validation

Economic and live-model suite passed 40 checks before two additional guard/work-radius assertions were added. Final run results are recorded below after execution. Tests cover actual simulation state changes, not screenshots alone. A real Ollama response for four mobile units, including a harvester, passed validation in 7.49 seconds.

Current limitations: no fog/minimap or sound; single-cell building collision footprints; limited separation and no projectile-wall obstruction. LLM latency increases tactical sluggishness as armies grow. See README for exact controls and rules, and ROADMAP for B–D.

Final validation: build succeeded with **0 warnings / 0 errors**; **42 checks passed**, including the two guard/work-radius assertions and an actual four-unit Ollama response in **5.00 seconds**. Final UI was relaunched and manually tested for surrender settlement (income/production totals), Play again ($1200, fresh units/ore), pause, and return to menu. The final window was left on the menu.

## Tactical visibility iteration

- Implemented independent team visibility, persistent explored terrain, informational minimap and rock-blocked line of fire.
- Same-team model batches include currently visible opponents only. Ore quantities are remembered per team and refreshed only in vision; hidden depletion does not alter the minimap or preferred-ore intelligence.
- Build: 0 warnings, 0 errors. **51 checks passed**, including actual four-unit Ollama decisions in **15.17 seconds**. Tests now include hidden resource changes and rescouting, along with scouting, fog closure, wall obstruction and mixed-team request rejection.
- Native Godot manual test: deployed from menu, selected guards with Tab and right-clicked into unexplored territory. Observed newly revealed terrain on the battlefield and minimap. After guards were lost, explored terrain remained dimmed and current enemy presence disappeared. Latest build was relaunched and verified for opening fog and pause.
- Remaining visual issue: remembered ore labels can be partially covered at a fog boundary. Full-match tactical balance, static enemy-building memory, camera interaction and performance validation remain open; this is not a release candidate.

## Combined-arms foundation

- Added recruitable Rocket Team ($120, barracks) and Siege Crawler ($320, factory), role tooltips, distinct launcher/barrel silhouettes, weapon-specific reloads and target-class damage. Computer recruitment includes both roles.
- Siege range is 2.5–6.5: allied vision can enable long-range fire; rock obstruction still applies. It currently fires direct shots, without deployment or delayed impact warnings. Those and full-match balancing remain open.
- Final build passed with 0 warnings/errors. **56 checks passed**, including real Ollama decisions for a batch containing a harvester, rocket team and siege crawler (**7.65 seconds**). Added counter-damage and actual minimum-range firing checks.
- Native manual play: built power, refinery, barracks and factory through normal UI; queued two rocket teams, one siege crawler and one tank; saw all four finish production (7 total mobile units, queues empty). Six recruit buttons and queue text fit without overlap.
- Fixed fog clipping ore labels by rendering remembered quantities after the fog layer. Latest build manually relaunched: the opening deposit showed the full `7840` quantity. Returned to the menu after verification.
- This validates production and combat-rule foundations, not balanced complete matches or release readiness.

## Counterable siege and artillery drill

- Siege units deploy for 1.25 seconds, reset deployment on movement, and launch fixed-position shells with a 1.2-second visible warning and 0.85-tile enemy-only impact radius. Shells do not home after firing; impact is resolved even if the firing unit is subsequently destroyed.
- **57 rule checks passed** after the siege simulation build, including deployment, delayed damage, movement dodge, impact damage and redeployment. Final UI build also completed with 0 warnings/errors. No new live-model call was required for the unchanged inference contract in this iteration.
- Added an explicitly scripted Artillery drill, independent of normal Ollama skirmishes. Manual commands remain available; Q explains manual training instead of starting inference. The drill has success/failure and retry.
- Native play confirmed red INCOMING rings before damage. In the final build, moving the tank into minimum range produced **VICTORY at 7 seconds**, tank **220/220 HP**, battery destroyed. Play again restored both units and warning circles. This is a focused training scenario, not a complete-match balance test.
- Recruit role tooltips were being overwritten by production requirements; combined both texts. Enlarged the menu to contain the new drill button.
- Also verified the failure path: leaving the tank stationary resulted in DEFEAT at 25 seconds with a readable suggestion to close the distance. Returned to the main menu.

## Central relay objective

- Added a public central relay: rifle/rocket capture in eight uncontested seconds, opposing armed mobile presence contests, abandoned progress decays, ownership provides rock-blocked six-tile vision. Ownership and capture status are explicitly public; nearby enemy identities remain visibility-filtered.
- Same-team Ollama snapshots now contain the public relay and allow validated infantry `capture` missions. This objective can be contested during the opening guard period; long-range autonomous base attacks remain restricted.
- Build passed with 0 warnings/errors. **66 checks passed**, including capture, contested progress, persistent relay sight, recapture removing old-team sight, target validation and a real mixed-role Ollama batch (**10.12 seconds**).
- Native gameplay: deployed normally, selected starting guards and right-clicked the relay. Observed `RELAY / ALLIED`, ownership color, expanded minimap visibility and the `Relay secured` notice. Withdrew the guards toward base; the relay remained allied and enemy forward buildings remained visible through its vision.
- Full-match balance and a recovery economy are still open. This objective adds a tactical reason to leave base; it does not prove the release gates complete.

## Persistent skirmish save/load

- Added validated version-1 JSON quicksave with flush-and-replace writes. Captures units and manual authority, construction, production queues, economics, ore, map obstacles, explored terrain/ore intelligence, relay state and pending shells. Loading creates a replacement simulation only after parsing/validation, cancels the old request and invalidates unit revisions.
- UI: F5/Save, F9/Load, menu resume; loads pause first. Training/completed matches cannot overwrite the active-skirmish save slot.
- Final build: 0 warnings/errors. **72 rule checks passed**, including economy/queue/authority restoration, shell/relay restoration, continued economy consistency, malformed/unsupported saves, completed-but-blocked production and atomic disk round-trip.
- Native manual test: saved with $1050 and a power plant at 105/350 HP with eight seconds of construction remaining, advanced the game, then F9 restored the unfinished plant, starting funds and paused state. Returned to the menu and used Load saved skirmish; resumed with Space, observed construction advancing and local inference restarting.
- One quicksave slot only. Full late-game saved-match comparison and crash/disk-full injection remain unverified. The save feature does not complete the settings/onboarding/packaging release gates.

## Audio feedback and persistent settings

- Added original deterministic PCM synthesis for button, completion, warning, shot, impact, victory and defeat cues. Uses a bounded six-player pool and visibility-filtered battle events. This introduces no third-party sound assets.
- F10/menu audio overlay provides volume, mute and a test cue. Opening pauses play; closing restores previous pause state. Settings persist in ConfigFile, with finite/type validation and a non-trapping close path on write failure.
- **74 checks passed**, including deterministic nonempty PCM and distinct result cues. Final native build passed with 0 warnings/errors.
- Native UI test: adjusted volume to 0.35, enabled mute and saved. Inspected persisted settings; restarted the app and verified slider position and enabled mute. Restored 0.55/unmuted. Loaded paused skirmish, opened settings, closed with Escape and confirmed the game remained paused. Test sound button was exercised; subjective listening/mixing and final device-output quality are not established by screenshots or PCM checks.
- Technical references: https://docs.godotengine.org/en/stable/classes/class_audiostreamwav.html and https://docs.godotengine.org/en/latest/classes/class_configfile.html .

## Recovery economy and mining assignments

- Added health-scaled completed-building salvage (50% nominal value multiplied by remaining HP fraction, plus full queued-unit costs), excluding cores. Recovered buildings lose production and supply immediately. Player and computer share the same operation.
- Computer reserves refinery/harvester recovery funds, can salvage military infrastructure, and suppresses discretionary military recruitment while recovering. Existing paid queues continue. This is not a guarantee of recovery with no remaining assets.
- Automatic new/fallback mining targets use explored intelligence and the work radius. A known but unsurveyed deposit remains eligible for inspection; known depleted deposits do not send miners to unscouted enemy ore. Right-clicking known ore assigns a player-controlled mining mission with a specific error on invalid assignment.
- Final build: 0 warnings/errors. **79 checks passed**, including surveyed depletion, unknown manual target rejection, salvage accounting, core protection and computer refinery reconstruction after credits were reset to zero.
- Native manual test loaded the existing skirmish, completed and salvaged its power plant: credits changed from $1050 to $1125 and power fell to 20. Selected harvester and right-clicked ore: `Player: harvest`, persistent cargo 160/160, clear missing-refinery feedback and mining assignment notice were visible.
- Full economic wipeout, late-game stalemate rules, expansion construction and difficulty balancing remain open release work.

## Guided economy and AI training

- Added eleven event-driven lessons: selection, movement, power, refinery, delivered income, barracks, rifle production, factory, tank production, relay capture and explicit delegation to a real local AI decision. Training cannot overwrite a skirmish save; replay restarts the lesson.
- Initial native run exposed autonomous troops leaving during slow lessons. Fixed by withholding inference for the first ten manual lessons. Existing mining jobs and all economic rules still execute normally. Final lesson enables local inference; there is no scripted decision presented as a model response.
- Also made a right-click on the relay issue persistent player capture orders to rifle/rocket units, preserving the task until Q or another command.
- Tutorial implementation tests passed in the **83-check** suite. Final gameplay fixes built with 0 warnings/errors. Replayed the final native build through selection, movement, power/refinery/income, barracks/rifle and factory/tank production; observed zero AI orders throughout these manual stages and guards staying in place. Sent four units toward the relay; infantry showed `Player: capture`.
- Final native full run completed all eleven lessons in **200 seconds**, with **14 applied real Ollama orders** only after reaching the delegation lesson. Selected rifle squad displayed `Ollama: advance` and a decision reason before the training-complete settlement. The command core remained intact; this was tutorial completion, not an ordinary combat victory.
- Play again reset to lesson 1 with $1200 and fresh units. Existing recruit/build tab selection persists on restart (minor UI polish still open). First-time-player usability and complete campaign teaching coverage are not claimed by this guided run.

## Two selectable battlefields

- Added map definitions and menu choice for Ashen Crossing and Split Basin. Split Basin uses parallel broken ridges, different ore placement and a warmer ground palette. Map ID is saved/restored; older version-1 saves default to the original map.
- Restart now returns production UI to BUILD. Map title appears in the battle HUD.
- Final build: 0 warnings/errors. **96 checks passed**. Each map validates wall-free starts/deposits, both sides reaching the relay and all ore, an alternative invasion route after blocking the first route's intermediate cells, map save/load preservation and 150 seconds of computer economic development.
- Native manual test selected Split Basin, deployed, sent guards to the relay and observed successful allied capture and central visibility. Saved this match, returned to the menu, selected Ashen Crossing, then loaded: the game correctly restored paused Split Basin with its ridge layout and relay ownership.
- Full-match pacing, faction balance and expansion defense are not established by navigation tests. These remain release gates.

## Initial faction variants and support abilities

- Added Bastion's 15% vehicle health and improved paid repair pulses; Veil's 15% combat/repair mobility. Shared roster and silhouettes remain; these are faction foundations, not complete independent technology trees.
- Factory support uses visible targets, $400, full power, 90-second cooldown and a 2.5-second interruptible warning. Siege Pulse launches three fixed-area shells. Blackout Field suppresses enemy building weapons/production for ten seconds; it leaves power supply and repairs active. Computer support is explicitly part of the rule-based director.
- Build passed with 0 warnings/errors. **109 checks passed**, including faction tradeoffs, hidden-target rejection, cooldown, damage delay, blackout/expiry, factory destruction interruption, save restoration of active blackout and pending support, and single activation after restore.
- Native Bastion run built power, refinery, barracks and factory, captured the relay and successfully called Siege Pulse against the visible enemy barracks. Quicksave at 115.73 seconds contained 37 applied real Ollama orders, faction IDs 1/2, $1520 spent (the $1120 building chain plus $400 support), cooldown ending at 191.67 seconds and enemy barracks at about 322/400 HP. The native screenshot showed the accepted cast and cooldown. The short incoming warning was not captured in this run.
- Native Veil run repeated the economic opening and relay capture, then successfully cast Blackout Field. At 1:33, the screenshot showed the enemy barracks labeled BLACKOUT, 87 seconds remaining on support cooldown and 33 applied real model orders.
- F9 during the Veil game correctly restored the paused Bastion save, Siege Pulse with 76 seconds remaining, $2560 and 37 applied orders.
- No full-match faction balance conclusion follows from these short feature runs. Native warning legibility under heavy combat, interruption counterplay, unit silhouettes and support balance remain to be evaluated.

## Relay construction and forward mining

- Relay ownership now grants construction within six tiles on currently visible sites, with a two-tile exclusion around the relay itself. Existing buildings survive ownership changes. Core construction radius remains 6.5 tiles.
- Completed friendly refineries extend a harvester's service area to nearby known deposits (up to five tiles, capped by its configured radius). Manual assignment, model preferred targets, validated replies and the harvesting cycle use the same service-area rule. Model harvest replies also reject unexplored deposits.
- The computer director can invest in a scouted refinery expansion when it owns the relay, has a factory and at least $650. Uses ordinary build validation and costs.
- Final build: 0 warnings/errors. **118 checks passed**, covering forward construction, incomplete refinery rejection, actual mining income, loss of relay ownership, destruction of refinery service, saved forward structures and computer expansion investment.
- Native new-match run captured the relay, built home and forward refineries, and recruited a harvester from the forward refinery at (14,5). At 116.57 seconds, the deposit at (15,3) had fallen from 8000 to 6000; the new harvester #25 held 80 cargo and displayed Ollama: harvest, with one applied decision. The match had 34 total real model orders, $4000 earned, $1000 spent and $4200 available. This is an economic feature test, not a complete match or balance verdict.
- Income accumulates quickly when military spending is withheld. Next balance work should measure complete matches and sustainable production, alongside AI latency at the unit cap. Relay snowballing and forward construction proximity to enemies need evaluation before release.

## AI scheduling and live latency visibility

- Added bounded urgency bonuses for wounded and newly delegated units, with growing wait priority so repeated urgent work can be overtaken. Batches remain same-team and at most four units; manually locked units remain excluded.
- Added F8 live monitor with wall-time request duration, rolling last-64 median/P95, eligible count, simulation-time request gap, failed calls and rejected orders. It stays live without pausing the match. Accepted decision timestamps are persisted for selected-unit age; older saves default to no timestamp. Request statistics reset on load/restart.
- **121 checks passed** after the scheduling change, including simulated 48-unit coverage, wounded priority and exclusion of manually controlled wounded units. Build: 0 warnings/errors. The 48-unit check does not measure real inference performance.
- Native resumed skirmish displayed the monitor correctly and continued simulation. First two completed real calls were about 8.2 and 12.3 seconds, with zero failures/rejected orders at that snapshot and 40 cumulative accepted orders. This is a small sample, not a stable percentile benchmark.
- Native inspection exposed queue age incorrectly including historical save time. Fixed it to track eligibility in this session; rebuilt successfully and verified the final native load displays 0.0 seconds while paused, with 21 eligible units and reset statistics.
- Model throughput remains a release concern. Queue scheduling does not by itself make per-unit model refresh timely at the unit cap. Measure compact prompts and batch alternatives next; do not replace failed model decisions with hidden scripted intents.

## Compact local-model transport

- Added compact fields with explicit unit identity/action/target and model-selected reason codes. English explanations are fixed expansions of those codes, not free-form generated reasoning. Unknown, duplicate and missing identities reject a complete response; revision and gameplay validation still apply. Original transport remains available to the comparison harness.
- Initial compact prompt incorrectly emitted -1 for the harvester's ore target. The comparison caught 3/4 valid orders. Explicit compact-field harvest instructions fixed this; no scripted replacement target was inserted.
- **125 deterministic checks passed** with compact decoding and malformed-contract cases. Build succeeded with 0 warnings/errors.
- Final eight-call A/B/B/A real qwen2.5:7b comparison passed all 32 orders. Opening verbose: 5.17, 5.80 seconds; compact: 3.71, 3.99 seconds. Combat verbose: 9.66, 6.38 seconds; compact: 7.71, 4.39 seconds. Across these small fixtures the averages were 6.75 versus 4.95 seconds (about 27% lower). Warm-cache and prompt switching affect timing; this is not a general latency guarantee.
- Combat fixture includes a damaged tank, repair rover, rocket and artillery with visible enemies. Both transports produce legal orders, but choose some different tactics. Legal-order coverage does not establish equivalent tactical strength.
- Native final-build resume accepted model requests with no failures or rejected orders in the observed monitor snapshot. At 2:32 it had 26 eligible units and 40 cumulative accepted orders; first two resumed calls measured 8.3 and 14.2 seconds, and the longest request gap was 35.7 simulation seconds. Later the selected forward harvester showed two accepted decisions and continuing deliveries; cumulative orders reached 48.
- The larger native world therefore did not reproduce the small-fixture latency improvement. Compact output alone is insufficient: world snapshot/input cost and refresh latency remain release gates. Keep this limitation explicit and measure snapshot reduction next.

## Grouped compact world observations

- Added separate ally/enemy tables with explicit row columns. Preserves the previous visible observation IDs, roles, health and rounded positions; faction membership is encoded by the table. Existing 30-observation selection remains unchanged. This does not expose additional fog data.
- Added model-reported input/output token counts and prompt/output evaluation duration to BrainResult, logs and the optional F8 monitor. Missing metrics default to zero; no decision behavior depends on them.
- An initial single-table format caused a rocket to choose a friendly attack target. Validation rejected it and the benchmark failed. Replaced it with explicitly named ally/enemy tables; no invalid target was silently repaired.
- Final build: 0 warnings/errors. **127 checks passed**, including observation visibility and exact compact field/identity preservation.
- Final real-model benchmark uses 24 mobile units on each team and four requested units, with identical input data across formats. All 32 decisions in eight opening/combat calls passed rule validation. Opening named/table input counts: 1380/1108 tokens (19.7% fewer); combat: 1592/1250 (21.5% fewer). Each response used 90 generated tokens.
- Named opening calls: 3.85/3.75 seconds; grouped: 6.67/3.71. Named combat: 3.80/3.77; grouped: 7.05/3.73. Named snapshots were already cached by earlier comparisons; grouped first calls evaluated input for 2.98/3.32 seconds, then about 0.04 seconds on repetition. Output generation stayed around 3.7 seconds. Do not claim that this cache-confounded wall-time comparison establishes a gameplay speedup.
- Run `--ai-input-benchmark` to repeat static inference fixtures; full-match latency and tactical strength still need separate validation.
- Native final-build resume: at 2:37, four completed calls had median 8.9 seconds and P95 12.4, with 26 eligible units, zero failures/rejected orders and 48 cumulative accepted decisions. Last call reported 1355 input tokens / 4.4 seconds and 90 output tokens / 4.6 seconds. Longest request gap reached 41 simulation seconds. The F8 timing row rendered legibly without overlap.
- The live game still has substantial refresh delay. Reducing input keys alone does not solve it; next investigate event-triggered reconsideration and avoiding redundant decisions for unchanged ongoing missions. During continued observation enemy forces destroyed the undefended forward refinery and harvester; no balance conclusion follows from leaving the player's army unbuilt.

## Event-triggered per-unit reconsideration

- Added session-local review state for accepted model orders. It changes request eligibility only; movement, target choice and new intent remain the existing model/rule pipeline. Stable jobs retain their current action.
- Reconsideration reacts to damage, changed visible nearby enemy IDs, nearby wounded allies for repair units, known ore/service access, armed-unit relay/phase changes, AI-level changes and lost attack/repair targets. Q is immediately due; manually locked units are excluded. No hidden enemies enter the trigger snapshot.
- Review backstops: safe harvester 60 seconds, safe repair rover 20, other safe units 30, nearby enemies 8. These are eligibility intervals after accepted responses, not guaranteed inference turnaround times. Context is captured at request time, so damage during inference is detected after accepting that reply. Loading drops review caches and requires new reviews.
- Final build: 0 warnings/errors. **134 checks passed**, covering stable orders, periodic review, damage during inference, new threats, manual authority, non-triggering cargo changes and fresh reviews after load.
- Native fresh match built power/refinery. At 0:58, selected harvester #4 displayed Ollama: harvest, two lifetime decisions, 40-second AI age and ongoing ore extraction. Eight completed calls had median 2.6 seconds/P95 7.4, with four due units and 3 seconds longest due wait. This is an opening sample, not a full-army latency guarantee.
- At 1:33, H showed Player: hold with the same two accepted decisions, confirming manual authority while other model requests continued. The monitor then had eight due units and a 22.2-second longest wait; later the queue reached 43.7 seconds as the computer army grew. Event filtering reduces unnecessary requests but does not prove adequate large-army throughput.
- Pressing Q changed the selected miner to Pending: hold. After a real reply it returned to Ollama: harvest with three accepted decisions, 6-second decision age and 80/160 cargo; credits resumed increasing. Final native screenshot was paused with this result. No scripted harvest order was inserted to replace the pending model reply.

## Batch-local observations and result visibility

- Replaced blanket building-first observation selection with a bounded round-robin share for each requested unit. Visible current targets lead each unit's nearest-neighbor list; fog filtering happens before selection. The model still chooses every returned intent.
- 138 deterministic checks plus three real-Ollama checks passed (141 total). New fixtures cover more than 30 visible buildings, separated requested units with nearby enemies, retained current targets, unique bounded output and empty batches.
- Native debug build loaded the expansion save and accepted ten new decisions (34 to 44 cumulative). First calls accepted 2/2 in 6.1 seconds and 4/4 in 12.4 seconds. This verifies live integration, not improved speed or tactical strength.
- With F8 open, surrender closed the diagnostic panel and exposed the result and Play again/Main menu buttons. F8 after settlement did not reopen it. No new inference starts after simulation completion.
- Large-army throughput remains unresolved. The observation change fixes information prioritization; it does not establish a latency improvement.
- Native Play again returned to a fresh $1200, three-unit opening, with the result hidden and normal controls restored.

## Explicit surrender settlement

- Surrender now ends the simulation with an explicit winner and `You surrendered` reason, preserving the command core instead of artificially destroying it. Repeated surrender cannot rewrite the result.
- Result presentation is independent of active simulation ticks, so a paused match can settle immediately. The same presentation path handles core destruction and training completion.
- Native verification loaded the expansion save paused at 116.57 seconds, then surrendered without resuming. The result displayed DEFEAT / You surrendered, 34 AI orders and the unchanged 1500 HP core.
- Build passed with zero warnings/errors; 141 deterministic checks passed. Native Main menu returned successfully after the paused surrender. This source revision has not yet replaced the previous standalone archive.

## Distribution refresh after surrender fix

- Re-exported current source successfully with zero build warnings/errors. The exported application passed 141 checks.
- Added `tools/verify_macos_archive.py` for repeatable final-archive verification: SHA-256, ZIP CRC, required instructions/notices, deep/strict signature verification, and an extracted application self-test from a temporary directory.
- The refreshed archive passed all these checks, including 141 checks in the extracted app. The prior note that the surrender source revision was not packaged is now superseded.
- This validates this Mac's archive/runtime path; it does not establish clean-machine readiness, Intel execution, public notarization or gameplay balance.

## Selectable opponent pressure

- Added Standard, Relaxed and Veteran economy profiles. They control director cadence, recruitment timing, strategic army target, producer queue depth and earliest support spending. No income, cost, unit attribute, fog or model-intent advantages are introduced. Shared autonomous staging remains 150 seconds.
- Relaxed targets 12 mobile/reserved units; Standard/Veteran target 24. Recovery mining can exceed the strategic target but remains subject to the global cap. Multiple refineries now count already queued harvesters before ordering another.
- The menu selector and HUD expose the profile. Save roundtrips preserve it; version-1 saves without the field default to Standard and unknown values are rejected.
- Build passed with zero warnings/errors. **151 deterministic checks passed**. At 150 simulated seconds without mobile model orders, Standard produced 21 units and reserved 24, Relaxed produced 9 and reserved 12, Veteran produced 21 and reserved 24. These are economic-policy fixtures, not full-match difficulty rankings.
- Native Relaxed run selected the option, built a power plant and refinery, earned credits and accepted 22 real Ollama orders. Saved paused with $3310, then changed the menu selection to Veteran and loaded the save: HUD correctly returned to Relaxed, with the same credits and order count. The original quicksave was backed up before this test and restored afterward; the test save is retained in the local build cache.
- Native tool key dispatch temporarily failed to locate the window while the process remained live. Reacquiring the app and using the visible controls completed the test without restarting the match.
- Full matches across both maps/factions and all profiles remain needed to tune the actual challenge. These initial profiles do not close the balance release gate.
- Native Veteran new-match selection also rendered the correct HUD profile with the normal $1200 opening. Export completed and its standalone application passed 151 checks.

## Complete native Veteran skirmish — Ashen Crossing

- Played the existing native build from the $1200 opening to natural core destruction, Bastion versus Veil on Veteran. No simulation cheats, time acceleration or artificial victory trigger were used. Manual tool inputs introduce substantial delay compared with a human player.
- Built power, refinery, barracks and factory; captured the relay, lost it and contested it again. Recruited rifles, rockets, tanks, a repair rover and siege crawlers; used Siege Pulse on visible enemies, replenished losses and attempted a defensive recovery after factory destruction.
- Fog correctly rejected an attempted support cast after losing relay sight. A later visible cast charged its cost and entered cooldown. Factory destruction removed vehicle production; infantry production remained available while its barracks survived.
- Natural defeat at **306.87997 simulation seconds**, **$3200 earned**, **18 units produced**, **75 accepted model orders**. The result remained visible with both restart/menu actions available. This verifies an actual economic and combat loop through settlement, not fair matchup balance.
- Captured console output contains **30 calls**, mean **8.6 wall seconds**, median **9.05**, P95 **12.1**; source durations are rounded to tenths. At 3:52, the native monitor showed 16 due units, longest due wait **136.3 simulation seconds**, zero failed calls and 21 rejected orders. This exceeds acceptable tactical responsiveness.
- The quantitative record is in `playtests/veteran-ashen-full-match.json`, transcribed from the native process console. The shared Godot log did not retain a complete match segment after other headless runs, so it was not used as a complete-match source.
- Rejections need reason-specific instrumentation: stale manual revisions, vanished/hidden targets and illegal model intents are currently pooled. Do not interpret all rejected replies as model hallucination.
- Observed usability issues: a disabled factory button gave insufficient explanation while barracks construction was pending; dense formations overlapped visibly near the relay, making individual selection and battle reading difficult.
- Next priorities: separate rejection causes and queue age per unit; reduce obsolete work while preserving genuine model intent; improve formation spacing and prerequisite feedback; then repeat complete matches on Relaxed/Standard and the second map. No release balance gate is closed by this single defeat.

## Per-unit inference diagnostics

- Added an Apply overload returning rejection categories while preserving the existing boolean API and rule behavior. Distinguishes missing units, changed revisions, active player locks, unavailable/friendly/hidden attack targets, unarmed attackers and opening attack restrictions; other action rule failures remain a grouped category.
- Main logs each requested unit ID, team, simulation time, age since last request, priority and trigger; each rejected reply records its action, target and reason. The age logged here is time since last request, not continuous due-queue residence.
- Development launcher now uses a unique `.build-cache/game-XXXXXX` log for every native run, so headless validation cannot overwrite the match trace. Verified against installed engine CLI help and native launch.
- Build passed with zero warnings/errors; **155 checks passed**, including separate stale-revision, player-control and hidden-target diagnostics and cleared rejection on acceptance.
- Native launcher created `.build-cache/game-vTeO47`. Its opening trace records player units 2/3/4 at simulation time zero, then three accepted real-model decisions in 7.7 seconds; opponent units 5/6/7 dispatched at 8.8 seconds. Paused the native session after confirming trace collection.
- This is observability work, not evidence of improved throughput. Next investigation should use these traces to attribute long waiting and rejected work before changing scheduling or the model contract. The standalone archive has not been refreshed for this diagnostic-only revision.

## Correct scheduling age for production and load

- Diagnostic trace exposed default LastRequest=-100 being clamped to zero: an unrequested unit produced late in a match received the whole match duration as scheduling age. Continuing reinforcements could repeatedly outrank genuinely waiting existing units. Loaded units also inherited historical match age.
- Added a session-local scheduling origin set at Spawn and Restore. Priority age is bounded by creation/load and the last actual request. It is not serialized; load starts a new scheduling session. Bounded urgency bonuses and same-team four-unit batches remain unchanged. No model decisions are fabricated.
- Added `tools/analyze_ai_log.py` to report completed-batch acceptance, request timing, triggers and rejection causes. Unfinished batches are excluded from the acceptance denominator. Scheduling age includes idle time and must not be described as continuous due-queue time.
- **158 checks passed**, including continual fresh replacements versus an older waiting unit, zero pre-birth age and zero inherited age on restore. Build passed with zero warnings/errors.
- Native before/after traces use the existing 116.57-second expansion save. Pre-fix trace dispatched late first requests with priorities above 170; the post-fix initial loaded requests started at age 0.0. Existing forward miner #25 received a threat-triggered review at 160.6 after the fix; the captured old segment did not review it again after its opening dispatch.
- Final post-fix native monitor was paused after nine completed calls: median 8.0 seconds, P95 11.0, 19 due units, longest due wait 54.2 simulation seconds, zero failures/rejected orders. It still had an in-flight batch. The queue delay remains too large for final tactical responsiveness.
- Raw trace snapshots and summaries are `playtests/pre-age-fix-resume.*` and `playtests/post-age-fix-resume.*`. Worlds diverge under model decisions and timing/cache differs, so these short runs demonstrate corrected scheduling behavior, not a controlled overall speedup or adequate full-army performance.
- Updated macOS export completed successfully; the standalone exported application passed all 158 checks and signature verification.

## Action-only model output experiment

- Only qwen2.5:7b is installed as a chat-capable local model; the other installed model is an embedding model. Added an explicit `--ai-reason-benchmark` experiment instead of silently switching models.
- Experimental compact replies retain each model-selected unit ID, action and target, omit the reason code and display a generic Model-selected action label. The decoder does not invent a rationale. Normal gameplay still requests reason codes.
- Build passed with zero warnings/errors; **159 checks passed**. Eight real-model A/B/B/A calls across 48-unit opening/combat fixtures returned 32/32 legal decisions.
- Opening: reason output 90 tokens, action-only 71; generation approximately 4.24 versus 3.29 seconds. Combat: reason output 114, action-only 88; generation approximately 5.28 versus 4.04 seconds. Wall times are affected by warm prompt cache; no full-game speedup is claimed.
- Combat outputs differ: action-only rockets attacked a visible enemy while reason-code rockets held. Both formats held the tank/artillery and repaired with the medic. Legality is insufficient to establish tactical usefulness; inspect perception and role-specific choices before adopting the experiment.
- Raw results and summaries are in `playtests/action-only-benchmark.*`. This experiment has not replaced default gameplay or the standalone archive. Next step is a native combat comparison with stronger tactical-quality criteria.

## Role-relevant perception and combat-fixture audit

- Extracted the shared fixture constructor and added `--ai-fixture-audit`. Before the fix, the combat fixture had a visible enemy core within artillery firing range and clear line of fire, but no enemy building survived the shared 30-entry observation list. Tank/rocket/artillery did retain several shootable mobile enemies.
- Observation queues now keep current visible targets, then nearby wounded allies for medics and directly shootable enemies for armed units; artillery gives its shootable buildings higher priority. Distance fills the remaining positions. Round-robin allocation, the 30-entry bound and pre-filtering by team vision remain intact.
- **162 checks passed**, including a crowded scene retaining the artillery building and medic patient without fog leaks. Build passed with zero warnings/errors. The post-fix audit confirms enemy core #1 now appears in observations.
- Real-model output comparison again returned 32/32 decisions accepted by current game validation. In the combat fixture, both formats now selected advance for tank/artillery, repair for medic and attack for rocket. This is a behavioral change, not proof of superior tactics. Some advance replies include non-sentinel targets even though the prompt requests -1; the current Apply rules accept these. Stricter target-contract handling remains follow-up work.
- Correction to interpreting earlier experiments: Hold automatically fires at eligible enemies in this RTS. A hold decision alone does not prove inactivity or a poor tactical decision. Future quality evaluation must measure actual firing, damage, survival and mission progress, not simply count attack actions.
- Raw post-fix audit and inference results are `playtests/role-observation-audit.log` and `playtests/role-observation-benchmark.log`. Action-only output remains experimental; default gameplay still requests reasons.
- Native load/resume accepted 23 new orders (34 to 57 cumulative). Paused monitor after seven completed calls: median 7.9 seconds, P95 10.2, zero failures/rejections and 48.8 seconds longest due wait. One request remained in flight. The game continued actual combat; player core had 1335 HP. This is integration evidence, not a throughput or balance pass.

## Action-dependent target contract

- Confirmed that non-sentinel targets on advance/hold/retreat could persist into the unit's automatic target selection. Apply now rejects these replies before mutating unit state, with a distinct rejection reason.
- Structured output partitions actions into targetless (-1), relay capture (20000), and targeted (nonnegative ID) branches. This constrains the model's own output; no invalid response is silently repaired. Existing visibility, role, revision and manual-authority validation still applies.
- Build passed with zero warnings/errors; **168 checks passed**, including rejection without revision change and valid sentinel acceptance for each targetless action.
- Eight real qwen2.5:7b A/B/B/A opening/combat calls returned 32/32 accepted decisions. A separate scan confirmed every hold/advance/retreat target was -1; the previous non-sentinel advance outputs no longer occurred in these fixtures. Results: `playtests/target-contract-benchmark.log`.
- This verifies current local engine/model support for the conditional schema and fixes the contract; it does not establish tactical superiority or a full-match latency improvement. Action-only mode remains experimental.
- Native load/resume reached 56 cumulative accepted orders (22 new). At the paused snapshot: seven completed calls, median 8.0 seconds, P95 9.7, zero failed calls and one rejected order. The trace attributes that rejection to the opening attack constraint, not the new target contract. Longest due wait remained 48.5 simulation seconds, so responsiveness is still an open release issue.

## Visible construction requirements

- Extracted non-spatial build requirements so button feedback and placement validation share the same prerequisites and affordability rules. Build buttons show the first blocking requirement or exact rounded-up credit shortfall; available buildings show time and signed power effect.
- Buttons remain clickable during active play when a requirement is unmet, reporting the reason without entering placement or charging funds. Paused/finished sessions disable them. Font sizing is applied once at setup.
- Native new-match check: clicking the factory before a barracks displayed Needs completed barracks and a bottom explanation; credits remained $1200. Built power and barracks, then successfully placed a factory after the barracks completed.
- With $380 remaining, the factory button displayed Need $70 more. Clicking it reported Insufficient credits and left funds at $380. Two-line labels rendered legibly in the maximized native window.
- Build passed with zero warnings/errors and all **168 existing checks passed**. No additional implementation-mirroring UI test was added; the changed user flow was exercised natively.
- Native control connection temporarily closed during testing. After reconnecting, inspected partial state before continuing: the power plant was already built and barracks placement still active, preventing duplicate construction.

## Group destinations and stationary separation

- Replaced sub-cell group offsets, which could round multiple units onto the same navigation cell, with distinct walkable destinations within six tiles of the clicked point. Each assignment checks reachability for its unit. Capture, harvesting and explicit enemy-target commands retain their existing behavior.
- Moved mobile separation to a single post-update pass so held, repairing and firing units participate. Exactly coincident pairs use a stable separation direction. Displacement respects walkability and preserves commands, revisions and manual authority; artillery displacement resets deployment.
- Build passed with zero warnings/errors; **174 checks passed**. New coverage includes coincident held units, unchanged manual authority, walkability, unique reachable destinations and twelve units completing movement into a compact separated group.
- An initial exact-slot arrival assertion failed: all paths had completed, but two units were displaced from their assigned anchors by later arrivals. The intended behavior is a loose formation, so the arrival check now requires completed paths, proximity to the group destination and minimum pair spacing. Exact-slot retention is not implemented.
- Native Standard / Ashen Crossing / Bastion match: built power and barracks, recruited four rifles and selected all six rifle squads. First right-click moved the group southeast of the barracks; Hold retained player control. A second right-click moved the full group west of the barracks. At 2:42 all six were visibly assembled at the second destination, and selected squad #2 displayed Player objective complete / hold. Units had distinct visible centers; selection rings still overlap visually. Paused after observation without overwriting the existing save.
- Native trace: `playtests/formation-native.log`. This is small-group integration evidence, not a dense-battle, choke-point or overall performance pass.
- Updated macOS export passed 174 standalone checks. The final archive also passed checksum, CRC, required-file and signature verification, plus all 174 checks after extraction outside the repository. It remains an ad-hoc-signed local test distribution.

## Crowded battery and action-only combat rollout

- Added a regression scenario with one held artillery unit and eight held infantry starting at exactly the same point. Against a stationary high-HP test refinery, the first shell fired at 3.00 seconds; after 20 seconds the target had lost 390 HP and deployment had accumulated to 18.27 seconds. The group settles rather than repeatedly preventing deployment. This does not cover continuous passing traffic or choke points.
- Build passed with zero warnings/errors and **176 checks passed**. The initial build exposed a duplicate local variable in the test method; it was corrected before collecting the new results. No gameplay rules changed in this iteration.
- Extended the existing reason-code/action-only A/B/B/A benchmark with actual 15-second combat rollouts after each fully accepted combat batch. Metrics include per-side net HP loss, batch survival/HP, enemy core HP, player shell count, batch travel and credits spent. Each run starts from the same fresh fixture; inference pauses the fixture, and no subsequent decisions occur during the rollout. This isolates one decision batch and is not a full-match latency test.
- Eight real qwen2.5:7b calls returned 32/32 legal orders. All four combat runs chose advance for tank/artillery, repair for medic and attack for rocket. All four produced identical results: player net HP loss 967, enemy net HP loss 948, one of four batch units surviving with 130 HP, enemy core still 1500 HP, four player shells, 4.41 tiles of total batch travel and three credits spent. Damage includes the surrounding army; net loss can conceal healing, so these totals do not attribute damage to an individual model decision.
- Opening output fell from 90 to 71 tokens; combat output fell from 113 to 89. Combat generation times were 5.56/7.17 seconds with reasons versus 4.18/4.33 without. Cache/prefill and limited repeats preclude a general latency claim. Identical tactics in one fixture also do not establish equivalence across healing, retreat, scouting and expansion cases.
- Retained default reason-code output. The low survival and untouched enemy core identify survival/target selection as the next tactical audit; neither alone proves a bug without a meaningful comparison strategy. Raw evidence: `playtests/combat-rollout-benchmark.log` and `playtests/crowded-battery-tests.log`.
- The existing downloadable package remains the previously verified 174-check gameplay build. This iteration adds developer evaluation and regression coverage only, so it did not replace the package or claim another native gameplay validation.

## Tactical comparisons and accurate model mechanics

- Added `--ai-strategy-benchmark`, reusing the actual combat rollout implementation. Four developer-only explicit strategies pass normal Apply validation; live gameplay retains real Ollama decisions. Hold plus medic support leaves one batch survivor and the enemy core at 1500 HP. Tank retreat leaves three survivors; artillery core targeting reduces the core to 1188 HP. Combining retreat and core targeting leaves three survivors and core HP 1266. These are alternatives for this fixture, not universally optimal policies.
- Corrected a key interpretation: the benchmark tank has 100/220 HP (45.5%), not less than 25%. Its refusal to retreat cannot establish failure to follow the old low-HP instruction. A truly critical-health fixture is still needed to test that condition directly.
- Updated the default prompt to use each unit's actual supplied weapon range instead of a shared four-tile range, explain automatic fire during Hold and advance, describe explicit artillery building targeting, and prioritize threatened tactical units' retreat below 25% HP. These remain model instructions, not automatic replacements for its choices.
- Eight real-model calls accepted 32/32 orders. Revised default combat output held tank/rocket/artillery and repaired a different ally; action-only output attacked with the rocket. All four revised runs retained two batch units with 230 total HP, compared with one previously; default enemy net HP loss fell from 948 to 770 and the core remained untouched. Survival improved in this narrow fixture at a damage tradeoff. Artillery target selection remains unresolved; no overall tactical superiority is claimed.
- Native resume of the existing expansion save reached 44 cumulative accepted orders (10 new). Paused monitor after three completed calls: median 10.7 seconds, P95 10.8, zero failures/rejections, 24 due units and 40.8 seconds longest queue wait. A fourth call was still in flight. This verifies integration, not acceptable full-army responsiveness.
- Build and **176 checks passed**. Raw evidence: `playtests/strategy-benchmark.log`, `playtests/tactics-prompt-benchmark.log`, `playtests/tactics-native.log`. Next tactical validation must include genuinely critical HP and isolated artillery opportunity before claiming these roles reliable.
- Updated local macOS package passed 176 checks both during export and after extraction outside the repository, plus checksum, CRC, required files and signature verification. Public release gates remain open.

## Isolated role probes and gameplay action-only output

- Added `--ai-role-benchmark` with logged factual observations and real qwen2.5:7b decisions. The tank is explicitly 44/220 HP with a visible rocket team two tiles away; artillery has a visible core five tiles away, clear line of fire and no mobile enemy distractors. Both formats are followed by the same 15-second simulation rollout.
- Before explicit health percentage, both formats held the critical tank and it died. Both formats also held artillery, which successfully fired five shells and reduced the enemy core to 1188 HP. Hold is effective against the isolated core; the earlier crowded artillery failure concerns target preference, not inability to fire.
- Added factual healthPercent and minRange to requested-unit observations, and clarified retreat priority over Hold as well as attack/advance. With these changes, action-only output selected retreat while reason-code output still held. The retreating tank travelled 1.96 tiles but still died before escaping the nearby rocket team; this is improved selection compliance, not a survival win. No automatic retreat or scripted fallback was introduced.
- Normal gameplay now explicitly requests action/target-only output. Developer benchmarks retain both formats. The UI uses the existing generic Model-selected action label rather than inventing a rationale. This adopts the lower generation cost supported by prior opening/combat comparisons and the current role probes; broader mixed-role tactical equivalence remains unproven.
- Native resume of the same saved skirmish accepted 22 new orders, reaching 56 cumulative. Seven completed calls: median 7.3 seconds, P95 7.5, no failed calls, one rejection (Opening attack constraint), 22 due units and 40.7 seconds longest queue wait. Four-unit outputs were 70–77 tokens. Previous reason-code native sampling had median 10.7 seconds, but the sample lengths and evolving worlds differ; this is not a controlled full-army speedup measurement.
- Build and 176 rule/contract checks passed. Evidence: `playtests/role-benchmark.log`, `playtests/role-percent-benchmark.log`, `playtests/compact-runtime-native.log`. Next work must address sustained queue delay and test a critical-health escape opportunity with sufficient reaction distance.
- Updated macOS export and extracted archive both passed 176 checks; archive checksum, CRC, required-file and signature checks passed. It remains a local test package with unresolved public release gates.

## Smaller local model evaluation

- Audited the previous native queue trace before changing scheduling. Of 23 dispatched orders, 22 were initial reviews and one was damage-triggered. Mean prefill was 3.62 seconds versus 2.77 generation. That trace does not support blaming repeated stable-unit reviews for its initial backlog; review intervals were left unchanged.
- Added `--benchmark-model=NAME` to inference benchmarks, defaulting to the existing 7B model and logging the chosen name. Re-ran the current 7B baseline using identical prompts/fixtures. No gameplay rule or default-model change was made.
- Downloaded qwen2.5:1.5b from the [official Ollama library](https://ollama.com/library/qwen2.5). Installed ID: 65ec06548149, 986 MB; existing qwen2.5:7b ID: 845dbda0ea48. The candidate remains installed for reproducible developer comparisons and can appear in the model selector; normal startup still prefers 7B.
- Candidate first request took 27.23 seconds, including cold loading. Subsequent four-unit calls took 0.96–1.98 seconds. Non-cached combat prefill was approximately 0.81 seconds and action-only generation 0.92–0.93 seconds, versus 7B prefill 3.57 and generation 3.95–3.99 seconds. Cold and warm results must not be conflated.
- Despite speed, all four candidate mixed-combat runs ordered Advance for the medic, rejected by the unchanged game rules. Total acceptance was 28/32 versus 32/32 for 7B; the benchmark correctly exited 1 and skipped partial-batch combat rollouts. Opening harvesting remained valid. This prevents claiming comparable tactical quality from faster output.
- Isolated probes selected retreat for the critical tank in both formats; it still died before escaping, matching the earlier retreat execution limitation. More seriously, both formats also retreated the full-health isolated artillery: zero shells/damage versus the 7B artillery's five shells and 312 core damage. Those retreat orders are legal but tactically poor in this fixture, so role-action restrictions alone would not resolve candidate quality.
- Candidate rejected as the default; no package replacement or native gameplay validation claimed for it. Existing verified package remains unchanged. Next candidate should have greater capacity, and must retain legality plus useful role behavior before a native throughput comparison. Raw logs: `playtests/model-7b-benchmark.log`, `playtests/model-small-benchmark.log`, `playtests/model-small-roles.log`.

## Medium model and a verified escape opportunity

- Downloaded official qwen2.5:3b, installed ID 357c53fb659c, 1.9 GB. Normal startup still prefers 7B. The downloaded candidate is available for explicit developer/model-selector use; no default replacement was made.
- Added a shared role-fixture builder and `critical-escape`, placing the rocket team three rather than two tiles from the 44/220 HP tank. `--ai-role-controls` runs explicit Hold and Retreat through normal validation and asserts the survival distinction. Hold dies; Retreat survives at 2 HP after moving 14.73 tiles. This verifies an actual escape opportunity before judging model choices. Controls exit successfully.
- With the same current prompts, 3B accepted 32/32 opening/mixed-combat orders. Its first cold request took 29.38 seconds; warm four-unit action-only requests took 2.06–3.72 seconds. In combat its action-only output explicitly targeted the core with artillery, reducing core HP to 1188 and producing 1070 enemy net HP loss, but only one batch unit survived. The matched 7B action-only fixture retained two units with lower damage; faster output does not establish dominance.
- Both 3B formats held the critical tank in the verified escape opportunity and it died. The new 7B role baseline also held and died there, so the problem is shared rather than proof that 7B is already tactically adequate. Both models' isolated artillery held and fired effectively under the retained prompt.
- Tested a temporary survival-first instruction: “FIRST check survival for each unit: if aiLevel is tactical, healthPercent is less than 25, and any visible enemy is within 6 tiles, choose retreat with target -1 for that unit. Do not hold, advance or attack in this case. Only when this condition is false, use the following role rules:”. It replaced the generic Rules introduction and removed the later softer low-health priority sentence. 3B still held the critical tank; action-only artillery instead requested harvest, rejected by game rules, and the role benchmark exited 1.
- Reverted the unsuccessful prompt experiment to the exact pre-experiment source. Next investigation is role-specific prompt scope and legal-action constraints; irrelevant cross-role instructions are a hypothesis, not a proven root cause. No candidate was promoted or claimed to pass native gameplay validation; the existing verified package remains unchanged.
- Evidence: `playtests/escape-controls.log`, `playtests/medium-role-baseline.log`, `playtests/model-medium-benchmark.log`, `playtests/model-medium-roles.log`, `playtests/medium-survival-first.log`. The rollback build passed with zero warnings/errors; release gates remain open.

## Scoped role instructions and visible threat facts

- Removed role instructions when that role is absent from the request batch, including the unconditional compact-format mining suffix. Scoping alone changed 3B artillery to explicit core targeting, but did not produce a successful low-health escape. That hypothesis was insufficient on its own.
- Added criticalHealth (below 25%) and incomingThreats to requested units. The latter counts visible, ready hostile weapons covering the unit's position within minimum/maximum range and with clear rock line of fire. It is potential weapon coverage, not confirmed incoming shots or all in-flight projectiles. This does not issue an automatic order or replace failed model replies.
- Combined scoped instructions and facts enabled the existing 7B model to select Retreat in both formats for both critical-health probes. In the verified three-tile escape opportunity, both retained the tank at 2 HP; the two-tile scenario remained fatal even with retreat. 3B still failed the escape probe, so it remains unpromoted. These samples demonstrate the combined change, not the independent causal contribution of each prompt edit.
- Mixed 7B comparison accepted all 32 orders. Gameplay's action-only combat rollout retained two batch units with 230 total HP and produced 752 enemy net HP loss, versus the matched earlier 798; enemy core remained untouched. Reason-code rollout retained one unit. This is a tactical tradeoff, not universal improvement.
- Added five meaningful threat-information checks: hostile-only coverage, fog filtering, blocked firing lines, dead threats and artillery minimum range, and artillery coverage inside its valid band. All **181 checks passed**, build zero warnings/errors.
- Native resume reached 58 cumulative accepted orders (24 new). At the paused snapshot: seven completed calls, median 8.5 seconds, P95 9.1, zero failures/rejections, 19 due units and 54.0 seconds longest queue wait; another call remained in flight. This does not establish a speed improvement over earlier samples. Queue delay remains an open release issue.
- Asked the user whether explicitly labelled/configurable local emergency reactions may supplement model-selected main tasks. No answer was available during this iteration, so no such reaction was enabled. Existing model-only action selection remains in place.
- Raw evidence: `playtests/role-scoped-medium.log`, `playtests/threat-facts-medium.log`, `playtests/threat-facts-large.log`, `playtests/scoped-threat-combat.log`, `playtests/threat-facts-native.log`.
- Updated macOS export and extracted archive both passed 181 checks; checksum, CRC, required-file and signature verification passed. This is still a local test distribution, not a completed public release.

## Witnessed combat destruction feedback

- Routed direct weapon hits and shell impacts through a shared damage method that records a destruction only on the alive-to-dead transition. Damage values and existing victory rules are unchanged. Cancellation, salvage and training setup removals do not use this path.
- Added a 2.4-second flash/ring, debris and rising smoke sequence with different infantry, vehicle and building scales. Existing wreck markers remain. At most 64 transient events are retained; ongoing-match expiry removes old events. End-of-match drawing can finish fading while simulation time is frozen. Transients are not restored from saves.
- Events capture which teams could witness the destruction. Rendering and the existing impact sound cue additionally require current visibility; hidden events do not replay when the area is later revealed. Existing six-voice audio limit remains in place. Audio routing was inspected; this pass did not provide an independent listening assessment of the final mix.
- All **185 checks passed**, including nonfatal damage, one event per death, unseen enemy suppression and expiry. Build passed with zero warnings/errors.
- Added a native visual-only `--destruction-preview`, with Space playback and 1/2/3 phase inspection, and isolated its input from uninitialized game UI. Observed 0.12-second flash/rings, 1.10-second smoke/debris and 1.80-second fade for all three scales. The preview uses the same drawing routine as gameplay but does not simulate combat or validate AI.
- `run-macos.command` now forwards quoted arguments. Added explicit developer `--pause-on-destruction` to pause once at the first witnessed visible combat destruction. It does not affect a normal launch.
- Native saved-match integration captured the forward refinery's destruction: the building disappeared, power demand changed from 50 to 25, and a flash/ring appeared at its location while weapon fire was visible. After resuming, that transient was no longer present; the area subsequently fell under fog. No save was overwritten. The corrected preview and battle logs contained no ERROR/Exception matches. Battle trace: `playtests/destruction-native.log`.
- Local emergency-reaction authorization is still unanswered; none was added. This visual feedback work is independent of that pending design choice and does not resolve the AI latency or remaining release gates.
- Updated export and extracted archive passed all 185 checks, plus checksum, CRC, required-file and signature verification. The package remains a local test distribution.

## Configurable focus pause

- Added the default-on Pause when window loses focus setting in the English GAME SETTINGS panel (F10). It persists alongside existing audio settings, preserving other configuration keys. Returning focus never automatically resumes the match; Space resumes and clears the stale loss-of-focus message.
- Native enabled test: opening a Finder window caused FOCUS_PAUSE at 89.83 seconds. Returning left the match paused. A completed model reply displayed Reply ready / resume to apply and was only applied after manual resume. Cmd+Tab did not emit a focus event in the automation environment and was not counted as verification.
- Disabled the setting, saved and restarted: native settings showed it off. Actual focus loss was logged with enabled=False at 147.14 and 253.09 seconds, while the HUD later reached 04:43 without pausing. Restored enabled=True, retaining volume 0.55 and mute=false; the existing quicksave was not overwritten.
- Fixed the settings-open edge case: a focus loss marks the previous pause state as paused so Save and close cannot resume combat accidentally. On the final build, a real focus event at 15.40 seconds with settings open was followed by a visibly PAUSED match after closing settings. A preliminary Finder window-close action did not trigger focus loss and was not counted.
- Evidence: playtests/focus-enabled-native.log, playtests/focus-disabled-native.log and playtests/focus-settings-native.log. Build passed with zero warnings/errors. This usability change does not resolve model queue latency or the remaining public release gates.
- Updated export and extracted archive passed all 185 checks, plus checksum, CRC, required-file and signature verification. The package remains a local test distribution.

## Lean observation experiment

- Added an opt-in leanFacts request option and --ai-facts-benchmark, keeping action-only output and grouped observations fixed while alternating full/lean/lean/full across fresh opening and combat fixtures. Normal gameplay remains on full facts. The experiment removes faction/speed/team from requested units, cargo/preferredOre from non-harvesters, and ore rows from batches without harvesters. Tactical health/threat/range facts and all selected world observations remain.
- Actual qwen2.5:7b accepted 32/32 orders. Opening input fell from 1235 to 1136 tokens; combat input from 1319 to 1151 (12.7%). First combat calls were 9.02 seconds full versus 7.81 lean, with prefill 4.76 versus 3.44 seconds. Repeated cached combat calls were 4.23 full versus 4.68 lean; there is no demonstrated generation-time or universal latency improvement. Request ordering/cache state matters, and first-opening loading overhead was not separately measured.
- All four combat rollouts were identical on measured outcomes: two selected survivors, 230 selected-unit HP, enemy net HP loss 752, enemy core 1500, four player shells. These single-decision rollouts freeze simulation during inference and do not establish live response latency.
- Ran --ai-role-benchmark --lean-facts. All six orders were legal. Both formats retreated critical tanks; the two-tile threat remained fatal, while the verified three-tile escape retained 2 HP. Isolated artillery held and fired five shells for 312 core damage in both formats. This preserves the previously observed role outcomes in these fixtures.
- Build passed with zero warnings/errors and all 185 existing checks passed. Raw logs: playtests/lean-facts-comparison.log and playtests/lean-facts-roles.log. Next step is native full-army queue validation before promotion. No release package replacement or live gameplay speedup is claimed for this experimental option.

## Native lean-facts validation

- Added the explicit --lean-facts runtime experiment flag to Main; normal launches retain full facts. Built with zero warnings/errors and launched ./run-macos.command -- --lean-facts. Loaded the existing expansion save without overwriting it, retaining its 34 cumulative accepted orders.
- Seven completed real-model requests accepted 24/24 new orders, reaching 58 cumulative. Median 8.6 seconds, P95 11.8, zero failed calls and zero rejected orders. Mean prefill 4.31 seconds versus generation 4.49 seconds. A final four-unit response completed while paused but had not been applied; it is excluded from the completed/applied denominator.
- Native paused monitor showed 20 due units and 45.7 seconds longest queue wait. This is not a controlled comparison with earlier evolving-world samples and does not establish a full-army speedup. In particular, reduced token count has not eliminated the large queue.
- Focus pause initially interrupted the observation at simulation time 131.00. Temporarily disabled it through settings to continue sampling, then manually paused and restored pause_unfocused=true. Audio volume 0.55 and mute=false were preserved. The game remains paused; no save was written.
- Evidence: playtests/lean-facts-native.log and playtests/lean-facts-native-summary.json. The candidate is not promoted, and the previously verified package remains unchanged. Next performance experiment should compare total time to obtain individual orders for the same army at different batch sizes, while checking legality and tactical role behavior, instead of assuming shorter input alone solves throughput.

## Army batch-size baseline and output-contract failure

- Added --ai-batch-benchmark with an identical 24-unit allied army and full opposing force. Requested order starts with the four mixed tactical roles, followed by remaining allied units in ID order. Full facts and action-only output are held fixed. Intended ordering is 4/8/8/4; requests are sequential and each variant begins from a fresh identical simulation.
- The first four-unit variant completed all 24 orders legally in 56.20 seconds across six calls, consuming 7674 input and 452 output tokens. Its 15-second rollout retained 13 allied mobile units and 1205 HP, dealt 752 enemy net HP loss, and left enemy core at 1500. These totals omit gameplay request gaps and simulation advancement during inference; they are not a live queue measurement.
- The first eight-unit request failed after 19.76 seconds with JsonException: Unknown or duplicate unit id. Existing Decode correctly rejected the whole response; no fallback or partial orders were applied. The benchmark exited 1 and did not reach the second eight-unit or final four-unit variants. Consequently this is an incomplete comparison and cannot establish an eight-unit throughput benefit or a repeatability estimate. Error-path token counters are zero because decoding failed before metrics were returned; zero is not evidence that the model processed no tokens.
- Retained the four-unit gameplay default. Next work must strengthen exact per-unit output association before retrying larger batches, with regression coverage for missing/duplicate IDs and tactical behavior. Raw evidence: playtests/batch-size-baseline.log. Build passed with zero warnings/errors. This developer-only experiment does not replace the previously verified release archive or satisfy the AI response-time release gate.

## Required unit-keyed output and completed batch comparison

- Added opt-in keyedOutput to OllamaBrain and --keyed-output to the batch benchmark. The JSON schema requires one property for every exact requested unit ID; each value retains model-selected action/target and existing conditional target constraints. No action is filled in by local fallback. The decoder rejects unknown, missing, duplicate and noncanonical unit keys, as well as missing, unknown or duplicate decision fields. Revisions still come from the request snapshot and gameplay Apply validation remains unchanged.
- Added eight focused parser checks. Build passed with zero warnings/errors; all 193 checks passed. Normal gameplay and the existing exported package retain the previous format and four-unit batches.
- Completed actual qwen2.5:7b --ai-batch-benchmark --keyed-output in 4/8/8/4 order. All 96 requested orders were legal. Whole-army times were 62.28 / 47.06 / 29.87 / 35.31 seconds respectively. Eight-unit batches used 5100 total input tokens and 417 output tokens, versus 7680 and 426 for four-unit batches. Repeated runs benefited from cache state; these four samples are not a statistically controlled hardware benchmark.
- All four 15-second rollouts matched: 13 allied mobile survivors, 1205 HP, 752 enemy net HP loss, enemy core 1500, four shells, and 15.287 total tiles travelled. Inference freezes the simulation in this fixture, so no claim about live tactical equivalence is made.
- Throughput is not emergency response time: the first batch took 10.80 / 18.15 / 9.94 / 5.05 seconds. Weighted mean unit completion times were 37.38 / 32.58 / 19.93 / 20.17 seconds. Eight-unit batches improved army completion here but delayed the first units, and the cached pair had nearly identical mean unit completion. A blanket batch-size increase is therefore not yet justified.
- Next integration candidate is bounded larger ordinary batches with small urgent batches, retaining real model decisions and testing endangered roles plus native queue behavior. This is independent of the unanswered request for local emergency-reaction authorization; none was added.
- Evidence: playtests/keyed-batches.log and playtests/keyed-batches-summary.json. The previous failure with unknown/duplicate IDs did not recur in this experiment, but this does not prove reliability for all roles, maps or model versions.

## Adaptive keyed batching adopted after native integration

- Added adaptive scheduling on top of existing bounded aging priority: when the leading unit is urgent, request at most two same-team urgent units; otherwise take up to eight ordinary same-team units, stopping before an urgent unit. Urgent means below 35% HP and visible ready hostile weapon coverage with clear firing line. Existing priority still chooses the leader, so sufficiently old ordinary work is not starved. No model action is synthesized and ongoing inference is not preempted.
- Six new scheduler checks cover ordinary cap, urgent isolation/team boundary, manual control, absence of visible threat, aged ordinary precedence and urgent cap. Build zero warnings/errors; all 199 checks passed. Keyed role probes accepted six orders: both critical tanks retreated, the three-tile escape survived at 2 HP, and isolated artillery held/fired five shells for 312 damage. Close-range tank remained fatal as before.
- Native --adaptive-batches loaded the unchanged expansion save at 34 cumulative orders. Eight completed calls accepted all 45 new orders, reaching 79, with zero failed calls/rejections. The native monitor used its lower-middle median of 12.7 seconds; the log analyzer conventional median was 12.9, P95 14.0. Mean prefill 5.25 seconds and generation 4.82. A ninth eight-unit reply completed while paused and remained unapplied, excluded from the applied denominator.
- An intermediate native snapshot showed 11 due / longest queue wait 38.1 seconds. Final paused snapshot showed 8 due / 3.8 seconds; this is a single moment in an evolving world, not a maximum or controlled latency reduction. Small calls in this trace included ordinary miners and do not independently prove urgent selection in native combat; urgency isolation is covered by scheduler checks and keyed role probes.
- Promoted adaptive keyed batching to normal gameplay based on the completed 96-order controlled batch comparison, role probes, scheduler tests and successful live larger-batch execution. --fixed-batches preserves the previous four-unit/array-output path for regression comparison. Full observation facts remain default; lean-facts remains opt-in.
- Settings were temporarily adjusted for background sampling and restored to pause_unfocused=true, volume 0.55, mute=false. The game remains paused and no quicksave was overwritten. Evidence: playtests/keyed-roles.log, playtests/adaptive-native.log and playtests/adaptive-native-summary.json. Sustained emergency reaction and complete fair-match testing remain open release gates.
- Updated default export and extracted archive both passed all 199 checks; checksum, CRC, required-file and signature verification passed. The archive remains a local test distribution, not a notarized Steam release.

## Air/ground/missile targeting foundation

- Added definition-level combat layer and weapon target flags. Current units retain Ground profiles and their previous armed/unarmed status and damage values. Air and Missile capabilities are distinct; defining anti-air does not implicitly grant missile interception. No new production unit has been shipped in this step.
- Applied the same target compatibility to model attack validation, explicit-target and automatic weapon selection, damage calculation, pursuit eligibility, AI weapon-coverage threat facts and role observation relevance. Ground artillery splash excludes airborne entities. Movement, aircraft rendering, air production and drone model mission vocabulary remain follow-up work.
- Eight focused integration checks use a temporary test-only airborne profile restored in finally: forbidden air attack, zero incompatible damage, threat facts, automatic fallback to a valid ground target, ground splash exclusion, explicit anti-air threat and actual anti-air fire. All 207 checks passed; build zero warnings/errors. These test profiles are not selectable aircraft.
- Native artillery drill verified normal ground combat: tank took shell damage, moved close to the battery, destroyed it and reached VICTORY / Drill complete: battery destroyed at 25 seconds, with 73/253 HP remaining. This scripted drill verifies ground regression, not real drone AI. Log: playtests/air-layer-native.log. No save was written.
- The existing 199-check distribution is retained until the playable drone/anti-air slice is ready; this foundation alone is not presented as the requested modern combat expansion.

## First playable reconnaissance drone and anti-air slice

- Added Drone bay ($300, 14s, -25 power), Wisp scout ($100, 8s, 70 HP) and Sentinel array ($220, 12s, -20 power). Bay and Sentinel require completed barracks. Wisp shares the 24-mobile-unit cap, is unarmed, flies at base speed 2.1 tiles/s, crosses rocks and building footprints and has a six-tile air reconnaissance radius. Sentinel has air-only weapons (18 damage, 5.8 range, existing 0.7s reload), requires visibility/clear line of fire and cannot hit ground or missiles. Current ordinary weapons remain ground-only.
- Air movement/formation accepts bounded map positions, separates crowding between layers and allows production exits above blocked ground. Building placement ignores airborne occupancy. Wisps cannot capture, harvest, attack or receive ground-rover repairs. Drawing uses raised quadrotor silhouette, ground shadow and hollow minimap icon; UI exposes production and build options.
- Scout targets are five public map sectors (IDs 30000–30004), independent of hidden enemies. Model Apply validates role/target. Generic mixed-role prompting first chose Hold and failed the air-role objective; retained failure log wisp-generic-prompt.log. Added a pure-Wisp mission prompt and role-appropriate action set; adaptive scheduling separates air and ground batches. Each drone still receives its own keyed model decision.
- Real qwen2.5:7b air probes then chose scout (4.02s; travelled 5.60 tiles) and threatened retreat (2.86s; travelled 13.09 tiles and survived at 14 HP). The threatened fixture gives the Sentinel an initial two-second cooldown, so it establishes an escape opportunity, not instant survival against an already firing weapon. Log: playtests/wisp-scoped-ai.log.
- Version 2 save schema preserves aircraft and scout missions; version 1 ground saves remain supported. Tests validate production, flight over rocks, off-map rejection, fog boundaries, mission validation, save restore, air defense and computer response only after seeing a drone. Final build zero warnings/errors; all 224 checks passed.
- Native normal skirmish built power, refinery, barracks, Drone bay and Sentinel through the UI, then queued and produced two Wisps. Observed raised airframes/shadows and expanded fog revealing enemy units. Box-selected Wisp #39, moved it to a map sector, restored AI with Q, and observed Ollama: scout / Orders 1 in its detail panel. A two-drone request for #39/#38 at simulation time 256.9 accepted both in 4.3s. Initial scheduling ages were 57.2 and 65.2 seconds; this remains a serious response-time limitation.
- The native trace includes one rejected ground infantry retreat because that unit died before the reply, correctly rejected as Unit unavailable; do not claim zero rejections for the whole match. Ground enemies destroyed the player's Sentinel and bay while airborne scouts survived, illustrating that anti-air is not general ground defense. This was not a complete balanced match. Game left paused; the existing quicksave was not overwritten. Log: playtests/wisp-native.log.
- Large swarms, armed drones, missile interception/strike units and advanced planes are not included. Further aircraft selection polish, opponent air production, balance and full-match performance are still required.
- Updated macOS export and extracted archive both passed all 224 checks, plus checksum, CRC, required-file and signature verification. This remains a local test distribution with open release gates.

## Computer reconnaissance economy — 2026-09-08

The computer now reserves one recon slot on Relaxed, two on Standard/Veteran, once a factory and two live/queued miners exist. A drone bay is considered 45 seconds after the difficulty recruitment time, after essential construction and reactive anti-air, with $350 left after its purchase. Wisp production uses the same reserve and counts both live and queued scouts. Ground recruitment preserves missing scout slots; all units share the difficulty army target and normal cap. Computer scouts use the existing individual model mission pipeline, not a scripted scouting order. Recovery may salvage Drone Bay and Sentinel structures to fund replacement mining.

Native Godot 4.7.2/OpenGL on Apple M3 Pro passed 232 checks, including all three difficulty production caps, low-funds exclusion and air-infrastructure salvage funding a replacement miner. Log: `.build-cache/computer-air-native-tests.log`. These are simulation tests inside the native engine, not a full-match visual or model-latency validation. Previous Wisp native rendering/model evidence remains applicable; a balanced complete match with both sides scouting remains unverified.

The updated exported app and extracted archive also passed 232 checks; archive checksum, CRC, required notices and ad-hoc signature verification passed. Evidence: `.build-cache/computer-air-export.log` and `.build-cache/computer-air-archive.log`.

## Single-click air/structure selection — 2026-09-08

Single clicks now pick one nearest friendly live screen anchor, with air/depth/ID tie-breaking. Box selection still selects mobile units, and Shift still adds. Previously every candidate within its click radius was added, allowing a drone click to include its underlying production building and route right-clicks to rally placement.

237 headless checks passed, including overlapping raised drone/building selection, building access, empty space, air tie-breaking and destroyed-unit exclusion. Native Godot on Apple M3 Pro loaded the existing v1 skirmish (without overwriting it), built barracks #34 and drone bay #38, and produced Wisp #41. The Wisp was moved directly above its bay: clicking its raised body showed exactly one Wisp selected; clicking the lower building anchor showed Drone bay #38. Reselecting the Wisp and right-clicking another position moved it there and displayed `Orders sent to 1 units`, not rally placement. Enemy Wisp flight was also visible. The match was left paused at about five minutes. This verifies input behavior, not complete-match balance. Runtime log: `.build-cache/selection-native.log`.

The exported and extracted selection-fix build passed 237 checks; archive integrity and ad-hoc signature verification passed (`.build-cache/selection-archive.log`).

## Air destination terrain rules — 2026-09-08

The map right-click handler previously rejected every rock cell before formation dispatch, even for flyers. It now rejects only out-of-map coordinates and delegates valid destinations to layer-aware formation placement: flyers get the requested point; ground units use nearby reachable walkable cells. Drone Bay rally placement now accepts in-bounds rock/building terrain, while ground producer rallies still require walkability.

Native Godot/OpenGL tests passed 241 checks, including rock rally acceptance, fractional off-map rejection, ground-rally rejection, mixed formation allocation and actual newly-produced Wisp orders to the rock rally. This pass used the native engine test runner; manual mouse-on-rock verification remains pending. Existing native mouse selection evidence is recorded above.

The exported and extracted air-terrain build passed 241 checks and archive integrity/signature validation (`.build-cache/air-terrain-archive.log`).

## Native air input acceptance — 2026-09-08

Added `--air-controls-fixture`, an opt-in native manual-control scene with a Drone Bay, Wisp, infantry and rock at (10,8). The HUD explicitly labels developer mode and disabled model AI; F5 cannot save this fixture. Loading a normal save or returning to the menu clears fixture mode. Normal launch still uses the existing menu and local-model flow.

Verified through physical mouse/keyboard actions via native CUA in Godot 4.7.2 on Apple M3 Pro: right-clicking the rock moved Wisp #11 above it; selecting bay #10 and right-clicking the same rock set a rally, and a newly queued Wisp flew there after production. Drag-selecting two Wisps and infantry showed three selected; a right-click on the rock issued three orders, left flyers above the rock and placed infantry on adjacent ground. F5 displayed the active-skirmish-only save message; the fixture was then paused. This closes the pending manual air-terrain input check above. It does not establish battle balance or model autonomy. Log: `.build-cache/air-controls-fixture.log`.

Reproduce with `./run-macos.command -- --air-controls-fixture`. The scenario is development-only and is not a menu game mode.

## Hornet attack-drone prototype — 2026-09-08

Hornet is now a separately identified, configurable ground-attack air unit produced in Drone Bay ($150, 10s, 85 HP). It fires every second for 8 damage to infantry, 6 to vehicles, 4 to structures, with range 2.8 and speed 1.8 before faction modifiers. Sentinel counters it; Hornet cannot target air/missiles or capture/scout/harvest/repair. Air tracers now use attacker and target altitude offsets. Adaptive requests separate Wisp and Hornet roles. Computer production adds one Hornet on Relaxed and two on Standard/Veteran after time 150, with the existing $350 reserve and shared population budget.

253 checks passed, covering production, ground damage, air exclusion, role validation, Sentinel kill, save/AI-level restoration and bounded computer production across difficulties.

Real qwen2.5:7b test: the original generic prompt chose hold at critical health and the drone died (`playtests/hornet-generic-prompt.log`). A focused per-Hornet prompt fixed the tested decision: healthy hold dealt 30 damage in 5 seconds (2.87s inference); threatened 14-HP Hornet chose retreat and survived (1.96s inference). The threatened fixture gives Sentinel a 2-second initial cooldown and freezes simulation during inference; this is not proof of real-time reaction safety under an already firing defense. Wisp scout and retreat cases also passed in the same run (`playtests/hornet-scoped-ai.log`). No emergency local AI fallback was added.

Native CUA verified `--hornet-controls-fixture`: Hornet #11 moved into firing range and shot visible harvester #13 with elevated tracer origin; the harvester was destroyed. RECRUIT displayed all eight roles and an unobstructed queue panel; clicking Hornet produced a second drone. Moving #11 into Sentinel #14's range resulted in its destruction and loss of forward vision. Fixture was then paused. This manual developer scene has model AI disabled and cannot save; actual model evidence is the separate benchmark above.

Still incomplete: sortie endurance/ammunition/rearming, swarm-scale performance, full-match economic balance, distinct faction air rosters and conventional missiles/advanced aircraft. Current Hornet uses the existing unlimited-ammunition weapon loop; this is a first attack prototype, not the complete planned drone expansion.

Hornet export and extracted archive passed 253 checks, checksum/CRC/required-file validation and ad-hoc signature verification (`.build-cache/hornet-archive.log`).

## Per-unit AI-level schema constraint — 2026-09-08

Keyed response schemas now remove retreat from basic units' action enums without affecting tactical units in the same batch. This constrains capabilities only: no health-triggered action is selected locally. Existing response validation, revision checks and manual authority remain in place. The legacy non-keyed path still relies on prompt and validation for this restriction.

255 rule/contract checks passed. A real qwen2.5:7b cohort of eight Wisps plus eight Hornets (four health/threat/AI-level conditions repeated per role) initially failed two basic-Wisp actions; after the schema fix all 16 independently selected actions passed validation and scenario checks. See SWARM_BASELINE.md and its raw before/after logs. No model or population default changed.

Exported and extracted AI-level build passed 255 checks plus archive integrity and ad-hoc signature validation (`.build-cache/ai-level-archive.log`).
# Headless UI geometry audit

Expanded sidebar audit passes: build/recruit/sidebar direct button bounds and intersections; single selection; mixed policy label; group policy application; preservation of manual lock; disabled policy control for no selection and building selection. Run with `--display-driver headless --audio-driver CoreAudio -- --ui-layout-audit --settle-audio`. [Log](playtests/ui-sidebar-audit.log). It exits without resource warnings under this settled-audio condition. This remains engine geometry/signal verification, not screenshot or real mouse/keyboard acceptance.

Driver/timing isolation: the engine's help confirms `--headless` selects Dummy audio. Running `--display-driver headless --audio-driver CoreAudio` successfully initializes CoreAudio but reproduces the same two references when quitting immediately after the click. The new diagnostic `--settle-audio` waits one second after that click; with CoreAudio the layout/interaction audit then exits without the leak warning. [Immediate CoreAudio](playtests/ui-coreaudio.log), [settled CoreAudio](playtests/ui-audio-settled.log). This narrows the observed issue to shutdown during active playback in this scene, not Dummy alone. It does not prove there is no normal-window issue. No delay or suppression was added to normal gameplay shutdown; the timing option is developer-only.

Audio exit investigation: verbose output identifies one AudioStreamWAV and one AudioStreamPlaybackWAV reference after the audit emits its button-click sound. Explicit Stop/Stream=null/cache disposal did not remove the warning; stopping before a 100ms deferred shutdown also failed. Both experimental shutdown edits were reverted, and the restored source builds cleanly. Evidence: [verbose baseline](playtests/ui-leaks.log), [explicit cleanup](playtests/ui-audio-cleanup.log), [deferred shutdown](playtests/ui-clean-shutdown.log). These headless runs do not prove the same leak on a normal audio driver. Next isolate driver behavior before changing normal shutdown.

`--ui-layout-audit` constructs the real Main controls, checks build/recruit button bounds and pairwise intersections after layout, and emits the retreat-policy button signal to verify the selected unit and label change to Cautious / 45%. It exposed a salvage button below its parent bounds and recruitment button overlaps caused by the initial 15px font expanding their minimum height. Salvage moved up 4px; recruit buttons now use 12px font and explicitly reset their size after the font override. The audit passes after both fixes. [Final log](playtests/ui-layout-final.log). This verifies control geometry and a signal path, not raster appearance or physical mouse hit testing. The audit process reports two ObjectDB instances leaked at exit; that cleanup warning remains to investigate. Archive predates these UI fixes.

## Display settings control audit

The settings panel now includes an English Display button sharing the F11 toggle handler. A headless Godot audit passed settings control bounds, opening settings pauses the match, and button/F11 activation preserves the modal and pause state. Test preferences are not written to the player settings file. Build passed with zero warnings/errors. Evidence: `.build-cache/display-settings-audit.log`. The headless driver does not prove actual fullscreen mode transitions, monitor sizing, or native macOS/Windows behavior; those remain pending. Sandbox logger/certificate diagnostics occurred during this run.

## Native macOS fullscreen visual check

Ran latest source with Godot 4.7.2 / OpenGL Metal on Apple M3 Pro. Used real mouse input to open Settings and switch Fullscreen to Windowed; native close/minimize/zoom controls appeared and the label changed to Windowed. F11 returned to Fullscreen and retained the settings modal. Entered Guided Training through the menu: battlefield, tutorial overlay and sidebar remained visible without cropping. Captures: `playtests/mac-fullscreen-settings.png`, `playtests/mac-fullscreen-training.png`. Closed the test game afterward.

Visual findings: fullscreen text is readable, but the initial battlefield occupies a small part of a mostly empty dark viewport; units and buildings still look like geometric placeholders. Build rows are tightly packed. Windowed mode restored to a visibly small window on this Retina display, making text too small. Improve window size/scale and battlefield presentation before release. This checks one Mac display only; Windows, multiple monitors, full matches and packaging are not covered.

## Retina window size correction

After the native check above, fullscreen exit now sizes a centered 16:10 window within 85% of the current screen usable width and height, instead of restoring the tiny initial override. Godot local API documentation confirms usable rectangles use pixels and support macOS/Windows. Build passed, zero warnings/errors. A new native Mac run, F11 input and screenshot confirmed a larger readable menu with no cropping (`playtests/mac-window-sized.png`). The test process was closed normally. Windows and monitor-switch cases remain unverified.

## Battlefield camera implementation

Added pointer-anchored wheel zoom, middle-button pan, Home reset and separate unscaled minimap rendering. Input projection applies the inverse camera transform; air selection anchors include scaled altitude. Godot UI audit now exercises wheel/pan/reset and projection round trips, and passed (`.build-cache/camera-audit.log`). Build passed with zero warnings/errors. Native training rendered at normal zoom, but the computer-use scroll action repeatedly returned noWindowsAvailable despite the live game process and readable window state. Therefore zoomed rendering, real wheel/pan, zoomed selection/build placement and Windows remain unverified. No claim of completed camera acceptance.

## Zoomed gameplay input audit

Fixed selection hit radius and right-click enemy/ore/relay radii to scale with the battlefield camera. Added a headless audit that sets 2× zoom plus a translated camera, calls the normal input handler to press/release on a troop, verifies selection, checks the enlarged edge hit radius, then clicks a valid power-plant tile through the normal placement handler and verifies the created structure location. Build passed with zero warnings/errors; CAMERA_INPUT_OK and UI_LAYOUT_OK passed in `.build-cache/camera-input-audit.log`. Sandbox logger/certificate diagnostics remain unrelated to these assertions. These are generated input events in headless Godot, not native mouse acceptance or zoomed screenshot verification.

## Keyboard camera controls

Added +/= and - zoom around battlefield center, arrows to pan, and Home reset via the early input callback so focused battle buttons do not swallow arrow keys. Settings modal excludes camera keys. Headless input audit passed keyboard zoom/pan/reset plus prior zoomed selection/build checks (`.build-cache/camera-keyboard-audit.log`); build passed without warnings/errors. Native fixture launch and window capture worked, but screenshot output was intermittently black/stale and did not establish a visible zoom change after key injection. `playtests/mac-camera-keyboard-zoom.png` is an inconclusive capture, not proof of zoom acceptance. Native rendering/input investigation remains open; the fixture process exited normally.

## Direct GPU camera render verification

Added `--camera-render-audit`: a frozen air fixture routes five generated + key events through the camera input callback, captures the real viewport after frame completion at 1× and 2.011×, then resets with Home and captures again. Native macOS OpenGL/Metal run passed, exiting normally. Reviewed the PNGs: geometry, sprites and fog enlarge together while sidebar/minimap retain their size. Base/reset PNGs are byte-identical. Fixed world geometry drawing behind the resource HUD by adding an opaque fixed header after world rendering; rebuilt and recaptured, confirming readable header text. Evidence: `playtests/camera-render-{base,zoom,reset}.png` and `playtests/camera-render-audit.log`.

This proves rendering and generated keyboard callback behavior, not native key delivery. Prior OS screenshot/input ambiguity remains unresolved. World-space labels become visibly soft at 2×; clipping/framing and typography need more polish. Windows remains untested.

## Screen-space world labels

Replaced scaled canvas text for structures, ore counts, relay and combat/support warnings with centered 12px screen-space text and a dark outline. Geometry and label anchors still follow the camera; glyphs no longer magnify with terrain. Build passed with zero warnings/errors. Native GPU frame audit passed at 1×/2.011×/reset; inspected base and zoom frames and confirmed sharp fixed-size structure and relay labels. Base/reset PNGs remain byte-identical. Evidence: `playtests/world-label-{base,zoom,reset}.png` and `playtests/world-label-audit.log`. Combat warning readability and densely packed label overlap have not been visually checked in this fixture.

## Minimap navigation and click isolation

Added left-click recentering through the minimap and a white view-center ring. The minimap panel consumes mouse buttons before world selection/orders/build placement, including the title and border area. Camera input audit now selects a troop, holds a power-plant placement, clicks a minimap location (press/release), then right-clicks there. Assertions confirm correct camera center, unchanged troop revision/unit count/selection, retained pending building and no active selection drag. Build passed; generated-input headless audit passed in `.build-cache/minimap-input-audit.log`. Native clicking and the new marker/title raster are not yet visually verified.

## Packaged native camera acceptance (Apple Silicon)

Launched the freshly exported app executable with `--air-controls-fixture`, targeting `local.ra7.signalfront` for real OS keyboard/mouse actions. Three = key presses enlarged the battlefield; after F11 switched to windowed mode, the change was visible. Space resumed the expected focus pause. Clicking the enlarged rifle unit changed selection from Wisp #11 to Rifle squad #12 with a selection ring and correct detail panel. Clicking a distant minimap position visibly recentered terrain while Rifle squad #12 stayed selected with Player: hold. Home restored the original overview. Captures: `playtests/packaged-native-zoom.png`, `playtests/packaged-native-minimap.png`, `playtests/packaged-native-home.png`. Application closed normally.

This resolves native keyboard zoom, Home reset, zoomed unit selection and minimap navigation on this Mac. Fullscreen screen capture intermittently returned black, including with the unique package identifier; the same-name-process hypothesis alone does not explain that behavior. Windowed captures supplied usable evidence. Native wheel/middle-drag, native zoomed construction, Windows and full-match acceptance remain open.

## Result and rematch controller audit

The UI audit now invokes actual result buttons after surrender and core destruction. It checks defeat/victory text, cancellation of the old inference session, fresh world/time/selection/session on rematch, and return to menu without retained battle panels. Build and headless UI audit passed (`playtests/match-flow-ui.log`, `MATCH_FLOW_OK`). No model calls or save-file writes occur. This proves controller/button-signal transitions, not native mouse interaction, visual layout of every result string, or a complete played match.

Result isolation fix: settlement now hides the battle sidebar. Hold/AI-release/repair callbacks reject finished matches, and production cancellation rejects a finished simulation. The UI audit invokes Hold and Autonomy after surrender and verifies the selected unit revision remains unchanged; it then exercises rematch/victory/menu transitions. Build and UI audit passed (`playtests/result-isolation-ui.log`). Native result composition and full manual play remain unverified.

## Tutorial mode completion gates

`AuditTutorialModes` uses the actual tutorial/controller callbacks with fixture-completed economy stages. It verifies rules-only instructions, rejection of empty selection/manual hold, rules-only completion after Q release without a model request, and hybrid completion only when a model decision state is present. Build and UI audit passed (`playtests/tutorial-modes-ui.log`, `TUTORIAL_MODES_OK`). The hybrid decision is injected for this check; no real model was called. Construction/movement were not played through in this audit, so a full native tutorial remains an open gate.

Rules-only monitor clarity: the AI panel bypasses model eligibility/queue accounting in explicit rules-only mode and lists local behavior plus player responsibilities. Pending-unit details and Q feedback no longer promise a future model decision, and unit details mark the model disabled. Build and UI audit passed; the audit verifies rules-only report text does not show a model queue, alongside existing tutorial/result checks (`playtests/rules-monitor-ui.log`). Native typography/layout and archive refresh remain pending.

Model selection stability: model discovery retains the selection current at response time, defaults to rules only, deduplicates names, and rejects responses/errors from an older refresh revision. Empty successful discovery selects rules only without disabling play; connection errors retain the list and explicitly offer rules-only play. The menu label now describes an AI mode rather than requiring Ollama. Build and UI fixture checks pass (`playtests/model-selection-ui.log`, MODEL_SELECTION_OK); checks apply synthetic discovery results to the actual OptionButton, not a live network race.

Rules-only save restoration: QuickLoad now delegates decoded state to ApplyLoadedGame, preserving validate-before-session-replacement behavior. The common restore path resets old camera zoom/pan and uses mode-specific resume text. UI audit serializes/decodes a rules-only snapshot in memory, invokes that same path, checks paused mode/selection/camera state, then resumes actual simulation and verifies no model request. Build and UI audit passed (`playtests/rules-load-ui.log`). No player quicksave file was read or written; native file-dialog/keyboard interaction is not established by this check.

Loaded setup synchronization: loading now updates map, AI level, request interval and model selector, appending the saved model name if discovery has not listed it. Bastion/Veil player faction selection also follows the save. This prevents the rematch handler from using stale menu values. The UI audit deliberately changes menu settings before load and verifies restoration, then runs existing rematch checks. Build and UI audit passed (`playtests/loaded-settings-ui.log`). Legacy Independent saves retain the existing faction selector because that legacy faction is not a selectable new-match faction; their loaded simulation itself remains unchanged.

## Terrain relief, roads and decals (presentation only)

Rocks were the last flat-paint obstacle: one unshaded polygon per cell, drawn before every unit, so
nothing could ever stand behind them. They are now merged into vertical runs once per map and drawn
as a ground footprint, a middle step and a raised top face 12 px high, with a lit rim on the two
edges facing the light, a darker edge on the other two and a two-pass cast shadow on the ground. The
bodies are submitted *inside* the unit pass, in depth order: before each unit, every plateau whose
depth key is shallower than that unit is drawn, so a structure standing behind a plateau is partly
hidden by its raised edge while a unit in front of the same plateau keeps drawing over it. This
replaced an earlier "redraw the plateau over the finished unit pass" approach, which could hide the
structure behind but also painted over the unit in front — the pixel fixture below is what exposed
that.

The same pass added dirt trails from each core to the relay and its nearest deposits (land-only
breadth-first search, so a road never depends on where a building stands; 176 segments across the ten
maps), deterministic per-style surface decals from a tile hash (patches, elongated marks, and
bitumen/ash stains, with a chance per tile that falls with map area so large maps stay spread instead
of filling a cap in scan order), and fine speckle gated behind a 1.2× zoom threshold. Units and
buildings gained size-aware contact shadows anchored to their own cell.

Verification: 949 self-tests pass (no simulation file changed); `--ui-layout-audit` prints
`TERRAIN_GEOMETRY_OK 10 maps, 44 merged plateau runs and 176 road segments on land` after asserting
that the merged runs cover the rock set exactly once, that every road cell and segment stays on land,
and that decals stay on land, stay under their cap and stay distributed between the map halves; the
new `--terrain-audit` (window required) renders a fixture twice with a structure behind a one-tile
plateau and a soldier in front of it and compares real pixels — `TERRAIN_OCCLUSION_OK
behind=2775/5740 front=0 pixels scale=2.25` — then `TERRAIN_RENDER_OK` (`playtests/terrain-occlusion.log`); `--camera-render-audit`
passes with `CAMERA_RENDER_OK`, and `--camera-render-audit --expanded-map-render` completes
`EXPANDED_MAP_RENDER_OK 10 maps` with native opening, developed-base and overview captures. The
`--skirmish-benchmark` scripted matches were re-run and two consecutive runs are byte-identical
(20 matches, 72 sample lines each, zero differing JSON lines; `playtests/skirmish-determinism.log`).

Cost: the dense focused 4K fixture holds an ordinary frame interval of median 16.67 ms / P95
16.82 ms / max 17.15 ms with no frame above 33.3 ms, while the `Main._Draw` callback rises from
2.271/2.458 ms to 4.151/4.615 ms median/P95 — the terrain layer is ~1.9 ms of CPU submission in a
vsync-bound sample. See `RENDER_PERFORMANCE.md` and `playtests/terrain-perf.log`. Still open: plateau-side strata and rubble,
post-combat scorch and crater decals, authored road routes instead of shortest land paths, and human
judgement of the look.

## Audio: hum-only bed and weapon/shell feedback

The background bed is no longer melodic. `MusicSynthesis` renders a 24-second stereo drone (detuned
root stack, low rumble, a quieter tenser combat layer with slow tremolo) with every frequency snapped
to an exact multiple of the loop rate, so the loop is phase-continuous; `MusicAudit` reports
`MUSIC_LAYER_OK` for both layers and `MUSIC_AUDIT_OK` for independent volume, master mute, alert
ducking, combat entry, pause fade and loop bounds. The default music volume dropped from 0.3 to 0.18
with a one-time migration for anyone who never moved the slider.

Effects gained per-class weapon cues (cannon, rifle, rocket, drone gun, anti-air, point defence,
naval, siege, missile), a launch report when a battery is visible, an incoming whistle when the impact
point is visible, an impact when the tracked shell resolves, and `explosion`/`explosion_big` for unit
and building destruction — each with its own synthesized PCM. Rapid weapon cues are rate-limited,
priority still evicts the quietest voice, and the pool grew from six to ten voices. `TESTS_OK 949`
covers the cue mapping and the new samples; `ROLE_AUDIO_OK`, `AUDIO_VISIBILITY_OK`,
`AUDIO_SETTLEMENT_OK` and `AUDIO_PRIORITY_OK` pass inside `--ui-layout-audit`, including the
hidden-shell bookkeeping that must wait for discovery, record exactly one warning and clear when the
shell resolves. Subjective mix judgement remains yours.

## Home screen: two pages instead of one crowded panel

The setup menu previously stacked the title, opponent pressure, battlefield and faction, the model
selector with its own refresh and API buttons, the request-gap slider, the connection status, the
start button, a drills row (Artillery, Naval, Load) and guided training in one 750 × 630 panel — and
it had no visible way to leave the game at all, so quitting depended on knowing Cmd+Q or closing the
window.

It is now one narrow vertical panel (440 x 648, two thirds of the earlier width) docked to the right
edge — the menu art (carrier, jets, armour) stays visible instead of being covered by a centred box —
with two pages inside it, each a single top-to-bottom stack. The first page holds only the
decisions that change an ordinary skirmish: battlefield with **Preview map**, opponent pressure,
guided training, Continue and the large **START SKIRMISH** button. Faction, unit-AI level, the optional
local model (selector, refresh, API settings, request gap) and the training drills with the AI monitor
moved to the second page. The summary line under the start button names the map, faction, opponent and
AI mode that the button will launch plus the first three buildings to place, so nothing on the hidden
page is a surprise. **Advanced settings >** in the panel corner switches pages and becomes
**< Quick start**; **Settings [F10]**, **Field manual [F1]** and the **Quit game (Cmd+Q)** button stay
visible on both pages, and the quit button opens the same confirmation dialog that Cmd+Q and the window
close button already used. The start button, its summary line and the utility row live outside both
pages, so switching pages cannot move or hide the primary action.

Verification: 949 self-tests still pass. `--ui-layout-audit` prints `MAIN_MENU_OK quickPageControls=5
advancedPageControls=8 panel=(1060, 156) size=(440, 648) quit=visible` after asserting that every
interactive control sits inside the panel, that no two interactive controls on a page overlap, that no
page control runs into the start/summary/utility rows below the page area (a page that grew too tall
used to slide under the start button), that the measured menu text fits the box it was given —
measured with real font metrics and re-flowed wrapping, because a Label's own rect cannot grow in this
fixed layout and is clamped up before its font-size override is live — that exactly one page is visible
after a switch, that no advanced-only control (model, unit AI, faction, request gap) appears on the
first page, that the panel is docked to the right and stays a narrow vertical column, and that a quit
action is visible. `--camera-render-audit --menu-render` captures both pages and then
presses the real quit button, confirming the dialog text and that cancelling returns to the home
screen; captures are written under the requested `--capture-dir`. `--quit-flow-audit` still reports
`QUIT_CONFIRM_SENT`, the tutorial-flow audit was updated to find the guided-training button through
the new page nesting, and the camera/UI audits were re-run after the change. Subjective judgement of
the new hierarchy is yours; the remaining open items are a dedicated in-game tutorial for the advanced
model settings and a keyboard/gamepad-only navigation path through the pages.

## Battlefield selection is a page, and the preview is real terrain

The old setup screen chose the map from a small dropdown and offered a "Preview map" button that
opened a 644 x 326 block diagram: flat coloured rectangles for water, ridges and ore, with the legend
carrying all the meaning. It was the weakest screen in the game, and the choice happened before the
picture.

Selection is now a page of its own. The home screen keeps **one battlefield entry** (the current map
and its size, plus "change"), and opening it shows a full-width page: the ten battlefields as a list on
the left with the current one highlighted, and a large preview on the right that follows the selection
immediately. Under the preview sit the map name, its description, and true statistics read from the map
definition: size, core separation, number of ore fields, water tiles or landlocked, terrain style and
ridge-cover tiles. **DEPLOY ON THIS MAP** applies the choice and returns to the home screen; **Cancel**
or Escape leaves the previous map untouched. Browsing the list never changes the match — the render
audit asserts exactly that.

The preview itself was rewritten to draw the battlefield rather than to diagram it: the map's own
ground colour and style palette (shared with the live renderer through `TerrainPalette`, so a briefing
cannot drift from play), water with a lighter coastal shelf wherever sea meets land, ridge runs drawn
as raised plateaus with a cast shadow, a shaded side and a lit top edge, ore diamonds, the relay ring,
labelled YOU/ENEMY cores and a faint eight-tile grid. The legend is a short caption instead of the only
source of information.

Verification: `--camera-render-audit --map-picker-render` opens the page for all ten maps, presses the
real list rows, asserts the preview and statistics follow the clicked map, asserts the match selection
does not change while browsing, asserts the load shortcut cannot reach the match behind the modal,
captures each map, and asserts Escape returns to the home screen before confirming map 4 and checking
the home entry and description updated (`MAP_PICKER_OK`). 949 self-tests, `UI_LAYOUT_OK`,
`TUTORIAL_FLOW_OK` (20 map/faction cases, which still drive the map through the option list the picker
writes to), `CAMERA_RENDER_OK` and `MENU_RENDER_OK` were re-run after the change. Still open: hovering a
list row does not preview it (only clicking does), and the preview does not show fog, ore amounts or
the minimap boundary.

## Cell terrain height and scree ramps (presentation only)

The plateau pass raised every rock run by the same 12 px, so a wide mass, a long ridge and a lone outcrop
all read as the same flat slab. Terrain now carries a **per-cell height field** derived once per map from
the rock set: a rock cell with at least two rock neighbours stands at level 2, the rest of a mass at
level 1, land and water at 0. The shipped maps build cover as one- and two-cell walls and ridges, which is
why the stricter "surrounded on all four sides" rule produced zero interior cells when it was measured
(310 rim cells, 0 interior): the wall-aware rule gives a long ridge a raised spine and leaves ends,
corners and lone pillars as a low cap. Across the ten maps this turns 44 flat runs into 96 merged runs —
60 rim cells at level 1 and 250 interior cells at level 2 — and the three-step shaded wall, its cast
shadow and the rim highlight all follow the cell height instead of a constant.

Walkable land at the foot of a cliff whose rock run is at least three cells long also gets a **scree
face**: the cell's own footprint with the corners that touch the cliff raised to the rim height, drawn as
ground paint in the rock side colour under the plateau bodies. 56 such cells exist across the ten maps.
They sit on cells the simulation already treats as walkable land, so nothing in the picture claims a unit
can climb a rock cell it still cannot enter.

**No simulation line changed.** `Simulation` does not read the height field: no rule, path, cost, sight
radius or balance value touches it. Verification: `TESTS_OK 949` unchanged; `--ui-layout-audit` prints
`TERRAIN_GEOMETRY_OK 10 maps, 96 merged plateau runs (60 rim cells, 250 interior cells), 56 scree ramps
and 176 road segments on land`, where the extractor asserts that every rock cell carries level 1 or 2,
each merged run carries the height of the level it was merged from, every scree cell is walkable land at
the foot of a long cliff, ramps are unique and capped, and rebuilding the cache reproduces the same field
and ramp list; `--terrain-audit` keeps the occlusion pixel fixture (`TERRAIN_OCCLUSION_OK
behind=2775/5740 front=0`) and adds a two-level review capture (`TERRAIN_HEIGHT_OK raisedRuns=2 runs=4
ramps=22`, `terrain-height-levels.png`). Ten native opening/base/overview captures were re-rendered
(`EXPANDED_MAP_RENDER_OK 10 maps`). The edge-scroll step of the RA2 audit now grabs window focus before
asserting, because it is gated on focus and had begun failing when a capture took it.

Still open: heights are derived rather than authored, so the simulation cannot yet treat a cliff as
impassable or a scree cell as a real ramp; that is phase T3 and needs a new scripted-match baseline.

## Shift-queued player orders

Red Alert 2 lets a player extend a unit's plan with shift-clicks; this project issued one order at a time
and discarded the previous one. Units now hold a bounded queue of up to eight player orders
(`Unit.Orders`, part of the saved state). Shift + right-click appends behind whatever the unit is doing,
and each queued order starts as the previous one finishes; a plain right-click replaces the whole plan, Q
clears it with the rest of the plan, and the selected unit draws the queued goals as a fainter chain so
the route is visible. Completing the final queued order releases the player lock exactly like a single
finished order, so local AI may resume instead of the unit standing locked forever. An unreachable queued
leg is skipped rather than wedging the plan, which is what the existing completion check already did for
a single order. Relay capture and mining assignments stay direct orders because they are loops rather than
steps a unit can finish; shift-clicking those issues a plain move instead.

Verification: eleven new rule checks bring the suite to `TESTS_OK 960`, covering ordering, the idle-unit
case, the cap, replacement by a plain order, the unreachable leg, and a save/restore that still executes
the queued plan. `RA2_CONTROLS_OK` now drives a real shift-click through the input handlers and asserts
that it queues behind the running order and that a plain click clears the queue. The manual, README and
sidebar hint were updated in the same pass. Still open: no waypoint markers on the minimap, no queue
reordering, and queued orders do not survive a unit being re-tasked by the model.

## Replay log, world hash and divergence reporting

Every match run in this project is deterministic — two consecutive `--skirmish-benchmark` runs are
byte-identical — but nothing turned a difference into a location, so "these two runs disagree" meant
diffing whole result files and guessing. The simulation now exposes a **stable world hash**
(`Simulation.WorldHash()`: tick, relay state, credits and production totals, ore amounts, then every
unit's id, kind, team, position, goal, health, construction, cooldown, deployment, cargo, target,
action, first path waypoint and queue depth, then shells) and a **replay log** of every input that comes
from outside the simulation: player orders, model decisions, scripted-player orders, external
recruitment (`Enqueue(..., external: true)`) and external construction
(`Build(..., external: true)`). Rule-AI behaviour is deliberately *not* recorded: it runs inside
`Tick`/`TickHybridAi` and is re-derived by re-simulating, which is what keeps the log small. Scheduling
bookkeeping (revisions, request ages, decision counters) is deliberately excluded from the hash so
harmless timing differences cannot be reported as divergence, and the tick index is derived from the
clock rather than stored, so a restored world hashes exactly like the live one.

`ReplayRunner` records a match, replays it against a freshly built world, and compares the hash stream
every 30 ticks. Verified two ways. First, in the rule suite: equal worlds hash equally, a restored world
hashes like the live one, a moved unit changes the hash and undoing the move restores it; a 45-second
scripted fixture records 18 external inputs and replays to `REPLAY_MATCH_OK ticks=1350 hashes=45
appliedOrders=18`, and dropping the first recorded input is reported as
`REPLAY_DIVERGED tick=60 expected=… actual=…` — the first hash sample after the dropped build, which is
the behaviour the tool exists for. Second, `--replay-benchmark` does the same on three real maps with the
scripted combined-arms player for 90 seconds each (`REPLAY_MAP_OK` 55, 47 and 45 inputs, 90 hash samples
each) and asserts that each deliberately broken replay diverges; the run ends with
`REPLAY_BENCHMARK_OK`. Evidence: `playtests/replay-benchmark.log`, `TESTS_OK 967`.

Still open: the log is in-memory for audits and is not yet written to disk or replayed through the UI,
so an interactive match cannot be replayed from a file yet, and a model decision is recorded as the
order it produced rather than as the raw reply. Wiring the log into the quicksave path (and a
`--replay-verify <file>` command) is the next step if replays are wanted as a player-facing feature
rather than as the AI-tuning tool they are today.

## Pathfinding burst smoothing, and a new scripted-match baseline

Measured first: at the 64-unit cap a whole-army order on the largest map expanded about 1621 cells per
path and cost **33.7 ms inside one tick — 101% of a 30 Hz step**. A faithful hierarchical search (HPA*,
Botea et al. 2004, implemented independently) was tried first and measured **worse** on these mostly-open
maps (22.8–48.4 ms per burst), because nearly every cluster boundary is an entrance, so it stays off by
default; the flat search did gain one route-identical win by reusing its priority queue (allocation 14 KB →
2.3 KB per order, twenty scripted matches byte-identical against the previous build at that point).

The burst itself was then fixed. Ground orders go through a planner with a per-tick budget of eight path
computations: an order issued while nothing waits and the budget is free resolves immediately, so single
orders, short hops and sea movement are unchanged, while a whole-army order is served over the following
ticks. A waiting unit keeps one place in a first-in-first-out queue and only its newest goal, so being
re-ordered while waiting serves the new plan instead of stranding it; a movement order with no path more
than 0.6 tiles from its goal re-requests rather than completing, which is what makes a save taken while
requests are pending safe. Measured: the order itself costs 1.0–2.7 ms, drains over **8 ticks**, and the
**worst single tick is 5.9–11.6 ms** (previous: one 33.7 ms burst); sustained repathing is 4.3–7.5 ms per
tick on six maps with a single 17.6 ms outlier. The **worst step anywhere is 17.6 ms, 53% of the budget**.

Verification: eight new rule checks bring the suite to `TESTS_OK 975` — the per-tick budget is respected,
the rest of the order still completes, an identical burst produces an identical world, and a save taken
while requests are pending restores to units that still move. The determinism gate holds: two consecutive
`--skirmish-benchmark` runs are byte-identical. Against the previous build, however, **all twenty scripted
matches changed timeline** (end times moved by up to ~200 simulated seconds) because units start moving up
to eight ticks later — **every winner is unchanged, 20/20** — and the new reference run is recorded in
`playtests/skirmish-baseline-burst-smoothed.log` with the comparison in
`playtests/determinism-burst-smoothed.log`. Setting `Simulation.MaxRepathsPerTick` high reproduces the old
timeline exactly if it is ever needed.

## Replays as a player feature

The replay log and world hash landed as an audit tool: recorded in memory, verified headlessly, with no way
to keep or watch a match. It is now a feature in the game.

**Recording (F6).** Starting a recording stores the exact starting world as a snapshot — so a match resumed
from a save can be replayed at all — then captures every input that comes from outside the simulation:
player orders (including shift-queued ones), model decisions, scripted-player orders, external recruitment
and external construction. Rule-AI behaviour is deliberately not recorded; it is re-derived by re-simulating
and a flag in the file records whether the hybrid rule layer ran, which is what makes a tutorial or drill
recording honest too. A world hash is stored every thirty ticks. Pressing F6 again writes a JSON file to
`user://replays/` and reports the file name, input count and hash count in the event feed.

**Playback (F7).** The newest recording is rebuilt from its starting snapshot and played through the normal
renderer, one simulated step at a time, applying the recorded inputs at the tick they were captured on and
running the rule layer exactly as the live match did. Space pauses, 1–4 set 1×/2×/4×/8×, Escape returns to
the menu, and the HUD shows the map, elapsed time, speed and a hash-mismatch warning if the re-simulation
stops matching the recording. Because the simulation is deterministic, the file is orders plus a snapshot —
kilobytes, not video.

**Verification.** Five new rule checks bring the suite to `TESTS_OK 980`: a fixture reproduces before being
written, a written recording loads back with its inputs, hashes and starting world, a loaded recording
reproduces every hash sample through the same `ReplaySession` the game plays back, a mid-match recording
captures its order, and a recording that starts from a saved world reproduces it. `REPLAY_PLAYBACK_OK`
inside `--ui-layout-audit` drives the real hotkeys: F6 starts, orders issued afterwards are captured, F6
stops and writes a file, F7 rebuilds and plays it through the live loop to the end with every hash matching,
Space and speed keys are accepted, and Escape leaves playback at the menu. `--replay-benchmark` now also
writes one of its recordings to disk, and `--replay-verify=<file>` replayed that file headlessly:
`REPLAY_FILE OK 20260912-003625-Frontier-Expanse.json map=Frontier Expanse entries=47 hashes=90 ticks=2700`.
Evidence: `playtests/replay-file.log`, `playtests/replay-playback-ui.log`.

Still open: there is no replay browser (F7 always takes the newest file), no way to name, share or delete a
recording from inside the game, a diverged replay only reports the first differing tick in the event feed,
and playback always runs at the recorded rule-layer setting rather than letting the viewer switch it.

## Replay browser, and the pathfinding outlier re-measured

F7 used to take the newest recording blindly. It now opens a **replay list**: every file in the replay
directory is listed newest first with its map, local recording time, input count and hash-sample count;
arrow keys move the highlight, Enter or a click plays it, Delete removes it from disk, and Escape closes
the list. An unreadable file is skipped instead of breaking the browser, and the list refreshes after a
deletion. `REPLAY_PLAYBACK_OK` was extended to drive the browser through the real keys — F7 opens it, the
newly written recording is listed and selected, Down/Up move the highlight, Enter starts playback, Escape
leaves it — and then to delete that recording through the browser and assert both the file and the list
entry are gone.

The 17.6 ms sustained-tick outlier reported on Tempest Coast in the earlier burst-smoothing measurement
**did not reproduce**. The routing benchmark now records which tick the worst sustained tick happened on,
and two clean repetitions (14 map-runs at the 64-unit cap) report a **worst sustained tick of 7.2 ms** over
tick indices 20–1556 and a **worst cold drain tick of 11.9 ms**, with no systematic first-burst pattern and
nothing near 17.6 ms, so the earlier sample is attributed to concurrent load (several audits were running
on the same machine during that measurement) rather than to a warm-up cost in the planner. The benchmark
now also reports which tick the worst sustained tick happened on, and the cold metric separates the
synchronously served orders from the deferred ones so a near-zero median cannot be misread as free work.
Repeated clean runs are recorded in `playtests/routing-repeat.log`.

The native full-match audit also had a real gap: in the earlier sweep the window lost focus and the run was
stopped by the harness timeout at 210 simulated seconds. The audit now takes focus itself at the start and
re-asserts it every five simulated seconds, and the re-run recorded `focused=True` in its samples; the
result is in `playtests/native-match-focused.log`.

## Terrain height becomes a rule

The height field behind the plateau rendering was decorative. It is now part of the simulation, and map
data can author it: `MapDefinition.Plateaus` takes rectangles of walkable high ground with a level, and
`MapDefinition.Ramps` takes the cells that join two levels. `HeightStep` permits any step between equal
heights, permits a one-level step only through a ramp cell, and refuses anything larger; it is enforced in
the flat A* neighbour loop, in the hierarchical local search and in `CanMoveTo`, which is the call the
movement and crowding code use, so a unit cannot be pushed over a cliff either. Ground units standing a
level above the plain see one tile further. The renderer takes the higher of the rock-derived level and
the map elevation and raises ramp corners towards any higher neighbour, so an authored staircase draws as
a slope rather than a wall.

Elevation is map data, not simulation state: `ApplyMapElevation` runs at construction and a restored world
re-derives it from the map, which the checks pin down explicitly. **All ten shipped battlefields leave
elevation at zero**, so nothing about the current game changes: the terrain geometry audit still reports
the same 96 merged plateau runs and 56 scree ramps as before the mechanism existed, and the twenty scripted
matches remain byte-identical. That is deliberate — a plateau changes where armies meet and how artillery
is screened, so authoring them onto real maps is a design decision for the owner and needs play, not tests.

Verification: fifteen new rule checks bring the suite to `TESTS_OK 995` — authored heights reach the rules;
a plain cell cannot step up a two-level cliff; a two-cell ramp staircase joins the levels one at a time;
`CanMoveTo` refuses the cliff step; a route to the top exists, climbs, ends on the plateau and has every
step legal; a two-level step beside a ramp is still refused; a ramp beside a cliff joins one level; high
ground sees further (97 → 137 visible cells); fixture-injected elevation does not travel through a save
while a map's own elevation does; and a map definition's plateaus and ramps reach the rules. `UI_LAYOUT_OK`,
`TERRAIN_GEOMETRY_OK` and `TERRAIN_RENDER_OK` were re-run, and the shipped-map numbers are unchanged.

## The hierarchical pathfinder had two real bugs, and is now covered

Adding checks for the hierarchical search — which is off by default and was therefore never exercised —
found two defects that had also corrupted the measurement used to justify switching it off. Entrance
sampling kept only one side of a cluster boundary, so the two cells of a crossing were not both entrances
and many clusters ended up with none at all; the abstract graph was disconnected and the search failed.
And the start cell was missing from the abstract chain, so the start-to-entrance segment was never
stitched and the route validator rejected every route as a jump. Both are visible in the first numbers as
a fallback on every query: the search ran, paid for itself and was thrown away.

With both fixed, twelve checks pin the path down: a long cross-map order is served hierarchically; its
route is walkable, adjacent, height-legal and ends on the destination; it is never shorter than the
optimal flat route and stays within half again of its length; the same query returns the same route; a
wall of buildings is routed around and never crossed; a plateau is crossed only at its ramp; a short hop
uses the flat search; and an explicit exclusion keeps using the flat search too.

The corrected measurement still says the flat search wins on these maps — for the right reason this time.
A 64-unit cold drain costs **50–130 ms** hierarchically against **12–32 ms** flat, and the worst sustained
tick on the largest map is **23.8 ms** against 7.5 ms, because on mostly-open ground nearly every cluster
boundary is an entrance and one cross-map order then needs thousands of cached local edge routes (2123)
against the flat search's 1621 expansions. It therefore stays off by default, and it is now a tested,
switchable alternative rather than code that could rot silently. `TESTS_OK 1007`.

## Where the slow frames actually come from

The previous native full match reported two frames over 33.3 ms with a 56 ms maximum and no way to say
what they were. The audit now keeps the slowest frames with the collection count observed inside each one
and how many units were alive, which settles it:

- **Rules-only match, 4K native:** 12893 frames, 100% focused, median 16.67 ms, P95 16.82 ms, max 41.39 ms.
  The only frame over the threshold is **frame 1** (41.39 ms, 9 units alive, **zero generation-0 collections
  inside it**) — the first frame after the match starts, which is asset and pipeline warm-up rather than a
  gameplay stall. No later frame exceeded the budget at all.
- **Hybrid match with `qwen2.5:7b`, 4K native:** 19998 frames, 100% focused, median 16.67 ms, P95 32.07 ms,
  max 89.29 ms, winner=0 at 358.17 simulated seconds, and the debrief replay before starting the next match
  verified. Splitting the frames by whether a model request was in flight explains the tail completely:
  frames **with** inference in flight are `n=17100, P95 33.53 ms, max 58.11 ms, 876 over budget`, while
  **idle** frames are `n=2898, P95 17.14 ms, max 89.29 ms, 1 over budget` — that one being the same startup
  frame. The process itself used `11.185 ms` of CPU per frame against a 16.67 ms frame, so the slow frames
  wait outside the game's own work: they coincide with local inference competing for the machine
  (`MODEL_LATENCY medianS=6.72 p95S=14.53 maxS=15.30`, `inferenceRealTimeRatio=0.999`, 40 requests, 112
  orders applied, 46 rejected by validation, 0 failures).

So the game holds its 30 Hz cadence; the hybrid tail is the cost of running a 7B model on the same Mac that
is rendering a 4K match. Evidence: `playtests/native-match-rules-slow-frames.log`,
`playtests/native-match-hybrid-qwen25-7b.log`.

## A fresh packaged build, and the audit bug that packaging exposed

The local packages in `dist/` predated this session's work and, worse, `tools/verify_macos_archive.py`
**could never have passed**: it crashed at its manifest check with `NameError: json` because the module was
never imported. That is fixed, the matching Godot 4.7.2 .NET export templates were reinstalled (they had
been removed from this machine, which is why no package could be rebuilt), and `Signal Front.app` was
re-exported and packaged: universal arm64 + x86_64, .NET 8.0.25 runtimes bundled, ad-hoc signed,
`dist/Signal Front-macOS-local.zip` at 144 MB with notices, `BUILD.json` and checksums.

Running the archive verifier then did what it is for: it re-extracted the archive **outside the repository
and ran the packaged app's own audits in headless mode**, and `AuditRa2Controls` failed with "A
sub-threshold drag cancelled the order" — deterministically, with no other Godot process running. The
cause was a defect in the audit I added earlier this session: its right-drag checks used a hard-coded
screen point `(700,400)`, which is inside the battlefield at the windowed sizes the audit had been run at
but **outside it in the smaller headless viewport the packaged verification uses**. Because the press was
rejected by the battlefield bounds while `rightButtonHeld` was still set from the previous fixture step,
the following motion was classified as a drag and the release correctly did not order. The audit now
derives its drag points from `BattleRight`/`BattleBottom`, asserts the point is inside the battlefield with
the bounds in the failure message, and the headless packaged path passes:
`RA2_CONTROLS_OK … shift-queued orders and Pause key` followed by `UI_LAYOUT_OK`.

The distribution preflight now inspects a real bundle and reports only the documented open gates:
`bundle_signature_valid` passes while `developer_id_signature`, `hardened_runtime`,
`notarization_ticket_stapled` and `gatekeeper_accepts` are false, which is the expected state of an
ad-hoc-signed development build. Evidence: `playtests/release-asset-gates.log`,
`playtests/macos-archive-verification.log`.

## The packaged verification found three more real defects

Running the archive verifier end to end (rather than trusting the audits run from source) found a chain of
defects that only appear in the shipped build:

1. **A sub-threshold right drag cancelled the order** in the packaged app. The cause was my own audit: its
   drag checks used a hard-coded screen point `(700,400)`, which is inside the battlefield at the windowed
   sizes it had been run at but outside the smaller headless viewport the packaged verification uses. The
   press was rejected by the battlefield bounds while `rightButtonHeld` was still set from the previous
   fixture step, so the following motion was classified as a drag and the release correctly did not order.
   The audit now derives its points from `BattleRight`/`BattleBottom` and asserts the point is inside the
   battlefield, with the bounds in the failure message.
2. **The naval drill menu entry no longer resolved.** `AuditNavalTraining` looked for a "Naval drill" button
   among the menu's direct children, which broke silently when the home screen gained a quick/advanced page
   split: the entry still exists and is reachable, but the audit's flat lookup failed with "Sequence
   contains no matching element". The audit now walks the whole menu tree, and — more importantly — the
   home-screen audit now **proves its own entries are reachable**: each mode entry must appear exactly once
   and be visible on the page that offers it, which is what would have caught this when the menu changed.
3. **The archive verifier itself could never pass.** It crashed on `NameError: json` at its manifest check,
   it capped the training audit at 60 seconds when the audit needs several minutes, and it still expected
   the "twelve map/faction cases" from when the game shipped six battlefields instead of twenty cases over
   ten. The import is fixed, the caps are 900 s (300 s for the quick ones), and the expected case count is
   read from the audit's own summary so adding a battlefield cannot invalidate the check again.

With those fixed, the packaged app passes its own suite, the UI/music/quit audits, all twenty training
cases and the naval training lifecycle (`NAVAL_TRAINING_OK`, `NAVAL_GRADUATION_OK`,
`NAVAL_TRAINING_LIFECYCLE_OK`) from inside the extracted archive. Evidence:
`playtests/macos-archive-verification.log`.

## The native branch of the archive verification, and one more stale expectation

`tools/verify_macos_archive.py --native` covers the render captures the plain run skips. Its first pass
reached `ARCHIVE_NATIVE_DRONE_OK` (cached drone bodies, three zoom levels, max-zoom capture, signature
intact), `ARCHIVE_NATIVE_DIRECT_OK` (uncached bodies) and `ARCHIVE_ROTATION_OK` in both modes (15 roles,
two teams, 360 headings and 240 critical views) and then failed on its last step: it asked for
`--map-briefing-render` and expected `MAP_BRIEFING_OK six actual maps`, but that audit no longer exists in
the source — the map preview it used to check is now the list-driven map picker, which reports
`MAP_PICKER_OK <n> actual maps`. The step now runs `--map-picker-render`, reads the battlefield count from
that marker instead of hard-coding six, and requires one captured preview per battlefield, so it cannot go
stale the same way again. Running the packaged app's picker audit directly confirms the current marker:
`MAP_PICKER_OK 10 actual maps, list-driven preview, confirm applies and cancel closes`.

Two smaller notes from the same exercise: the verifier passes absolute capture directories (a relative
`--capture-dir` resolves against the packaged app's own working directory rather than the shell's, which
is why a manual reproduction with a relative path produced no files), and the `sandbox_extension_issue_file_to_process`
line macOS prints for the extracted app is harmless — the audits in the same run passed before and after it.

## The battle layout verified across window aspect ratios

Window sizing was the one player-facing dimension nothing checked: the audits all ran at whatever size the
developer's window happened to have, and a hard-coded screen point from exactly that assumption had already
broken the packaged verification once. `AuditResizeLayout` now sweeps the window through five sizes at
different aspect ratios and checks every player-facing panel against the content rectangle: the sidebar,
bottom HUD, resource strip, build and train tabs, queue readout, selection caption and help, the army
control row and the three policy buttons, plus the map picker and replay browser overlays at the smallest
size.

Writing it produced two findings worth keeping:

- **A resize sweep that only sets the window size would be vacuous.** The project stretches with
  `canvas_items` and `expand`, so the layout lives in *content* coordinates and the content size only
  changes when the window's aspect ratio differs from the 16:10 base. The first version asserted the
  viewport against the requested window size and "passed" while the viewport never changed; it now asserts
  the window really resized, that the content area did not collapse, and that the sweep produced at least
  three **distinct content sizes** — otherwise the check fails as meaningless.
- **The game also starts fullscreen** (`display/window/size/mode=3`), and macOS needs real time to leave
  the fullscreen space, so the audit enters windowed mode with a timer-backed retry before asserting
  anything.

Measured sweep, with panels and mouse-to-world click mapping verified at each step:

```
RESIZE_LAYOUT_OK 5 window sizes (1920x1080->1706x960, 2560x1080->2275x960, 1600x1200->1536x1152,
  1280x1024->1536x1228, 1024x768->1536x1152), sidebar/HUD/controls inside the window, battlefield
  and click mapping intact
```

So the layout holds at ultra-wide (2275 px of content width) and at tall 4:3 windows (1536 x 1228), and a
right click still reaches the unit afterwards. `UI_LAYOUT_OK` and `TESTS_OK 1007` remain green.

The sweep also had to learn about headless runs: the packaged archive verification drives
`--ui-layout-audit` headless, where the window cannot leave `Minimized` and sizes do not apply, so those
runs verify the panels and the click mapping at the single content size they have (and print
`RESIZE_LAYOUT_OK headless single size (64x64->1536x1536)`) instead of pretending to sweep. The windowed
path keeps the full aspect-ratio sweep.

## The replay timeline, and seeking that cannot hide a divergence

A recording is a starting snapshot plus inputs, so seeking is not a stored intermediate state: the session
rebuilds the world from the snapshot and replays to the requested tick, which makes every jump exact rather
than approximate. Backwards seeks restart first. Every hash sample passed on the way is still compared, so a
jump cannot hide a divergence — a seek that lands on a broken replay reports `HASH MISMATCH` on screen.

Playback now shows a thin timeline across the bottom of the battlefield: the filled track is progress, the
white playhead is the current position, and **every recorded order is marked**, which is what makes the
order-stepping keys useful. Controls: arrows seek five seconds (Shift: thirty), comma and period step to the
previous and next recorded order, Home and End jump to either end, Space pauses, 1–4 set the speed, Escape
leaves. The HUD line reads `REPLAY / map / mm:ss of mm:ss / n% / xN`.

Cost: seeking to the end of the 2700-tick (90-second) benchmark recording takes **1.57 s wall including
Godot's own start-up**, so a five-second step is effectively instant and a full jump is a fraction of a
second.

Verification: five new rule checks bring the suite to `TESTS_OK 1012` — seeking to the end reproduces the
recording and stays verified, seeking backwards restarts and stays verified, seeking forward again
reproduces the same world at the end, seeking to the same tick twice gives the same world, and the next and
previous order ticks bracket the current position. `REPLAY_PLAYBACK_OK` drives the real keys end to end in
`--ui-layout-audit` (now `.../autosave/seek`): Home rewinds to tick 0, End reaches the recorded end with the
hash comparison still verified, Left rewinds five seconds, Right advances them, and Period lands exactly on
the next recorded order. `RESIZE_LAYOUT_OK` and `UI_LAYOUT_OK` remain green.

## The replay timeline is mouse-driven too

The keyboard seeking from the previous round now has mouse equivalents, because scrub-to-a-moment is the
gesture a viewer actually reaches for:

- **Hover** the timeline and the nearest recorded order is named in the event feed (`Timeline 00:42 /
  nearest order 00:41 move unit 37`), with a taller notch drawn at that order.
- **Click** anywhere on the track and the replay seeks there.
- **Drag** previews the position while the button is held — the timeline fills to the pointer, the playhead
  follows it and playback pauses — and replays to the point on release. Previewing instead of seeking on
  every motion event matters because a seek is a re-simulation: doing it per event would stutter.
- A click **away** from the timeline does not seek, and playback still consumes its own input so a stray
  click cannot issue orders into a recorded match.

Verification: `REPLAY_PLAYBACK_OK` now ends with `.../autosave/seek/scrub` and asserts each of those
behaviours through real events — hovering produces a tick and an order description, a drag enters the
paused scrubbing state and its preview follows the pointer, releasing lands within two ticks of the
requested quarter of the recording with the hash comparison still verified, and a click in the middle of the
battlefield leaves the position untouched. `TESTS_OK 1012` and `UI_LAYOUT_OK` remain green, and a freshly
exported package verifies end to end again.

## Zooming the replay timeline, and the inverted control the audit caught

A long match crowds hundreds of order marks into a few hundred pixels, so the timeline now zooms into a
window around the playhead: `+`/`-` or the mouse wheel change the span, a thin strip under the track shows
the whole recording with a bracket around the visible window, marks outside the window are skipped, and the
canvas label reports the nearest order together with the visible range (`00:41 move unit 37 / view
01:30-02:30`). Zooming keeps the playhead centred, so clicking inside a narrowed window seeks within that
window.

The zoom steps are **derived from the recording** rather than a fixed ladder: each step halves the duration
down to an eighth, and half-minute to ten-minute windows are added when they are shorter than the recording.
That matters because a fixed ladder made the feature dead on short recordings — the first version could not
narrow the six-second audit fixture at all, and the audit failed with "Wheel zoom did not narrow the
timeline (180 of 180)".

The same audit then caught a second, dumber defect: the zoom directions were inverted, so wheel-up and `+`
widened the view and the "did not narrow" failure persisted after the ladder was fixed. Both were found by
asserting the *behaviour* (span narrows, playhead stays inside the window, zooming all the way out restores
the whole recording, a click in the narrowed window lands within four ticks of its centre) rather than by
checking that a key was pressed.

`REPLAY_PLAYBACK_OK` now ends with `.../autosave/seek/scrub/zoom`; `TESTS_OK 1012`, `UI_LAYOUT_OK` and
`RESIZE_LAYOUT_OK` remain green, and a freshly exported package verifies end to end again.

## The recorded-order list, and a fixture that was hiding a real gap

`L` during playback opens the list of recorded orders: one row per external order with its time, action,
queued marker, unit and destination, a summary of how many orders the recording holds, and a click on a row
seeks to that order through the same verified replay path the timeline uses. The list is rebuilt once per
recording, the row nearest the playhead is highlighted and scrolled into view, and the highlight follows
seeks — including a jump back to the start.

The audit for it initially failed with "The highlighted order row is 0, expected 2", which turned out to be
a defect in the **fixture**, not the feature: the audit pressed F6 and then issued all three orders in the
same tick, so every recorded order had the same timestamp and "the nearest order" was legitimately the
first row. The fixture now spaces the orders two seconds apart, which is also what makes the order-stepping,
highlight and list assertions meaningful; the recorded fixture grew from 180 to 300 ticks as a result. This
is the second time an assertion about *which* row or tick is nearest exposed a fixture that could not
distinguish the cases it claimed to test.

`REPLAY_PLAYBACK_OK` now ends with `.../autosave/seek/scrub/zoom/orders`; `TESTS_OK 1012`, `UI_LAYOUT_OK`
and `RESIZE_LAYOUT_OK` remain green, and a freshly exported package verifies end to end again.

## Filtering and keyboard navigation in the recorded-order list

The list grew the two things that make a long recording navigable rather than merely readable. `F` cycles
the kind of order (all, move, attack/advance, build and recruit, other standing orders) and `U` cycles by
unit, with the summary line naming both filters and the row count (`filter: move / unit: 37 / 4 of 47
orders shown`). The up and down keys move a selection, Enter seeks to it, and the selection and the
playhead highlight are drawn at different strengths so a viewer can tell "where the recording is" from
"where I am looking". While the list is open the arrows belong to the list instead of seeking the view,
which is the one place the two meanings of the arrow keys would otherwise collide.

Verification extends `REPLAY_PLAYBACK_OK` to `.../autosave/seek/scrub/zoom/orders/filter`: every filter
cycle is checked against the row count computed from the recording itself (and the filter's own name in the
summary), cycling all the way round returns to every order, the unit filter lists exactly the rows of the
unit it names and cycling it returns to all, Down selects the second row and Enter lands within one tick of
that order, Up moves the selection back, and the hash comparison stays verified through all of it.

`TESTS_OK 1012`, `UI_LAYOUT_OK` and `RESIZE_LAYOUT_OK` remain green, and a freshly exported package
verifies end to end again.

## Shareable, self-proving recordings

A recording already contained everything needed to reproduce a match (starting snapshot, inputs, hash
samples), but nothing tied those contents to the file: a copy that was edited, truncated in transit or
re-saved by hand would simply be replayed and could pass or fail without anyone knowing why. Recordings now
carry a **SHA-256 digest over the starting snapshot, the inputs and the hash samples**. It is written on
save, checked on load, and a mismatch marks the file `DAMAGED` in the replay list rather than refusing to
open it, so an intact recording can always be inspected. `--replay-verify` gained the same localisation for
a broken replay: the divergence message now names the recorded order that preceded the split.

Measured with the 2700-tick benchmark recording:

- intact copy: `REPLAY_FILE OK … entry=47 hashes=90 ticks=2700 REPLAY_MATCH_OK`
- one recorded input edited by hand: `REPLAY_FILE DIVERGED … REPLAY_DIVERGED tick=2700 expected=… actual=… after 00:09 hold unit 0 -> (7,38)`

That second result is worth stating plainly: the edited input stayed invisible to the hash comparison until
the **last** sample, because the scripted player re-orders constantly and the tampered order was superseded
long before it could change the world in a way the sampled hash would catch. A replay whose inputs were
quietly altered can therefore look perfectly reproducible for most of the match. That is exactly why the
digest exists rather than relying on the hash comparison alone, and why the divergence message now points at
the order before the split.

The replay list gained two actions for this: **Export selected** copies the recording to
`Desktop/Signal Front replays` and opens the folder (skipped during audits so no Finder window appears), and
**Copy details** puts a summary line with both the input digest and the file checksum on the clipboard.
Four new rule checks bring the suite to `TESTS_OK 1016`: a saved recording carries a checksum, an altered
recording is reported as damaged, a file checksum can be reported for sharing, and a divergent replay names
the order that preceded it. `REPLAY_PLAYBACK_OK` now covers export and clipboard as well
(`.../browser=list/select/play/export/delete/autosave/seek/scrub/zoom/orders/filter`), asserting the exported
copy exists and carries the same digest.

One environment detail the packaged run taught: the archive verification drives the UI audit **headless**, and
a headless display server has no clipboard to read back, so the clipboard assertion failed there
(`Copying replay details did not reach the clipboard`) even though the copy path itself ran. The assertion is
now display-aware — headless runs exercise the copy without requiring that it can be retrieved, exactly like
the resize sweep's headless path.

## A diagnostics bundle for a replay that stops reproducing

A one-line divergence message is not enough to work out why a recording stopped reproducing, so both the
command line and the game now write a small JSON bundle next to the recordings (`user://replays/diagnostics/`):
the reason, the recording's identity and file checksum, whether its input digest matched, how many of its
inputs were applied, the **first** divergent tick with both hashes and the order that preceded it, the
recorded orders around the split, and a snapshot of both teams (credits, earned, produced, alive) with every
living unit's kind, position, health, action and queued-order count — about 5.6 KB for the 2700-tick
benchmark recording. `--replay-verify` writes one on failure and prints `REPLAY_DIAGNOSTICS path=…` plus a
one-line `REPLAY_DIAGNOSTICS_SUMMARY`; the game writes one automatically the first time playback diverges and
on demand with `D`.

Two measurements with the same recording, tampering with different inputs, are worth recording together:

- editing a **late, superseded** input (`Entries[5]`) stayed invisible to the hash comparison until the
  **last** sample: `REPLAY_DIVERGED tick=2700 … after 00:09 hold unit 0 -> (7,38)`
- editing an **early** input (`Entries[1]`) was caught at the next sample: `REPLAY_DIVERGED tick=120 …
  after 00:03 hold unit 0 -> (10,39)`, with the bundle naming tick 120 and both hashes

The first case is the reason the digest exists: an altered recording can look perfectly reproducible for
most of a match. The second is what the bundle is for: it names the moment and the decision. Fixing one
inconsistency found while writing this: the status message used to report the **last** mismatching sample
while the bundle reported the **first**, so `REPLAY_DIVERGED` now names the first divergence, matching the
tick in the bundle.

Verification: five new rule checks (`TESTS_OK 1021`) assert that a diverging replay writes a bundle, that the
bundle names the divergent tick and both hashes, lists the orders before and after the split, snapshots both
teams and the living units, and records the digest status and file checksum. `REPLAY_PLAYBACK_OK` ends with
`.../orders/filter/diagnostics`, driving the real `D` key and parsing the file it writes.

## Reading a diagnostics bundle inside the game

The bundle was only useful if someone opened the JSON, so the game now reads it back. `K` during playback
(or **Diagnostics** in the replay list) opens a panel showing the recording it belongs to, whether the match
reproduced or where it split, both hashes with the order that preceded the split, the recorded orders before
and after it, both teams' credits, earnings, production and living counts, and the unit mix per team at that
moment — plus **Copy summary**, which puts a one-line description such as

```
diverged at 00:05 / Ashen Crossing / 4 inputs / 20s / digest ok / Legacy: 1200 credits, 3 alive  Legacy: 440 credits, 3 alive / reason check fixture / after 00:04 move unit 2 -> (14,12) / units: Infantry×4, Base×2, Harvester×2, Refinery×1, PowerPlant×1, Barracks×1
```

on the clipboard together with the file name, and **Open file**, which reveals the bundle so it can be
attached to a report. The reader and the writer are separate types in the same file with case-insensitive
JSON matching, and a check reads a written bundle back, which is what keeps the two from drifting apart: the
display path cannot silently disagree with what was written.

Verification: `TESTS_OK 1022` adds a check that a written bundle reads back with the same divergent tick,
both hashes, orders on both sides of the split, two teams and a unit list. `REPLAY_PLAYBACK_OK` ends with
`.../orders/filter/diagnostics+viewer`, driving the real `K` key both ways, asserting the panel names the
split and the teams, that it stays inside the window, that copying the summary is reported, and that `K`
closes it again.

## Comparing two recordings

Tuning the model or the rules produces a pile of recordings and no quick answer to "did that change anything?".
`J` during playback (or **Compare newest two** in the replay list, or `--replay-compare` from the shell)
compares the two newest recordings: map, factions and model of each, their length, **orders per minute**,
**action mix** (move, attack, build, recruit, capture, hold and so on), the first order time, the longest gap
between orders, the digest status, and each run's **outcome** — which required recording the result in the log
in the first place: `MatchFinished`, winner, end reason and final tick are now written when a recording is
saved, and a recording that predates that field falls back to its last hash sample instead of claiming
"00:00". Differences are listed as plain notes, including the ones that invalidate a comparison, such as
"different maps", "different factions" or "different model".

Measured with two recordings present (a short audit fixture and the 2700-tick benchmark run):

```
A: Ashen Crossing / Bastion vs Veil / model Rules only (no model) / 00:10 / 3 orders / unfinished after 00:10
B: Frontier Expanse / Bastion vs Veil / model (unknown) / 01:30 / 47 orders / unfinished after 01:30
orders per minute A 3  B 32,15
note: different maps: Ashen Crossing vs Frontier Expanse
note: recorded orders 3 -> 47 (+44, +1466.7%)
note: build: 0 -> 5 / capture: 0 -> 1 / move: 3 -> 30 / recruit: 0 -> 11
```

Writing this also caught a serialization trap worth recording: the comparison type exposes its numbers as
**fields**, and `System.Text.Json` serializes properties by default, so the first report round-tripped as an
empty object and read back as zeros — the check that writes and re-reads a report failed with exactly that,
and the writer now sets `IncludeFields`.

Verification: four new rule checks bring the suite to `TESTS_OK 1026` — a comparison counts every order into
the per-minute buckets, reports the action mix and first order time, does not invent differences between
identical recordings, and the written report reads back with the same numbers.
`REPLAY_PLAYBACK_OK` ends with `.../diagnostics+viewer/comparison`, comparing the two newest recordings,
asserting the panel shows the per-minute counts and stays inside the window, that a report is written and
matches what is on screen, and that copying the comparison is reported. Evidence:
`playtests/replay-comparison.log` and `playtests/replay-comparison-report.json`.

## Comparing whole benchmark runs

Per-match comparison answered "did this recording change?", but the scripted baseline is twenty matches, so a
rules or AI change needs the whole set. `--skirmish-compare=<old log>,<new log>` reads two
`--skirmish-benchmark` logs and classifies every match: **same**, **timeline moved** (same winner, different
length), **outcome changed** (different winner) or **missing** in one of the logs, printing a row per change
and a one-line summary with the largest shift. The generated JSON report is stored in the local build cache
under a skirmish comparison filename when that comparison has been run; it is not retained as a source artifact.

Three runs recorded together show what the tool is for:

- **two runs of the same build**: `compared 20: same 20, timeline moved 0, outcome changed 0` — the
  determinism gate expressed as a change table rather than a raw diff
- **this build against the committed baseline**: the same `same 20` line, which is the no-drift check that
  every round has been doing by hand with `diff`
- **before and after burst smoothing**: `compared 20: same 0, timeline moved 20, outcome changed 0, largest
  shift -381.0s (Ashfall Atoll Veil)` — the baseline change recorded earlier in this session, now quantified:
  twenty matches shifted, **no winner changed**, and the extremes were Ashfall Atoll Veil (-381 s) and
  Frontier Expanse Veil (+83 s)

Verification: four new rule checks bring the suite to `TESTS_OK 1030`, using a fixture with one row of every
kind — unchanged, moved, changed outcome and missing in each direction — so the classification, the largest
shift and the report round-trip are pinned. The benchmark's own output is untouched, so
`--skirmish-benchmark` remains byte-identical. Evidence: `playtests/skirmish-compare.log`.

## Benchmark recordings, and the order counts they add to the change table

The whole-run comparison could say which matches changed winner or length, but not *how* they were played, so
`--skirmish-benchmark --record-replays=<dir>` now writes one recording per match (twenty for a default run,
named by map, faction and difficulty) with the same starting snapshot, inputs, hash samples, outcome fields
and digest as any other recording. Recording only collects state, and the run proves it: the benchmark's
printed JSON is **byte-identical to the committed baseline** with recording enabled (zero differing lines), so
the simulation is untouched.

`--skirmish-compare=<old>,<new> --skirmish-replays=<old dir>,<new dir>` then adds two columns to every row —
the order count and the action mix of each run — and counts the matches whose order count changed. Measured:

```
two recorded runs of the same build:
  compared 20: same 20, timeline moved 0, outcome changed 0, order counts changed 0

the same comparison with one recording edited (one of Ashen Crossing Bastion's 66 orders dropped):
  SKIRMISH_COMPARE_ROW same Ashen Crossing Bastion winner 1->1 seconds 215->215 (+0.0)
    orders 66->65 / old [advance:24 build:8 recruit:34] / new [advance:24 build:7 recruit:34]
  compared 20: same 20, timeline moved 0, outcome changed 0, order counts changed 1
```

The edit demonstration is synthetic on purpose — it shows the column reporting a difference that did *not*
change the winner or the length, which is exactly the kind of change the table previously could not see (and
the action mix points at the dropped `build` order straight away).

One self-inflicted regression was caught by the existing checks while wiring this up: the new order-count
line was inserted *inside* the else-if chain that counts same/moved/outcome/missing rows, so missing rows
started being counted as missing-in-new and the fixture check failed with `missing 1+4` instead of `1+1`. The
counting is now a `switch`, and the same check is what proves the fix. Two more checks cover the
recordings-attached path: per-match recordings add order counts and action mixes, and only matches whose count
actually changed are counted. `TESTS_OK 1032`.

## Where two recordings of the same match start to differ, and keeping their folders bounded

A winner/timing table cannot say *when* a change started to matter. `--replay-diff=<a>,<b>` compares two
recordings of the same match sample by sample and reports the **first tick whose world hash differs**, how
many samples were identical before it, both hashes, and the recorded orders around that moment on each side.
It exits 0 when the recordings are identical and 2 when they diverge, so a script can branch on it. Measured:

- two real benchmark runs of the same match: `REPLAY_DIFF_OK identical for 214 samples (03:34)`
- a synthetic second copy whose hashes start differing at 00:05 (what two genuinely different builds look
  like to the tool): `REPLAY_DIFF_DIVERGED first difference at 00:06 after 5 identical samples (A
  ce9b07bc4bb0fe75 vs B 94c15de611eaa42f)`, with the three orders around the split listed for both sides

The synthetic case is labelled as such because a *hand-edited* recording cannot demonstrate this: dropping a
recorded order leaves the recorded hashes untouched (that is what the input digest is for), so a genuine
difference has to come from two real runs.

Recordings, diagnostics, diffs and comparison reports accumulate, so `--prune-recordings=<dir>[,keep[,maxMB]]`
and the replay list's **Clean up old files** button keep the newest files and optionally a size budget. The
benchmark prunes its own `--record-replays` directory to the newest 200 files (ten default runs) after each
run, and nothing else is ever deleted without the player asking. Measured: pruning a five-file scratch
directory to the newest three reported `pruned 2 file(s)` and left `run-3, run-4, run-5`.

Verification: seven new rule checks bring the suite to `TESTS_OK 1039` — identical recordings report every
sample identical, the first differing sample is named with both hashes, the divergent moment shows the orders
before and after it, different lengths are reported, the report round-trips, pruning keeps the newest files
and reports what it freed, and pruning respects a size budget. Evidence: `playtests/replay-diff.log`.

## The tick-level diff, in game, with a jump to the divergence

The diff engine from the previous round is now reachable where a player already is: `Y` during playback (or
**Diff newest two** in the replay list) diffs the two newest recordings and, when they disagree, shows the
first differing tick, both hashes and the recorded orders around that moment on each side, with **Jump to
divergence** starting the newer recording and seeking to that tick, **Copy summary**, and **Y** to close.
When the recordings agree it says so instead of offering a jump.

Two rough edges were found and fixed while wiring this up, both by the audit rather than by inspection:

- The viewer keys (`Y`, `J`, `K`) were only handled **during playback**, so after jumping to a divergence —
  which stops playback — pressing `Y` again did nothing. They now work from the menu as well, which is also
  the behaviour a player wants: a recorded match can be inspected without starting it again.
- The audit's own fixture pair was not deterministic: file timestamps only have second resolution, so "the two
  newest recordings" could resolve to a different pair than intended (and an earlier version read a stale
  `replayDiff` as a result). The fixtures now pin their modification times explicitly.

Verification: `REPLAY_PLAYBACK_OK` ends with `.../comparison/diff` and drives the real keys end to end — a
divergent pair is prepared by saving a copy whose later hash samples differ (a stand-in for two different
builds), `Y` opens the panel and it names both recordings and shows the orders around the split, **Jump to
divergence** starts playback and lands within two ticks of the first difference, an identical pair (the same
log saved twice) is reported as identical, copying the summary is reported, and `Y` closes it. `TESTS_OK`
stays at 1039 because this round added no new rule checks — the engine was already covered and this is UI
wiring.

A third environment-dependent flaw in the same audit surfaced only in the **packaged headless** verification
(`ReplayIO.Load` on a file the browser's delete step had removed in that ordering), which is the second time
this session that running the audit inside the extracted archive found something the source run did not. The
fixture now stays in memory instead of being re-read from disk, so the audit no longer depends on which file
happened to be newest.

## Retention policy, usage reporting, and the sample diff inside the comparison

Where recordings go and how long they are kept is now visible and configurable rather than implicit.
`--replay-storage` prints, and the replay list's summary line shows, what each folder holds:
`recordings 30 (1.5 MB) / diagnostics 3 / diffs 5 / comparisons 4 / keep 50 recordings and 20 of each report
kind`. The policy lives in `user://replay-storage.cfg` (`keep_replays`, `keep_sidecars`, `max_megabytes`) so
it can be changed without a rebuild, `--prune-recordings=<dir>[,keep[,maxMB]]` applies it to any folder, and
the **Clean up old files** button applies it to the user folders. Measured: pruning a benchmark recording
directory to two files reported `pruned 18 file(s), freed 2.8 MB, 0.4 MB kept`.

The replay comparison also reports the tick-level verdict for the pair it compared — `sample diff: identical
for 10 samples (00:10)`, or the first differing tick when there is one — so the one-line comparison answer
now covers *whether the runs were the same*, not only how they differed in orders and outcome.

Verification: three new rule checks bring the suite to `TESTS_OK 1042` — the retention policy round-trips
through its config file (including the megabyte budget), restoring a policy writes it back unchanged, and
usage reports a folder's file count and size. One fixture defect was caught by the check itself: the test
passed `64` to a byte-valued field where it meant 64 MB, so the round-trip reported "no size limit"; the
fixture now passes bytes. `UI_LAYOUT_OK` and `REPLAY_PLAYBACK_OK` remain green and the exported package
verifies end to end. Evidence: `playtests/replay-storage.log`.

## Retention policy in game, and a cleanup that never surprises

The retention policy is editable where the recordings are: the replay list now carries two option buttons
— **keep 20/50/100/200/500** recordings and **no size limit / 250 / 1000 / 4000 MB** — and changing one
writes `user://replay-storage.cfg` immediately and refreshes the storage line. That line also reports what
the next cleanup *would* remove, so pressing **Clean up old files** is never a surprise:

```
recordings 29 (1.4 MB) / diagnostics 3 / diffs 5 / comparisons 5 /
keep 50 recordings, 20 of each report kind and 200 benchmark files, no size limit /
next cleanup removes nothing
```

The benchmark's own recording directory now follows the same policy through a `keep_benchmark` field
(default 200 files, ten default runs) instead of a hard-coded number, so the tool and the player agree on
what "too many" means.

Verification: one new rule check (`TESTS_OK 1043`) proves a preview reports the files and bytes a cleanup
would remove **without deleting anything** and that the policy round-trips with the benchmark field; the
policy round-trip check now also covers `keep_benchmark`. `REPLAY_PLAYBACK_OK` ends with
`.../comparison/diff/storage` and drives the editor through the real option button — selecting "keep 20"
writes the policy, the storage line refreshes to match, and the previous policy is restored afterwards.
`UI_LAYOUT_OK` remains green. Evidence: `playtests/replay-storage-policy.log`.

## The first frame of a 4K match, attributed and halved

The native match audit could say that frame 1 exceeded the budget but not where the time went, so the audit
now records the two measured callbacks per slow frame (`processMs`, `drawMs`, and the remainder) and a new
`--draw-phases` flag breaks the draw callback into its sections for the first three frames. Measured at
3840×2160 on the rules-only match:

```
before:  NATIVE_SLOW_FRAME frame=1 intervalMs=52.03 processMs=13.93 drawMs=32.28 restMs=5.82
         DRAW_PHASE battleTerrain 18.47 / units 8.28 / fogAndMinimap 2.09 / overlays 1.86 / …
after:   NATIVE_SLOW_FRAME frame=1 intervalMs=39.34 processMs=12.44 drawMs=22.23 restMs=4.67
         (second clean run: 42.68 / 13.74 / 23.78 / 5.17)
         DRAW_PHASE battleTerrain 9.68 / units 8.48 / fogAndMinimap 2.11 / overlays 1.91 / …
```

The terrain pass was the culprit, and the cause was placement rather than cost: `RefreshTerrainStyle()` — the
one-off build of the height field, merged plateau runs, shoreline runs, roads and decals — was called lazily
from the first battle draw. It now runs when the match is set up (and in the tutorial, naval drill and siege
drill, which replace the world after `StartMatch`), so the same work happens on the deploy click instead of
inside the first rendered frame. The worst frame of a whole 4K match fell from **52.0 ms** to **39.3–42.7 ms**
across two clean runs and no longer gates the frame budget by 1.6×.

What remains is attributed and honest: about 8.5 ms of first-frame drawing is the first use of the unit
sprite atlases (Godot uploads a texture when the renderer first draws with it, which needs a visible draw),
about 12–14 ms is the first `_Process` tick (vision, economy and layout initialisation), and ~5 ms is outside
both callbacks. Those are candidates for a future warm-up pass, not mysteries.

### A second attempt, measured worse, and reverted

The remaining first-frame cost was attacked with a "warm-up frame": draw one battle frame while the menu still
covers the screen, so pipelines and textures are warm by the time the player sees the battlefield. It was
implemented behind `--battle-warmup` (so audits keep their menu-visibility assumptions) and measured:

```
NATIVE_SLOW_FRAME frame=0 intervalMs=57.71 processMs=12.96 drawMs=22.21 restMs=22.54 gen0CollectionsInsideFrame=2 living=0
```

Worse than the 39–43 ms it was meant to improve, and with two collections inside the frame: hiding the menu,
revealing the sidebar and drawing the first battle frame all land in the same interval, and the "pre-roll"
interval the audit could time was not the expensive one. The change was **reverted** and the negative result is
kept here rather than quietly dropped: the terrain-cache move from the previous round is what actually helped.

With the experiment removed, a third clean run of the same build measured

```
NATIVE_MATCH_COMPLETE winner=1 frames=12895 medianMs=16.67 p95Ms=17.17 maxMs=29.43
```

— **no frame over the 33.3 ms budget at all** in that run. The honest summary across the clean runs of this
build is a first-frame interval of **29.4–42.7 ms** (run-to-run variance on that one frame is real, likely
thermal), against **52.0 ms** before the terrain cache was moved to match setup, and the worst match maximum
observed fell from 52.0 ms to 42.7 ms even in the slowest run.

## A replay review page in the manual, and the silent overwrite it uncovered

The replay tooling was spread across the manual's other pages and this file, so the field manual (F1) gained a
sixth page, **Replays & review**, with four sections: record and watch, find a moment, when something looks
wrong, and the command-line equivalents for tuning runs. The manual panel is wider (1180 px) with six tabs of
182 px, and the audit now asserts the tab count, that the page carries each section and names the keys a
review actually needs (F6, F7, K, J, Y, L, `--replay-verify`, `--replay-storage`), and that the panel stays
inside the window — it is also part of the aspect-ratio resize sweep.

Writing the audit for it exposed a class of flakiness that had been appearing since the replay browser landed:
the game names recordings by timestamp with **second** resolution, so a manual stop and the automatic save in
the same second produce the same name and the second one **overwrites** the first. That is a real data-loss
bug for a player who records and immediately leaves, not just a test artefact — the audit had been hitting it
by accident. Recordings, comparisons, diagnostics bundles and diffs now append a numeric suffix when the name
already exists, and a new rule check proves two saves in the same second produce two files. The audit also
copies its fixture to an explicit name before using it and cleans up fixtures a crashed run may have left, so
it no longer depends on which file happens to be newest.

Verification: `TESTS_OK 1044` (the new collision check), `FIELD_MANUAL_OK` with the review-page assertions,
`REPLAY_PLAYBACK_OK` and `UI_LAYOUT_OK`, and the resize sweep checking the wider manual panel at five window
sizes.

## What the game remembers, and the first-run tip

Two small first-run conveniences, both verified through the real startup path rather than only in an audit:

- **The setup is remembered between runs.** Map, faction, difficulty, model, unit AI level and request gap are
  written to `user://session.cfg` when leaving a match and restored at start-up. The model is remembered by
  **name**, not index, because the model dropdown is filled asynchronously after start-up: an index would point
  at nothing at restore time. A hand-written fixture with an unquoted `model_name=qwen2.5:7b` made Godot log a
  parse error and fall back to defaults, which is the intended failure mode; with the value quoted properly the
  launch log reads `SESSION_RESTORED map=5 faction=1 difficulty=0 model=qwen2.5:7b manualTipSeen=True`.
- **A first-run tip until the review page has been seen.** The quick start hint ends with "F1 opens the manual
  (Replays & review covers recording)" until that page is opened once, after which the tip disappears and the
  flag is saved.

Developer audits neither read nor write the player's session file (they run with command-line arguments), so a
test run cannot depend on or disturb the player's own setup; the audit instead points `SessionPath` at a
fixture file to exercise the real save/load code, and asserts the round-trip and both states of the tip.
`MAIN_MENU_OK`, `UI_LAYOUT_OK` and `TESTS_OK 1044` remain green, and the packaged verification passes.

## The Windows package refreshed from this session's source

`dist/` held a Windows archive built on 2026-09-09, before every change in this session — terrain height,
shift-queued orders, replays, pathfinding pacing, the replay panels and the manual's review page all postdate
it. It has been re-exported from the current tree (`godot --headless --path . --export-release "Windows Local
Test" …`), repackaged and re-verified:

```
WINDOWS_PACKAGE_STRUCTURE_OK: x64 PE, game data, .NET 8.0.25, notices, ZIP CRC and SHA256; native Windows execution NOT tested
WINDOWS_ARCHIVE_OK: independent extraction, checksum, CRC, safe members, x64 PE, runtime metadata and notices; Windows execution NOT tested
```

The archive is 91.5 MB, unsigned, and `dist/windows/BUILD.json` records `version 0.1.0`, `signing unsigned`,
`status cross-exported development build; Windows runtime unverified` — the same honest status as before, now
describing the current build rather than a three-day-old one. One operational detail worth writing down: the
exporter does **not** create the output directory, so `dist/windows/` must exist before the export or it fails
with `Prepare Template: The given export path doesn't exist`.

`docs/RELEASE.md` also gained a "Where this build stands" table at the top: what is verified (with the audit
names and the `ARCHIVE_OK` archive verification) next to each open gate and who can close it, so the four
signing/platform gates are readable without reconstructing them from three hundred lines of history.

## The current package re-verified with its native branch

The macOS archive was re-verified including the branch that needs a real window and the render captures, so
the package that ships the newest code is confirmed by the same checks as the source tree:

```
ARCHIVE_UI_OK / ARCHIVE_MUSIC_OK / ARCHIVE_QUIT_OK
ARCHIVE_TRAINING_OK: all 20 map/faction cases
ARCHIVE_NAVAL_TRAINING_OK
ARCHIVE_NATIVE_DRONE_OK / ARCHIVE_NATIVE_DIRECT_OK
ARCHIVE_ROTATION_OK (cached) / ARCHIVE_ROTATION_OK (direct)   15 roles, two teams, 360 headings, 240 critical views
ARCHIVE_MAP_PICKER_OK: 10 battlefield previews
ARCHIVE_OK
```

The build documentation was brought up to date in the same round, with the commands actually run rather than
described: `docs/WINDOWS_BUILD.md` now carries the `./export-windows.command .build-cache/godot-templates.tpz`
invocation (run end to end this round, both verification markers reproduced, evidence in
`playtests/windows-rebuild-script.log`) plus the by-hand sequence and the failure it hits if the output
directory is missing; `docs/LOCAL_BUILD.md` carries the macOS export, package, archive, `--native` and
preflight commands with a pointer to `docs/SIGNING.md` for the four gates this build cannot close.

## The documentation checked against the source

Documentation drift has cost real time in this project: a release verifier asked for an audit flag that had
been removed, the Windows instructions described a step that needed a directory to exist first, and the manual
named keys that had moved. `tools/verify_docs.py` now checks that promise directly: it reads every markdown
document, extracts the **tool paths and command-line flags** they tell a reader to use — from fenced code
blocks, command-looking lines and backticked flags — and fails if a referenced tool does not exist or a flag is
handled nowhere in `Scripts/` or `tools/`.

```
DOC_CHECK paths=101 flags=63 documents=24
DOCS_OK: every documented tool path exists and every documented flag is handled in the source
```

Flags this project deliberately retired are listed in the tool with a comment naming them as history
(`--battle-warmup` was measured and reverted, `--map-briefing-render`) so that prose *about* them stays
readable while a *command* using them would still fail the check. The check is self-tested: a bogus flag
injected into a code block is reported (`DOC_UNKNOWN_FLAG … DOCS_FAILED`, exit 1) and the document is restored
afterwards; both runs are in `playtests/docs-consistency.log`. It is part of the command list in
`docs/LOCAL_BUILD.md`.

## Reconciling the documentation's current-state claims

With `tools/verify_docs.py` checking that documented *commands* still exist, the remaining drift is in prose
that a reader takes as current. A review found six such spots and reconciled them without deleting history:

- `docs/OPENRA_REFERENCE.md` said "We have no replay and no in-match divergence check" and listed replays as
  work to build. It now records what was built — `WorldHash`, the recorded input stream, the input digest, the
  first-divergence report, the in-game F1/F6/F7/K/J/Y path and the headless verifiers — and names the one part
  of OpenRA's design with no counterpart here: a live **peer** comparison, which a single-player game has
  nothing to compare against.
- The same file's shift-queue plan is marked as built (bounded queue of eight, Shift appends, ordinary orders
  clear it, save/load, unreachable legs skipped), and its three "open questions for the project owner" are
  answered with the evidence that answered them: the presentation-only first slice, map-authored elevation
  becoming a rule later, and the benchmark policy answered in practice with `timeline moved 20, outcome
  changed 0`.
- `docs/NEXT_STEP_PLAN.md` presented "949 rule checks" as the current suite; it now reads "the full suite
  (1044 at the time of writing, 949 when this phase landed)", and its T2.5 heading points at T3 instead of
  leaving "still presentation only" as the last word.
- Four open `TODO.md` items gained a **Since then** sentence recording what has since been measured or built
  (native 4K pacing and the attributed first frame, paced repathing and the reused path queue, archive
  re-verification and the signing runbook, both packages rebuilt), leaving the original text intact.

`docs/playtests/docs-review.log` records the review and re-runs the documentation check afterwards
(`DOCS_OK`).

## Every developer flag, indexed and kept current

The project has accumulated 176 command-line flags — audits, benchmarks and diagnostics — documented in
scattered prose, which is how a removed flag ended up being asked for by a verifier. `docs/DEVELOPER_FLAGS.md`
is now **generated** from the source: every flag literal the code handles, the files that handle it, and the
documentation line that describes it (or `not described in prose yet`, which is honest for the ~114 internal
diagnostics). `tools/verify_docs.py --require-flag-index` fails when the index does not match the source, so a
new flag cannot stay undiscoverable, and the generation is stable (the index is excluded from its own
description source, or it would depend on its previous contents).

The flags a developer actually reaches for now have one-line descriptions in `docs/LOCAL_BUILD.md`
(`--self-test`, `--skirmish-benchmark`, `--replay-benchmark`, `--replay-verify`, `--replay-diff`,
`--replay-compare`, `--skirmish-compare`, `--replay-storage`, `--prune-recordings`, `--routing-benchmark`,
`--ui-layout-audit`, `--native-match-audit`, `--terrain-audit`, `--camera-render-audit`,
`--tutorial-flow-audit`, `--naval-training-audit`, `--music-audit`, `--quit-flow-audit`, `--draw-phases`),
which the index then picks up.

Verification: the index was generated, re-generated and required in sequence (`FLAG_INDEX_WRITTEN`,
`FLAG_INDEX_OK` twice, proving stability); adding a flag to the source made the requirement fail
(`FLAG_INDEX_STALE`, exit 1); regenerating made it pass again. `playtests/flag-index.log` has all four runs,
and `tools/verify_docs.py` still reports `DOCS_OK`.

## One command for the whole gate set

The gates live in several tools and audits, and a stale archive is easy to miss, so `tools/verify_release.py`
runs them in order and prints one line per gate plus every gate's own output, ending in `RELEASE_SWEEP_OK n/n`
or the failing gate's output. It is also the evidence file a handover wants: one log, one commit, one answer.

The first sweep did its job immediately by **failing**:

```
GATE FAIL packaged archive    1.3s
Archive contains stale player/build instructions
```

The packaged `READ_ME.md` is a copy of `docs/LOCAL_BUILD.md`, and two rounds of documentation edits had gone by
without repackaging. The fix was to repackage, not to relax the check. The complete sweep then reported:

```
RELEASE_SWEEP_OK 15/15 gates
  asset inventory / sprite assets / documentation / flag index (183 flags)
  rule suite TESTS_OK 1044 / replay benchmark / ui layout / terrain / camera render
  tutorial flow (20 cases) / naval training / music / quit flow
  packaged archive ARCHIVE_OK / determinism (83 scripted result lines byte-identical)
RELEASE_SWEEP_OUT_OF_SCOPE: Developer ID signing, notarization, clean-machine install, Intel execution,
  native Windows execution and Steam need credentials or hardware outside this repository (docs/SIGNING.md);
  human acceptance of feel, balance and art is not automatable.
```

Both runs are kept: `playtests/release-sweep-caught-stale-archive.log` (the failure that found the staleness)
and `playtests/release-sweep.log` (the clean 15/15 sweep at this commit).

## The eleventh map: Mesa Shelf, the first battlefield with authored elevation

The T3 mechanism had no content: every shipped battlefield was flat, so "the ramps are the only way up" was a
statement about a test fixture rather than about a map. **Mesa Shelf** (80 × 60, `Highland`) is the first map
that uses it. Each side gets a mirrored mesa — 12 × 8 cells at level 2 — with two two-cell staircases (a ramp
cell at level 1 beside one at level 2), so the top can be reached from either side but nowhere else, and the
high ground overlooks the middle. Four deposits, the same number every map has: each team's own beside its
start and a central pair inside the relay's forward construction radius. Rocks, mesas and staircases are all
built by the same mirroring helpers, so both sides get identical ground by construction.

What the checks say, and what they caught:

- `TESTS_OK 1077` (up from 1044): fifteen authoring checks plus the eighteen large-map invariants for the new
  map. The authoring checks assert that elevation covers walkable land only, that every ramp cell sits on a
  height boundary **and is raised** (a ramp cell is only *flagged*; its level has to come from the elevation
  data, and a flagged flat cell joins nothing), that the relay, the enemy base and every deposit are reachable
  through the ramps for both teams, that **every high cell is reachable on foot**, that a restored world
  derives the same elevation, and that a map may not define more deposits than the simulation uses.
- Two real map-authoring traps were found and are now guarded: a flagged ramp cell with no elevation is dead
  geometry, and the simulation fills exactly **four** deposit slots from the map, so extra entries would
  silently never appear in play.
- `--terrain-audit` had to learn the same lesson as in T3: it asserted that the raised runs cover the rock set
  exactly, which an authored mesa legitimately breaks. It now accepts rock plus authored elevation:
  `TERRAIN_GEOMETRY_OK 11 maps, 116 merged plateau runs (60 rim cells, 310 interior cells), 118 scree ramps
  and 184 road segments on land`.
- The map picker's briefing drew only rock ridges, so the new mesa was invisible in the briefing. It now draws
  authored high ground too (`MAP_PICKER_OK 11 actual maps`, capture `map-picker-10.png`), which is what a
  player chooses a map by.

**The baseline consequence, measured rather than assumed.** The scripted benchmark runs 22 matches now
(eleven maps × two factions) and the ten existing maps are untouched:

```
pair_diff_lines=0                     two consecutive runs byte-identical
matches=22                            up from 20
vs_baseline_diff_lines=9              only additions
removed_result_lines=0                no existing match changed
Mesa Shelf Bastion: winner=1 at 339s  policy=baseline
Mesa Shelf Veil:    winner=1 at 264s  policy=baseline
```

So adding the map extended the baseline without moving a single existing result, which is the property worth
having. **Its balance is not tuned**: the scripted player loses both matches on it, and whether the mesa is a
good position, too central, or simply unfamiliar to the scripted policy is a play question for the owner. The
new baseline is committed as `playtests/skirmish-baseline-eleven-maps.log` and the evidence for all of the
above is `playtests/eleventh-map.log`.

## Bilingual interface (English and Simplified Chinese)

The interface ships in two languages and the switch is live. `--locale-audit` runs the whole thing in
Simplified Chinese: it presses the language control for real, requires every bound control to return to
English byte for byte and back to Chinese, requires the menu, briefing, settings and manual chrome to be
fully translated (`LOCALE_CHROME_OK: 110 bound controls`), checks the bundled face through the engine
(`LOCALE_FONT_OK`), then starts a live match and requires no lookup in it to fall back (`LOCALE_MATCH_OK`).
It prints `LOCALE_AUDIT_OK language=zh_Hans translated=469 bound=110`.

Two details worth keeping: command-line runs always start in English except this audit, so a saved
language setting can never change what an audit sees; and a translation whose key no source file mentions
anymore is a stale entry, which `tools/verify_locale.py` refuses instead of letting a reworded string
quietly fall back to English. That check found five real cases on its first run, including three map
descriptions that had been reworded after they were translated.

The remaining gap is measured, not guessed: `tools/verify_locale.py` prints
`LOCALE_OK table=469 glyphs=44810 pending=143`, where `pending` counts English strings still assigned to
interface controls (sidebar details, event feed, AI report, debrief rows, training narration). Audit and
benchmark fixtures are excluded because a player never sees them. The six field-manual bodies and the
`Rules only (no model)` model-list entry are documented in `docs/LOCALIZATION.md` as known gaps.

## Lightning storm: the first superweapon

`--superweapon-audit` plays the storm the way a player meets it and prints `SUPERWEAPON_AUDIT_OK`: the build
catalog offers the conduit, the gate refuses it with `Requires completed vehicle factory.` and opens when the
factory stands, the sidebar badge reads `Storm charging 50% [V]` and refuses presses until it is charged,
`Storm READY [V]` starts targeting, the click on visible terrain casts it, a frame is drawn during the 3 s
build-up (the closing ring and the beam from the conduit), nothing is damaged before it lands, then four
pulses over 6 s damage the buildings and ground units inside radius 6, knock out power there for 8 s, spare
aircraft, and clear themselves. It also checks the computer calling its own storm and the counter the design
promises: killing the conduit takes the charge with it. Details line:
`SUPERWEAPON_AUDIT_DETAILS chargeSeconds=300 radius=6 unitDamage=120 buildingDamage=60 blackout=8 buildUp=3 duration=6`.

The tactical warhead came next (`SUPERWEAPON_AUDIT_DETAILS storm=300s/6t/120d warhead=420s/8s
flight/7t/600d radiation=15s`): the same audit proves the silo's gate and badge, a launch click, the missile
in flight, a **real interception by the opposing team's Aegis** (the flash is observed during the flight,
the missile leaves the air, no radiation and the target survives), then an undefended launch that destroys
its target, leaves exactly one radiation zone, records a blast for the explosion pass and leaves the badge
uncharged. Its rules are 39 checks in `Scripts/WarheadTests.cs`, including the air factor measured against a
ground unit at the same distance (60 vs 120 at the edge) and friendly fire, which the warhead has and the
storm does not.

The rules behind the storm are 33 checks in `Scripts/SuperweaponTests.cs`, which is where the mistakes were caught:
a fixture without enough generation (the storm correctly refuses to charge), a blackout that must pause the
charge instead of losing it, a strike that must not kill the caster's own units, and a replay input that must
carry the exact target rather than the tile it was truncated to. A player's support and storm casts are now
recorded as inputs; support casts were not recorded before, so a replay of a match that used one would have
diverged.

**Key ownership.** The storm first shipped on `G`, which silently took the guard order away from the player:
`StormInput` is consulted before the order keys, so `G` never reached `GuardOrder`. The audit now presses the
real keys - `G` must still guard, `V` and `N` must start their superweapon targeting, Esc must cancel - which
is the kind of thing a button-only test cannot see.

**The last two powers.** `--superweapon-audit` now ends with the chrono shift and the Aegis field, and its
details line reads
`storm=300s/6t/120d warhead=420s/8s flight/7t/600d radiation=15s chrono=240s/2s build-up field=180s/12s dome/4t`.
It presses `T` and clicks, checks the shift is telegraphed before it lands, waits for the arrival notice,
then raises a dome with the button, absorbs 300 damage on a tank inside it and draws the dome for a frame.
Two rules are worth remembering because they are interactions rather than stats: a dome raised over its own
emitter protects the emitter (so the counter is to wait it out, attack elsewhere, or place the dome away from
the emitter and kill that), and the chrono shift picks its travellers by distance instead of by the player's
selection, which is what keeps replays exact and lets the computer use the same power with the same code.

**Strike aircraft.** `--strike-air-audit` prints
`STRIKE_AIR_AUDIT_DETAILS skyhammer=2.88 speed/14s reload/1.2t min marauder=1.44 speed/0.55s burst/160hp pass=3.1t->1.5t bursts=9`
and proves the fighter's gate (drone bay plus factory), the catalog listing, a bomb pass measured on the far
side of its target (`(fighter - victim) · heading > 0`), the gunship's sustained bursts, a Sentinel array
engaging both through the real damage path, and that neither aircraft can target an interceptor. Two design
notes worth keeping: the release is detected from the fighter's own cooldown rather than the target's health,
because base defenses chip the target independently and made the first version of the check flaky; and the
bomb range had to come down to 3.2 tiles with a 1.6 s run, because a 5.5-tile release left the fighter short
of its target and the "pass" was really a hover.

**The locale audit now visits the whole game.** `--locale-audit` opens the AI monitor, the replay browser and
its four panels, the model provider dialog and the save panel, starts both training drills, starts the
tutorial, opens the debrief, and selects one of every kind in the build and recruit catalogs so every detail
line and tooltip is built at least once. Translation gaps in a panel nobody visits used to be invisible; now
they fail the audit.

That widening found a real crash rather than a missing word: `StartSiegeDrill` built its fixture with
`new Simulation(sim.MapIndex, ..., expandedMap: false)`, so starting the artillery drill while one of the large
battlefields was selected indexed past the legacy map set and threw. The drill now forces a legacy map the way
the naval drill already did, and the audit deliberately starts it with the largest map selected so the case
stays covered.

The same pass translated the AI monitor (status button, report body, request timing), the debrief (outcome,
time/units/credits line and the comparison line) and fixed two templates whose placeholders did not match the
code, which the stale-key check in `tools/verify_locale.py` caught.

**Panels translated.** The same coverage pass translated the replay browser (retention and size options, the
empty-list line, export and delete results), its storage usage lines, the diagnostics, diff, comparison and
recorded-orders panels, and the save panel (preview tooltip, unavailable and recovery text, quicksave
confirmations). The table is 622 entries and `tools/verify_locale.py` reports 92 literals left, down from 205.
Two details worth keeping: a joined sentence must be translated where it is *composed* rather than looked up
again at the call site, which is what produced a Chinese-string-not-found entry until the extra `Loc.T` was
removed; and the coverage check now accepts full-width punctuation as translated, so a layout template with a
Chinese bracket and a "MB" unit counts as localised while pasted English still does not.

**The translation worklist reached zero.** `tools/verify_locale.py --strict` now prints
`LOCALE_OK table=671 glyphs=44810 pending=0` and the release sweep runs it with `--strict`, so a new English
string in the interface fails the gate. Getting there meant translating the replay browser, its four panels,
the save panel, the replay storage lines, the AI report body, the training and drill HUDs and the replay
status lines (record, play, pause, seek, scrub, timeline, divergence and the order queue).

Two tooling fixes made the last stretch trustworthy rather than tedious. The worklist scan now reads a whole
file instead of a line, so a sentence spanning two source lines is read as one string rather than two
fragments; and it skips literals that carry a named interpolation (`{TimeText(...)}`) while keeping this
project's own `{0}` templates, and skips lines that compare a control's text against a literal, which are
assertions rather than player-facing text. Before those fixes the report listed dozens of strings that were
already translated, and a worklist nobody trusts is worse than none. The same pass caught one real gap the
runtime audit could not reach: the AI report body is only written while its panel is open, so the audit never
looked it up.

**The Lifter.** `--strike-air-audit` now ends with the transport and prints
`STRIKE_AIR_AUDIT_DETAILS lifter=4 capacity loaded=4`: it selects two infantry with the lifter, loads them
through the same right-click path a player uses, checks that they are gone from the world (counting only that
section's riders, because earlier sections left infantry of their own on the map), checks the button reads
`cargo 2/4`, presses `U`, checks they are back, then loads four of the five and checks the capacity holds.

The design decision worth remembering is that carried units are *removed* from `Units` rather than flagged as
aboard. That makes "inside the transport" mean what it says for every rule that walks the world - vision,
targeting, damage, pathfinding, the minimap, the AI - instead of requiring each of them to remember to skip a
passenger. The cost is that their ids have to be counted when the next one is allocated and validated on load,
which the save format and its checks now do.
