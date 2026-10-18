# Architecture refactor

Scope: all six recommendations from the architecture review. The changes preserve tick ordering, historical rule revisions, saved enum IDs, command wire names and resource paths. All six items passed the completion audit on 2026-09-25.

## Components and boundaries

| Item | Result | Evidence |
| --- | --- | --- |
| 1. Main responsibilities | Main composes the runtime and bridges Godot events. BattleSession owns the world and fixed-step clock; BattleOrderController owns formation/capture/mining dispatch and stop/guard/deploy/scatter group commands; ReplayRecorder owns recording and hash boundaries; ModelDecisionController owns request generations and cancellation; BattleCameraTransform and BattleMusic own camera/audio state; BattleRenderer owns unit ordering, culling and drawing dispatch; BattleHud and WorldLabelRenderer own header and label layout. Feature views and individual art painters remain in Presentation. | ComponentBoundaryTests, BattleSessionTests and ModelDecisionControllerTests; native camera/input, model-pending/recovery, replay-playback and UI audits. |
| 2. Snapshot isolation | Core/Replay holds replay data contracts; Core/Snapshots contains explicit SavedGame, UnitSnapshot and EconomySnapshot contracts. Snapshot/restore own mutable units, passengers, paths, queued orders, production, economy and ore state. Simulation maps state; Infrastructure/Persistence encodes, validates and stores it. | SnapshotIsolationTests cover independent capture/restore and historical JSON shape; full save/replay regressions pass. |
| 3. Layer responsibilities | Core and Simulation hold definitions, perception, snapshots and rules. Application owns commands, queries, model/agent coordination, strategic request construction and training scenarios. Presentation owns Godot controls, input, resources and painters. Infrastructure owns HTTP clients, credentials, storage and data migration. Model protocols are separate from clients; JevDriver consumes IJevClient. Domain rules no longer depend on OllamaBrain or filesystem operations. | Structural checks reject misplaced Main implementations, UI localization adapters in lower layers, UI types in Application, domain transport/filesystem calls, embedded view audits and migrated command bypasses. |
| 4. Commands and queries | Player controls, economic actions, settings, transports, powers, models, agents and replay operations route mutations through IBattleCommands. Existing rule validation and replay hooks are retained. Internal replay compatibility commands preserve historical raw actions and split guard records. IBattleQueries returns independent economy and selected-unit values to HUD/control handlers. Training setup and progression belong to explicit scenarios; renderers read the world without issuing gameplay mutations. | BattleCommandTests cover ownership, invalid inputs, queues, manual priority, model revisions, recording, version 1/2 replay equality, query isolation and world rebinding. TrainingScenarioTests and full teaching audits cover setup, progression, outcomes and retries. |
| 5. Diagnostics and automation | EnableDiagnostics excludes diagnostic sources from production. DiagnosticHost runs logic tests without creating Main, art or audio. PureRules runs without Godot. The Windows GitHub Actions job that built/imported, ran pure tests, full self-tests, replay/UI audits, architecture/docs checks and a production build was removed on 2026-10-17; those checks run locally per the CONTRIBUTING matrix. Local test exports opt into diagnostics; production excludes DiagnosticHost.tscn. | Compile-item evaluation: Debug 446 sources, including 177 diagnostic sources; ExportRelease 270 sources, zero diagnostic sources. Standalone host, Debug and ExportRelease checks are recorded below. |
| 6. Layout and documentation | Presentation is grouped by feature; application, model transport, persistence and replay storage have explicit locations. Godot UIDs were retained during moves. README is an entry point with separate player, implementation and asset guides. Historical docs/playtests evidence is retained. | Active documentation paths/flags and 43 relative links checked; 39 map previews actually recaptured and imported after the final catalog change, then their source/image manifest recorded and verified. |

These boundaries live in one Godot assembly. The structural verifier checks the listed rules. The ArchitectureChecks .NET tool additionally uses Roslyn syntax and symbol resolution to reject domain dependencies on outer layers, filesystem/network APIs and Godot nodes, and application/infrastructure/replay dependencies on presentation. Eight regression fixtures cover aliases, qualified names, forbidden APIs and valid similarly named members. This is a CI-enforced source dependency gate, not a separate assembly graph or runtime/reflection analysis. Rendering views still read domain objects for per-frame drawing; gameplay controls use value queries and typed commands. Network, disk and scene composition remain adapter responsibilities.

## Verification

- Independent host: final full `TESTS_OK 2812` on the completed source tree.
- PureRules: `PURE_RULES_OK 15`, without Godot, network or platform credential store.
- Native UI: `UI_LAYOUT_OK`, including `RA2_CONTROLS_OK` (focused edge scrolling), `CAMERA_INPUT_OK`, `TRACKPAD_CAMERA_OK`, `AI_PENDING_SIMULATION_OK`, `AI_RECOVERY_OK` and `REPLAY_PLAYBACK_OK`.
- Teaching: `TUTORIAL_FLOW_OK` for 39 map/faction combinations; naval construction, production, combat, paid repair, graduation and retry lifecycle pass.
- Replay benchmark: all 13 maps emit `REPLAY_MATCH_OK`; deliberate removal of the first input produces divergence; suite emits `REPLAY_BENCHMARK_OK`.
- Map preview gate: `MAP_PREVIEWS_OK`, 39 imported 800×450 battle captures. A rendered center preview was visually inspected.
- Architecture and active documentation checks pass; 273 developer flags are indexed. Translation validation has 1048 entries and zero pending strings. Optional glyph coverage was not checked because fontTools is unavailable.
- Debug and ExportRelease builds pass. Final production rerun also passes. NuGet vulnerability lookup reports NU1900 because its service is unavailable; production also reports unused diagnostic instrumentation fields. Neither is a compilation error.

The native audit exposed deferred catalog sizing: a newly shown category could retain a zero-height scroll extent. Catalog refresh now synchronizes the explicit content size; the audit waits for native container and scrollbar updates before checking identical geometry constraints. The focused native rerun passed.

Logs and compile-item inventories are retained under `.build-cache/architecture/`. No public deployment or package release was performed.

## Reproduce

```sh
dotnet run --project tests/PureRules/PureRules.csproj
dotnet build --nologo -p:EnableDiagnostics=true
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . res://Scripts/Diagnostics/DiagnosticHost.tscn -- --self-test
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --ui-layout-audit --settle-audio
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . -- --replay-benchmark
dotnet build --nologo -c ExportRelease -p:EnableDiagnostics=false
python3 tools/verify_architecture.py
dotnet run --project tests/ArchitectureChecks/ArchitectureChecks.csproj -- .
python3 tools/verify_docs.py
python3 tools/verify_docs.py --require-flag-index
python3 tools/verify_map_previews.py
python3 tools/verify_locale.py --strict
```

To refresh previews after visual changes, run `./run -- --generate-map-previews` and only then `python3 tools/verify_map_previews.py --record`. Tests with mock HTTP servers need loopback access; native audits need a focused window and access to Godot user data. Sandbox-only failures must not be reported as passing results.

## Layout follow-up

The battle views are grouped under Commands, Economy, Powers, Participants, Sidebar, Dialogs and World. BattleHud remains the composition entry at the feature root. Godot UID files follow their scripts. The empty legacy Scripts/AI directory was removed. `tests/README.md` documents pure .NET tests, symbol-based architecture checks, fixture data and Godot diagnostics.

This follow-up extracts tactical orchestration as one complete feature; remaining visual Main partials are still view adapters and painters, and can be converted feature by feature. It does not claim that every Main partial has become an independent component. Native focus auditing waits up to ten seconds for the OS to grant focus, then retains the same mandatory focus and edge-scrolling assertions.

Follow-up verification: `TESTS_OK 2812`, `PURE_RULES_OK 15`, `ARCHITECTURE_RULE_TESTS_OK 8` and `ARCHITECTURE_SEMANTIC_OK 446`; native `UI_LAYOUT_OK` including focused edge scrolling, tactical controls, replay playback and AI recovery; ExportRelease compilation with zero diagnostic sources. All 39 previews were regenerated and imported again after the feature-directory move. Sandbox launches could not obtain window focus; the native audit passed outside the sandbox with the original focus assertions enabled.
