# 提交计划：954 个未提交变更

准备于 2026-09-15。**本文件只是计划**：实际提交需要用户授权，尚未执行。

工作区当前有 **954 个变更（68.3 MB）**。注意 `git status --short` 会把未跟踪目录折叠成一行，显示成 183 个——**用 `-uall` 才是真实数量**。

## 0. 提交前的清理（已完成，待一并提交）

`git status` 原始是 **1018 个文件、85 MB**。其中两类按项目自己的取舍原则排除：

| 排除项 | 规模 | 理由 |
|---|---:|---|
| `*.blend1` | 50 个 / 5.9 MB | Blender 的自动场景备份，是构建产物；`.blend` 本身保留，因为资源清单把它作为证据链引用，而 `.blend1` **清单里根本没有提到**，仓库也从未跟踪过任何一个 |
| `docs/playtests/**/*-frames.json` | 15 个 / 12.1 MB | 逐帧原始采集。`.gitignore` 里项目自己的原则是 "Local diagnostic captures; **retain text evidence** and actual game assets"，而文件名以 -frames.json 结尾的那些是 capture 不是 evidence；摘要与 `.log` 全部保留。仓库此前**没有任何**逐帧文件被跟踪 |

两条规则已加进 `.gitignore`；加完后 `verify_asset_inventory.py --release`、`verify_docs.py`、`verify_sprite_assets.py` 仍全部通过。

## 1. 建议的提交分组

| # | 范围 | 文件数 | 体积 | 说明 |
|---|---|---:|---:|---|
| 1 | 源码与工具（`Scripts/`、`tools/`） | 132 | 1.3 MB | 十八轮的全部代码改动 + 新增的 `PlaytestSuite.cs` |
| 2 | 文档与清单（`docs/*.md`、`docs/licenses/`） | 9 | 0.2 MB | 执行计划、开发者 flag 索引、资源清单 |
| 3 | 美术资源（`Assets/Factions/`） | 294 | 40.3 MB | 36 套单位图集 + 23 套建筑精灵 + `.blend` 源 + 元数据 |
| 4 | 试玩证据（`docs/playtests/`） | 515 | 26.4 MB | 对局回放、结果 JSON、日志、新增的 suite 报告 |
| 5 | 工程配置（`.gitignore`、`export_presets.cfg`、`README.md`、`localization/`） | 4 | 0.2 MB | 含本次新增的两条忽略规则 |

**分组是"按范围"而不是"按作者"**：工作区里本来就有一批先于本轮的在途改动，而且和本轮的改动**混在同一批文件里**（例如 `Content.cs` 同时含有在途的科技前置改动和本轮的核心耐久注释）。所以无法按作者干净切分，也不应该尝试。

对应命令（**未执行**）：

```sh
git add Scripts tools && git commit -m "Add playtest suite, AI pacing fixes and the strike-air audit repair"
git add docs/*.md docs/licenses && git commit -m "Record the plan, regenerated flag index and refreshed asset inventory"
git add Assets/Factions && git commit -m "Add rendered faction art for twelve unit and six structure kinds"
git add docs/playtests && git commit -m "Retain playtest evidence for the current candidate"
git add .gitignore export_presets.cfg README.md localization && git commit -m "Ignore Blender backups and raw frame captures; update docs"
```

## 2. 提交前必须由人确认的三件事

1. **资源许可**。`docs/licenses/` 复核在项目里是**暂停**状态（`TODO.md` 记为 "paused at the owner's request, not cleared"）。本轮新增的美术全部是 Blender 自制（`tools/render_faction_tanks.py` 生成，无外部来源），但 `ASSET_INVENTORY.json` 的 `--release` 检查只验证"清单与文件一致、无第三方占位资源"，**它明确写着 "not legal clearance"**。
2. **仓库体积**。一次提交 40 MB 美术是正常的一次性成本，但 `docs/playtests/` 已跟踪 1483 个文件、本轮再加 515 个。若希望仓库不再增长，建议后续把试玩证据改为只保留每次里程碑的最新一份，历史归档到 release 附件。
3. **提交粒度**。上面是 5 个提交；若希望可 bisect，第 1 组的 132 个文件还可以按主题再拆（试玩套件 / AI 修复 / 审计修复 / 美术接线）。

## 3. 提交后的验证

```sh
python3 tools/verify_release.py --no-display   # 期望 RELEASE_SWEEP_OK 17/17
python3 tools/verify_release.py                # 带显示期望 23/23
```

CI 状态需在推送后确认；本仓库尚无 GitHub Actions 运行记录可参考。
