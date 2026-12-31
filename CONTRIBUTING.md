# How to contribute · 参与开发

欢迎通过修复问题、完善规则测试、改进界面、翻译和文档参与 RelaySunder。先从 [README](README.md) 运行项目，再按 [源码学习指南](docs/development/CODE_GUIDE.md) 找到相关层；[逐文件索引](docs/development/SOURCE_INDEX.md) 说明每个源码文件的职责和阅读入口。[AGENTS.md](AGENTS.md) 是自动化协作者的仓库约定。

## 贡献授权

提交自有代码即表示你有权将这项贡献按 GPL-3.0-only 提供给项目和接收者。引入第三方代码或素材时，请注明来源、适用许可并保留原有声明。适用范围见[项目许可证](LICENSE)和[第三方声明](THIRD_PARTY.md)。

## 准备环境

- 游戏使用 Godot **4.7.2 .NET**、C# 12，目标框架为 .NET 8。普通 Godot 编辑器不包含 C# 支持。
- 安装能构建 `net8.0` 的 .NET SDK；首次构建需要从 `NuGet.Config` 配置的源还原依赖。ArchitectureChecks 使用当前 SDK 自带的 Roslyn。
- 工具使用 Python 3。仅在运行相应工具时安装 Pillow、fontTools、Blender 或 Laya/MLX 等额外依赖，详见 [工具指南](tools/README.md)。
- macOS 启动器默认使用 `/Applications/Godot_mono.app/Contents/MacOS/Godot`。安装位置不同可设置 `RS_GODOT`；直接执行 Godot 命令时也需要替换路径。

```sh
./run
```

选择 **Rules only** 即可离线开发普通对局。模型服务、真实凭据与系统钥匙串测试单独配置，不是首次运行的前提。Windows 环境见 [Windows build](docs/WINDOWS_BUILD.md)。

## 从一个具体改动开始

1. 描述问题的复现条件、当前表现和预期表现。规则问题记录地图、参与者、阵营、规则版本与操作顺序；界面问题记录语言、窗口尺寸和缩放。
2. 阅读相关文件头，找到生产调用点及已有回归套件。可用 `rg '类型名或方法名' Scripts tests` 搜索引用。
3. 检查工作区已有修改。通常使用 `codex/简短主题` 分支；明确约定直接在 main 工作时遵循该约定。
4. 保持改动集中。行为修复附能重现问题的测试；纯注释和局部排版不必制造重复实现的测试。
5. 根据下表验证，说明实际运行的检查、结果和没有验证到的平台或场景。
6. 提交说明写清问题与结果；有 PR 时附复现、验证和相关证据。不要把临时日志、模型密钥、下载缓存或本地应用包混入提交。

## 代码和注释约定

文件头应回答三个问题：本文件负责什么、学习它之前先读哪里、调用它时有什么约束。关键类型说明状态归属和依赖；关键方法说明输入坐标或单位、线程、版本、返回失败与副作用。复杂流程解释顺序和原因，尤其是回放边界、取消与资源释放。不要给每次赋值复述语法，也不要只把函数名翻译成一行注释。

新注释可以使用中文，保留准确的类型名和协议名。已有英文注释有有效背景时继续保留。XML 文档用于类型和方法契约，普通注释用于局部算法原因；不要把文案写进运行时字符串冒充注释。修改代码时同步修正注释，过时的保证比缺少注释更危险。

`Main` 和 `Simulation` 使用 partial 按功能分文件，文件不是独立实例。新增成员前搜索整个类型，避免分文件之间隐藏的状态耦合。复杂方法按具名阶段组织，每个语句独立排版；不要在文档改动中顺便重排模拟阶段、抽换算法或改变公开协议。

## 必须保持的边界

- **外部命令**：玩家、模型和回放通过 `IBattleCommands` 提交意图；界面通过 `IBattleQueries` 读取值。渲染有受控的实时读取，不表示允许界面直接修改单位。
- **状态归属**：`Simulation` 持有可变世界。`UnitCollection` 仅限制集合成员修改，单位对象本身仍然可变。独立快照必须深复制队列、乘员等集合。
- **时间与确定性**：固定步长为 1/30 秒。单位顺序、相同评分的取舍、伤害结算顺序、规则 revision 和哈希采样时机都影响回放。旧规则开关集中在 `RuleCapabilities`。
- **模型并发**：游戏线程捕获观察并应用回复；网络线程处理请求数据。换局取消旧请求，回复应用前检查版本和所属方。客户端传回动作不是执行授权。
- **持久化**：先校验，再恢复；有效备份不能被损坏主档覆盖。协议字段、地图索引、枚举数值或 wire 动作变化需考虑旧存档与回放。
- **本地化与素材**：英文原文可能就是翻译键，尤其手册整页字符串。新增素材同时维护来源、清单与相关元数据，不把存在文件等同于完成授权或视觉验收。

## 选择验证范围

| 改动 | 必要验证 |
| --- | --- |
| 文档、注释、排版 | `git diff --check`、文档检查；源码改动加编译，跨目录大批量改动加架构检查 |
| 模拟、命令、经济、快照、回放 | 对应回归套件与完整游戏自检；协议或时序改动加回放基准 |
| 应用编排、依赖方向 | 文本架构检查、Roslyn 两种编译配置检查 |
| 界面、输入、渲染 | 构建和相关审计，加原生窗口中的操作与截图检查；无头成功不证明视觉效果 |
| 翻译、手册文案 | 本地化检查和切换语言后的界面检查 |
| 工具脚本 | 相关 Python unittest、语法检查及适当的只读验证 |
| 资源、导出、分发 | 对应素材校验、构建身份与归档验证；目标平台实际运行见发布指南 |
| 配音、音乐与播报提示 | `python3 tools/voice_script.py --check`（新增播报后先 `--write` 更新录制脚本）与 `--music-audit`、`--audio-feedback-audit` |

从仓库根目录运行常用检查：

```sh
git diff --check
python3 tools/verify_docs.py
python3 tools/verify_docs.py --require-flag-index
python3 tools/verify_architecture.py
dotnet run --project tests/PureRules/PureRules.csproj
dotnet build --nologo
dotnet run --project tests/ArchitectureChecks/ArchitectureChecks.csproj -- .
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . res://Scripts/Diagnostics/DiagnosticHost.tscn -- --self-test
dotnet build --nologo -c ExportRelease -p:EnableDiagnostics=false
```

最后一步验证生产配置能排除诊断代码。之后运行诊断前重新执行 Debug 构建。首次运行或素材变化后，先使用 `./run` 完成资源导入，或按 [本地构建指南](docs/LOCAL_BUILD.md) 导入。自检成功标记为 `TESTS_OK`；还需检查退出码与错误日志，不能只搜索一条成功字符串。

```sh
python3 -m unittest discover -s tools -p 'test_*.py'
```

新增命令行选项时更新相应指南，再运行 `python3 tools/verify_docs.py --write-flag-index` 生成参数索引。不要手改生成表格掩盖失效参数。

## 证据和提交

本地日志优先放在 `.build-cache/` 或系统临时目录。只有需要长期复现的摘要、夹具和证据才纳入 `docs/playtests/`，写明构建版本与条件，不覆盖旧报告。不要把历史通过记录当作当前提交的验证结果。

提交信息例如 `docs: explain battle lifecycle and contribution workflow` 或 `fix: preserve replay order after loading`。PR 描述先讲问题和变更后的行为，再列验证。资产提交需遵循 [素材政策](docs/ASSET_POLICY.md) 与 [第三方声明](THIRD_PARTY.md)。打包、签名、公证和公开发布按 [发布指南](docs/RELEASE.md) 处理。
