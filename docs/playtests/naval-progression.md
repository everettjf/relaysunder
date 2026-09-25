# Computer technology funding and naval mission continuity — 2026-09-09

The computer now protects money for its next applicable shipyard, frigate or Atlas purchase instead of letting routine infantry, vehicle and raider queues spend it indefinitely. It keeps the existing $350 economic buffer. Recovery, visible armed threats near the core, and air interception take priority. Savings are released when the requirement is fulfilled, no army slot remains, or no legal shoreline site exists. Player prices, production times, population cap and damage are unchanged.

Computer naval planning and public-coast patrols now begin at 180 simulated seconds instead of 240, still requiring an established factory/refinery economy and two miners for production. Missile procurement remains at 240 seconds and requires a currently visible enemy structure. Building placement now exposes its existing site checks separately from affordability, so the director can evaluate a legal future purchase without injecting temporary credits or duplicating placement rules.

When aircraft have already explored the coastline, computer frigates now continue along navigable water toward the publicly known opposing core sector. They preserve explicit player/model missions and only fire at currently visible legal targets. The prior reconnaissance-only rule left the completed frigate holding at its home coast indefinitely.

## Evidence and limits

The funding-only comparison produced a shipyard but no frigate in the six-match suite (skirmish-technology-budget.log). Earlier naval readiness then produced one frigate in Tidal Reach/Bastion, but final-state logging showed it idle at its own shoreline (skirmish-early-naval.log). After the patrol fallback, the same frigate reached the opposing coast: final position approximately (2.06, 4.00), rather than (20.00, 2.07). See skirmish-naval-progression.log.

| Scenario | Final duration | Winner | Computer frigates produced |
| --- | --- | --- | --- |
| Ashen Crossing / Bastion | 4:02 | Scripted player | 0 |
| Ashen Crossing / Veil | 6:31 | Scripted player | 0 |
| Split Basin / Bastion | 4:12 | Computer | 0 |
| Split Basin / Veil | 3:33 | Computer | 0 |
| Tidal Reach / Bastion | 6:36 | Scripted player | 1 |
| Tidal Reach / Veil | 5:02 | Scripted player | 0 |

All six final benchmark matches reached core destruction and exited successfully. The scenario scripts and their limitations are described in skirmish-baseline.md. This is not balanced combined-arms play: no Atlas was produced in these six matches, one coastal scenario still ended without a frigate, and both coastal scenarios favored the fixed player script after the naval investment. The development cost creates a real ground-force tradeoff that still needs human playtesting. The 12–18 minute pacing target remains unmet.

Focused regression coverage verifies savings before affordability, actual mining-funded shipyard and frigate completion, emergency budget release, hidden-enemy independence, invalid-coast release, fulfilled missile-budget release, the three-minute boundary, actual coast traversal and damage against a visible coastal refinery, and no firing at an explored but currently hidden inland core.

The initial patrol fixture incorrectly expected an unescorted frigate to hit the inland core from the shoreline. Its failed assertion is retained in naval-patrol-visibility-expectation.log. Frigates have a 5.5-tile vision radius and 7-tile weapon range, while that core is six tiles inland. The fixture was corrected to use a visible coastal target and explicitly verify the hidden core is undamaged; game vision and targeting rules were not relaxed.

Final tests: 544 simulation checks passed in naval-progression-tests.log, exit 0 without runtime errors. Build succeeded without compiler errors; NU1900 still reports unavailable NuGet vulnerability metadata in this environment. Existing Mac/Windows distribution archives predate these changes. Native full-match, Windows, visual quality, pacing and Steam acceptance remain open.
