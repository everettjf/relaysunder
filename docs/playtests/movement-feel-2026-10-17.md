# 车辆转向、直线路线、斜向等速与建筑占地 · 2026-10-17

分支 `codex/movement-feel`，基于 main `bc8e394`。本地环境：macOS、Godot 4.7.2 .NET、net8.0，固定 30 Hz。本轮只做一轮代码审查排在第二批的移动学四项，全部放在新的规则 revision 31（`RuleCapabilities.VehicleTurning`、`StraightRoutes`、`EuclideanSpeed`、`StructureFootprints`），快速遭遇战经 `ModernControls` 一并启用；旧存档与回放保持原规则。

## 改动

1. **转向速率与加速**（`Scripts/Simulation/VehicleMotion.cs`，`Scripts/Simulation.cs` TickUnitMovement）：地面车辆（坦克、光棱坦克、矿车、支援车、攻城车、Atlas）的车体按种类速率转动（Atlas 100°/s、攻城车 120、矿车 150、光棱 170、坦克 180、支援车 220）。与下一路点方向相差超过 45° 时先原地调头，本步不移动；进入 45° 以内后起步，`Throttle` 在 0.4 秒内从 0 升到 1 并按比例缩放步长；路径为空时归零。坦克与光棱坦克开火时车体不再转向（炮塔由表现层瞄准），其他单位仍转向目标。`Throttle` 进入 `UnitSnapshot`（为 0 时省略，旧存档字节不变），并在 VehicleTurning 下参与世界哈希。步兵、飞机、舰船不变。表现层 `FactionTankAtlas`、`FactionArtilleryAtlas` 在该规则下直接用规则车体朝向，不再按下一路点推算。
2. **玩家车辆路线拉直**（`SimulationPathfinding.SmoothPath`）：此前绕开停驻车体规划的路线（`traffic != null`）跳过视线拉直；revision 31 下同样拉直，拉直的直线检查同时拒绝停驻车体占用的格子。
3. **斜向等速**：八向移动时按"欧氏/曼哈顿"缩放步长的规则只在旧 revision 保留；新规则下各方向速度相同。
4. **建筑占地**（`Scripts/Core/Content.cs` Footprint、`Scripts/Simulation/StructureFootprints.cs`）：指挥核心、车辆工厂、无人机坞、精炼厂、风暴导管、信号尖塔、导弹发射井占 3×3；发电厂、兵营、光子阵列、雷达站、超时空室、船坞占十字 5 格；防御塔、力场发生器、围墙 1 格。`Walkable`、A* 的建筑遮罩、路线拉直、人群分离快照与放建筑后的局部重寻路都改为整片占地。出厂口、集结点可达检查、精炼厂交货、工程师到达距离各加 `FootprintReach`；`Approach` 对占地内目标搜索两格环；放置要求占地全在陆地（船坞栈桥可伸入水面）且无单位站在其上；放置预览按实际占地画红格。卡在占地内的单位允许在本格内移动走出。旧 revision 继续只阻挡中心格。

`SavedGameValidator` 接受 revision 31；`ParticipantSimulationTests` 的 `--participant-rules-revision` 上限同步到 31。

## 实测

- 新增 `Scripts/Diagnostics/Tests/MovementFeelTests.cs`，每条同时对比 revision 30：
  - 朝东的坦克被命令向正南：revision 30 第一步就移动（5 步 0.175 格），revision 31 前 5 步原地调头、第 12 步油门 0.42、第 42 步油门 1.00，42 步后行驶 1.03 格（旧规则 1.47），车头朝南。坦克向南开火时车体仍朝东；攻城车炮击时转向目标；步兵即时转向；存档恢复后油门保持 1。
  - 玩家坦克从 (10,20) 到 (18,28)：revision 30 路线 8 个路点（折线），revision 31 拉直为 2 个。步兵同向斜走 60 步：revision 30 走 1.98 格，revision 31 走 2.80 格（等速）。
  - (20,20) 的车辆工厂：revision 30 只有中心格不可通行，坦克路线贴着工厂（经过 (20,21)）；revision 31 角格与边格都不可通行，防御塔仍只占 1 格，路线绕过整块，300 步后都到达工厂另一侧。
  - revision 31 下：工厂出厂的坦克出生在 (29.9,22)，占地之外；载满矿车向 3×3 精炼厂交货 320，停在 (17.9,16) 占地边缘；工程师从边缘修满精炼厂；占地内有单位、水面在占地下分别拒绝为 "Area occupied." 与 "Invalid terrain."，空地接受；revision 30 两种情况都接受。
  - 转向、拉直、斜向与放建筑一起录制 420 步回放 `REPLAY_MATCH_OK`。
- 完整自检 `TESTS_OK 6163`（此前 6135，差值为本套件）。
- `--ui-layout-audit --settle-audio` 无头：`RA2_FEEL_OK`、`UI_LAYOUT_OK`（选择、命令、放置预览与 Ctrl 强制攻击在新默认规则下仍通过）。
- `--replay-benchmark`：六张地图 `REPLAY_MATCH_OK`、`REPLAY_BENCHMARK_OK`。录制与回放同在本次构建里进行，证明确定性与旧 revision 代码路径仍可复现，不是与改动前录像的逐哈希对比。
- `dotnet build --nologo` 与 `dotnet build --nologo -c ExportRelease -p:EnableDiagnostics=false` 通过；`python3 tools/verify_locale.py` 通过（fontTools 缺失，字形未检）。
- `git diff --check`、`python3 tools/verify_architecture.py`、`python3 tools/verify_docs.py`（含 `--require-flag-index`）、`tests/PureRules`（15）、`tests/ArchitectureChecks`（Debug 551 / Production 343 源文件）通过。

## 限制

- 原生手感未经真人验收：原地调头、起步斜坡和路线拉直只在无头规则测试中测量，车体转动与炮塔配合的观感需要在真实窗口里看。
- 转向只作用于车体朝向与是否起步，车辆仍沿路径折线的方向行驶，不做转弯半径；人群避让的偏转不受转向速率限制。
- 斜向等速意味着直线路线比旧规则更快到达，平衡影响未在脚本对局矩阵中评估。
- 建筑占地按美术尺寸分三档，不是逐像素轮廓；船坞保留十字以免遮住岸线。旧地图上作者摆放的建筑若与岩石或矿区重叠，占地只会叠加在本已不可通行的格子上。
- 没有 Windows 实机验证；仓库已无 CI。
