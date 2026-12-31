# 开发工具指南

先读 [贡献指南](../CONTRIBUTING.md)。此目录既包含只读检查器，也包含生成素材、启动服务、构建打包和公证工具；按任务选择入口，不能把所有脚本无差别执行一遍。每个工具的文件头给出学习顺序，原有模块说明保留调用方式。

## 环境与副作用

- 常规验证使用 Python 3；图像工具需要 Pillow，字体字形检查需要 fontTools。
- `render_environment.py`、`render_faction_tanks.py`、`render_faction_buildings.py` 运行在 Blender Python 中；`render_visual_library.py` 调度离线渲染。生成素材会写文件，完成后按对应清单与图集规则验证。
- Laya 桥接的 Python、MLX、权重和服务准备见 [LAYA_LOCAL](../docs/LAYA_LOCAL.md)；真实模型实验会调用服务。
- macOS 编码工具依赖系统 AVFoundation；原生审计需要 Godot .NET 和适用的桌面环境。
- 打包会生成归档，签名会修改应用，公证会连接外部服务。发布完整流程见 [RELEASE](../docs/RELEASE.md)。
- 一些脚本在模块顶层执行任务，不要为了查看 API 而随意 import。先阅读文件头和参数解析；并非每个脚本都保证帮助模式完全无副作用。

## Python 工具逐文件导航

| 文件 | 用途 | 学习与使用 |
| --- | --- | --- |
| [analyze_ai_log.py](analyze_ai_log.py) | 汇总原生 AI 日志中的请求响应指标；只使用能配对的记录 | 先读 summarize 的配对规则，再看文件末尾参数解析；输入游戏日志，输出统计或指定报告 |
| [build_identity.py](build_identity.py) | 把导出绑定到构建前源码快照与实际应用字节 | 先读 source_snapshot 和 app_snapshot，再读 verified_identity；导出与打包流程用它验证身份 |
| [export_macos_store.py](export_macos_store.py) | 在隔离工程导出沙盒测试 app 或正式商店 pkg | 默认本地 ad-hoc；正式签名要求账号资料，不上传，见 [Mac App Store](../docs/MAC_APP_STORE.md) |
| [verify_macos_store.py](verify_macos_store.py) | 读取实际应用签名与沙盒权限 | 本地检查与 `--submission` 分开；不等同于 App Review |
| [test_export_macos_store.py](test_export_macos_store.py) | 验证导出配置隔离及权限差异 | 纯 Python unittest，不签名 |
| [test_launchers.py](test_launchers.py) | 检查启动器帮助与错误短路 | zsh / PowerShell 可用时执行对应测试 |
| [check_macos_release.py](check_macos_release.py) | 只读检查 macOS 分发的技术前提 | 先读 inspect 再读 main；签名、公证与游戏体验验收是不同证据 |
| [clean_sprite_alpha.py](clean_sprite_alpha.py) | 按指定模式清理图像透明度，保留 RGB | 先读 clean 的连通边界规则；选择输入输出路径并逐张审阅结果 |
| [compare_visual_performance.py](compare_visual_performance.py) | 顺序运行两份项目的原生绘制对照 | 先读参数与 ABBA 执行顺序；两份项目需已还原和导入，运行时保持机器负载一致 |
| [faction_visual_style.py](faction_visual_style.py) | 为离线美术管线提供统一阵营配色 | 先读 load_style 和 linear_rgb；Blender 的线性颜色与运行时 sRGB 不可直接混用 |
| [jev_client.py](jev_client.py) | 通过外部代理接口控制运行中的席位 | 先读 request 再读 main；需要游戏中的代理服务，候选由服务端提供 |
| [laya_server.py](laya_server.py) | 提供本地 Laya MLX 到 Jev 协议的桥接 | 先读 compact_state、select_options 和 make_handler；依赖及启动步骤见 docs/LAYA_LOCAL.md |
| [package_macos.py](package_macos.py) | 打包已经验证的本地 macOS 导出和声明文件（包内 READ_ME.md 复制自 docs/PLAYER_README.md） | 先读参数和构建身份检查；会生成归档，导出、签名和发布各有独立入口 |
| [package_windows.py](package_windows.py) | 打包 Windows 交叉导出的文件 | 先读参数和文件清单；结构检查不能代替 Windows 机器上的运行验证 |
| [package_windows_store.ps1](package_windows_store.ps1) | 将 Windows 生产导出封装为 MSIX 候选包 | 需 Windows SDK 与 Partner Center 身份；独立解包核对全部文件，详见 [商店指南](../docs/WINDOWS_STORE.md) |
| [prepare_app_icon.py](prepare_app_icon.py) | 在 macOS 图标网格中合成应用图标并检查尺寸 | 先读 grid_problems、verify 和 compose；输入输出及依赖以命令参数为准 |
| [prepare_icon_alpha.py](prepare_icon_alpha.py) | 提取选定图标的外部透明边界 | 先读固定输入输出路径与边缘连通遍历；脚本会生成图像，不是只读校验器 |
| [probe_ai_schema.py](probe_ai_schema.py) | 把已记录模型请求重新发送到本地服务以比较格式 | 先读参数和请求变体；输入含 AI_REQUEST_PAYLOAD 的开发日志，会实际调用模型服务 |
| [surface_detail.py](surface_detail.py) | 为离线渲染的单位与建筑材质添加程序化做旧（斑驳、边缘掉漆、凹处污渍、竖向水痕、底部积尘、粗糙度变化） | 先读 weather 的 kind / env 约定；由两个阵营渲染脚本的 material() 调用，只改着色节点，不改几何、枢轴与帧契约；改动后需重渲全部阵营素材 |
| [refine_visual_models.py](refine_visual_models.py) | 为既有 Blender 模型添加次级结构 | 先读 refine_models；由离线渲染流程调用，需保留方向帧和武器锚点契约 |
| [render_cursors.py](render_cursors.py) | 使用 Blender 生成战场上下文鼠标光标图集 | Blender 后台运行；写入 `Assets/UI/Cursors/` 的图集、热点元数据与可编辑源场景 |
| [render_effects.py](render_effects.py) | 使用 Blender 生成爆炸火球到烟尘的逐帧图集 | Blender 后台运行；写入 `Assets/Effects/` 的图集、帧元数据与可编辑源场景 |
| [render_environment.py](render_environment.py) | 使用 Blender 生成确定性的环境模型与图集 | 先读材质和场景构造；在 Blender 后台执行，会写入素材和可编辑源场景 |
| [render_terrain_surfaces.py](render_terrain_surfaces.py) | 生成四种可平铺的地表材质（草地、雪地、土地、碎石） | 纯 Python 标准库；`python3 tools/render_terrain_surfaces.py` 覆盖 Assets/Terrain/Environment 下四张 PNG，之后需重新导入并更新素材清单 |
| [render_landscape_trees.py](render_landscape_trees.py) | 生成针叶、阔叶、棕榈及积雪变体 | Blender 后台运行；写入景观图集、脚点元数据与可编辑模型 |
| [render_landscape_buildings.py](render_landscape_buildings.py) | 生成八类城市建筑、双轮廓变体与地块内设施 | Blender 后台运行；四种占地、干燥/积雪共 128 帧，写入图集、投影元数据与可编辑模型 |
| [verify_landscape_assets.py](verify_landscape_assets.py) | 检查景观图集运行时契约 | Python/Pillow 只读验证帧布局、透明边距、积雪脚点、导入设置与两平台导出的元数据筛选 |
| [verify_landscape_pack.gd](verify_landscape_pack.gd) | 验证实际导出包中的景观 | 在仅含空白 project.godot 的目录运行 Godot，使用 `--headless --path <空项目> --script <本脚本绝对路径> -- <PCK绝对路径>`；拒绝源码回退，读取 JSON、纹理和遮挡掩码。可先用现有预设的 `--export-pack` 生成本地 PCK；不签名或发布应用 |
| [audit_landscape_compression.gd](audit_landscape_compression.gd) | 对比景观图集的 S3TC/BPTC 压缩数据量 | Godot 编辑器二进制以 `--headless --path . --script tools/audit_landscape_compression.gd` 运行；只向 `.build-cache/landscape-compression` 写报告和解码对照图，不修改导入设置；不代表 GPU 驻留或视觉验收 |
| [bake_landscape_mask.gd](bake_landscape_mask.gd) | 从原始建筑 alpha 烘焙 CPU 遮挡掩码 | Godot 编辑器 `--headless --path . --script tools/bake_landscape_mask.gd`；写入 `buildings-mask.res/json` 并逐位验证；建筑图重建后必须重跑 |
| [render_faction_buildings.py](render_faction_buildings.py) | 使用 Blender 按占地为三个阵营渲染建筑（生产建筑、核心基地、防御塔、雷达与超级武器），带投影阴影；炮塔另渲染 32 方向炮头图集 | 先读 FOOTPRINTS、ANCHORS 与 G() 坐标换算；占地必须与 Content.ShapedFootprint 一致（自检会核对），写入 Assets/Factions/<阵营>/<建筑>/shaped-v1.*（炮塔另有 Head/）；`--device GPU` 使用 Metal |
| [build_pick_masks.py](build_pick_masks.py) | 为 VRAM 压缩的图集生成每像素 1 位的点击遮罩（`<图集>.png.pick`），导出的 arm64 包无法在 CPU 读取 ASTC 像素，点击判定与目录裁剪读取它 | 重渲或改导入设置后用 .build-cache/venv 的 Python 运行；`--check` 只读核对（导出脚本会运行），遮罩随包导出 |
| [render_faction_tanks.py](render_faction_tanks.py) | 使用 Blender 生成阵营载具的分层方向图集；`--animation` 为步兵生成行走、开火与倒地帧 | 先读参数、材质和模型构造；方向数、帧大小和锚点必须与运行时元数据一致；`--device GPU` 使用 Metal |
| [render_nuke.py](render_nuke.py) | 使用 Blender 生成战术弹头蘑菇云逐帧图集 | Blender 后台运行；写入 `Assets/Effects/mushroom-v1.*` 与可编辑源场景 |
| [render_ambient_effects.py](render_ambient_effects.py) | 使用 Blender 生成建筑火焰与蒸汽的无缝循环图集 | Blender 后台运行；写入 `Assets/Effects/flame-v1.*`、`steam-v1.*` 与可编辑源场景 |
| [voice_script.py](voice_script.py) | 从源码生成配音录制脚本并检查录音文件 | 只读源码；`--write` 写入 `docs/audio/VOICE_SCRIPT.md`；`--check` 检查 `Assets/Audio/Voice`、`Assets/Audio/Music` 的命名、格式、时长与来源说明 |
| [compose_soundtrack.py](compose_soundtrack.py) | 用 numpy 合成四首原创战斗原声并导出 OGG Vorbis | Blender 后台运行（借其 numpy 与 audaspace 编码）；写入 `Assets/Audio/Music/*.ogg`；`-- --preview` 只把 30 秒片段写到 `.build-cache/` |
| [render_tech_sites.py](render_tech_sites.py) | 使用 Blender 生成中立地图物件：科技设施（油井、野战医院）与奖励箱精灵 | Blender 后台运行；写入 `Assets/TechSites/` 的精灵、地面锚点元数据与可编辑源场景；`-- crate` 等键名只重绘对应精灵 |
| [render_visual_library.py](render_visual_library.py) | 按保留元数据重建选定的阵营素材；可提高帧尺寸与方向数（0.12.0 单位库：384 像素、32 方向） | 先读作业列表和 render；调用 Blender 并更新输出，完成后运行相关素材校验 |
| [screen_openra_source.py](screen_openra_source.py) | 对源码做启发式相似性筛查 | 先读 lines 和比较阈值；无匹配只表示未命中筛查，不能作为来源许可结论 |
| [sign_and_notarize_macos.py](sign_and_notarize_macos.py) | 执行 macOS 签名、公证及后续验证 | 先读 main 与 signable_files；需要真实凭据并会修改应用和调用外部公证服务 |
| [test_ci_text_encoding.py](test_ci_text_encoding.py) | 回归检查 Windows 默认编码下的仓库文本读取 | 模拟 Windows-1252，运行架构扫描和中文文档索引生成、校验往返 |
| [test_build_identity.py](test_build_identity.py) | 回归检查导出身份与文件字节一致性 | 先读 BuildIdentityTests；通过 unittest 运行，不需要实际发布应用 |
| [test_laya_server.py](test_laya_server.py) | 验证 Laya 桥接的协议压缩与候选选择 | 先读 LayaBridgeTests；不加载模型权重的契约测试 |
| [test_verify_release.py](test_verify_release.py) | 验证发布门禁拒绝失败或不完整的基准输出 | 先读 BenchmarkCompletionTests；通过 unittest 检查门禁，而非执行发布 |
| [verify_architecture.py](verify_architecture.py) | 通过静态文本规则快速检查层边界 | 先读目录规则，再运行 Roslyn ArchitectureChecks；该脚本不能替代符号级检查 |
| [verify_asset_inventory.py](verify_asset_inventory.py) | 检查保留素材清单与来源记录是否完整 | 先读参数与清单字段规则；文件存在不等于已经获得权利或完成视觉验收 |
| [build_preview_trailer.py](build_preview_trailer.py) | 从本机原生超级武器连续画面和项目现有素材剪辑 45 秒预告，并编排原创配乐与战斗音效 | 先按 [镜头来源](../marketing/trailer/README.md) 抓取；需要 ffmpeg 和 Pillow，只写 `.build-cache/` 与 `dist/` |
| [verify_docs.py](verify_docs.py) | 检查文档中的工具路径与参数，并维护参数索引 | 先读 source_flags、flag_descriptions 与 main；普通模式只读，写索引模式更新生成文档 |
| [verify_environment_assets.py](verify_environment_assets.py) | 检查环境图集安全性与材质连续性 | 先读资源路径与断言；输入是保留的源素材，不修改图像 |
| [verify_locale.py](verify_locale.py) | 检查翻译表、文本调用与字体覆盖 | 先读 collect 和字形检测；修改文案后运行，字形检查需要额外字体依赖 |
| [verify_macos_archive.py](verify_macos_archive.py) | 在构建目录之外验证 macOS 归档 | 先读参数和 run_game；会解压并实际启动应用，需要适用的 macOS 环境 |
| [verify_map_previews.py](verify_map_previews.py) | 核对地图预览与生成时源码摘要 | 先读 digest 和记录分支；通常只读，记录模式仅在重新生成预览后使用 |
| [verify_release.py](verify_release.py) | 按顺序执行本地发布门禁并汇总状态 | 先读 gate 和 main；会构建并运行审计，不能代替无法在本机执行的平台验收 |
| [verify_sprite_assets.py](verify_sprite_assets.py) | 只读检查建筑源图像的尺寸与透明度 | 先读 inspect 再读 main；需要 Pillow，失败应修复源素材后重新导入 |
| [verify_tank_atlases.py](verify_tank_atlases.py) | 只读检查载具分层图集的布局与元数据 | 先读目录扫描和图集断言；素材或帧契约变化后运行 |
| [verify_windows_archive.py](verify_windows_archive.py) | 在导出目录外核对 Windows 归档字节 | 先读参数和解压验证；不会运行 Windows 二进制 |
| [visual_contact_sheet.py](visual_contact_sheet.py) | 从实际运行时素材生成审阅联系表 | 先读输入列表和输出路径；需要图像依赖，只生成审阅文件 |
| [visual_coverage.py](visual_coverage.py) | 按现代兵种目录盘点实际美术覆盖 | 先读目录解析与输出清单；来源存在和人工审阅通过是独立状态 |

## 平台脚本与配置

| 文件 | 用途与边界 |
| --- | --- |
| [run_macos_audit.command](run_macos_audit.command) | 启动原生审计；按参数选择场景，保留输出日志。 |
| [verify_windows_runtime.ps1](verify_windows_runtime.ps1) | 随解压后的 Windows 包运行生产版启动/退出烟雾测试；`-Diagnostics` 仅用于带诊断代码的导出。 |
| [encode_godot_movie.swift](encode_godot_movie.swift) | 把 Godot AVI 指定帧编码为 MP4；输出同名文件会被替换。 |
| [根启动入口](../run) / [macOS 启动器](../run-macos.command) | 构建、导入、启动；Godot 路径可通过 RS_GODOT 覆盖。 |
| [Laya 启动器](../run-laya-macos.command) | 启动本地模型桥接，先完成模型环境准备。 |
| [macOS 导出](../export-macos.command) / [Windows 导出](../export-windows.command) | 使用根 export_presets.cfg；生成 dist 内容并检查模板和构建身份。 |

## 验证工具改动

```sh
python3 -m unittest discover -s tools -p 'test_*.py'
python3 tools/verify_architecture.py
python3 tools/verify_docs.py
```

工具注释应说明输入、输出、依赖、失败条件和是否写入文件或连接服务。输出报告不是验收的替代品：基准需要完整结果和一致环境，静态资源检查不能证明运行画面，归档字节检查不能证明目标平台可运行。
