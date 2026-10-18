# 专一攻击、强制攻击与放建筑重寻路 · 2026-10-17

分支 `codex/focused-orders`，基于 main `aa12a46`。本地环境：macOS、Godot 4.7.2 .NET、net8.0，固定 30 Hz。本轮只修一轮代码审查指出的四条"单位不听话"的模拟层行为，全部放在新的规则 revision 30（`RuleCapabilities.FocusedAttack`、`LocalPlacementRepath`、`QueuedAdvance`），快速遭遇战经 `ModernControls` 一并启用；旧存档与回放保持原规则。

## 改动

1. **指定攻击专一**（`Scripts/Simulation.cs` TickUnit、`Scripts/Simulation/ForcedFire.cs`）：玩家显式攻击命令（`Source=="Player"`、动作 attack）只认指定目标。目标不在射程或没有射线时，单位继续向它接近（TickUnitMovement 的追击逻辑不变），途中仍向射程内其他敌人开火但不再 `return` 停车；目标进入射程后原地开火。目标死亡后与原来一样：射程内没有敌人时结束命令或取下一条 Shift 路点。电脑规则、模型 `Apply` 与旧 revision 保持原来的"打射程内任意敌人"。
2. **放建筑只让受影响单位重寻路**（`SimulationPathfinding.RepathAroundStructures`）：`Build`、`PlaceStructure`、`PlaceWallLine` 不再对所有单位调用 `Destination`。revision 30 下只有路径线段（按半格采样）或目标点落在新占用格的单位重新请求路线，其余单位保留现有路径；下一步被挡时仍由 `CanMoveTo` 检查按原逻辑重规划。旧 revision 继续全员重寻路。
3. **Shift 路点在攻击移动之后续接**（`Scripts/Simulation.cs` TickUnitMovement 末尾）：advance 到达目的地（或路线用尽且队列非空）、不在等待寻路且射程内没有武器目标时取下一条队列命令。先写的复现检查 `QUEUED_ADVANCE` 确认 revision 29 的坦克停在攻击移动终点、队列剩 1 条；revision 30 继续走到下一路点，有敌人时先打完再走。
4. **强制攻击补齐**（`BattleOrderController.Issue` 的 `forceFire`、`BattleOrders.cs`、`ContextCursor.cs`、`ForcedFire.cs`）：Ctrl/Cmd + 右键可见的己方或盟友单位、建筑（不含选中单位自身）发出 attack 命令，TickUnit 对这类玩家命令放开敌对检查；Ctrl/Cmd + 右键空地对攻城车、Atlas 导弹车发出新的 wire 动作 `attack-ground`（`UnitAction.AttackGround`，枚举追加在末尾，存档校验与翻译表同步），单位接近到射程后部署并持续向该点发射炮弹，炮弹走既有 `ResolveShells`（只伤敌方地面单位、办公楼与桥梁）；其余单位计入 `GroundFireRefused`，界面经 `ShowCommandRejection` 提示"仅限攻城单位"，旧规则提示"这套规则不包含炮击地面"。未探索点、战场外与最小射程内在 `Order` 入口直接拒绝，回放也走同一拒绝。光标：Ctrl 悬停己方/盟友单位显示 `force_fire`，悬停空地按选中单位能否炮击显示 `force_fire` 或 `nomove`；办公楼与桥梁保留原有分支。目标圈同时标出被强制攻击的友军。

`SavedGameValidator` 接受 revision 30；`ParticipantSimulationTests` 的 `--participant-rules-revision` 上限同步到 30。小地图的 Ctrl 攻击仍只选敌军、仍要求视野，未改。

## 实测

- 新增 `Scripts/Diagnostics/Tests/FocusedOrderTests.cs`（84 条检查）：开阔地坦克旁放一辆超厚血的敌方诱饵、8 格外放目标步兵。revision 29 坦克 10 秒内移动 0.00 格、目标存活；revision 30 移动 4.51 格、击杀目标后命令完成，途中诱饵也被打中。强制攻击己方步兵：revision 29 零伤害，revision 30 受伤且目标单位自身不被下令。攻城车炮击 5 格外的点：电厂被炮弹持续命中，存档恢复后继续开火；坦克被拒绝；revision 29 全部拒绝。20 辆坦克分五排东进时在最下一排的路线上放电厂：revision 29 有 12 辆路径被清空等待预算、未受影响的 16 辆里只有 3 辆路径不变；revision 30 0 辆丢路径、16 辆未受影响的路径原样保留、4 辆穿过工地的重新绕行。攻击移动续接见上文。revision 30 的攻击、attack-ground、强制攻击、排队 advance 与建造一起录制 420 步回放 `REPLAY_MATCH_OK`。
- 完整自检 `TESTS_OK 6135`（此前为 6051 量级，差值为本套件）。
- `--ui-layout-audit` 无头：`RA2_FEEL_OK ... Ctrl force fire on own unit and ground, force-fire cursors`——用真实 `_UnhandledInput` 事件 Ctrl + 右键己方步兵使坦克进入 attack 且目标为该步兵、右键空地使攻城车进入 attack-ground 而坦克保持原命令并显示拒绝文本；合成 Ctrl 按键在无头环境被引擎登记，三种光标预测（友军 force_fire、空地有攻城车 force_fire、只有坦克 nomove）通过。`UI_LAYOUT_OK`。
- `--replay-benchmark`：六张地图 `REPLAY_MATCH_OK`、故意丢首条输入的分歧被检出，`REPLAY_BENCHMARK_OK`。该基准录制与回放同在本次构建里进行，证明的是确定性与旧 revision 代码路径仍可复现，不是与改动前录像的逐哈希对比。
- `dotnet build --nologo`、`dotnet build --nologo -c ExportRelease -p:EnableDiagnostics=false`、`python3 tools/verify_architecture.py`、`python3 tools/verify_docs.py`（含 `--require-flag-index`）、`python3 tools/verify_locale.py`（fontTools 缺失，字形未检）、`tests/PureRules`（15）、`tests/ArchitectureChecks`（Debug 548 / Production 341 源文件）、`git diff --check` 通过。

## 限制

- 原生手感未经真人验收：光标、拒绝提示与炮击节奏只在无头审计中以合成输入检查，需要在真实窗口里用鼠标试 Ctrl/Cmd + 右键友军、空地和"追着打"的观感。
- 炮击地面只对发射炮弹的攻城车与 Atlas 开放；猎蜂的碎片、光棱等直射武器不能打地面。Veil 攻城车的精确攻城（直射）在炮击地面时同样改为发射炮弹。炮弹沿用现有规则只伤敌方，所以强制向友军"炮击"不会伤到友军，强制向友军直射会。
- 攻击地面命令不会自行结束（与红警一致），排在它后面的 Shift 路点不会执行。
- 攻击专一只影响玩家命令；目标进入迷雾后单位走到最后已知位置停下，与改动前相同。
- 放建筑的受影响判定按半格采样路径线段，八向平滑路线斜切格角时可能漏判，由下一步被挡时的既有重规划兜底。
- 没有 Windows 实机验证；平衡影响（强制攻击友军、持续炮击）未做脚本对局矩阵。
