# 资源目录使用与维护

这里保存运行时美术、字体、图集元数据及部分可编辑源文件。先读 [素材政策](../docs/ASSET_POLICY.md) 和 [第三方声明](../THIRD_PARTY.md)，再沿所修改资源的加载入口阅读代码。资源存在、元数据通过、来源许可和视觉验收是不同事项。

## 如何阅读一个资源

从 `Scripts/Presentation/Rendering/` 或 `Scripts/Presentation/Shared/` 搜索资源路径。方向图集先看 JSON 中的方向数、帧尺寸、逻辑大小与锚点，再看 PNG 和加载器；分层车体、炮塔要一起理解。字体由 LocalizationFont 加载，地图预览由大厅地图选择器使用。

| 文件或目录 | 用途与维护规则 |
| --- | --- |
| `Factions/` | 阵营建筑、单位、图集和配色；生成流程见 [图集管线](Factions/TANK_ATLAS_PIPELINE.md)。 |
| `Previews/` | 地图实景预览和生成摘要；修改地图或绘制后按预览验证工具流程重新生成。 |
| `Fonts/` | 字体与来源声明；详见 [字体来源](Fonts/PROVENANCE.md)，保留字体许可。 |
| `UI/Cursors/` | Blender 渲染的情境光标图集与热点元数据；见 [来源](UI/Cursors/PROVENANCE.md)。 |
| `Effects/` | Blender 渲染的爆炸逐帧图集；见 [来源](Effects/PROVENANCE.md)。 |
| `TechSites/` | Blender 渲染的中立科技设施（油井、野战医院）与奖励箱精灵；见 [来源](TechSites/PROVENANCE.md)。 |
| `Audio/Voice/` | 可选录音覆盖目录，文件名对应合成语音提示；见 [说明](Audio/Voice/README.md)。 |
| `Audio/Sfx/` | 可选录制音效覆盖目录，文件名对应界面与战斗音效提示；目前没有随附文件，见 [说明](Audio/Sfx/README.md)。 |
| `Shaders/` | 画布着色器；`battle_grade.gdshader` 是战场后处理（调色、泛光、暗角），由 `Scripts/Presentation/Rendering/BattleGrade.cs` 设置参数；`water_sheen.gdshader` 在离屏小视口里生成可平铺的水面高光，由 `Scripts/Presentation/Battle/World/WaterSheen.cs` 叠加到水面网格。 |
| 其余美术目录 | 按资源路径由相应加载器使用；读取邻近 PROVENANCE、清单或源文件记录。 |
| `*.png`, `*.jpg`, `*.otf` | 二进制运行时素材；说明写在邻近 Markdown 或清单中。 |
| `Source/*.blend` | 可编辑 Blender 场景；自动备份 `.blend1` 不纳入版本控制。 |
| `atlas-*.json`, `sprite-*.json` | 加载契约；不能插入注释，修改字段时同步检查加载器与验证工具。 |
| `MANIFEST.json` 等清单 | 跟踪来源、输出或摘要，按所属管线更新，不随意增加伪注释字段。 |
| `.gdignore` | 告知 Godot 跳过源文件目录的标记；通常为空，说明保留在本指南。 |
| `*.import` | Godot 导入设置和路径信息；通过编辑器或既有导入流程维护，不能当作美术描述文件。 |
| `*.prompt.txt`, `PROVENANCE.md` | 保留生成意图和来源证据；新增版本补充记录，历史记录保留原貌。 |

## 修改后的检查

相关工具及依赖见 [tools/README.md](../tools/README.md)。按素材类型选择 sprite、tank atlas、environment、map preview 或 inventory 检查，再由 Godot 导入并在原生画面中检查方向、比例、透明度、命中区域与所属方可读性。不要只更新截图而忘记它引用的元数据和生成摘要，也不要为纯源码注释改动重新生成整套资源。
