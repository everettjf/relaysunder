# 阵营建筑素材

当前为美术样板，使用内置 imagegen 生成，非 CLI/API。原始 RGBA PNG 保留在项目内，旁边的 `.prompt.txt` 是实际生成提示词，`PROVENANCE.md` 记录来源。不得把此表当作全兵种完成清单。

| 阵营 | 核心基地 | 车辆工厂 | 主超级武器 |
|---|---|---|---|
| 壁垒 | [素材](Bastion/command-core-v1.png) · [提示词](Bastion/command-core-v1.prompt.txt) | [素材](Bastion/vehicle-factory-v1.png) · [提示词](Bastion/vehicle-factory-v1.prompt.txt) | [风暴装置](Bastion/storm-conduit-v1.png) · [提示词](Bastion/storm-conduit-v1.prompt.txt) |
| 帷幕 | [素材](Veil/command-core-v1.png) · [提示词](Veil/command-core-v1.prompt.txt) | [素材](Veil/vehicle-factory-v1.png) · [提示词](Veil/vehicle-factory-v1.prompt.txt) | [核弹井](Veil/missile-silo-v1.png) · [提示词](Veil/missile-silo-v1.prompt.txt) |
| 共鸣 | [素材](Resonance/command-core-v1.png) · [提示词](Resonance/command-core-v1.prompt.txt) | [素材](Resonance/vehicle-factory-v1.png) · [提示词](Resonance/vehicle-factory-v1.prompt.txt) | [信号尖塔](Resonance/signal-spire-v1.png) · [提示词](Resonance/signal-spire-v1.prompt.txt) |

导入：原图 1254×1254，不做破坏性裁切；Godot 最大尺寸 512，开启 mipmap 和透明边缘修复。修改导入设置后需运行 Godot 编辑器导入。素材通过 `FactionRoster.ArtId` 和 `Scripts/FactionArt.cs` 加载，战场、预览、图标、施工轮廓和透明命中读取同一资源。

玩家颜色由运行时色条标注，现代建筑不整体染为敌方红色。风暴电极、信号核心、充能条和核弹升起由运行时绘制；图片不包含这些完整动态状态。

三方坦克现已有可重复渲染的分层多朝向样板，详见 [坦克图集流程](TANK_ATLAS_PIPELINE.md)。飞机多朝向素材、进一步的轮廓/动画细化以及其余建筑和单位仍待完成。所有资源仍需整帧性能、实际交互和发布包验收。

维修车采用原创 Blender 网格离线渲染：三方各 16 朝向、192 像素单帧、88 逻辑像素画布，路径为各阵营 `Medic/`。生成命令：`Blender --background --factory-startup --python tools/render_faction_tanks.py -- --faction Bastion --unit Medic --directions 16 --size 192`（替换阵营后重复）。保留 Source/medic-source-v1.blend、元数据及生成脚本，Source 被 .gdignore 排除。图集启用 mipmap；壁垒为履带工场/吊臂、帷幕为六轮服务车/扫描臂、共鸣为悬浮平台/链接环。玩家色条独立绘制，维修机制不受素材改变。

## Harvester direction atlases

Original meshes in `tools/render_faction_tanks.py --unit Harvester`: Bastion tracked crusher, Veil wheeled intake truck, Resonance hover collector. Each has 16 headings at 192 px, one transparent body layer, 104 logical units and an editable `Source/harvester-source-v1.blend`. Cargo is drawn from the live carried amount rather than baked into the empty hopper. Render with the same Blender command used for the other units, choosing `--unit Harvester`; validate with `python3 tools/verify_tank_atlases.py --unit Harvester`. Mipmaps are enabled. No downloaded meshes.
