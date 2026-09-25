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
