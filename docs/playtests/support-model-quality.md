# Support-model outcome checks

## Separate wounded and escort facts

The newer source-only `--support-task-facts` experiment implies the isolated role prompt and replaces the six-candidate list with `woundedAllies` and healthy `escortTanks`, derived from those same bounded, observed candidates. It does not force a selected target or alter the final Apply checks.

The eight-Medic cohort improved from 4/8 correct priorities per format to 7/8 normal and 8/8 packed. Normal output's remaining error was hold, rather than following a full-health ally. In a subsequent 30-second hybrid rollout, the idle rover was explicitly verified to acquire a damaged target through local rules on the first tick. Both formats produced 32 repair pulses, spent 96 credits, retained all eight rovers and kept both critical Tactical rovers alive. These are combined-system outcomes, not a claim of flawless model decisions. Direct-role failure still produces exit 1.

The full single-unit matrix revealed a regression: normal output held in both healthy-escort requests and failed actual following. Packed output passed all eight single-unit calls across damaged ally, healthy escort, mining and critical Medic, as well as all eight cohort priorities. This points toward evaluating a dedicated packed Medic cohort, not enabling the normal-output prompt globally. Default scheduling and gameplay remain unchanged, and no package was exported. Native scheduling/latency and normal mixed-force integration are still untested for the candidate.

Raw logs: `support-task-cohort.log`, `support-task-rollout.log`, `support-task-roles.log`; structured evidence: `support-task-results.json`. Source build passed with zero warnings/errors. These small fixtures and cache-sensitive timings do not establish release readiness.

## Isolated role prompt and cohort review

Actual request inspection confirmed that the candidate facts reached Ollama intact, including full-health Tank 8 and its maximum HP. No serialization loss was found. A new source-only `--support-role-prompt` variant replaces the generic combat instructions only for all-Medic, keyed, action-only requests. It also includes a maximum of six nearest observed repair candidates per Medic to bound repeated facts. Other cohort types retain the existing experimental appended instructions; normal gameplay is unchanged.

The isolated role prompt passed all 16 single-unit calls across damaged ally, healthy escort, mining and critical Medic, including both reply formats. See `support-role-runtime.log`. This does not prove cohort-level target selection.

The eight-Medic cohort mixes healthy, critical Tactical and critical Basic units. An initial check accepted any allied repair target and reported success. Inspecting the actual target HP exposed an insufficient assertion: four of eight rovers selected a full-health Tank despite a wounded candidate. The strengthened check requires repair of a damaged candidate when one is present, separately from critical retreat. Both normal and packed replies fail this stronger check for the same four rovers. All 16 commands were legal; only eight satisfied the priority. The corrected run exited 1, with `needsRepair`, target HP and maximum HP in `support-cohort-review.log`. Do not cite the earlier `roles=True` as quality acceptance.

Both formats correctly restricted retreat to critical Tactical units in this fixture. Prompt token counts were 2921 and 2950; no full-match throughput conclusion is supported. Source build passed without warnings/errors. No package export or default prompt/scheduler change was made. Next work should explicitly represent damaged-patient versus escort choices and evaluate target priority across a cohort before any promotion. Results are in `support-role-results.json`.

The source build passed with zero warnings/errors and all 625 default checks passed after the experiments (`support-experiment-tests.log`). Model-quality failures above remain failures despite those default checks.

Source-only experiments; packaged gameplay retains its previous model prompt and protocol. `--support-model-benchmark` runs fresh simulations for damaged ally, healthy tank escort, mining income and critical Medic. Each scenario alternates normal/packed/packed/normal output with installed qwen2.5:7b. Decisions must match the requested unit, pass actual Apply, and are followed by 30 seconds of hybrid-rule plus simulation ticks. Direct model-role success is reported separately from combined-system outcomes. `--support-scenario=critical-medic` narrows the fixture; `--support-facts` opts into the experimental support prompt and named candidate facts.

Baseline: damaged-ally and healthy-escort each returned hold in all four requests. Local rules restored all 60 missing HP for 21 credits, but a healthy tank moving away was not followed (final distance 5.955 tiles). Mining used the correct ore in all four requests and earned 480 credits. Normal-versus-packed output alone did not change these behaviors.

First support-facts prompt added observed allies' current/max HP and explicit repair/escort priority. All 12 damaged/escort/mining requests chose the expected role and achieved their outcome. Healthy escorts finished within 2.268 tiles without spending credits. However, the subsequent critical-Medic fixture returned repair in both normal-output requests while packed output retreated. Local rules overrode the unsafe repair and achieved retreat in every case. Thus role success and hybrid recovery must not be conflated.

The current experimental prompt spells out numbered retreat/repair/escort/hold priorities. It fixed critical retreat in all four requests, but regressed all eight damaged/healthy support requests to hold, again failing healthy escort. Mining remained correct. This candidate is rejected for normal play. No mixed-army or native candidate promotion was attempted after the regression.

The source request now conditionally includes repair candidates only when the explicit experimental flag is present. Candidates come from the existing bounded visible observation set and exclude self, enemy, unready and airborne units. This does not expose unseen enemy facts. Current normal gameplay receives no new fields or prompt text.

Next work should isolate support-role instruction conflicts and validate the entire support matrix, including critical survival and a mixed cohort, before enabling new prompts. Do not optimize only the last failing scenario. All individual decisions and outcome metrics are retained in `support-model-results.json` and the adjacent four raw transcripts. Timings are cache-sensitive and do not establish throughput improvement.
