# Repository guidance for coding agents

适用于整个仓库。开始修改前阅读 [README.md](README.md)、[CONTRIBUTING.md](CONTRIBUTING.md) 和 [源码学习指南](docs/development/CODE_GUIDE.md)。这是 Godot 4.7.2 .NET / C# 12 的 RTS，目标框架 net8.0；`SignalFront` 命名空间与 `RA7` 程序集名是保留的工程标识。

## 找到正确的修改层

- `Scripts/Main.cs`：Godot 组合入口。界面、输入和绘制实现放在 `Scripts/Presentation/`。
- `Scripts/Simulation.cs`、`Scripts/Simulation/`：可变世界、确定性规则和固定步模拟。
- `Scripts/Core/`：定义、领域值和协议。领域文本用 `GameText`，界面适配用 `Loc`。
- `Scripts/Application/`：会话、命令、查询、AI 编排和训练。不依赖具体网络客户端或 Godot 控件。
- `Scripts/Infrastructure/`：文件、凭据与模型传输。回放领域流程位于 `Scripts/Replay/`。
- `Scripts/Diagnostics/`：开发测试、审计和基准，生产构建排除。`Scripts/Bootstrap/ProductionStartup.cs` 提供互斥的生产入口。
- 逐文件职责见 [SOURCE_INDEX.md](docs/development/SOURCE_INDEX.md)，工具副作用与依赖见 [tools/README.md](tools/README.md)。

## 编辑约定

检查 `git status`，保留不属于当前任务的改动。使用 `rg` 搜索整个 partial 类型的调用与字段，再修改分文件。通常创建 `codex/` 前缀分支；用户明确要求在 main 提交时遵循其要求。提交只包含本次任务相关文件。

新增或修改源码时维护文件头的职责、学习顺序和使用方式；关键类型和函数记录状态归属、线程、坐标、失败和副作用。保留解释历史行为的有效注释，不添加只复述语法的注释。JSON、二进制、生成资源和第三方许可通过目录说明解释，不能为覆盖注释而破坏格式或改写历史证据。

避免把注释任务扩大为规则重构。保持 30 Hz 步长、阶段顺序、遍历取舍、延迟伤害结算、历史规则 revision、枚举值和回放采样边界。外部意图通过 `IBattleCommands`，普通界面读数通过 `IBattleQueries`；渲染的实时读取不授权写入。`UnitCollection` 的只读成员视图不等于元素不可变。

模型观察与结果应用在游戏线程执行；异步传输只处理请求数据。换局取消旧工作，回复再次验证单位版本与所属方。存档需深复制可变状态、校验后恢复；凭据不能进入源码、日志或配置文件。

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

编译边界或大批量源码改动还需 `dotnet build --nologo -c ExportRelease -p:EnableDiagnostics=false`。原生 UI、渲染与平台分发不能仅凭无头检查宣称通过。真实模型服务、钥匙串、公证与上传具有外部依赖，按任务范围选用，不把缺少环境记成通过。

日志保存在临时目录或 `.build-cache/`；需长期保留的证据另写摘要并标明条件。新增参数同步生成 `docs/DEVELOPER_FLAGS.md`。交付说明记录改动、实际验证及限制；遵循用户已授权的提交与推送范围，不擅自签名、公证或发布。
