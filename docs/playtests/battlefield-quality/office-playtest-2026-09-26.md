# 驻军实战测量与修复 · 2026-09-26

本轮发现并修复两项规则问题：楼体遮住自身背面视野（revision 13），以及 AI 在门旁友军附近提前停步、丢失入口目标（revision 14）。旧规则通过版本分支保留。

## 测量条件

- 固定街区：地图 21 同一座 6 人、1400 耐久办公楼，三阵营分别使用同阵营普通血量三辆坦克，面对 0/1/2/4/6 名步兵或火箭兵，共 30 组。驻军直接布置入楼；坦克从真实可走地面实际接近和攻击。另有一架普通血量被动侦察机统一攻击方开局视野，没有增血或伤害作弊。
- 正常开局：地图 13/21/31 的 2/4/6 席位，全本地规则 AI、正常初始资源和正常生产；对照驻军关闭/开启，共 6 局样本。每局到胜负或 900 模拟秒结束。无头加速，不是原生帧率测试或 20 分钟墙钟稳定性测试。
- 驻军人数和曾观察到的乘员按 1 模拟秒采样；在途/攻楼任务按 60 秒采样。等待按单位 ID 和办公楼 ID 的同一任务连续采样跨度记录，0 表示未跨连续采样点，不表示瞬间到达。所有最终世界均通过存读档哈希核对。
- revision 12 的早期等待采样只按单位 ID 跟踪，可能串联不同目标，因此其约 420 秒数值仅作为调查线索，不能直接与后续两版比较。

## 普通血量正面交战（revision 14）

| 阵营 | 驻军 | 人数 | 坦克存活 / 3 | 楼剩余耐久 | 结束秒数 |
| --- | --- | ---: | ---: | ---: | ---: |
| Bastion | Infantry | 0 | 3 | 0 | 25.3 |
| Bastion | Infantry | 1 | 3 | 0 | 25.3 |
| Bastion | Infantry | 2 | 2 | 0 | 26.9 |
| Bastion | Infantry | 4 | 0 | 146 | 33.8 |
| Bastion | Infantry | 6 | 0 | 608 | 22.6 |
| Bastion | Rocket | 0 | 3 | 0 | 25.3 |
| Bastion | Rocket | 1 | 0 | 168 | 34.9 |
| Bastion | Rocket | 2 | 0 | 828 | 18.4 |
| Bastion | Rocket | 4 | 0 | 1180 | 9.2 |
| Bastion | Rocket | 6 | 0 | 1378 | 3.7 |
| Veil | Infantry | 0 | 3 | 0 | 25.1 |
| Veil | Infantry | 1 | 3 | 0 | 25.1 |
| Veil | Infantry | 2 | 2 | 0 | 29.5 |
| Veil | Infantry | 4 | 0 | 542 | 23.2 |
| Veil | Infantry | 6 | 0 | 806 | 16.9 |
| Veil | Rocket | 0 | 3 | 0 | 25.1 |
| Veil | Rocket | 1 | 0 | 498 | 25.7 |
| Veil | Rocket | 2 | 0 | 938 | 14.7 |
| Veil | Rocket | 4 | 0 | 1158 | 9.2 |
| Veil | Rocket | 6 | 0 | 1378 | 3.7 |
| Resonance | Infantry | 0 | 3 | 0 | 27.5 |
| Resonance | Infantry | 1 | 3 | 0 | 27.5 |
| Resonance | Infantry | 2 | 2 | 0 | 32.4 |
| Resonance | Infantry | 4 | 0 | 509 | 27.5 |
| Resonance | Infantry | 6 | 0 | 826 | 19.1 |
| Resonance | Rocket | 0 | 3 | 0 | 27.5 |
| Resonance | Rocket | 1 | 0 | 608 | 25.7 |
| Resonance | Rocket | 2 | 0 | 1004 | 14.7 |
| Resonance | Rocket | 4 | 0 | 1202 | 9.2 |
| Resonance | Rocket | 6 | 0 | 1380 | 3.7 |

30 组在 180 秒上限内结束。修复后六名普通步兵和六名火箭兵均能守住该场景中的三坦克正面攻击；这仅证明窗口火力不再被自身视野截断，不证明所有楼型、方向或兵力成本已平衡。revision 14 的这 30 组结果与 revision 13 完全一致，精确进门修复没有改变该受控火力对照。

## 正常开局对照（revision 14）

| 地图 | 席位 | 驻军开关 | 观察到的入楼士兵 | 入楼任务最长连续采样跨度 | 倒塌楼 | 胜负已结束 |
| --- | ---: | --- | ---: | ---: | ---: | --- |
| Orbital Freightlands | 2 | False | 0 | 0s | 0 | False |
| Orbital Freightlands | 2 | True | 0 | 0s | 0 | False |
| Sunken Megalopolis | 4 | False | 0 | 0s | 0 | True |
| Sunken Megalopolis | 4 | True | 0 | 0s | 0 | True |
| Crown of Islands | 6 | False | 0 | 0s | 0 | False |
| Crown of Islands | 6 | True | 22 | 0s | 1 | False |

六席位 revision 13 样本观察到 24 名入楼士兵、120 秒的同目标连续等待；revision 14 样本观察到 22 名、未跨连续采样点等待。两次对局发生不同战斗演化，因此人数变化不是策略优劣的统计证据。门旁友军导致的目标丢失另由独立回归直接复现和验证。

2 人与 4 人样本没有观察到驻军：最终侦察记忆分别显示 19/20 座可驻军楼均未被观察。需要检查据点与常用交战路线的关系，而不能将这两局算作驻军覆盖通过。两席位和六席位样本到 900 秒仍未产生胜负，不能称为完整自然对局验收。

## 验证与证据

- 运行命令：`Godot --headless --path . -- --office-playtest`。应使用正常主场景诊断分发；`DiagnosticHost.tscn` 专用于自检，不分发这个基准参数。最初误用该场景得到的是自检输出，未计入对战矩阵。
- 最终矩阵：`.build-cache/office-entry-playtest.log`，退出 0，`OFFICE_PLAYTEST_COMPLETE results=36`。最终快照留在 `.build-cache/office-playtest-map{13,21,31}-final.json`，不纳入长期资源。
- 专项：`.build-cache/office-entry-subset.log`，退出 0，`TESTS_OK 1590`。四面独立射击、外部墙阻挡、历史盲侧、视野存档，以及门旁真实两格路径的旧版停驻/新版入楼均有回归。
- 完整：`.build-cache/office-entry-full.log`，退出 0，`TESTS_OK 4745`；未发现引擎错误、失败或异常。
- Debug、ExportRelease 构建通过，0 错误；Debug 两条 NU1900 网络审计警告，生产另有九条已有 CS0649 警告。语义架构九个规则夹具及 Debug 481 / Production 298 个源文件边界通过。文档、287 个参数索引、文本架构和空白检查通过。预览源哈希未变化。
- 原始结果：[入口视野基线](office-playtest-r12.json)、[四面视野](office-playtest-r13.json)、[精确入楼](office-playtest-r14.json)。JSON 为上述诊断生成的测量结果，包含固定场景、阶段截止和世界哈希；不是生产配置或素材。

下一步仍需远程/空中反制、更多楼型与方向、地图据点覆盖、原生操作与最终美术验收。普通对局尚未默认启用驻军。
