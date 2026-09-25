# Local repair during model standby

Model `hold` previously set a Medic's source to Ollama, excluding it from automatic repair acquisition. Nearby damage could therefore go untreated until another model reply. Idle model-controlled repair rovers now use the same local repair acquisition as initial standby, with existing reachability, funds, target-layer and threat handling.

Player hold (including after its temporary lock expires), model movement and explicitly selected model repair/escort targets retain priority. The local order increments revision, so an older model reply cannot cancel the new repair. This is a local rule change; no output-format experiment is enabled.

The six added checks exercise real `Simulation.Apply`, hybrid rule ticks and simulation ticks: model hold acceptance, local target acquisition, stale reply rejection, actual HP increase with credit expenditure, explicit escort preservation and manual hold preservation after expiry. Existing tests also cover aircraft exclusion, blocked paths, completed repair and no revision churn. Source build passed with zero warnings/errors; 625 checks passed.

The mixed-army model benchmark helped identify the hold decision, but its rollout uses `Simulation.Tick` without `TickHybridAi`. Its old zero-repair result alone does not prove normal game behavior. The new regression exercises the normal rule-plus-simulation path directly.

Packaged build: 2026-09-09T21:18:49.083432+00:00. Independent extraction passed 625 checks, UI interactions, all six tutorial cases, naval training, archive integrity and signature. See `repair-standby-tests.log` and `repair-standby-archive.log`. This verifies the regression and packaging, not a new full-match model performance result.
