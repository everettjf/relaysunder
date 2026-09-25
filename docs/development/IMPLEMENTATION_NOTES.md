# Implementation notes

Feature and experiment notes retained from the original README. See [the refactor tracker](ARCHITECTURE_REFACTOR.md) for architecture work in progress.

## AI design

Each eligible mobile unit receives its own validated intent from Ollama. Each side has independent vision; requests include only that side's currently visible enemies and last observed ore quantities. One request contains up to eight ordinary units or two urgent units of the same team, with a required output property for every requested unit ID. Its 30-entry visible observation budget is shared round-robin across those units, retaining visible current targets, then role-relevant targets before nearby units. Artillery prioritizes visible buildings within firing range and clear line of fire; medics retain nearby wounded allies. Buildings do not receive blanket priority. Waiting time raises scheduling priority, with bounded bonuses for wounded units and newly delegated units; older requests can overtake repeated urgent work. BASIC permits attack/advance/hold/repair/harvest; TACTICAL also permits retreat. Selected friendly units can change level. Starting defaults are selected in the menu and inherited by produced units.

AI-controlled armies stage for the first **150 seconds**: only nearby defensive attacks are legal, and autonomous advance is rejected. Infantry can still capture the central relay during this period. Player commands can attack at any time. This is a commander task constraint, not an invulnerability timer. Harvest targets are limited by each harvester's configurable work radius (currently 11 map units from its core, extended by completed friendly refineries serving nearby deposits). Invalid/stale replies are rejected.

The computer uses the same funds, construction and queues, with a rule-based economic director. It builds infrastructure and recruits replacements. When a refinery or harvester is missing, it reserves recovery funds, may salvage completed military buildings, and pauses discretionary military production until the recovery requirement is met. This cannot guarantee recovery if no funds or salvageable assets remain. **Hybrid AI combines per-unit Ollama tactics with local mission and survival rules; Ollama does not select building placements.** Movement, shooting, harvesting/deposit cycles and production run in C#. Normal skirmishes run local reactions even while inference is pending or unavailable. The unit panel identifies rule orders as Rules; the UI still shows model retry status.

Four-unit calls currently take several seconds on the tested M3 Pro. The menu's request gap is additional delay after a response. Larger-army latency, formations and balance still need work.

### AI monitor

Press **F8** or **AI monitor** during a match. The live panel reports in-flight batch size and wall time, median/P95 for the last 64 completed calls, units due for reconsideration, longest due-queue wait in simulation time, failures and rejected orders. It does not pause the game. Queue age starts when a unit becomes due for reconsideration in the current session; historical save time is excluded. Loading or restarting resets request statistics. The selected-unit detail also shows time since its last accepted model decision; older saves have no recorded decision timestamp.

The urgency bonus is bounded; manual orders remain excluded from inference. Scheduling age starts no earlier than unit creation or the current load session, so newly produced units cannot inherit the whole match duration as waiting credit. A 48-unit scheduling test verifies both teams receive batches without mixing team observations. This tests scheduling coverage, not real-time model performance at the unit cap.

### Event-triggered reconsideration

Accepted model missions continue without repeated requests while their relevant situation stays stable. Damage, a changed set of visible nearby enemies, changed nearby repair needs, known mining access, relay ownership, the end of opening restrictions, AI-level changes and lost targets trigger reconsideration. Q also makes the selected unit due again. Manually locked units remain excluded.

Periodic review remains a backstop: 60 seconds for safe mining, 30 for ordinary safe missions, 20 for repair units and 8 when enemies were nearby. These intervals determine when a request becomes due, not when the model will answer. The queue may still delay a due request. Observations are captured before inference; damage during a request still triggers review after that response. The cache is local to a session and discarded on load. Failed or rejected model replies never mark a mission reviewed and never create substitute actions.

### Compact model replies

Normal gameplay requests one explicit unit ID, action and target per requested unit, omitting reason codes to reduce generation work. The UI shows the actual action and a generic Model-selected action label; it does not invent a rationale. Unknown IDs, duplicate IDs and missing decisions reject the response. Rule validation and revision checks still run before each order is applied. No action is synthesized to replace a failed response. Developer comparisons can still request model-selected reason codes; unknown reason codes reject those responses.

Requests omit instructions for roles absent from the batch. Each requested unit includes a critical-health flag (below 25%) and a count of visible hostile weapons covering its position, respecting minimum/maximum range and rock-blocked firing lines. This is potential weapon coverage, not proof an enemy is currently firing or a warning about every projectile already in flight. Fog remains authoritative. These facts inform the model and the local tactical emergency rule. Below 25% health with visible compatible threat coverage, autonomous tactical units retreat immediately. Basic AI and manual orders do not use that reaction. Healthy idle Hornets continue their standing raid after the opening phase.

`--ai-benchmark` compares the original verbose transport with the compact transport using the same opening and combat fixtures, in A/B/B/A order. It calls the actual local `qwen2.5:7b` model, reports elapsed time and accepted orders, and exits unsuccessfully if a batch fails its contract. Results measure these fixtures, not full-army gameplay or all installed models.

### Compact world input

Visible world observations use separate `allies` and `enemies` tables with a column legend. Each row preserves ID, role, health and rounded position; team membership is encoded by its table. The existing 30-observation limit and visibility filtering are unchanged. This is a transport change, not additional fog information or automatic target selection.

`--ai-input-benchmark` compares named records against the grouped tables, keeping compact replies fixed. It creates 24 mobile units per side, tests opening and combat snapshots, and reports model-provided token counts plus input/output timing. These are static inference fixtures; they are not a substitute for a full live match at the unit cap.

## Verification

```sh
dotnet build --nologo
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . -- --self-test
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . -- --self-test --live-ollama
```

Tests cover construction, prerequisites, occupancy, finite mining, deposits, queues, refunds, power loss, production, player-order protection, AI guard/mining constraints, core victory and computer development. The live test actually calls Ollama, including a harvester decision. Manual Godot playtests are recorded in `docs/PLAYTEST.md`.

## Scope and implementation

Current milestone: **B — tactical skirmish, in progress**. Independent fog, an informational minimap, scouting memory and rock-blocked line of fire are implemented. Thirteen selectable maps now have real battle-camera previews, including climbable snow high ground and walkable wetland; full faction matchup balance remains unverified. Rocket teams and siege crawlers are available. Versioned quicksave/load is implemented. Original synthesized effects and persistent audio settings are implemented. No tech center or Steam integration yet; the original ambient/combat score is implemented. A Windows cross-export exists, but native Windows validation is deferred while macOS is prioritized. Buildings have single-cell navigation footprints with spacing checks; movement separation is basic. Hidden enemy buildings do not yet have last-seen silhouettes.

`Scripts/Core/Content.cs` defines current costs and stats; `Scripts/Core/Combat.cs` defines weapon damage, reload and role descriptions. `Scripts/Simulation.cs` remains the simulation entry point, with rules in `Scripts/Simulation/`. `Scripts/Main.cs` is the Godot scene entry point, with UI and rendering in `Scripts/Presentation/`. Application orchestration and AI scheduling live in `Scripts/Application/`; model protocols and snapshots are in `Scripts/Core/Models` and `Scripts/Core/Snapshots`. HTTP clients, credentials and persistence live in `Scripts/Infrastructure/`. Deterministic replay code remains in `Scripts/Replay/`; tests, audits and benchmarks are isolated in `Scripts/Diagnostics/`. See [the architecture refactor](ARCHITECTURE_REFACTOR.md) for component boundaries and verification.

Mac dependencies verified: Godot 4.7.2 .NET, SDK 10.0.201. `NuGet.Config` includes the local installed Godot package directory. Windows/Steam work is deferred.

Development launches through `run-macos.command` print a unique `.build-cache/game-*` log path. `OLLAMA_REQUEST` includes per-unit scheduling context; `OLLAMA_REJECT` distinguishes stale/manual control and attack-target failures. Request age is distinct from the F8 due-queue age. These logs are local debugging evidence, not a claim that all rejected orders are model errors.

Analyze one native trace with `python3 tools/analyze_ai_log.py PATH --output report.json`. Use `--start-line N` to isolate an older log segment after a load. The report separates completed-batch acceptance, timing, request triggers and rejection causes; scheduling age is not continuous queue residence.

`--ai-reason-benchmark` compares model-selected reason codes with the action/target-only response now used by gameplay, using the same full-army opening/combat observations in A/B/B/A order. Legal orders alone do not establish tactical quality.

For each fully accepted combat batch, the benchmark now advances the actual simulation for 15 seconds and emits an `AI_COMBAT_ROLLOUT` JSON record: net HP loss on each side, selected-unit survival and HP, enemy core HP, player artillery shells fired, selected-unit travel and credits spent. Each comparison starts from a fresh identical fixture. These are single-decision rollouts with no later model decisions or inference-time simulation advancement; they do not measure full-match responsiveness or establish balance. Damage totals include the surrounding army, and healing can offset net HP loss.

`--ai-fixture-audit` prints the combat benchmark’s visible enemies, directly shootable targets and which of those targets survive the observation budget. The audit and inference benchmarks share one fixture builder.

`--ai-strategy-benchmark` compares hold, tank retreat, artillery core targeting, and their combination in that same combat fixture using validated explicit orders. This developer-only scripted comparison never replaces live model decisions. It uses the same rollout metrics as the inference benchmark; JSON identifies each run with a `strategy` field.

`--ai-role-benchmark` isolates a 20%-health tank facing a rocket team at two or three tiles, and an artillery unit with only the enemy core in range. It prints actual observations, model decisions in both output formats and subsequent combat outcomes. `--ai-role-controls` checks the three-tile escape opportunity with explicit Hold/Retreat orders: Hold must result in death and Retreat in survival. These developer probes do not replace live AI decisions or establish full-game tactical quality.

Inference benchmarks accept `--benchmark-model=NAME` to test an explicitly installed Ollama model against the same fixtures. They default to qwen2.5:7b and log the selected model; this developer option does not change the gameplay model selection.

Model output uses action-dependent target constraints: hold/advance/retreat require -1, capture requires 20000, and attack/repair/harvest require nonnegative IDs followed by world-state validation. The game rejects invalid targetless replies without rewriting them or changing the unit’s order.

`./run-macos.command -- --destruction-preview` opens a visual-only effect viewer. Space plays/pauses; 1, 2 and 3 freeze flash, smoke and fade phases. `--pause-on-destruction` instead runs the normal game and pauses once at its first witnessed visible combat destruction, for native integration inspection. These are explicit developer options, not normal match behavior.

Construction buttons show missing prerequisites or the extra credits needed. Click an unavailable option during active play to see its explanation; funds are only charged after a valid placement. Available options show build time and their power supply/consumption.

`--ai-facts-benchmark` compares full and experimental lean requested-unit facts in A/B/B/A order with action-only replies and grouped world tables fixed. Lean facts omit repeated faction/speed/team, non-harvester cargo/preferredOre, and the ore table when no harvester is requested. Weapon ranges, HP, critical-health/threat facts, positions, current actions, observed allies/enemies and relay data remain. Gameplay still uses full facts pending native queue validation. `--ai-role-benchmark --lean-facts` probes the candidate with the critical-health and artillery fixtures.

For native candidate validation, `./run-macos.command -- --lean-facts` applies the experimental observation reduction to live model requests. Omit the flag for the retained full-facts default.

`--ai-batch-benchmark` compares four- and eight-unit batches for the same 24-unit allied army in a dense combat fixture, in 4/8/8/4 order. It uses full facts and action-only replies, sequential calls, and no simulation advancement during inference. It logs individual orders, cumulative army decision time and a 15-second rollout after complete legal coverage. Transport/format failures abort the experiment with a nonzero exit; partial output is not a successful army result. Normal gameplay now uses the validated adaptive keyed-output scheduler; use --fixed-batches for the legacy four-unit transport.

Add `--keyed-output` to `--ai-batch-benchmark` to test a required object property for every requested unit ID, with independently model-selected action/target values. The decoder rejects missing, unknown, duplicate or noncanonical unit keys and unexpected/duplicate decision fields. Revision and gameplay rule validation remain in place. Normal gameplay now uses this keyed format with adaptive batching.

Normal gameplay (also accepted with `./run-macos.command -- --adaptive-batches`) uses keyed replies with up to eight ordinary units or up to two urgent units per request. Urgency means below 35% HP and currently covered by a visible ready hostile weapon with clear line of fire. Existing bounded priority chooses the leading unit/team; aged ordinary work can still lead, and ordinary batches stop before an urgent unit. Manual orders remain excluded. This only schedules model requests: it does not choose emergency actions or preempt inference already in flight. Adaptive batching is now the normal default; --fixed-batches restores the legacy four-unit array-output path. Role probes also accept `--ai-role-benchmark --keyed-output`.

### Hornet attack drone (prototype)

Drone Bay can now produce the Hornet: a fragile airborne ground attacker. Use it against exposed troops and miners; Sentinel arrays counter it. Each drone retains its own AI setting and orders. It cannot attack aircraft or capture objectives. Computer opponents can produce limited numbers after their opening buildup. Endurance/rearming and swarm-scale balance are not implemented yet.

The game starts in borderless fullscreen on macOS and Windows. Use Settings → Display, or press F11 (Fn+F11 on Macs using media keys), to toggle windowed mode. The minimum logical canvas is 1280×800; wider screens expand the battlefield instead of adding side borders. The sidebar and lower HUD adapt to the viewport. Fullscreen and window switching have been checked on one Mac display; Windows and multiple monitors still need verification. Exiting fullscreen centers a window fitted within 85% of the current display’s usable area.

### Battlefield camera

Scroll over the battlefield to zoom (75–250%), anchored under the pointer. Hold the middle mouse button and drag to pan; Home resets the view. Keyboard alternatives: +/= and - zoom around the battlefield center, and arrow keys pan. The minimap and controls stay at their normal size. New skirmishes reset the camera. Native render audits cover zoom/reset and full-width layout; pointer-driven full-match acceptance is still incomplete.

Click the tactical minimap to center the battlefield on that location; the small white ring marks the current view center. Left-click minimap navigation preserves selection and pending building placement. Right-click issues troop orders or sets a selected producer’s rally point.

### Prism tank (Bastion only)

A completed Photon array unlocks the Prism tank at the vehicle factory: $650, 28 seconds, 160 HP. It charges for 0.85 seconds, fires a ground-only beam at up to 6.2 tiles, and splits into at most two nearby visible enemies at half damage. Primary damage is 18 against infantry, 55 against vehicles and 80 against structures; recovery is 3.2 seconds. Movement and losing the target cancel charging. Its light armor makes screening units important. Veil and Resonance cannot produce it.

Armored ground vehicles now use body spacing and steer around each other; formation destinations spread with the selection size. Infantry and support workers retain soft crowd separation so service areas remain usable. Walkable plateaus lift units, contact shadows and weapon effects, and clicks map back to the raised surface. The three factions have original Blender infantry and rocket-infantry models rendered in 16 directions; this adds equipment detail, not a skeletal walking animation.

### Photon array

A completed vehicle factory unlocks the Photon array: $420, 18 seconds, 420 HP, 50 power demand. Scroll the BUILD list to find it. It requires full power, charges a ground-target beam for one second, then deals 80 damage to armor/buildings or 30 to infantry before 2.8 seconds of recovery. Blackout, insufficient power, or loss of target interrupts charge. Air units and longer-range siege are its intended counters. Up to two ready allied arrays within 4 tiles and with a clear link can contribute +50% damage each. Contributors enter cooldown and cannot also fire their own shot.
