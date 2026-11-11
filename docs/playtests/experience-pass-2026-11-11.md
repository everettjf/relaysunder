# 体验加强：规则 revision 35、电脑性格、内容与画面（2026-11-11）

分支 `codex/experience-pass`，基于 `5ce222c`（0.12.0）。本文记录这一轮做了什么、怎么验证、以及哪些没有做或没有验证。全部在 Apple silicon Mac 上进行；Windows 未运行。真人试玩没有进行，任何“手感”结论都只是自动检查的结果。

## 新规则（revision 35，只对新开对局生效）

由世界上保存的 `CombinedArms` 开关（快速遭遇战、战役）或参战方规则 revision 35（自定义战斗）启用，写入存档、回放起始快照和世界哈希；更早的存档和回放不带该开关，行为不变。

| 项目 | 内容 | 回归 |
| --- | --- | --- |
| 碾压 | 行驶中的主战坦克、棱镜坦克、矿车压死车体下方或前方的敌方步兵；停驻车辆和友军不触发 | `CrushTests` |
| 兵力上限 | 每方 2 方 96、3 方 80、4 方 72、5–6 方 64；满编的电脑难度跟随上限 | `CrushTests` |
| 采矿车通行权 | 行驶中的采矿车不再被停驻的友方车辆顶住（见下文缺陷） | `CrushTests` |
| 数值时代 | 单位携带所属世界的数值时代；revision 35 起共鸣武器伤害 90% → 95% | `CrushTests` |
| 炮艇 | 第二种战舰 Corsair：$300、航速约为护卫舰 1.7 倍、射程 4.2、可对空 | `GunboatTests` |
| 电脑性格 | 新增空军、海军、要塞；快速遭遇战的电脑每局随机一种并存入世界 | `PersonalityTests` |
| 席位让分 | 自定义战斗每席位收入 50%–200% | `PersonalityTests` |

不属于规则 revision、对所有世界生效的改动：巡逻（新的 wire 动作 `patrol`，旧回放不含它；规则早于 revision 30 的世界拒绝该命令）、按键重绑定、战斗镜头微震、高画质调色与泛光、图形化资源读数、建筑卡片缩略图、战后损失与击毁统计（观察性计数，不进哈希）、音效文件覆盖目录、战役第 4–6 关。

## 发现并修复的既有缺陷：采矿车被停驻坦克卡死

`--faction-matrix-audit` 在图集地图的 1 号席位上发现：壁垒或共鸣方全场只入账 800，兵力停在 27。追踪显示两辆采矿车停在工厂与无人机舱之间的两格通道里，前方路点上停着一辆在工厂出口待命的坦克。软体间距要求采矿车与车体中心保持 1.36 格，比通道还宽，于是采矿车既过不去也不换路。revision 34 下同样复现，是既有问题。

revision 35 起，行驶中的采矿车对停驻的友方车辆恢复软体间距之前的 0.7 格，可以挤过去，停下后再被隔开。同一场对局（Orbital Freightlands，帷幕对壁垒）1 号席位第 6 分钟的累计收入从 800 变为 6720，兵力峰值从 27 变为 43。旧世界保持原行为，`CrushTests` 对两种规则各有一条断言。

## 阵营对阵矩阵

`--faction-matrix-audit`（无头）：两个“困难”电脑，起始资金 5000，自适应双人布局，每个有序阵营对各一场，单场上限 18.2 分钟（加时开始前停止）。每步先调用 `TickHybridAi` 再 `Tick`，与纯规则对局相同。固定开局不是胜率：这张表只说明是否存在从任一席位都赢的阵营。

修复采矿车之后、共鸣仍为 90% 时（`.build-cache/faction-matrix/matrix2-*.log`，Convergence、Orbital Freightlands、Stormbreak Harbor、Frostwatch Lakes，24 场非镜像局）：壁垒约 10/16，帷幕约 7/16，共鸣约 4/16。

共鸣调到 95% 之后（`matrix3-*.log`，前三张图 18 场）：共鸣 4 胜 4 负 4 场超时（其中 2 场伤害领先、2 场持平）；壁垒对帷幕为壁垒 4 胜、帷幕 2 胜、1 场超时。0 号席位仍然占优，非镜像局里 1 号席位的兵力峰值普遍低十余个单位。一场壁垒镜像局（Orbital Freightlands，6 分钟）两侧累计收入为 10100 对 9640，差约 5%，0 号席位更早建第三座精炼厂；没有发现第二个类似采矿车卡死的硬故障，席位差异的其余来源未查。

超级武器：对局打到 10 分钟以上时出现施放（修复后 18 场共 7 次）；6 分钟内结束的对局里没有超武建成。此前文档中“自然对局零触发”的记录是在更早的规则下测得的。

## 电脑性格实测

`PersonalityTests` 在 Convergence 上让 1 号席位采用指定性格，与均衡对手打 8 分钟自然对局（核心每秒回满，只观察建设）：

| 性格 | 结果 |
| --- | --- |
| 空军 | 整场造出 15 架打击机（均衡 8 架）；需要第二座无人机舱和对地面生产的资金预留才达到 |
| 要塞 | 8 座炮塔（均衡 5 座） |
| 海军（Tidal Ring） | 5 艘护卫舰（均衡 2 艘） |

## 验证记录

| 检查 | 结果 |
| --- | --- |
| `--self-test` | TESTS_OK 6680（本轮只加入巡逻断言后的首次运行为 6610；此后新增碾压与上限、性格与让分、炮艇、战役 4–6 关等断言） |
| `dotnet build`（Debug） | 0 警告 0 错误 |
| `dotnet build -c ExportRelease -p:EnableDiagnostics=false` | 0 错误；10 条警告均为既有的诊断字段未赋值警告 |
| `tests/ArchitectureChecks` | ARCHITECTURE_SEMANTIC_OK，Debug 575 / Production 352 个源文件 |
| `tools/verify_architecture.py`、`verify_docs.py`（含 `--require-flag-index`）、`verify_locale.py` | 通过；用 `.build-cache/venv` 的 Python 运行时字形覆盖也通过（44810 个字形） |
| `tests/PureRules` | PURE_RULES_OK 15 |
| `--ui-layout-audit`（无头） | 退出码 0，61 项 OK |
| `verify_tank_atlases.py --unit Corsair` | 96 帧通过 |
| `build_pick_masks.py --check` | 67 张压缩图集一致 |
| `tools/verify_release.py`（有显示，未加 `--native`、`--determinism`） | 截至试玩套件的 22 项门禁全部通过：素材清单、精灵、阵营美术加载、本地化、文档、参数索引、规则套件 6680、各原生渲染与界面审计、单位射程、试玩套件（519 秒，每场都结束）。教学流程审计（138 个地图阵营组合，约一小时）结果见下一行；其后的“打包归档”门禁针对 `dist/` 里 0.12.0 的旧包，本轮没有重新导出，不适用 |
| 教学流程审计（门禁第 23 项） | TUTORIAL_FLOW_OK：138 个地图阵营组合，5025 秒。整轮结果 26/27：海军训练、音乐、退出流程也通过；唯一失败的是“打包归档”（`Archive contains stale project asset records`），原因如上一行 |
| 地图预览 | `--generate-map-previews` 重新截取 138 张，PNG 逐字节未变；`verify_map_previews.py --record` 后清单通过 |
| 原生截图 | 调色泛光开关对比（`--camera-render-audit --sustained-combat-render [--battle-grade]`）、侧栏、战后结算；截图在 `.build-cache/grade-on`、`grade-off`、`ui-pass` |

## 没有做或没有验证的

- **真人试玩**：没有。巡逻、碾压、镜头微震的强度、调色观感、新关卡难度都没有人实际玩过。
- **录制音频**：没有素材。只增加了音效覆盖目录 `Assets/Audio/Sfx/`（语音覆盖目录此前已有）。
- **法线贴图光照、水面着色器**：没有做。水面沿用现有的分块顶点着色动画。
- **十张手工地图、每阵营两条开局**：没有做。
- **单位显示比例**：没有改，只提高了兵力上限。
- **按键设置面板**：设置页的入口按钮有原生截图（`--settings-render`），弹窗审计 `--dialog-layout-audit` 通过；绑定列表本身没有截图，也没有做真实按键的改键操作。
- **炮艇的游戏内观感**：图集校验通过，没有截取游戏内画面。
- **性能**：没有做受控的帧时间对比。`--camera-render-audit --native-resolution --render-performance` 在密集夹具（90 个单位）上开、关后处理各跑一次，两次都稳定在 60 Hz 垂直同步（P95 16.8 ms，无超过 33 ms 的帧），但开启的那次窗口只到 1600×1000、关闭的那次是 3840×2160，分辨率不同，且垂直同步封顶看不出余量：只能说明 1600×1000 下后处理没有造成掉帧，4K 下的开销没有测到。两方对局的单位总数上限从 128 升到 192，低于性能门槛所用的 384。
- **Windows**：未运行。后处理着色器依赖屏幕纹理的 mip 链，OpenGL 兼容渲染器下是否可用没有验证。
- **既有失败**：`--camera-render-audit --naval-render` 报 “Final recruit row is not fully visible”，在 `main`（`5ce222c`）上同样失败，与本轮无关，未修。

## 开发参数

`--faction-matrix-audit`，配合 `--matrix-maps=<序号,…>`、`--matrix-minutes=<n>`、`--matrix-pair=<甲>/<乙>`、`--matrix-revision=<n>`、`--matrix-skip-mirrors`、`--matrix-style=<性格>`、`--matrix-trace`；`--battle-grade` 与 `--no-battle-grade` 强制开关后处理；`--opponent-style=<性格>` 指定快速遭遇战的电脑性格（命令行运行默认均衡）；`--synthesized-audio` 忽略录制音效覆盖。
