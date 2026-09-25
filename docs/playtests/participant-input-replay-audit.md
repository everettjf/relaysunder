# 多阵营输入回放：局部代码审计

本记录是源码调用链审计，不代表所有输入已完成原生整局验证。

| 输入 | 实际调用链 | 本轮结论 |
|---|---|---|
| 停止 S / 保持位置 | `Order(hold, manual:true)` 后设无限锁定 | `Order` 本身已设无限锁定，后续赋值没有引入额外状态差异 |
| 部署 D | 仅火炮/Atlas，`Order(hold, manual:true)` 后设无限锁定 | 与停止相同；单位类型筛选发生在录制之前 |
| 警戒 G | `GuardPlayerUnit` 先 hold，再解除锁定 | 已修复：新增 `guard-reactions` 事件；立即状态及哈希回归通过，源码自检 1512 项通过 |
| 散开 X | `ScatterOrder` 根据威胁选点，调用 `Order(move, manual:true)` | 录制的是最终选定目标点，回放无需重新做威胁选点；本方法在 Order 后没有额外状态修改 |
| 指定矿点 | `AssignMining` 校验矿区/路线后调用 `Order(harvest, manual:true)` | 录制包含矿点 ID 与坐标，Order 后仅设置界面提示 |
| 运输装载/卸载 | `LoadPlayerTransport` / `UnloadPlayerTransport` | 独立事件，装载记录实际乘员 ID；已有文件往返及 seek 回归 |
| AI 等级/撤退策略/修理/集结/取消/出售 | `ParticipantReplayControls` 包装方法 | 独立事件，已有混合操作回放回归 |

依据：`Scripts/Ra2Controls.cs`、`Scripts/Main.cs`、`Scripts/ScatterOrders.cs`、`Scripts/EconomyRecovery.cs`、`Scripts/Simulation.cs`、`Scripts/ParticipantReplayControls.cs`、`Scripts/Replay.cs`、`Scripts/ParticipantReplayTests.cs`。

仍需覆盖：原生快捷键与鼠标完整操作链、多阵营超级武器混合整局、保存/恢复期间的录制生命周期，以及长回放时间精度。旧文件中未记录的警戒解除锁定不能自动补回。后续导出包已纳入警戒修复，包内 1512 项自检通过；构建身份见 docs/PLAYTEST_CANDIDATE.md。
