# 满员办公楼跨会话生命周期 — 2026-09-26

扩展原生换局审计，将空楼开局升级为满员、55% 耐久的驻军楼起点。复现并修复一个清理遗漏：TransitionBattle 原先清理办公楼索引和选中状态，但 hoveredOfficeId 依赖下一次绘制重算。现在新局、读档、回放和菜单切换都同步清空该悬停 ID。

## 前后证据

- 修改前，新增审计在第一次读档后退出 1：`Old office interaction/index survived load`。源码检查对应未清空的 hoveredOfficeId；日志 `.build-cache/office-transition-before.log`。
- 修复后原生审计退出 0：十轮 new/load/replay/menu 全部通过，29 个旧世界在显式 GC 后全部释放；日志 `.build-cache/office-transition-after.log`，无 ERROR、WARNING、Exception 或 ObjectDB 警告。

命令：

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --battlefield-transition-render --capture-dir=.build-cache/office-transition-captures
```

## 覆盖

地图 13、20、21、27、31 各运行两轮，包含双人、四人、六人、雪地、城市、群岛和无可驻军楼的炼油区。八轮有驻军的场景在入口生成步兵，通过 EnterOfficeCommand 实际进驻，并推进模拟一步；另外两轮验证空办公楼集合。不是自然寻路或经济对局。

小/中/大楼分别实际覆盖 2/4/6 人满员与 330/550/770 HP。每次读档和零命令回放都检查楼 ID、归属、耐久及乘员 ID 一致。零命令回放验证的是驻军起始状态恢复，不把它算作本轮新验证了进驻命令录制。

切换前刻意填入移动痕迹、尘土、选中/悬停办公楼、办公楼索引、楼后选取与烟尘状态；切换后同步检查清理，不让后续绘制掩盖残留。树木、建筑图集及原始 alpha 遮挡掩码实例保持不变。

[逐轮状态与内存结果](office-transitions-2026-09-26.json)。显式回收后托管堆约 66.24 MiB，RSS 852.31 MiB。旧世界弱引用存活数为 0，但这不是所有单位/引擎/GPU 资源无泄漏或 RSS 稳态的证明。当前菜单按设计保留最后一个世界，未将它误算为退休对象。

窗口 1280×800，十轮均无焦点；本轮不提供前台性能或真人操作结论。截图保存在 `.build-cache/office-transition-captures/`。

Debug 与 ExportRelease 编译通过；语义架构、结构架构、291 参数索引、138 张预览摘要和空白检查通过。NU1900 仍提示离线 NuGet 漏洞源不可达，生产还有既有 CS0649 警告。仅改会话清理与诊断夹具，没有改动战斗规则或美术资源。

此前交付的本地评审 ZIP 早于本次悬停清理修复；该归档的身份与当时结果不变，最终交付需重新导出，不能把本次源码通过记到旧包上。
