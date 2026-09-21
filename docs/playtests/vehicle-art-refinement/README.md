# 坦克与主力飞机美术细化

2026-09-20。更新三阵营 Tank 与 Hornet 的六份可编辑 Blender 源模型、九张运行时图集及其资源清单。没有改变战斗代码。

## 视觉变化

- 壁垒：加宽重型炮塔、分层侧颊与反应装甲、烟幕筒、排气和散热结构；飞机增加涵道定子、护架、发动机喷口和座舱框。
- 帷幕：收窄为楔形炮塔，增加精密观瞄与流线侧裙；飞机增加翼面嵌板、发动机进气口、倾斜双尾翼与座舱框。
- 共鸣：悬浮舱增加机械冠盖和环形结构，炮塔增加径向护甲与光学核心；飞机增加分段环形护甲、导体和内嵌传感器。
- 六套资源增加深色陶瓷嵌板、缎面边条、耐热铜色机械件与烘焙凹槽阴影。Cycles 采样由 24 增至 48。

[同朝向前后对比](comparison.png) 上方为同倍率放大，下方为各自的逻辑帧尺寸。坦克按相同枢轴合成底盘和炮塔；该图不包含游戏中的玩家色、动态附件和地面阴影。BEFORE 为修改前本地资源的备份，AFTER 为本次实际运行时 PNG，不是概念图。

## 资源和运行成本

坦克仍为 16 朝向、底盘/炮塔两层，飞机仍为 32 朝向、单层，帧均为 192 像素；逻辑尺寸分别为 96 和 100。帧数、图集尺寸、纹理格式、枢轴与运行时绘制路径没有变化。细节在离线阶段烘焙，不增加运行时模型面数或绘制层数。这不等于实测帧耗时结论；本轮没有进行性能基准或全兵种美术验收，也未更新 dist 发布包。

## 重现与验证

按 [离线生成流程](../../../Assets/Factions/TANK_ATLAS_PIPELINE.md) 对三阵营分别使用 `--samples 48` 生成 Tank 和 Hornet，然后导入 Godot。

```
python3 tools/verify_tank_atlases.py
python3 tools/verify_tank_atlases.py --unit Hornet
python3 tools/verify_asset_inventory.py
./run -- --faction-tank-audit --capture-dir=docs/playtests/vehicle-art-refinement
./run -- --faction-aircraft-audit --capture-dir=docs/playtests/vehicle-art-refinement
```

- `atlas-checks.log`：192 帧完整、朝向不同、具有实体像素及透明留白；80 项资源清单哈希通过。
- 编译通过；有仓库原有 C# 警告和 NuGet 漏洞数据源网络警告，无编译错误。
- `tank-native.log`：原生 Metal 3840×2160，通过三阵营 16 朝向、分层炮塔与渲染不改变模拟状态验证。检查了近景、独立炮塔朝向及开火截图。
- `aircraft-native.log`：原生 Metal 3840×2160，三阵营 32 朝向、442368 次透明度点击采样、336 个其他载具绘制检查通过；三方飞机实际移动、射击地面目标并被防空击落，450 次存档/渲染哈希一致。检查了飞机近景和与建筑同镜头的普通/近景截图。

截图沿用仓库规则作为本地诊断产物，不纳入版本控制；文字与日志保留。
