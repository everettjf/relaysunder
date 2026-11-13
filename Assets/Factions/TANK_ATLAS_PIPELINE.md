# 坦克离线图集实验

> 2026-11-13：全部阵营单位与建筑以做旧材质重渲。`tools/surface_detail.py` 在 `material()` 创建材质时接入程序化磨损（逐部件明度差、斑驳、边缘掉漆露底、凹处污渍、竖向水痕、自地面向上的积尘、粗糙度起伏与表面凹凸），按单位类别区分陆、空、海与建筑四种环境。步兵（Infantry / Rocket / Engineer）改为圆润肢体、战术背心、弹匣包、背包与露脸头盔的新模型，动画分组规则、枪口点、帧尺寸与方向数不变。载具与建筑的几何未改，因此只有步兵的法线图集需要重渲。

> 2026-11-11：每张由 `render_faction_tanks.py` 生成的方向图集旁边多一张 `<层>-normal-atlas-v1.png`（相机空间法线，帧尺寸为颜色图集的一半，供高画质下的动态光照使用）。重渲颜色图集后用同一命令加 `--normals --size <颜色帧尺寸的一半>` 重渲法线图集；该模式不改颜色图集、元数据和 `.blend` 源文件。

> 0.12.0 起全部单位图集以 384 像素（步兵静态 256、步兵动画 192）、32 方向重渲（`render_visual_library.py --frame-pixels 384
> --infantry-pixels 256 --animation-pixels 192 --min-directions 32 --animations --device GPU`），导入为 VRAM 压缩；下文的
> 16 方向、192 像素是历史记录。帧契约仍由每个 `atlas-v1.json` 声明，运行时与校验脚本按元数据读取。

当前正在执行全资源彩色升级：材质由 `Assets/Factions/visual-style-v2.json` 统一定义，经 `tools/faction_visual_style.py` 转换 sRGB 到 Blender 线性颜色；红金、蓝白、紫绿涂装替代下文历史记录中的统一暖灰。`tools/refine_visual_models.py` 增补可编辑机械结构，`tools/render_visual_library.py` 按已有元数据批量渲染，保持方向数、枢轴和逻辑显示尺寸。候选资源可通过 `--output-root` 暂存，通过结构与实机检查后接入。当前状态和未完成项见 `docs/playtests/colorful-overhaul/README.md`。

可编辑源模型由 `tools/render_faction_tanks.py` 创建；不使用下载的模型、运行时烘焙或 AI 图片编辑。当前三方各 16 朝向，底盘和炮塔分层，共 96 帧。

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup \
  --python tools/render_faction_tanks.py -- --faction Bastion --directions 16 --size 192
python3 tools/verify_tank_atlases.py
```

分别以 `Bastion`、`Veil`、`Resonance` 渲染，产物位于各阵营 `Tank/` 下。`Source/tank-source-v1.blend` 是可编辑源场景，由 `.gdignore` 排除出 Godot 导入。图集保留 RGBA，每帧有透明留白；Godot 导入不缩小，启用 mipmap 和透明边缘修复。

投影与游戏一致：`screen=(worldX-worldY, (worldX+worldY)*0.57)`。Blender 模型使用局部 +X 为车头，渲染时以 `π/2-heading` 映射到游戏坐标。角度零为游戏世界 +X；帧按行排列。两层均以地面中心 `(0.5,0.5)` 为枢轴，逻辑尺寸 96，原始帧 192。

`Scripts/FactionTankAtlas.cs` 负责导入、方向量化和动态分层。行进底盘跟随路径，炮塔可独立朝向可见射程内目标；玩家色条、履带提示、悬浮起伏和短时后坐由游戏绘制。实际开火时间仅用于表现，不参与存档、订单、战斗数值或世界哈希。

现代阵营现默认使用图集；`./run -- --legacy-tank-art` 可切回旧绘制作对照。关闭时不加载图集（专用对照测试除外），Legacy 存档阵营仍使用旧素材。原生对照：`--faction-tank-audit --tank-atlas-benchmark`。测试入口会断言已进入战斗，并检查真实坦克绘制次数，避免把主菜单或空场测量算作成功。

验收仍待完成：正常/近景动态清晰度、连续转向、炮口和击中特效匹配、完整交互、真实战斗整帧性能、加载与纹理内存、长时间运行和发布包。当前模型是可重复渲染的首版，壁垒与帷幕仍需强化轮廓差异；不能据此宣布全兵种美术完成。

## 静态建筑精灵

同一个脚本也产出建筑：`--static` 渲染**一帧不旋转**的 dimetric 图（建筑不转向），按 alpha 包围盒裁剪，再用 `--aspect W:H` 补到与游戏矩形相同的长宽比。

```sh
Blender --background --factory-startup --python tools/render_faction_tanks.py -- \
  --faction Bastion --unit Aegis --size 320 --samples 24 --static --aspect 48:58
```

产物与图集同目录（`Assets/Factions/<阵营>/<单位>/`）：`<unit>-v1.png` 加 `sprite-v1.json`，另有可编辑的 `.blend` 源。长宽比必须取自 `Scripts/BuildingPicking.cs` 的 `RawBuildingSprite`，否则精灵会被 `DrawTextureRect` 拉伸，并可能让标签锚点错位；补到相同比例后，点击测试、标签锚点和矩形都无需改动。

| 单位 Kind | 游戏矩形 | 裁剪比例 |
|---|---|---|
| Aegis | 48 × 58 | `--aspect 48:58` |
| Sentinel | 64 × 64 | `--aspect 64:64` |
| PhotonArray | 86 × 116 | `--aspect 86:116` |
| Shipyard | 110 × 96 | `--aspect 110:96` |

## 材质配色

### 坦克与 Hornet 第二轮细化（2026-09-20）

三方 Tank / Hornet 使用脚本内限定于这两类单位的第二套细化参数：深色陶瓷嵌板、缎面护甲边条、耐热铜色机械件，以及离线烘焙的凹槽遮蔽。共享建筑和其他载具的材质参数保持原样，因此这轮只需重渲六套模型。壁垒采用宽炮塔与分块重装甲，帷幕采用窄楔形炮塔与翼面嵌板，共鸣采用分段环形结构与光学核心。

重现时 Tank 用 `--directions 16 --size 192 --samples 48`，Hornet 用 `--unit Hornet --directions 32 --size 192 --samples 48`，分别运行三阵营。重新生成对应的可编辑 `.blend`、图集与元数据后，更新素材清单中的九张 PNG 哈希。帧尺寸、逻辑尺寸、方向数、枢轴及炮口位置不变。对比和验证记录见 [第二轮验收](../../docs/playtests/vehicle-art-refinement/README.md)。

手绘建筑精灵被采样后落在**色相 25–33 度**（暖橙棕）。Blender 侧原先按阵营用色相区分（壁垒暖黑 / 帷幕蓝 / 共鸣紫），实测受光面是 183–247 度，与建筑并排时读作不同材质。

现在的规则：**阵营身份靠明度与饱和度承载，色相统一留在暖带内**。`armor` 三阵营分别为 `(.225,.208,.175)` / `(.44,.432,.415)` / `(.345,.305,.288)`，`edge` 为 `(.71,.702,.685)`。改色后实测受光面为 39.8 / 43.6 / 20.6 度。

青色只保留在发光件（`light`，emission 0.7）上，作为科技点缀——与手绘建筑"restrained cyan lights"一致。所以按最亮四分位采样会读到青色，那是发光件而不是护甲；判断配色要看主体而非高光。

改动共享基础材质后必须重渲全部产物：脚本产出的 50 个资源（36 套单位图集 + 14 套建筑精灵）共用基础材质定义。只修改限定于 Tank / Hornet 的第二轮细化参数时，重渲对应六套模型即可。
