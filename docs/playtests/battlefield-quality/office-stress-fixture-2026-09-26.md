# 驻军楼压力场景覆盖（2026-09-26）

原有密集压力夹具启用了驻军规则，但没有填入驻军，也没有固定破窗和重伤阶段。新增 `--stress-offices` 变体，补充专门负载；它不替代自然对局平衡或最终性能验收。

## 夹具行为

- 从当前地图选择投影范围紧凑的 2/4/6 人办公楼，镜头围绕楼群。原生检查要求三栋完整楼体边界都位于战场视口。
- 从现有每方 64 人的军队中转入 12 名士兵，分别满员；从现有军队中给每栋楼安排一个敌方地面单位。不会额外增加部队上限或总人数。
- 三栋楼分别固定在 100%/55%/20% 生命阶段。只有 `DIAGNOSTICS` 构建有这项生命下限，生产构建不包含它；常规游戏的楼房仍会正常坍塌。保护值不写入快照，也不是正常玩法。
- 主战场正常推进，窗口产生真实射击事件。日志分别记录场上人数、驻军人数、各楼容量/状态/射击计数；最终要求每栋楼都满员存活且产生射击。
- 总人数统计包含驻军。四方为 244 场上 +12 驻军，六方为 372 场上 +12 驻军。

## 场景与命令

四方城市：`Godot --path . -- --participant-native-stress=60 --stress-map=21 --stress-offices --stress-windowed --stress-fixed-frames=1800 --three-factions`。

六方岛城：`Godot --path . -- --participant-native-stress=60 --stress-map=31 --stress-mixed --stress-offices --stress-windowed --stress-fixed-frames=1800 --three-factions`。

原来的六方地图 27 是 Blackwater Refineries 炼油区，不包含夹具所需三档办公楼。该组合会明确拒绝，未将炼油设施改成可驻军楼房。

无头夹具验证必须使用主场景入口：`Godot --headless --path . -- --participant-stress-audit --stress-offices`。它检查人数守恒、健康阶段下限和各楼真实射击，不计算原生帧率。

## 已取得的证据

[结构化结果](office-stress-fixture-2026-09-26.json)包含两张图的无头验证，以及短场景的状态计数；没有将失焦帧率纳入有效性能记录。

- 无头入口退出 0：`OFFICE_STRESS_FIXTURE_OK maps=2 capacities=2/4/6 health=100/55/20% sustained firing and army population`。
- 两张图各运行 300 预热帧 +120 测量帧的短场景（命令改为 `--participant-native-stress=10 --stress-fixed-frames=120`），共推进约 7 秒模拟。每栋楼分别产生 14/28/42 个观察到的射击事件，人数保持 256/384；完整入镜和逐楼占据/射击条件成立。
- 开始时刻的真实引擎截图：[四方城市](office-stress-city-2026-09-26.png)、[六方岛城](office-stress-island-2026-09-26.png)。已检查楼群和密集地面/海空负载的构图。这两张图均为模拟开始时刻，不能冒充战斗末态或系统鼠标操作证据。
- **Mac 锁屏，短场景都因失焦退出 1，性能样本作废。** 保留日志 `.build-cache/office-stress-city-short.log`、`office-stress-island-short.log`；它们不是通过的完整原生性能审计。解锁后仍须运行 1800 帧前台采样及长期稳定性测试。

第一轮短场景暴露了独立选取最近楼房导致裁切、驻军没有附近目标的问题；最终版本改成紧凑楼群、完整边界检查、每栋楼安排既有敌军，并记录逐楼开火。无头检查与原生场景现在复用同一构造流程。

## 代码验证

Debug 编译通过，0 错误；ExportRelease 排除诊断编译通过，0 错误，保护血量入口不进入生产。生产构建的既有警告为 NU1900 及诊断字段 CS0649。

DiagnosticHost 的普通完整回归本轮输出 `TESTS_OK 4982`，退出 0，证明常规模式的伤害和坍塌仍通过现有测试；日志 `.build-cache/office-stress-headless.log`。DiagnosticHost 固定执行普通自检，不能用压力参数选择新夹具；新夹具的实际检查日志为 `.build-cache/office-stress-fixture-check.log`。后续只调整诊断场景选点、目标布置和计数，常规规则未再变化。

最终结构架构、语义架构、290 参数索引、预览摘要和空白检查分别记录在工具输出；新增源码文件数量为零。这里没有声称前台性能、触控板操作、夜雨视觉或真人对局验收已经完成。
