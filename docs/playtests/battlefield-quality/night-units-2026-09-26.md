# 夜景军用单位光照补齐

2026-09-26，当前工作区增量。沿用默认关闭的夜景设置，不增加旧版本兼容分支。

矿车、维修单位、火炮分层图集、Hornet 飞行器图集及程序绘制炮塔接入已有夜景单位光照。矿石货物和旋翼同步处理；玩家标记、维修特效、血条及炮击预警保持原有颜色。炮塔图鉴使用原有静态绘制入口，不受战场夜景偏好影响。地图预览来源列表补充上述专用渲染文件。

## 实际验证

- 原生 `--camera-render-audit --night-weather-render` 退出 0，36 张截图；日志无 ERROR、WARNING、Exception 或 FAILED。新增三阵营 × 六类单位（坦克、矿车、维修单位、火炮、Hornet、炮塔）× 两档缩放的白天/夜间对照，世界哈希、单位点击与 INCOMING 预警检查通过。
- 原有三张沿海地图、未知区域灯光、办公楼侦察记忆和窗口发射位置检查同时通过。日志：`.build-cache/night-units-render.log`。
- 已查看三个阵营的近景夜间截图，以及 Bastion 对应白天和远景夜间截图；单位轮廓、玩家标记和红色预警可辨。
- Debug 构建零错误、一条 NU1900；ExportRelease / EnableDiagnostics=false 构建零错误、10 条警告（一条 NU1900、九条既有 CS0649）。日志为 `night-units-build.log`、`night-units-production.log`。
- 原生重新生成 138 张地图预览并完成导入、来源摘要记录与素材清单更新。

## 对照画面与范围

[Bastion 白天](night-units-Bastion-1.50-day-2026-09-26.png)、[Bastion 夜间](night-units-Bastion-1.50-night-2026-09-26.png)、[远景夜间](night-units-Bastion-0.85-night-2026-09-26.png)、[Veil 夜间](night-units-Veil-1.50-night-2026-09-26.png)、[Resonance 夜间](night-units-Resonance-1.50-night-2026-09-26.png)。

这是固定状态渲染夹具，并非自然交战、全兵种识别或系统鼠标操作验收；夹具保留原有基地，其阵营不用于上述单位对照。未取得本轮前台性能证据。夜景仍默认关闭，旧本地测试 ZIP 尚不包含这些修改。
