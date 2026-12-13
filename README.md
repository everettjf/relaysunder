# Orbiraze · 诸星裂境

An original planetary RTS in the classic base-building tradition, built with Godot 4.7.2 .NET and C#. Three factions, ten hand-authored featured battlefields among 43, skirmish and 2–6 seat custom battles, a six-mission campaign, a map editor with mission export, local rules AI with optional model controllers, and an eight-track soundtrack. The interface supports English and Simplified Chinese.

Version **0.20.1** is a macOS preview for hands-on testing on Apple silicon Macs ([release notes](docs/RELEASE_NOTES_0.20.1.md), [manual test checklist](docs/PREVIEW_MANUAL_TEST.md)); it follows the 0.20.0 preview ([notes](docs/RELEASE_NOTES_0.20.0.md)), the 0.19.0 preview ([notes](docs/RELEASE_NOTES_0.19.0.md)), the 0.18.0 preview ([notes](docs/RELEASE_NOTES_0.18.0.md)), the 0.17.0 preview ([notes](docs/RELEASE_NOTES_0.17.0.md)), the 0.16.0 preview ([notes](docs/RELEASE_NOTES_0.16.0.md)), the 0.15.0 preview ([notes](docs/RELEASE_NOTES_0.15.0.md)), the 0.14.0 preview ([notes](docs/RELEASE_NOTES_0.14.0.md)), the 0.13.0 preview ([notes](docs/RELEASE_NOTES_0.13.0.md)) and the 0.12.0 preview ([notes](docs/RELEASE_NOTES_0.12.0.md)), the 0.11.0 preview ([notes](docs/RELEASE_NOTES_0.11.0.md)), the 0.10.0 preview ([notes](docs/RELEASE_NOTES_0.10.0.md)) and the 0.9.0 release candidate ([notes](docs/RELEASE_NOTES_0.9.0.md)). The gates still open before publishing — human play acceptance, another clean Mac, Intel support, Developer ID signing and notarization — are tracked in [docs/RELEASE.md](docs/RELEASE.md) and [TODO.md](TODO.md); validation results are indexed in [docs/EVIDENCE_INDEX.md](docs/EVIDENCE_INDEX.md).

## License

The project’s own game code is free software under **GPL-3.0-only**. You may run, modify and redistribute it under GPL version 3. If you distribute builds, the GPL’s corresponding-source requirements apply. Artwork, branding and separately supplied game content have their own terms. See the [license and scope](LICENSE) and [third-party notices](THIRD_PARTY.md).

## Run

Install **.NET SDK 8 or newer** and **Godot 4.7.2 .NET**. The standard Godot editor and the .NET runtime alone are not sufficient.

| Platform | Double-click | Terminal |
| --- | --- | --- |
| macOS | `run-macos.command` | `./run` |
| Windows | `run.cmd` | `.\run.cmd` in PowerShell |

Both launchers check dependencies, build the game, import assets, and launch from the repository directory. They do not install dependencies automatically. Godot arguments are forwarded; use `./run --help` or `.\run.cmd --help` for launcher help. Game logs are written to `.build-cache/`.

On macOS, the default editor is `/Applications/Godot_mono.app/Contents/MacOS/Godot`. Set `RA7_GODOT` to its executable when installed elsewhere; `GODOT_EXE` is also accepted. On Windows, discovery checks `RA7_GODOT`, then `GODOT_EXE`, an editor under `tools/godot/`, and known editor names on PATH. Use the Godot .NET console `.exe`.

See [local build instructions](docs/LOCAL_BUILD.md) and [Windows setup](docs/WINDOWS_BUILD.md) for platform details.

## Play and create

Ordinary battles use local rules and require no model service. Start with **GUIDED TRAINING**, then **Campaign** ([missions and their format](docs/CAMPAIGN.md)) or a skirmish. **Advanced settings → Configure AI opponent** supports Jev and, in ordinary macOS builds, Laya. Laya is unavailable on Windows and in Mac App Store builds.

Open **Advanced settings → Map editor** to create, validate, save and play custom maps for 2–6 participants. The editor's **AI assistant** supports Ollama and OpenAI-compatible Chat Completions services. It previews a validated proposal before you apply it; applying a proposal is undoable. This map-authoring feature is separate from battle controllers. Prompts and map layouts are sent to the service you configure; API keys stay in memory. See the [map editor guide](docs/MAP_EDITOR.md) for setup and data handling.

Battle controls include box-selection previews, visible order routes, fixed-position guards, control groups and production cancellation. See the [player guide](docs/PLAYER_GUIDE.md) for shortcuts and the distinction between Move, Attack-move, Guard and Stop.

## macOS distribution

The ordinary source launcher and the Mac App Store export use different platform policies. With the prerequisites in the [Mac App Store guide](docs/MAC_APP_STORE.md) installed, create and inspect a local sandbox candidate:

```sh
./export-mac-app-store.command
python3 tools/verify_macos_store.py
```

The default output is `dist/mac-app-store/Orbiraze.app`, an ad-hoc signed test app that cannot be submitted to the store. The store build uses native file panels, container storage and session consent for optional AI requests. Formal package export requires Apple account signing materials and passing release checks; the tool does not upload or submit for review. Local sandbox success does not establish App Store approval or compatibility with every Mac. See the [dated validation record](docs/playtests/mac-store-launchers-2026-09-26.md) for what was actually tested and its limitations.

## Learn the code · 学习源码

第一次参与时，建议按以下顺序阅读：

1. [源码学习指南](docs/development/CODE_GUIDE.md)：入口、一帧到模拟步、命令、模型、存档与回放的完整路径。
2. [逐文件索引](docs/development/SOURCE_INDEX.md)：全部 C# 文件的职责与阅读入口；每个文件头也提供学习和使用说明。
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
