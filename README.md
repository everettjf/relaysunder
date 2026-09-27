# Orbiraze · 诸星裂境

An original planetary RTS built with Godot 4.7.2 .NET and C#. Play custom battles with 2–6 participants, three factions, local rules and optional model controllers. The interface supports English and Simplified Chinese.

This is a local development build, not a public release. Current release work is tracked in [TODO.md](TODO.md); validation results are indexed in [docs/EVIDENCE_INDEX.md](docs/EVIDENCE_INDEX.md).

## Run

Install the .NET SDK and Godot 4.7.2 .NET, then run:

```sh
./run
```

On macOS, double-click **run-macos.command** (or run `./run`). On Windows, double-click **run.cmd**. Both check dependencies, build the game, import assets, then launch; installation is not automatic.

The launcher builds the game and imports assets. It defaults to `/Applications/Godot_mono.app/Contents/MacOS/Godot`; set `RA7_GODOT` for a different editor location. On Windows it also finds `GODOT_EXE`, the editor in `tools/godot/`, or an editor on PATH; use the .NET console executable. Ordinary skirmishes use local rules without a model service. **AI opponent** supports Jev, plus Laya on macOS; Laya is hidden on Windows. See [local build instructions](docs/LOCAL_BUILD.md) for packaging.

## Learn the code · 学习源码

第一次参与时，建议按以下顺序阅读：

1. [源码学习指南](docs/development/CODE_GUIDE.md)：入口、一帧到模拟步、命令、模型、存档与回放的完整路径。
2. [逐文件索引](docs/development/SOURCE_INDEX.md)：全部 501 个 C# 文件的职责与阅读入口；每个文件头也提供学习和使用说明。
3. [How to contribute · 贡献指南](CONTRIBUTING.md)：环境准备、代码与注释约定、验证矩阵和提交流程。
4. [AGENTS.md](AGENTS.md)：自动化协作者的仓库边界与工作约定。

工程仍保留 `RA7` 程序集名和 `SignalFront` 命名空间；它们是内部标识，公开名称为 Orbiraze。`Main` 和 `Simulation` 的 partial 分文件各自组成同一个类型，不能把一个分文件当成独立组件来实例化。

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

## Repository map

| Location | Responsibility |
| --- | --- |
| `Scripts/Core/`, `Scripts/Simulation/` | Domain contracts, mutable world and deterministic rules |
| `Scripts/Application/` | Sessions, commands, value queries, AI scheduling and training |
| `Scripts/Presentation/`, `Scripts/Main.cs` | Godot composition, input, UI, audio and rendering |
| `Scripts/Infrastructure/`, `Scripts/Replay/` | Storage and transport adapters; replay execution and comparison |
| `Scripts/Diagnostics/`, `tests/` | Development audits, regression suites and architecture checks |
| [tools/](tools/README.md) | Asset, analysis, verification and packaging utilities |
| [Assets/](Assets/README.md), [localization/](localization/README.md) | Runtime resources, provenance and translations |
| [docs/](docs/README.md) | Current guides, design context and historical evidence |

## Documentation

- [Player guide](docs/PLAYER_GUIDE.md): controls, battle systems, factions and model setup.
- [Mac App Store](docs/MAC_APP_STORE.md): sandbox behavior, local candidates and signed export requirements.
- [Custom battles](docs/CUSTOM_BATTLE_CONTROLLERS.md): participant seats and controllers.
- [Map editor](docs/MAP_EDITOR.md): create, save and test custom battlefields.
- [Developer flags](docs/DEVELOPER_FLAGS.md): generated command-line index.
- [Evidence index](docs/EVIDENCE_INDEX.md): current validation and historical playtests.
- [Documentation index](docs/README.md): design, development, release and provenance guides.
- [Asset policy](docs/ASSET_POLICY.md), [third-party notices](THIRD_PARTY.md) and [license](LICENSE).

The [33-map world atlas](docs/development/WORLD_ATLAS.md) covers 2–6 players, with 240×180 to 320×240 battlefields, cities, forests, highlands and shared naval waters.
