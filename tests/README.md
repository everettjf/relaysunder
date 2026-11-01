# Test entry points

| Location | Purpose | Runtime |
| --- | --- | --- |
| `PureRules/` | Translation and credential-transaction rules | .NET, no Godot process |
| `ArchitectureChecks/` | Roslyn symbol-based layer checks and their regression fixtures | Installed .NET SDK and restored GodotSharp reference; no Godot process |
| `fixtures/` | Reproducible simulation inputs | Loaded by the relevant diagnostics |
| [Scripts/Diagnostics](../Scripts/Diagnostics) | Simulation tests, scene/UI audits and performance benchmarks | Godot .NET; excluded from production compilation |

From the repository root:

```sh
dotnet run --project tests/PureRules/PureRules.csproj
dotnet build --nologo
dotnet run --project tests/ArchitectureChecks/ArchitectureChecks.csproj -- .
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . res://Scripts/Diagnostics/DiagnosticHost.tscn -- --self-test
```

ArchitectureChecks uses the Roslyn assemblies bundled with the active SDK and targets that SDK's major .NET version. It does not download an analyzer package. The regular build supplies GodotSharp through the project's existing package restore. Native UI audits are described in the [architecture verification record](../docs/development/ARCHITECTURE_REFACTOR.md).

## How to read and extend a test

The [2026-10-29 combat/audio record](../docs/playtests/combat-audio-polish-windows-2026-10-29.md) compares formation command costs and parking times, and records native sound/effect/input checks. `--formation-command-audit` measures 64/128/256-unit orders; `--audio-feedback-audit --sound-preview-dir=<directory>` exports original synthesized WAV previews. See the [polish guide](../docs/development/MOVEMENT_AND_COMBAT_POLISH.md) for state ownership and compatibility.

Start with the source file header, then read fixture construction, the action under test and its assertions. Godot rule suites are registered by `Scripts/Diagnostics/Tests/Tests.cs`; add a new suite to that dispatcher so it actually runs. PureRules links a deliberately small set of source files in its project file. ArchitectureChecks first exercises violation fixtures, then resolves the project under Debug and Production symbols.

Keep a regression focused on observable behavior and its boundary cases. Use existing seeded worlds or explicit fixtures where possible. For replay changes, include the relevant protocol version and check that deliberate divergence is detected. Network-independent tests use mock services; real providers, system credentials and native UI audits have separate environment requirements.

`fixtures/` contains reproducible inputs. JSON fixtures cannot contain comments: describe their purpose in the consuming test and preserve schema, enum IDs, ordering and rule versions. Files with `.uid` are Godot script identities, not test documentation. Build outputs under `bin/` and `obj/` are disposable and untracked.

See the [contribution guide](../CONTRIBUTING.md) for the verification matrix and [source guide](../docs/development/CODE_GUIDE.md) for runtime ownership. A headless pass does not establish native display, focus, audio or target-platform acceptance.

## Windows text encoding

The repository no longer carries a GitHub Actions workflow; the former Windows job (build, import, launcher, self-test, terrain-route, replay and UI audits, production build) must be run on a Windows machine by hand, because a macOS pass cannot establish Windows runtime behavior. The Python checks read and write repository text explicitly as UTF-8. The tool regression suite (`tools/test_ci_text_encoding.py`) includes a simulated Windows-1252 default to catch decoding failures and corrupted Chinese flag descriptions without requiring a Windows machine.

## Input feel baseline

Native `--input-feel-audit` exercises six fixed scenarios, scaled viewport input, repeated selection and commands, partial acceptance and feedback expiration. `--input-feel-demo` provides a fixed recording sequence. See [the baseline guide](../docs/development/INPUT_FEEL_BASELINE.md) for metrics, screenshots and the distinction between synthetic input/content scaling and Windows hardware/DPI acceptance.

The [movement and combat polish guide](../docs/development/MOVEMENT_AND_COMBAT_POLISH.md) describes `--movement-recovery-audit`, `--combat-polish-audit` and the manual `--movement-controls-fixture`, including the limits of body-spacing sampling, native input and rendering evidence.
