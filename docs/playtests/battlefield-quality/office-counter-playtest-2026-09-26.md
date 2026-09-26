# 满员办公楼反制样本 · 2026-09-26

本轮没有改动伤害、血量、射程或攻击规则。新增独立诊断矩阵验证普通单位的实际反制效果。所有 24 组均发生实际伤害并完成拆楼，没有到达 180 模拟秒上限。

## 条件与边界

- 地图 21 同一座 6 人、1400 耐久楼。三阵营各自同阵营交战，分别驻守六名步兵或六名火箭兵；攻击方为三辆火炮、三辆 Atlas、三架 Hornet 或三架 Skyhammer。
- 普通血量、普通武器和冷却，未增加生命或忽略命中阶段。单位从真实可走地面接近，由实际攻楼命令选择射位；另有一架普通血量被动 Wisp 提供初始视野，所有样本结束时仍存活。
- 对照不是等资源/等科技实验。未加入敌方防空、反导、反冲锋部队、维修或主动支援。步兵和火箭兵的现行武器只对地，因此本组中的飞机无损不能解释为有防空街区也能无损。
- 三辆攻城单位的起点按同一入口距离选择，其中一辆可能进入火箭兵窗口射程；实际损失已计入结果。并非三台均站在理想最远射位的理论 DPS 测试。
- 这是固定楼型和进攻方向的无头加速测量，不是自然完整对局、原生帧率、真人操作或全局平衡验收。

| 阵营 | 六名驻军 | 进攻兵种 | 拆楼秒数 | 存活 / 3 | 攻方剩余总生命 |
| --- | --- | --- | ---: | ---: | ---: |
| Bastion | Infantry | Artillery | 21.8 | 3 | 448 |
| Bastion | Infantry | Atlas | 23.1 | 3 | 621 |
| Bastion | Infantry | Hornet | 118.3 | 3 | 255 |
| Bastion | Infantry | Skyhammer | 70.6 | 3 | 360 |
| Bastion | Rocket | Artillery | 31.5 | 2 | 299 |
| Bastion | Rocket | Atlas | 32.1 | 2 | 414 |
| Bastion | Rocket | Hornet | 118.3 | 3 | 255 |
| Bastion | Rocket | Skyhammer | 70.6 | 3 | 360 |
| Veil | Infantry | Artillery | 21.4 | 3 | 390 |
| Veil | Infantry | Atlas | 23.1 | 3 | 540 |
| Veil | Infantry | Hornet | 118.0 | 3 | 255 |
| Veil | Infantry | Skyhammer | 70.5 | 3 | 360 |
| Veil | Rocket | Artillery | 31.1 | 2 | 260 |
| Veil | Rocket | Atlas | 32.1 | 2 | 360 |
| Veil | Rocket | Hornet | 118.0 | 3 | 255 |
| Veil | Rocket | Skyhammer | 70.5 | 3 | 360 |
| Resonance | Infantry | Artillery | 21.8 | 3 | 390 |
| Resonance | Infantry | Atlas | 23.1 | 3 | 540 |
| Resonance | Infantry | Hornet | 131.3 | 3 | 255 |
| Resonance | Infantry | Skyhammer | 72.0 | 3 | 360 |
| Resonance | Rocket | Artillery | 31.5 | 2 | 260 |
| Resonance | Rocket | Atlas | 32.1 | 2 | 360 |
| Resonance | Rocket | Hornet | 131.3 | 3 | 255 |
| Resonance | Rocket | Skyhammer | 72.0 | 3 | 360 |

## 对当前设计的含义

窗口视野修复后的满员楼可以击败三坦克正面攻击，同时保留已实现的远程和空中反制：本场景火炮/Atlas 约 21–32 秒拆楼，Hornet 约 118–131 秒，Skyhammer 约 71–72 秒。这里没有证据要求立即降低驻军伤害；仍需在不同楼型、方向以及有防空/反导的混合兵力下检查反制成本。

地图覆盖原因另已定位：WorldAtlas 当前建筑生成先排除距道路中心小于 9 格的候选原点，再排除距道路中心小于 8 格的占地。这会让常规沿路步兵的 5.5 格视野无法发现许多办公楼，与上一轮两席位/四席位样本零侦察记录一致。下一步需要版本化的路边办公楼布点，并保留足够车道、步兵间隙、起始区/矿区保护与绕行空间；不能简单把全体建筑随机挤到道路上。

## 证据

- 命令：`Godot --headless --path . -- --office-counter-playtest`。使用正常主场景的诊断分发。
- `.build-cache/office-counter-playtest.log`，退出 0，`OFFICE_PLAYTEST_COMPLETE results=24`；每条结果均 `collapsed=true`、`timedOut=false`。
- [原始诊断结果](office-counter-playtest-r14.json)：包含兵种、规则版本、普通生命值、成本、首发伤害时间、存活情况和最终移动/展开状态。JSON 为诊断输出，非游戏配置。
- 本轮仅扩展诊断及文档；未改生产战斗规则。此前完整规则回归 4745 项通过的证据仍对应当前生产规则，未将本轮基准冒充完整自检。构建和架构结果汇入本目录 README。

默认开局仍未启用驻军，路边据点覆盖、最终视觉、实际输入与整局验收继续待完成。
