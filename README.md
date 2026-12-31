# RelaySunder

[![Preview v0.1.0](https://img.shields.io/badge/preview-v0.1.0-ef9b4e)](https://github.com/everettjf/relaysunder/releases/tag/v0.1.0)
[![macOS arm64](https://img.shields.io/badge/macOS-arm64-555555)](https://github.com/everettjf/relaysunder/releases/download/v0.1.0/RelaySunder-0.1.0-macOS-arm64.zip)
[![Windows x64](https://img.shields.io/badge/Windows-x64-3b75c3)](https://github.com/everettjf/relaysunder/releases/download/v0.1.0/RelaySunder-0.1.0-Windows-x64.zip)
[![Godot 4.7.2 .NET](https://img.shields.io/badge/Godot-4.7.2%20.NET-478cbf)](https://godotengine.org/)
[![Code license GPL-3.0-only](https://img.shields.io/badge/code-GPL--3.0--only-6b9b52)](LICENSE)

An original planetary RTS in the classic base-building tradition, built with Godot 4.7.2 .NET and C#. Three factions, ten hand-authored featured battlefields among 56, skirmish and 2–6 seat custom battles, a six-mission campaign, a map editor with mission export, local rules AI with optional model controllers, and an eight-track soundtrack. The interface supports English and Simplified Chinese.

![RelaySunder planetary battlefield key art](Assets/Menu/relaysunder-interplanetary-v1.png)

## Screenshots and videos

| City battlefield | Waterfront battlefield |
| --- | --- |
| ![A city battlefield with roads and industrial buildings](Assets/Previews/map-16-landmark.png) | ![A second city battlefield beside water](Assets/Previews/map-36-landmark.png) |

These images are from the project artwork and in-game map previews. Explore the [33 visual resource types and 56 maps](docs/MODEL_MAP_REVIEW_CATALOG.md) one by one.

[![Native game capture of a superweapon strike](marketing/trailer/superweapon-native.jpg)](https://github.com/everettjf/relaysunder/releases/download/v0.1.0/RelaySunder-0.1.0-superweapons.mp4)

*A native game capture. Select the image to watch the superweapons cut.*

| Video | What it shows |
| --- | --- |
| [▶ 45-second preview trailer](https://github.com/everettjf/relaysunder/releases/download/v0.1.0/RelaySunder-0.1.0-trailer.mp4) | Battles, maps and superweapons with an original soundtrack edit. |
| [▶ Gameplay cut · 15 seconds](https://github.com/everettjf/relaysunder/releases/download/v0.1.0/RelaySunder-0.1.0-gameplay.mp4) | Combat and battlefield views. |
| [▶ Superweapons cut · 18 seconds](https://github.com/everettjf/relaysunder/releases/download/v0.1.0/RelaySunder-0.1.0-superweapons.mp4) | Four superweapon effects and a warhead strike from native game captures. |

The MP4 files are [v0.1.0 Release attachments](https://github.com/everettjf/relaysunder/releases/tag/v0.1.0); they are not stored in Git.

Version **0.1.0** is the RelaySunder public preview ([release notes](docs/RELEASE_NOTES_0.1.0.md), [manual test checklist](docs/PREVIEW_MANUAL_TEST.md)). Human play acceptance, another clean Mac, Intel support, Developer ID signing and notarization remain open for a broader 1.0 release; see [docs/RELEASE.md](docs/RELEASE.md) and [TODO.md](TODO.md). Validation results are indexed in [docs/EVIDENCE_INDEX.md](docs/EVIDENCE_INDEX.md).

Download the source, macOS and Windows previews, and trailer from the [v0.1.0 release](https://github.com/everettjf/relaysunder/releases/tag/v0.1.0). The Windows archive is a cross-export; native Windows play has not yet been verified.

## License

The project’s own game code is free software under **GPL-3.0-only**. You may run, modify and redistribute it under GPL version 3. If you distribute builds, the GPL’s corresponding-source requirements apply. Artwork, branding and separately supplied game content have their own terms. See the [license and scope](LICENSE) and [third-party notices](THIRD_PARTY.md).

## Run

Install **.NET SDK 8 or newer** and **Godot 4.7.2 .NET**. The standard Godot editor and the .NET runtime alone are not sufficient.

| Platform | Double-click | Terminal |
| --- | --- | --- |
| macOS | `run-macos.command` | `./run` |
| Windows | `run.cmd` | `.\run.cmd` in PowerShell |

Both launchers check dependencies, build the game, import assets, and launch from the repository directory. They do not install dependencies automatically. Godot arguments are forwarded; use `./run --help` or `.\run.cmd --help` for launcher help. Game logs are written to `.build-cache/`.

On macOS, the default editor is `/Applications/Godot_mono.app/Contents/MacOS/Godot`. Set `RS_GODOT` to its executable when installed elsewhere; `GODOT_EXE` is also accepted. On Windows, discovery checks `RS_GODOT`, then `GODOT_EXE`, an editor under `tools/godot/`, and known editor names on PATH. Use the Godot .NET console `.exe`.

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

The default output is `dist/mac-app-store/RelaySunder.app`, an ad-hoc signed test app that cannot be submitted to the store. The store build uses native file panels, container storage and session consent for optional AI requests. Formal package export requires Apple account signing materials and passing release checks; the tool does not upload or submit for review. Local sandbox success does not establish App Store approval or compatibility with every Mac. See the [dated validation record](docs/playtests/mac-store-launchers-2026-09-26.md) for what was actually tested and its limitations.

## Learn the code · 学习源码

第一次参与时，建议按以下顺序阅读：

1. [源码学习指南](docs/development/CODE_GUIDE.md)：入口、一帧到模拟步、命令、模型、存档与回放的完整路径。
2. [逐文件索引](docs/development/SOURCE_INDEX.md)：全部 C# 文件的职责与阅读入口；每个文件头也提供学习和使用说明。
3. [How to contribute · 贡献指南](CONTRIBUTING.md)：环境准备、代码与注释约定、验证矩阵和提交流程。
4. [AGENTS.md](AGENTS.md)：自动化协作者的仓库边界与工作约定。

游戏程序集为 `RS.dll`，`SignalFront` 命名空间是内部工程标识。`Main` 和 `Simulation` 的 partial 分文件各自组成同一个类型，不能把一个分文件当成独立组件来实例化。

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
