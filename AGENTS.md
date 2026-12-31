# Repository guidance for coding agents

适用于整个仓库。开始修改前阅读 [README.md](README.md)、[CONTRIBUTING.md](CONTRIBUTING.md) 和 [源码学习指南](docs/development/CODE_GUIDE.md)。这是 Godot 4.7.2 .NET / C# 12 的 RTS，目标框架 net8.0；`SignalFront` 命名空间是保留的工程标识，游戏程序集为 `RS.dll`。

## 找到正确的修改层

- `Scripts/Main.cs`：Godot 组合入口。界面、输入和绘制实现放在 `Scripts/Presentation/`。
- `Scripts/Simulation.cs`、`Scripts/Simulation/`：可变世界、确定性规则和固定步模拟。
- `Scripts/Core/`：定义、领域值和协议。领域文本用 `GameText`，界面适配用 `Loc`。
- `Scripts/Application/`：会话、命令、查询、AI 编排和训练。不依赖具体网络客户端或 Godot 控件。
- `Scripts/Infrastructure/`：文件、凭据与模型传输。回放领域流程位于 `Scripts/Replay/`。
- `Scripts/Diagnostics/`：开发测试、审计和基准，生产构建排除。`Scripts/Bootstrap/ProductionStartup.cs` 提供互斥的生产入口。
- 逐文件职责见 [SOURCE_INDEX.md](docs/development/SOURCE_INDEX.md)，工具副作用与依赖见 [tools/README.md](tools/README.md)。

## 编辑约定

检查 `git status`，保留不属于当前任务的改动。用户要求同步最新代码时先 fetch 并比较当前分支与远端 main；工作区允许时使用 fast-forward，同步有分叉时先确认差异，不用 reset 或强推覆盖他人工作。使用 `rg` 搜索整个 partial 类型的调用与字段，再修改分文件。通常创建 `codex/` 前缀分支；用户明确要求在 main 提交时遵循其要求。提交只包含本次任务相关文件。

新增或修改源码时维护文件头的职责、学习顺序和使用方式；关键类型和函数记录状态归属、线程、坐标、失败和副作用。保留解释历史行为的有效注释，不添加只复述语法的注释。JSON、二进制、生成资源和第三方许可通过目录说明解释，不能为覆盖注释而破坏格式或改写历史证据。

避免把注释任务扩大为规则重构。保持 30 Hz 步长、阶段顺序、遍历取舍、延迟伤害结算、枚举值和回放采样边界。2026-11-11 起不再要求兼容旧存档和旧回放：新的规则改动直接对新对局生效，不必再加 revision 开关；现有的历史规则分支仅作为测试夹具的运行环境保留，迁移夹具前不要删除（`--self-test --collect-failures` 可一次列出受影响的断言，见 [记录](docs/playtests/experience-pass-2026-11-11.md)）。外部意图通过 `IBattleCommands`，普通界面读数通过 `IBattleQueries`；渲染的实时读取不授权写入。`UnitCollection` 的只读成员视图不等于元素不可变。

模型观察与结果应用在游戏线程执行；异步传输只处理请求数据。换局取消旧工作，回复再次验证单位版本与所属方。存档需深复制可变状态、校验后恢复；凭据不能进入源码、日志或配置文件。

## 启动、地图 AI 与平台分发

- macOS 使用 `./run` 或 `run-macos.command`；Windows 使用 `run.cmd`（内部调用 `run-windows.ps1`）。启动器要求 .NET SDK 8+ 和 Godot 4.7.2 .NET，负责构建、导入与参数转发，不自动安装依赖。修改启动流程时同时检查依赖发现、含空格路径、退出码与两个平台的说明；日志放在 `.build-cache/`。
- 地图编辑器的 Ollama / OpenAI-compatible Chat Completions 是创作工具，与普通战斗的 Jev / Laya 控制器分开。先读 [地图编辑器指南](docs/MAP_EDITOR.md)；网络传输在 `MapAiClient`，版本与候选应用在 `MapAiCoordinator`。模型只能提交受限编辑提案，验证并经用户应用后才修改草稿，不得直接执行代码或覆盖文件。
- 商店行为通过 `DistributionPolicy.MacAppStore` 读取导出 feature `mac_app_store`，不能仅凭 macOS 平台判断。商店版不发现 shell/环境战斗凭据、不启动本地模型进程、不自动迁移容器外旧数据、不开放开发 HTTP 监听；Laya 隐藏，旧控制器配置按既有规则回退。
- 商店版外部文件访问必须走原生选择面板。地图外部目标的备份留在容器，不能假定有权限创建相邻 `.tmp/.bak`，也不能把覆盖写描述为原子替换。容器内草稿继续使用原子保存。AI 授权需说明目的与服务地址，取消不能发送请求，更换目的地重新征求许可。
- 修改导出前读 [Mac App Store 指南](docs/MAC_APP_STORE.md) 和 [发布指南](docs/RELEASE.md)。`export-mac-app-store.command` 默认生成本地 ad-hoc 沙盒候选，`--diagnostics` 只用于本地审计；`--store` 需要明确的账户签名材料并执行素材门禁。不要把本地签名验证当作正式商店包、审核或全机型验证通过，不通过改摘要绕过素材预览门禁。

## 验证与交付

按 CONTRIBUTING 中的改动矩阵选择检查。常用命令：

```sh
git diff --check
python3 tools/verify_architecture.py
python3 tools/verify_docs.py
python3 tools/verify_docs.py --require-flag-index
dotnet run --project tests/PureRules/PureRules.csproj
dotnet build --nologo
dotnet run --project tests/ArchitectureChecks/ArchitectureChecks.csproj -- .
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . res://Scripts/Diagnostics/DiagnosticHost.tscn -- --self-test
```

纯文档改动运行差异与文档检查即可，不需要重复完整游戏测试。启动器或导出工具改动运行相关 Python 测试，并在对应系统实际启动；仓库不再配置 GitHub Actions，Windows 构建、导入与审计需在 Windows 实机运行，没有运行记录的不能记为通过。

编译边界或大批量源码改动还需 `dotnet build --nologo -c ExportRelease -p:EnableDiagnostics=false`。原生 UI、渲染与平台分发不能仅凭无头检查宣称通过。真实模型服务、钥匙串、公证与上传具有外部依赖，按任务范围选用，不把缺少环境记成通过。

日志保存在临时目录或 `.build-cache/`；需长期保留的证据另写摘要并标明条件。新增参数用 `python3 tools/verify_docs.py --write-flag-index` 同步生成 `docs/DEVELOPER_FLAGS.md`。新增 C# 文件维护 `.uid` 和 `docs/development/SOURCE_INDEX.md`。交付说明记录改动、实际验证及限制；遵循用户已授权的提交与推送范围，不擅自签名、公证或发布。

每次修改完成并验证后，提交本次改动并推送到当前任务分支，交付时报告提交和远端分支。
