# 源码学习与维护指南

这份指南解释如何沿运行流程阅读项目。先完成 [README](../../README.md) 的启动步骤，再按下面的路线学习；需要找具体文件时使用 [逐文件索引](SOURCE_INDEX.md)。开发流程和验证命令在 [CONTRIBUTING](../../CONTRIBUTING.md)，自动化协作者约定在 [AGENTS.md](../../AGENTS.md)。

## 第一次读代码

1. **从入口到一帧**：`Main.tscn` 把场景绑定到 `Scripts/Main.cs`。读 `_Ready` 的组合与初始化，再看 `Presentation/Runtime/MainRuntime.cs` 的 `_Process`。绘制入口 `_Draw` 在 Main 中，退出资源释放在 `_ExitTree`。
2. **从一帧到模拟步**：`Application/Battle/BattleSession.cs` 持有世界和积累时钟，以 1/30 秒推进 `Simulation.Tick`。一个画面帧不等于一个模拟步。正常播放与回放的推进入口不同。
3. **从操作到规则**：沿 `Presentation/Input/MainInput.cs` → `Presentation/Battle/Commands/BattleOrders.cs` → `Application/Battle/BattleOrderController.cs` → `BattleCommands` → 具体模拟规则。点击先换算世界坐标，执行时重新解析 ID 和所属方。
4. **从状态到界面**：一般读数使用 `Application/Queries/BattleQueries.cs` 的值结果；单位绘制通过 `Presentation/Rendering/BattleRenderer.cs` 受控读取实时对象，再分派具体素材和效果。
5. **从世界到磁盘再回来**：读 `Simulation/SnapshotMapping.cs`、`Core/Snapshots/`、`Infrastructure/Persistence/`。快照负责独立状态，codec 负责 JSON，validator 负责合法性，SaveGame 负责原子文件与备份。
6. **从外部模型到可接受动作**：读 `TacticsRequestOptions` → `TacticsRequestBuilder` → `ModelDecisionController` / `ParticipantModelRuntime` → `Infrastructure/Models/`。请求发出时的世界可能已过期，返回结果必须再验证。
7. **用测试检验理解**：从 `Scripts/Diagnostics/Tests/Tests.cs` 找对应套件，阅读“构造场景、执行动作、检查结果”。测试入口见 [tests/README.md](../../tests/README.md)。

本节未带 `Scripts/` 的源码路径均相对于 `Scripts/`。文件头中的学习顺序也会使用同目录文件简称；通过逐文件索引可跳转到完整路径。

## partial 文件如何使用

`Main` 与 `Simulation` 的多个分文件在编译后各自组成一个类型。`new Simulation(...)` 会创建整个世界，不是只创建 `Simulation.cs` 中的一小块；场景也只拥有一个 Main 实例。分文件能直接访问同一类型的私有状态，因此“文件不同”不构成依赖隔离。

阅读一个分文件时，先看文件头的职责与入口，再搜索入口的调用点、它读写的字段和相关测试。不要仅凭 `public` 或目录位置判断线程安全。独立服务如 `BattleSession`、`ModelDecisionController`、`DirectionalAtlas` 有自己的生命周期，应从构造它们的位置理解使用方式。

## 需要重点理解的契约

### 时间、顺序和回放

Simulation 先推进世界系统，再执行单位行为，最后统一结算已排队的直射伤害。把伤害提前到某个单位的回合中会改变双方齐射语义。遍历顺序、目标平局取舍和寻路队列同样可能改变世界哈希。

`ReplayRecorder` 捕获起始快照、外部输入和定期哈希。旧双人协议在 tick 后采样，多参与者协议在 tick 输入边界采样；`ReplaySession` 必须采用配套顺序。向后跳转通过重建起点并重放实现，途中仍校验哈希。正常读档递增单位请求版本以拒绝旧模型回复，回放创建世界则恢复录制要求的版本语义。

`RuleCapabilities` 把历史 revision 转成具名开关。新增行为要明确旧版本如何执行，不能把所有旧档默默视为最新规则。地图编号、阵营与单位枚举、动作 wire 字符串同样属于持久化契约。

### 所属方、可见性和模型请求

参与者 ID 是稠密的经济索引；阵营、联盟、玩家颜色和出生槽位是独立概念。观察和候选生成只使用该参与者允许知道的信息。模型得到的候选或单位 ID 不是永久授权，执行时还要确认当前单位存活、所属方与请求 revision。

网络回调不能读取或修改实时 Simulation。换局入口 `Presentation/Runtime/BattleTransition.cs` 先保存旧录制并停止旧工作，再替换世界、查询、命令与界面状态，防止旧回复落到新对局。

### 快照、文件与资源

只读集合只约束集合成员，不保证 Unit 本身不可变。快照的乘员、队列、路径等可变内容必须复制，不能共享引用。增加持久化状态时同时检查 Capture/Restore、validator、哈希与旧档默认值。

存档 JSON 能解析不代表能恢复。WriteAtomic 先检查新档，只把有效旧主档轮换到备份，然后替换主文件。ReadWithBackup 向调用方报告是否恢复，界面应保留这一信息。

绘制缓存按地图或姿态身份复用；状态变动需走失效入口。屏幕、世界、带高程的投影和图集像素是不同坐标空间。纹理、图像、音频流与取消令牌需在相应生命周期结束时释放，不能靠换局自动消失。

## 按问题选择入口

| 要修改的问题 | 先读 | 验证方向 |
| --- | --- | --- |
| 玩家命令、选择和编队 | BattleOrderController、BattleCommands、BattleSelection | 命令测试与原生输入审计 |
| 生产、采矿、恢复经济 | SimulationEconomy、EconomyRecovery、SimulationDirector | 经济回归、基准与回放 |
| 寻路、高地、海军移动 | SimulationPathfinding、HierarchicalPath、NavalMovement | 地形路线与寻路测试 |
| 模型调度或取消 | TacticsRequestBuilder、ModelDecisionController、ParticipantModelRuntime | mock 服务回归；真实服务另外验证 |
| 存档或回放异常 | SnapshotMapping、SavedGameValidator、ReplaySession | 隔离、备份、文件和确定性测试 |
| 界面布局、双语 | ResponsiveLayout、LocalizationUI、TranslationCatalog | 布局、本地化与原生窗口 |
| 绘制成本、遮挡 | BattleRenderer、TerrainGeometryCache、FrameMetrics | 原生渲染审计及有控制条件的采样 |
| 打包或平台运行 | 项目配置、导出脚本、tools/README | 对应平台编译、归档与实际运行 |

## 界面配色与页面职责

界面颜色集中在 `Presentation/Shared/UiPalette.cs`，控件状态在 `Presentation/Battle/Dialogs/InterfaceTheme.cs`。所有页面、弹窗、列表和输入控件统一使用石墨灰，不再保留浅色面板分支。琥珀色用于主操作、选中状态与进度，普通价格使用正文色，禁用说明仍须可读。

`Main.Panel` 与 `CreateInterfaceTheme` 共享同一组深色表面；`LabelAt` 统一处理文字角色。`Ink` 仅用于琥珀色按钮上的深色文字，普通正文使用 `Text`；独立 Window 使用 `CreateDialogTheme`。不要把界面色板用于战争迷雾、地形、阵营颜色或战斗标记。

修改颜色后先构建，再运行 `--ui-layout-audit` 检查布局与文字对比度；原生窗口运行 `--ui-capture` 和 `--dialog-layout-audit` 检查实际截图、双语与弹窗状态。截图可用 `--capture-dir` 保存到 `.build-cache/`，无头检查不能替代视觉复核。

## 支持的 AI 控制器

普通游戏入口只支持 Jev 和 macOS 上的 Laya。`ModelProviderUI.cs` 的平台选择器使用稳定 item ID，不能把过滤 Laya 后的列表索引当作持久化控制器值。旧大厅设置中的不可用控制器回退到规则席位；实时读档移除通用模型连接并将不可用外部控制器回退到规则。回放仍保留原始快照语义。

OpenAI/Ollama 通用适配器与旧凭据流程仅保留给明确的历史回归审计，`LegacyModelDiagnostics` 在生产配置恒为 false；正常启动不创建其配置弹窗、不发现模型、不读取旧密钥、不发送通用推理请求。

## 哪些文件适合直接写注释

所有维护中的 C#、Python、启动脚本与配置都有文件头或格式允许的注释。源码中重点解释入口、关键类型和容易误用的约束；历史注释仍保留。

其余文件通过目录说明管理：

- [Assets/README.md](../../Assets/README.md)：纹理、字体、Blender 源文件、图集 JSON、导入元数据和来源记录。
- [localization/README.md](../../localization/README.md)：翻译 JSON 的键与格式契约。
- [tools/README.md](../../tools/README.md)：每个工具的用途、依赖与副作用。
- [tests/README.md](../../tests/README.md)：夹具与可执行验证入口。
- [文档目录](../README.md) 和 [证据索引](../EVIDENCE_INDEX.md)：现行指南与历史记录。

JSON 不支持注释；不要插入 `//` 或新增伪注释字段。`.uid`、`.import` 等标识或引擎元数据不逐条写说明。图片、字体、视频和 `.blend` 使用邻近 README、PROVENANCE 或清单说明。第三方许可保留原文；历史日志、报告、校验和及生成的参数索引不为了补注释而改写。预览清单按源码原始字节做摘要，纯注释也可能让摘要失配；应区分历史失配与本次变更，不把直接改摘要当成重新生成截图的证据。`RA7.sln` 是解决方案入口，具体编译行为读三个 `.csproj`；其固定格式不额外包装文件头。

## 结构仍可继续改善的地方

这轮注释与局部排版不表示架构问题全部解决。Main 和 Simulation 仍是大型共享状态 partial 类型；一些规则和诊断方法仍较密集。后续提取独立对象时应优先明确状态所有者和依赖边界，以行为回归保护提取过程，而不是仅按行数拆文件。既有结构审查见 [复审记录](CODE_STRUCTURE_REFACTOR_RESULTS.md)；其中测试数量和行数是当时快照，不是持续更新的承诺。
