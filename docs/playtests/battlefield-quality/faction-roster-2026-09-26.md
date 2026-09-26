# 三阵营逐兵种方向图册 · 2026-09-26

后续进展：本报告发现的建筑悬空问题已在[静态建筑落地修复](static-ground-2026-09-26.md)中修正，以下保留发现时的证据。

新增 `--camera-render-audit --faction-roster-render`。使用当前工作区 Debug 原生窗口，1280×800；图册每行从左到右为 Bastion、Veil、Resonance。此诊断未包含在 v3 应用包中，正常游戏渲染未改动。

## 实际结果

- 15 种移动角色与 4 种防御设施，三阵营、16 朝向、0.8/2.0 两档缩放，共 1824 个姿态。
- 152 张原生截图，退出码 0，日志无 ERROR/WARNING/Exception/FAILED。
- 检查单位锚点处于画面内、无缺失绘制分派、每次绘制与截图前后世界哈希一致。
- 人工查看 Tank、Infantry、Artillery、Tidebreaker、Marauder、Medic、Harvester、PhotonArray、Aegis 的代表截图；未声称逐张人工看完 152 张。
- 构建 0 错误，离线 NuGet 漏洞源警告；架构、参数索引、diff 检查通过。

## 发现的未完成项

**视觉验收未通过。** PhotonArray 和 Aegis 的模型底部与接触阴影分离，近景明显呈悬空感。下一步需核对图集落地锚点、绘制矩形及点击轮廓，修正后重新原生截图。

本图册为静止陈列，海军也放在统一展示坐标，不证明海军通行、自然开火、炮口贴合、受损状态、性能或真人可辨识度。首次运行清空基地使经济界面报错；保留基地后完整复跑成功，最终结果来自复跑。

完整截图位于 `.build-cache/faction-roster-captures/`，逐文件哈希见同名 JSON；原生日志 `.build-cache/faction-roster-native.log`。

![三阵营坦克](faction-roster-tank-2026-09-26.png)

![光子设施悬空问题](faction-roster-photonarray-2026-09-26.png)

![反导设施悬空问题](faction-roster-aegis-2026-09-26.png)
