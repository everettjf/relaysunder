# 结构复审修复记录

对应 [2026-09-25 复审](CODE_STRUCTURE_REVIEW_2026-09-25.md)。本轮从状态归属、依赖边界和可读性着手，保留历史协议、规则门槛、模拟阶段顺序和主要绘制算法。回归中另修复了地形装饰数量上限和分布问题。

## 已实施

| 问题 | 修改 |
| --- | --- |
| 会话切换分散 | `BattleTransition` 统一结束录制、停止外部驱动、取消请求、重置回放与交互状态、替换世界和更新界面。`BattleSession.Transition` 管理运行、暂停和时钟；`BattleSelection` 持有选择及编组。开局、读档、回放和菜单使用同一入口。 |
| 存档职责及校验 | `SavedGameCodec` 处理 JSON，`SavedGameValidator` 按元数据、单位、参与者、世界及效果校验，`SaveGame` 保留原子写入和备份兼容入口；`SnapshotMapping` 逐字段映射。空 Passengers/Orders 和缺失条目进入 InvalidDataException 路径，错误带单位 ID，备份恢复用例验证。 |
| 模型调度依赖具体网络客户端 | `TacticsRequestBuilder` 在游戏线程捕获观察和解码上下文；`TacticsRequestOptions` 校验组合；`PreparedTacticsRequest` 不持有实时世界。多参与者调度器直接依赖 IParticipantModel，OllamaBrain 保留兼容调用入口并处理传输。协议 helper 迁入 Application。 |
| 渲染审计巨型方法 | 主流程调用 39 个具名场景方法、独立 fixture 准备与采样流程；`RenderAuditOptions` 校验配置，`RenderFrameSamples` 持有采样，`RenderFrameReport` 输出分析。修复排序绘制耗时后丢失帧关联的问题，用副本计算分位数。 |
| 模拟主循环复杂 | 分成 TickWorldSystems、TickUnit、FindWeaponTarget、TickUnitMovement，保留伤害延迟结算、单位顺序、目标平局规则和阶段顺序。 |
| 单位可变状态与字符串动作 | 共用 UnitAction/UnitActions 移到领域层；运行态使用枚举，协议保留原有字符串。ID、所属方和动作写入收为 internal，显式 JsonInclude 保留原序列化契约。UnitCollection 对外只读，提供值类型枚举器；MutableUnits 仅供领域、训练构建和诊断使用，并由架构检查限制。 |
| 分散的规则数字门槛 | RuleCapabilities 集中命名历史能力开关；业务判定使用具名能力，历史 revision 的储存、哈希和精确版本比较仍保留。 |
| 地形缓存与绘制混合 | TerrainGeometryCache 持有几何、复用缓冲和构建算法，Main 只负责绘制及环境艺术更新；诊断调用 Invalidate，不再写缓存身份字段。 |
| Atlas 重复 | DirectionalAtlas 共用单层 body atlas 的加载、元数据校验、帧区域和 alpha 命中测试。Repair、Harvester、Aircraft 复用；分层炮塔及特殊动画保留原有实现。 |
| 命令结果不一致 | CommandResult 提供成功与原因码，成功结果统一清空旧错误；保留 bool/out 兼容入口。命令契约与执行器分开。 |
| 查询隔离范围 | 增加 BuildingCondition 值查询，建筑状态界面从查询获取生产、断电、维修和资金状态。渲染继续受控读取实时单位，避免每帧复制世界。 |
| 架构检查缺口 | Roslyn 检查同时解析 Debug 和 Production，要求语义编译完整解析，禁止 Application→Infrastructure；ReplayRecorder 的编码依赖由组合入口注入。增加 Application transport 违规夹具。 |
| 可读性和内容 | 整理重点控制流及存档映射；Content 对外提供只读定义和不可变目录；更新失效代码路径。FieldManualContent 将长手册内容与控件逻辑分开，以多行字面量保留原始翻译键；locale 工具识别 verbatim 字面量。 |

## 设计边界

Main 和 Simulation 仍保留 partial 功能分区。本轮没有把所有分文件改成独立对象，也没有引入 ECS、反射命令框架或全局事件总线。运行态单位仍可由内部规则更新；查询提供值隔离，集合只读不声称单位本身不可变。结构化命令结果仍携带既有领域提示，界面继续负责本地化。

手册文本在转换前后逐项比较，六页内容完全一致。Unit 的非公开 setter 使用显式序列化标记；现有快照契约测试在首轮捕获了该问题，修正后通过。

## 验证

- Debug、ExportRelease 构建成功，均为 0 错误。
- 完整游戏自检：`TESTS_OK 3501`；纯规则测试：`PURE_RULES_OK 15`。
- Roslyn 架构检查：9 个规则夹具通过；Debug 468、Production 287 个编译源文件完整解析通过。总索引含互斥入口，因此数量与单配置编译不同。
- 原生界面审计：`UI_LAYOUT_OK`，包含输入、生产、音频、读档、回放及新增的 `SESSION_TRANSITIONS_OK`。地形几何检查覆盖全部 46 张地图。
- 原生渲染审计：`CAMERA_RENDER_OK`；检查了初始、放大、重置三张截图。全军场景采样 180 帧，逐帧报告正常输出。窗口未聚焦，且没有受控的前后基线，本次数据不用于声称性能提升。
- 文档参数索引 276 项通过；本地化 1116 条、待翻译 0；结构检查及 `git diff --check` 通过。

地形回归发现旧断言未区分 authored landscape 的坡脚覆盖，也假定南北可用陆地面积相同。断言现按地图几何和可用陆地比例验证。另发现 speckle 未执行上限、patch 在扫描时截断；现先收集候选，再按全图顺序均匀采样到各自上限，保留确定性和绘制顺序。46 张地图的上限及分布检查通过。

环境限制：NuGet 漏洞数据查询出现 NU1900 警告；生产构建还有诊断专用字段未赋值警告。缺少 fontTools，本次未检查字体字形覆盖。运行日志位于 `/private/tmp/ra7-structure-*.log`，截图位于 `/private/tmp/ra7-structure-render/`，这些临时文件不是仓库交付物。
