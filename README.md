# Orbiraze · 诸星裂境

An original planetary RTS built with Godot 4.7.2 .NET and C#. Play custom battles with 2–6 participants, three factions, local rules and optional model controllers. The interface supports English and Simplified Chinese.

This is a local development build, not a public release. Current release work is tracked in [TODO.md](TODO.md); validation results are indexed in [docs/EVIDENCE_INDEX.md](docs/EVIDENCE_INDEX.md).

## Run

Install the .NET SDK and Godot 4.7.2 .NET, then run:

```sh
./run
```

The launcher rebuilds the game and imports assets. It defaults to `/Applications/Godot_mono.app/Contents/MacOS/Godot`; set `RA7_GODOT` for a different editor location. Choose **Rules only** to play without a model service. See [local build instructions](docs/LOCAL_BUILD.md) for packaging.

## Develop

```sh
dotnet run --project tests/PureRules/PureRules.csproj
python3 tools/verify_architecture.py
dotnet build --nologo
dotnet run --project tests/ArchitectureChecks/ArchitectureChecks.csproj -- .
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . res://Scripts/Diagnostics/DiagnosticHost.tscn -- --self-test
```

See [test entry points](tests/README.md) for the separation between .NET checks and Godot diagnostics.

Offline self-tests include local mock HTTP services. Live model tests are separate and opt-in.

`Scripts/Main.cs` is the Godot entry point. `Scripts/Simulation.cs` and `Scripts/Simulation/` implement the battle rules; `Scripts/Core/` holds definitions and shared value logic. `Scripts/Application/` contains orchestration, `Scripts/Presentation/` contains views and rendering, and `Scripts/Infrastructure/` handles persistence, model transports and credentials. `Scripts/Diagnostics/` contains test and audit entry points.

The [architecture refactor tracker](docs/development/ARCHITECTURE_REFACTOR.md) records the six requested improvements and their verification status. [Implementation notes](docs/development/IMPLEMENTATION_NOTES.md) retain detailed feature and experiment context.

## Documentation

- [Player guide](docs/PLAYER_GUIDE.md): controls, battle systems, factions and model setup.
- [Custom battles](docs/CUSTOM_BATTLE_CONTROLLERS.md): participant seats and controllers.
- [Developer flags](docs/DEVELOPER_FLAGS.md): generated command-line index.
- [Evidence index](docs/EVIDENCE_INDEX.md): current validation and historical playtests.
- [Documentation index](docs/README.md): design, development, release and provenance guides.
- [Asset policy](docs/ASSET_POLICY.md), [third-party notices](THIRD_PARTY.md) and [license](LICENSE).

The [33-map world atlas](docs/development/WORLD_ATLAS.md) covers 2–6 players, with 240×180 to 320×240 battlefields, cities, forests, highlands and shared naval waters.
