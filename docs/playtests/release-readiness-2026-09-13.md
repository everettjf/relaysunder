# 发布准备与自动试玩 — 2026-09-13

## 本轮范围与结论

当前为本地 macOS 测试候选，不能称为公开发行完成。此轮使用真实鼠标键盘检查新手入口，另以固定混合兵种策略自动完成 18 场对局。两类证据分开记录；自动获胜率不代表人类玩家胜率。

## 实际发现与修复

- 中文训练的动态标题与步骤说明绕过翻译；小地图和暂停卡片直接绘制英文。补齐 11 步标题/说明及绘制调用，加入实际控件与全步骤翻译回归。翻译表由 695 项增至 719 项。
- Mac 无 Pause 键时，失焦恢复必须绕到 Esc 菜单。暂停卡片现在可直接点击继续，不下达单位命令；原 Pause 键和菜单入口保留。
- 发布汇总仅检查进程退出与最后的成功标记，可能掩盖 Godot 的 ERROR。现拒绝引擎及脚本错误，并以错误后仍打印成功标记的测试覆盖。
- 刷新开发参数索引；重新导出包含镜头丢失松键修复及上述改动的独立 App/ZIP。

真实输入在修复前已验证：中文菜单 → 训练 → 失焦暂停 → Esc 菜单恢复 → Tab 选兵 → 右键移动 → 进入第 3 步 → Cmd+Q 确认退出。没有覆盖或续玩既有存档。修复后的画面和操作复测见下方补充。

## 自动对战

命令：`Godot --headless --path . -- --skirmish-benchmark --focus-maps --all-difficulties --combined-arms-player --support-player`。

普通起始资源、规则 AI、同一脚本策略，三张重点地图 × 两阵营 × 三难度。18/18 正常结算，无 900 秒超时。当前 UI/翻译改动不改变这些模拟规则。

| 难度 | 地图 | 玩家阵营 | 时长（秒） | 玩家结果 |
|---|---|---|---:|---|
| Relaxed | Frontier Expanse | Bastion | 637 | 胜 |
| Relaxed | Frontier Expanse | Veil | 603 | 负 |
| Relaxed | Tempest Coast | Bastion | 594 | 胜 |
| Relaxed | Tempest Coast | Veil | 626 | 负 |
| Relaxed | Mesa Shelf | Bastion | 682 | 负 |
| Relaxed | Mesa Shelf | Veil | 452 | 负 |
| Standard | Frontier Expanse | Bastion | 566 | 负 |
| Standard | Frontier Expanse | Veil | 547 | 负 |
| Standard | Tempest Coast | Bastion | 560 | 负 |
| Standard | Tempest Coast | Veil | 501 | 负 |
| Standard | Mesa Shelf | Bastion | 443 | 负 |
| Standard | Mesa Shelf | Veil | 375 | 负 |
| Veteran | Frontier Expanse | Bastion | 397 | 负 |
| Veteran | Frontier Expanse | Veil | 276 | 负 |
| Veteran | Tempest Coast | Bastion | 427 | 负 |
| Veteran | Tempest Coast | Veil | 265 | 负 |
| Veteran | Mesa Shelf | Bastion | 471 | 负 |
| Veteran | Mesa Shelf | Veil | 493 | 负 |

该脚本轻松难度胜 2/6，标准和老兵均 0/6。首个己方移动单位损失集中在 168–176 秒，与脚本固定行动时机有关，不能据此证明地图节奏相同。结果支持继续调查防守、阵营匹配与兵种投入回报，尚不足以直接调整全局数值。

## 下一步优先级与验收

1. **首次体验**：完成中文教学 11 步、暂停/恢复、开始对局；新玩家能不查文档地完成经济开局。审查其他动态绘制文本，不能仅依赖静态翻译计数。
2. **轻松难度的防守窗口**：用守家、扩张、地面主力、空军突袭四种策略对照上述地图/阵营，分析首次受袭前可用兵力、反制成本与失去经济后的恢复；保留回放后再调数值。
3. **战斗可读性与反制反馈**：真实输入检验空袭预警、基地遇袭、断电、矿区耗尽和落败原因是否能被及时理解。损失反馈要说明可采取的行动。
4. **操作和长局稳定性**：实际右/中键拖动跨侧栏和跨窗口、拥堵路口/矿车/生产出口；独占机器做聚焦的海陆空密集长局与小模型对照，不混用后台样本。
5. **发行闭环**：独立压缩包在干净 Mac 完成启动 → 教学 → 对局 → 存档 → 退出 → 重开读档 → 结算 → 再来一局。公开分发另需完成签名、公证和尚未清理的授权事项；本轮未签名公证或发布。

## 本地证据

- `.build-cache/readiness-focus-matches.log`：18 场完整采样及结果。
- `.build-cache/release-readiness-export.log`：最终导出及独立规则检查。
- `.build-cache/readiness-release-sweep.log`：本轮完整原生/确定性发布检查。
- `dist/BUILD.json`：精确源码快照及包内文件摘要；`dist/SHA256SUMS.txt`：ZIP 摘要。

规则检查：1332；翻译检查：719 项、pending=0；发布验证器回归：3 项通过。首次受沙箱限制的导出和 UI 夹具写入失败，后续在获准的正常 Godot 用户目录环境重跑；不将初次失败当作游戏规则故障。

## 最终验证结果

`RELEASE_SWEEP_OK 22/22 gates`，进程成功退出。原生 UI（含暂停点击及拖动松键回归）、渲染、22 组教学、海军训练、音乐、退出、独立 ZIP 均通过。两次完整基准的 87 条结果逐字相同。完整日志保存在 `docs/playtests/readiness-release-sweep.log`。

最终包的真实鼠标复测未完成：桌面工具能读取菜单窗口和截图，但坐标操作反复返回 `noWindowsAvailable`，按路径/标识符重新连接与重置控制会话未解决。首次试玩发现是真实输入证据；修复后的点击恢复和翻译目前以原生内置输入/控件回归及独立包验证为证，不能代替最终人工鼠标验收。未宣称完成一整局真实鼠标对战、完整存档重开链路、声音主观验收、第二台 Mac 或全部镜头拖动组合。

最终包：UTC `2026-09-13T17:02:04.625929+00:00`；基于 `94993ab54e2f4cc5b2101d60bd9591d5c88c04f3` 的未提交工作树；源码快照 `8d2508cb152ff2e8578da366e13e2a83b3e97015da641296335fde8502f511be`；ZIP SHA-256 `4cd636ee56988af41f5cf4ed539fd4300be7e73517bd9e236fa84868e69a92f3`。后续仅编辑报告和清单，没有改变已验证的运行时代码。
