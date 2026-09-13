# Local macOS first version — delivery plan

Updated 2026-09-13. This is the concise delivery overview. The authoritative detailed plan is [DEVELOPMENT_PLAN_V1.md](DEVELOPMENT_PLAN_V1.md). Older plans and reports are historical evidence, not current completion claims.

## Fixed scope

Keep Godot + C#, local macOS play against AI, English game text, and the warm orange/cream drone-cover direction. Finish the existing roster and two factions. Preserve the full-height left battlefield, right-side information layout and room around new buildings.

Rules provide immediate reliable behavior. Optional model decisions must be bounded, validated and subordinate to player orders. A model must never be required to finish a match.

Steam, Windows, notarization, multiplayer, campaign, a public map/mod editor and an engine migration are outside this gate. Source-notice investigation remains paused; this is not a provenance clearance.

## Baseline

Latest update: runtime `0e5055b` passes 1310 rules and ends all 18 focus difficulty cases after strike-mission repairs. See [current results](playtests/m2/focus-difficulty-recovered.md). The baseline below is historical; native focus/performance and final candidate gates remain open.

The reviewed source is `3eca1a5`; the latest recorded export is `23410bd`. Current source and package are not interchangeable. See sections 3 and 13 of [the detailed plan](DEVELOPMENT_PLAN_V1.md) for evidence and the ordered remaining work.

The focus difficulty sweep ended 17 of 18 matches; Relaxed / Mesa Shelf / Veil remains reproducibly stalled. The full release sweep passed 21 of 22 gates, with native focus-dependent interaction still open. Recent strike-aircraft performance samples were entirely unfocused and do not certify the target. Material improvements and model match completions are partial evidence, not milestone completion.

## Stage 1 — reliable matches (pending)

- Reproduce recorded land-map/hybrid stalls with seeds, orders and model timing. Distinguish pathing, targeting, retreat, economy and model causes.
- Recover unreachable targets and expired intentions without revealing hidden enemies or overriding active player orders. Prevent retreat/resupply from becoming indefinite inactivity.
- Verify rules-only, enabled-model and unavailable/timeout provider behavior. Reject stale or invalid responses and continue local rules.
- Exercise crowded production exits, construction, transports and narrow routes. Keep current spacing; fix reproducible traffic failures before considering a larger footprint rewrite.

Acceptance: known stall cases recover for an observable reason; both factions can finish representative land/coastal matches; provider failure does not freeze play. Log prolonged inactivity and its cause instead of forcing a winner. Add focused regression tests for fixes and native checks where input or movement changes.

## Stage 2 — tactical depth and balance (pending)

Polish three existing maps first: Frontier Expanse for expansion, Tempest Coast for combined arms and Mesa Shelf for terrain/routes. These names are verified in Scripts/Maps.cs. Keep other maps selectable and smoke-test them.

- Review starting safety, construction space, ore access, travel times, alternate routes and expansion exposure for both spawn sides.
- Document existing unit roles, counters and economic costs. Assess drones, anti-air, armor, artillery, naval forces and superweapon warning/counterplay.
- Differentiate the two factions through existing mechanics and tradeoffs. Do not add units simply to increase content volume.
- Compare paired seeds/scenarios when changing values. Scripted losses alone do not justify weakening AI.

Acceptance: both factions have viable openings on each focus map, contested expansion and more than one useful attack approach. Record six map/faction combinations plus relevant difficulty spot checks. Separate automated completion from human balance feedback; do not infer equal win rates from a small sample.

## Stage 3 — coherent art, UI and sound (pending)

- Inventory existing artwork and standardize perspective, silhouettes, lighting, team markings and shadows. Prioritize infantry, tanks, drones and utility vehicles, then aircraft, naval units and defenses.
- Generate needed original assets in small batches. Inspect transparency, orientation, scale and readability in-game before expanding the batch.
- Use orange/cream for interface identity while keeping terrain, enemies, selection and danger distinct. Avoid tinting everything orange.
- Review menus, production, selection, pause, settings, save/load and results at fullscreen and supported smaller windows. Persistent information belongs on the right; the left battlefield keeps its full height.
- Inspect attack origins, hits, deaths and scars in isolated and crowded scenes. Make order, production and threat audio distinguishable; prioritize urgent alerts and avoid spam.

Acceptance: representative land/air/naval scenes have consistent artwork and readable roles/team colors at normal zoom; no clipped essential UI; audible events remain clear over music. Re-measure native dense scenes after significant art changes. User preference review follows agent inspection.

## Stage 4 — candidate freeze and local delivery (pending)

1. Freeze a candidate after the preceding fixes. Run appropriate rules, tutorials, full matches and native interface checks against that revision.
2. Verify selection/groups/queued orders, placement/cancel, transport, superweapons, save/restart/load, replay, pause/focus and fullscreen transitions.
3. Measure a dense native battle and a full match, with model concurrency where available. Record hardware, resolution, frame-time distribution and errors; do not generalize one Mac to all hardware.
4. Export standalone app and ZIP. Check archive integrity, signature, assets, build identity and extracted-app startup. Update PLAYTEST_CANDIDATE.md with exact-candidate evidence, separating historical results.
5. Supply short player sessions; fix blocking findings and repeat affected checks before final delivery.

Acceptance: no known reproducible blocker to starting, controlling, saving/loading or finishing matches; documented stalls resolved; current candidate checks pass. Record remaining cosmetic/optional work explicitly. Another physical Mac/Intel remains unverified unless tested. Local completion does not establish Steam release readiness.

## Test ownership

Agent: implementation, reproducible scenarios, automated checks, available native interaction and screenshots, performance measurement, packaging and evidence. Do not substitute user testing for unfinished implementation.

User, after a reviewable candidate exists:

1. Short training session: readability, controls, fullscreen and sound.
2. Two complete matches using different factions, including a coast: pacing, AI pressure, counters and enjoyment. Save/restart/load in one session.
3. Optional second-Mac install if hardware is available.

Feedback should include build, map/faction/difficulty, rules/model mode, reproduction steps, expected/actual behavior and screenshot/replay where useful. Ask for further sessions only to resolve findings, not an exhaustive user-run matrix.

## Execution order

Stage 1 → Stage 2 → Stage 3 → Stage 4. Commit reviewable fixes with evidence, update this plan at stage boundaries and keep optional additions in TODO.md. Next implementation action: restore the Mesa stall snapshot, establish and fix its recovery failure, then repeat the difficulty matrix before closing balance, presentation and focused native performance gates. This planning update does not claim implementation work is complete.
