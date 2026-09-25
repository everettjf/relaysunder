# 代码结构复审（2026-09-25）

基于提交 `a388630`。本次只审查结构，没有修改运行逻辑。对 `Scripts` 下全部 452 个 C# 文件做了结构扫描，对下面列出的主要边界和热点做了人工阅读；不等于逐行验证所有文件的功能正确性。完整扫描列表见 [逐文件索引](CODE_STRUCTURE_INVENTORY_2026-09-25.md)。

## 总体判断

现有目录划分、类型化命令、值查询、快照隔离、生产构建排除诊断代码，以及进入 CI 的架构检查，都是值得保留的成果。下一轮应集中解决状态归属、职责边界和复杂表达式，不宜再以移动文件或缩短文件行数为主要目标。

扫描结果：41,363 行 C#；175 个文件声明 `partial class Main`，这些文件合计 19,853 行；67 个文件声明 `partial class Simulation`，合计 4,640 行。这里统计的是包含该声明的整个文件，含注释和辅助类型，不是类的精确代码行数。另有 612 行超过 200 字符，包括合法的长文本和测试数据，不能全部视为问题。

`partial` 适合分区，但不会形成封装边界：不同文件仍能读写同一对象的私有状态。当前最大的改进空间就在这里。

## 优先处理

### 1. Main：把会话切换集中到一个入口

涉及 `Scripts/Main.cs`、`Presentation/Runtime/MainRuntime.cs`、`Presentation/Battle/Dialogs/SaveUI.cs`、`Presentation/Replay/ReplayUiController.cs`、`Application/Battle/BattleSession.cs`。

`StartMatch`、`ShowMenu`、`ApplyLoadedGame` 和 `StartReplayPlayback` 分别处理请求取消、世界替换、选择清理、训练标记和界面显示。当前已有 `BattleSession`，但其职责主要是世界引用和固定步长推进，整场游戏的切换流程仍分散在 Main 各个分文件里。

建议先提取统一的会话切换流程，明确退出旧世界、取消驱动、替换世界、重置交互、进入新模式的顺序。不同进入方式通过参数表达差异，UI 根据结果更新。再逐步让 Lobby、Replay、Selection 等组件拥有各自状态；不要一次性把全部 partial 文件改成对象，也不要创建一个包含所有字段的巨型 Context。

收益：新增一种训练或回放模式时，不需要复制一长串重置语句。验证应覆盖新局→读档→回放→菜单，以及等待模型响应时切换世界。

### 2. 存档：拆开映射、校验与磁盘写入

涉及 `Simulation/SaveGame.cs`、`Infrastructure/Persistence/SaveGame.cs`、`Core/Snapshots/UnitSnapshot.cs`、`Core/Snapshots/EconomySnapshot.cs`。

现有快照深复制边界合理，应该保留。问题是 `Snapshot` 的对象初始化集中在一条约 2,020 字符的行里；`SaveGame.Decode` 同时负责反序列化、版本判定、地图解析和大量对象约束，部分条件约 1,500 字符。这会让新增字段、核对空值和定位损坏状态很费力。

建议：先逐字段格式化；再提取 `ValidateMetadata`、`ValidateUnits`、`ValidateEconomies`、`ValidateEffects` 等命名方法，返回含对象 ID/字段路径的诊断信息；随后按需分出 codec、validator、store。保留原有原子写入和备份逻辑。

具体的防御性缺口：`Decode` 调用 `u.Passengers.Any(...)` 前没有检查 `Passengers` 是否为 null，显式包含 `Passengers: null` 的 JSON 会走空引用异常，而不是约定的无效存档异常。这也会绕开 `ReadWithBackup` 中按异常类型选择的恢复路径。这里是静态代码推导，本次未运行该输入复现。校验重构应增加这种畸形输入及备份恢复用例。

`UnitSnapshot` 的字段重复是协议映射，不建议为去重而让存档直接序列化可变 `Unit`。保留深复制和历史 JSON 兼容性。

### 3. 模型：分离战术请求构造与网络客户端

涉及 `Application/AI/ParticipantModelRuntime.cs`、`Infrastructure/Models/OllamaBrain.cs`、`KeyedDecisions.cs`、`PackedAirDecisions.cs`、`SharedAiFacts.cs`。

调度器已经接受 `IParticipantModel`，但内部仍创建 `OllamaBrain[]`。`OllamaBrain.Decide` 同时读取战场、形成观察、决定合法动作、拼提示词、构造 schema、调用网络和解析响应，并接受许多布尔选项。类名和 Infrastructure 所在层都不足以解释这些职责。

建议把无网络的战术请求构造与响应解码独立出来，参照现有 `StrategyRequestBuilder`。网络客户端只处理 endpoint、HTTP 和 provider 协议；调度器负责超时、预算、取消、过期回复和命令应用。请求格式使用经过校验的选项或明确的模式，而不是继续增加布尔参数。保留在游戏线程捕获输入、网络续体不访问实时世界的约束。

### 4. CameraRenderAudit：拆解单个庞大的执行流程

`Diagnostics/Audits/CameraRenderAudit.cs` 有 1,473 行，主体集中在 `AuditCameraRendering()`。场景选择、命令行组合、预热、窗口调整、采样、指标计算、截图和退出交织在一起；局部函数并未解决整个方法的复杂度。

建议形成 `RenderAuditOptions`、fixture builder、sample collector、report writer，主方法只描述执行顺序。已有抽出的 fixture/capture helper 应继续复用。不要只是把相同共享状态的方法搬到更多 Main partial 文件。保留原有输出标记、采样定义和排序规则，保证已有工具仍可比较结果。

## 随后渐进调整

### 5. Simulation.Tick：明确阶段与单位处理步骤

`Scripts/Simulation.cs:348` 开始的 `Tick` 连续处理全局系统、目标选择、射击、特定单位能力、移动、寻路恢复、订单完成和胜负。67 个分文件让功能容易定位，但这些系统仍共享整个 Simulation。

先在类内提取可命名的小步骤，明确阶段顺序与每一步的提前退出语义，再选择输入输出清晰的计算形成独立策略。直接伤害延迟结算、单位遍历顺序、寻路预算、回放哈希时点都属于行为，不能在“整理结构”时改变。当前不建议改为 ECS 或全面事件总线。

### 6. Unit：缩小任意写入面，逐步类型化动作

`Simulation/UnitModels.cs` 同时包含通用单位状态、运输乘员、采矿、飞机攻击航线、光棱充能、生产和命令队列，且几乎都是公开可变字段。`Action`、`Source` 是字符串；Application 的 `UnitAction` 已类型化，但运行态和协议还不统一。

优先把命令相关状态修改集中到领域操作，明确 ID、所属方、生命、订单和移动状态的写入者。若领域也使用动作枚举，应将共用类型放在领域层，而不是让领域引用 Application。序列化边界继续使用既有字符串并显式转换。特殊能力状态可逐步分组，不必马上给每个单位分配许多组件对象。

`public readonly List<Unit>` 只禁止替换列表，不阻止外部增删，也不保护 Unit。可以先缩小集合公开接口，但应清楚 `IReadOnlyList<Unit>` 仍不能保证元素只读。

### 7. 历史规则：集中解释 revision 对应的能力

`ParticipantRulesRevision` 在扫描范围出现 125 次，包括读写、校验和测试，并不都是条件分支。`ParticipantSimulation.cs`、`Simulation.cs` 以及战斗、AI、请求构造中有许多数字门槛。

建议集中为具名的兼容规则能力，例如表达某一行为是否启用，让游戏逻辑读到含义而不是版本数字。必须保持旧存档、旧回放的原行为，不能把所有版本规范化到最新版；也不需要为每个历史 revision 复制一个完整 Simulation。

### 8. 地形：把缓存构建和逐帧绘制分开

`Presentation/Rendering/BattleTerrain.cs` 为 709 行，同时维护缓存、生成几何、决定颜色、处理可见范围并提交绘制。

适合抽出独立的 terrain cache/builder，让 renderer 拥有明确的缓存实例和失效条件。保留现有批处理、重用数组和提交顺序；不能为了“纯函数化”在每帧复制几何。需要用同一场景的画面和帧耗时验证。

### 9. Atlas：抽取确实重复的基础操作

`FactionRepairAtlas.cs`、`FactionHarvesterAtlas.cs` 有相同形状的 atlas 元数据读取、版本/尺寸校验、方向帧矩形计算和 alpha 命中测试；Aircraft、Artillery、Tank 等文件也值得按协议差异对照。

可以先抽 `DirectionalAtlas` 数据对象、loader 和命中测试。不同兵种的工具动画、货物、攻击反馈保留独立。不要为了统一接口把这些差异塞进一个巨型 switch。

### 10. BattleCommands：统一结果语义

`Application/Commands/BattleCommands.cs` 统一了外部修改入口，方向正确，应继续保留。当前包含命令 DTO、动作编解码和执行分派；返回 `bool + out string`，有些直接返回领域 bool 的分支没有重新设置 message，会保留初始的 `Unit unavailable`。

建议逐步使用结构化 `CommandResult`（成功状态、原因码、参数），在 UI 层翻译为文本。先统一结果约定，再根据实际增长拆出 command contracts/codec；目前的 switch 本身没有必要替换为反射注册或复杂 handler 框架。

### 11. Query 边界：扩展需要隔离的读模型

`Application/Queries/BattleQueries.cs` 返回独立值对象，是可取的设计，但目前只覆盖经济和选中单位。渲染仍直接读取世界，这在当前性能约束下有合理性。

新增跨线程、可缓存、可独立测试的界面时，优先提供相应读模型。高频渲染可使用受控的只读视图或按帧复用缓冲，不要每帧深复制整个战场，也不要制造一个巨大的通用 Snapshot。

### 12. 架构检查：补上现有工具明确没覆盖的部分

`tests/ArchitectureChecks/Program.cs` 已使用 Roslyn 的符号解析，并覆盖别名及部分类型等情况，比只检查目录可靠。当前允许 Application→Infrastructure，所以不会拒绝上面的 OllamaBrain 和 ReplayRecorder→SaveGame 耦合；同时只检查语法错误，语义解析本身不以所有编译错误作为失败条件；解析只使用 `DIAGNOSTICS` 并排除 ProductionStartup。

建议完成模型和 codec 接口拆分后再收紧依赖门禁；确保待分析的引用可靠解析，并为生产条件编译单独增加边界分析。现有 CI 已分别编译 Debug 和生产版本，这降低编译风险，但不能替代生产配置下的依赖分析。Python 检查保留为快速、窄范围的约束，不必与 Roslyn 重复实现一整套规则。

## 可读性与维护的小改进

- `Main.cs`、`Simulation/SaveGame.cs`、`Infrastructure/Persistence/SaveGame.cs`、`OllamaBrain.cs`：先整理多语句单行、长条件和命名。与行为修改分开提交，便于 review。
- `Presentation/Battle/Dialogs/FieldManual.cs`：最长行 6,232 字符来自手册文本，不能据此判定算法复杂。适合改为可阅读的多行字面量或内容资源，但需要保留本地化提取与键匹配。
- `Core/Content.cs`：公开的 Dictionary、数组仍可变；若运行时没有修改需求，可提供只读访问。数值留在代码中便于类型检查，目前没有必要立即做外部配置系统。
- `Core/Content.cs`：注释中仍有 `Scripts/Transport.cs` 等搬迁前路径，可改为类型/方法名或真实路径。文件移动后的注释检查可补进现有工具。
- `Simulation/SaveGame.cs` 与 `Infrastructure/Persistence/SaveGame.cs`：职责已经不同，但同名文件在搜索和编辑器标签中容易混淆；可分别采用 SnapshotMapping 与 SaveGameCodec/Store 等反映职责的名字。
- `Presentation/Shared`：同时容纳音乐合成、本地化、预览、绘制批处理和提示。后续提取组件时再按职责归位，不需要单独开展一轮目录搬家。

## 适合保留的部分

- `Simulation/AirDefenseSiteRanker.cs`：约 35 行，输入、排名优先级和稳定平局规则清楚；可继续作为小型策略提取的参照。
- `Presentation/Camera/BattleCameraTransform.cs`、`Presentation/Replay/ReplayTimelineGeometry.cs`：独立计算和状态边界明确，不应为了减少文件数合回 Main。
- `Application/AI/ModelDecisionController.cs`：请求代次、取消和丢弃异常观察集中，值得保留；避免与其他 runtime 的通用部分过早合并。
- `Core/Snapshots/*`：显式协议模型及深复制的重复具有目的，应保留。
- `Presentation/Rendering/BattleRenderer.cs` 与 `BattleRenderAdapter.cs`：已形成排序/分派与 Godot 绘制的接缝，可渐进扩展，不必因为接口方法多就立即重做。
- `RA7.csproj`、`tests/PureRules`、独立 DiagnosticHost、现有 CI：已经建立生产/诊断隔离和自动验证，不应再把“新增测试入口”当成未完成架构工作。

## 建议实施顺序

1. 格式化重点复杂表达式、修正失效注释，不改行为。
2. 存档校验拆分和畸形输入/备份恢复用例；拆分渲染审计执行流程。
3. 战术请求构造与网络传输分离，并收紧相关架构检查。
4. 统一会话切换，逐步减少 Main 的共享状态。
5. Simulation 阶段整理、运行态封装、规则能力命名；每步用历史回放和固定场景验证。

纯格式化和小型可逆整理无需另造镜像测试。影响存档、时序、生命周期和网络取消的改动应运行对应现有测试并补行为缺口；绘制变动必须核对视觉和性能。不要把上述建议合成一个超大的重构提交。

## 本次验证

- `python3 tools/verify_architecture.py`：通过。
- `dotnet run --project tests/ArchitectureChecks/ArchitectureChecks.csproj --no-restore -- .`：8 个规则回归夹具通过，451 个诊断配置 C# 源文件的语义边界检查通过（排除 ProductionStartup）。
- 本次未修改游戏代码，未运行游戏功能、渲染或性能回归；以上通过不代表本文建议涉及的所有行为已经重新验证。
