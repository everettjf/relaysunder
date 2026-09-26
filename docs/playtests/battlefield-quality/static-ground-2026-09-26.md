# 建筑落地锚点修复 · 2026-09-26

上轮图册中 PhotonArray、Aegis 的模型与地面阴影分离。原因是 Blender 静态图片按透明边缘裁切，却继续使用旧程序绘制矩形的原点；两者没有相同的地面位置。

## 修改

- 静态生成器保留模型地面原点在裁切后图片中的 `groundPivot`，采用 PNG 向下的 Y 坐标。
- 重新生成 14 个静态阵营变体：三阵营 Aegis、Sentinel、PhotonArray、Shipyard，加 Veil ChronoChamber 和 Bastion FieldEmitter。源帧 320×320、48 samples，按原游戏矩形比例裁切。
- 游戏加载锚点并用于 `BuildingSprite`，因此实际绘制、建造渐显、摆放预览和图片点击判定共享矩形。图集建筑不再沿用旧程序式 Aegis/Sentinel/Shipyard 点击轮廓。
- 地图预览指纹新增静态 sprite JSON，锚点变化也会令旧预览失效。

## 实际验证

原生 Debug，1280×800，非性能测试。完整兵种图册 152 张截图、1824 姿态复跑成功；新增静态建筑子集 48 张截图、448 姿态，14 变体在两档缩放下逐网格检查不透明像素可以点选，28 组全部通过。两次退出码均为 0，未见引擎错误、警告或异常。

实际查看全部六类静态建筑的 2.0 倍代表截图。悬空间隔已消除，脚座与接触阴影对齐。编译 0 错误、1 条离线 NuGet 漏洞源警告；架构、参数索引及 diff 检查通过。138 张地图预览重新原生捕获，随后导入、记录指纹并核对素材清单。

复现：`--camera-render-audit --faction-roster-render --static-building-render`。完整日志、图册在 `.build-cache/static-building-native.log` 和 `.build-cache/static-building-captures/`；完整兵种复跑为 `.build-cache/static-ground-native.log`。

这证明模型落地与图片轮廓点选修正，不证明武器发射原点、所有状态覆盖层、真实鼠标、性能或全局画质完成。静态建筑图片不会随诊断 Facing 旋转；船厂在统一陆地陈列坐标，仅检验图片位置。v3 应用包尚未包含本修复。

![光子设施修正后](static-ground-photonarray-2026-09-26.png)

![反导设施修正后](static-ground-aegis-2026-09-26.png)
