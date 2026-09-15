# Signal Front — 当前多阵营本地试玩包

应用：`dist/Signal Front.app`。压缩包：`dist/Signal Front-macOS-local.zip`。本地签名测试包，完整方案与公开发布验收仍未完成。

## 当前内容

三阵营、2–6 方自由混战/联盟配置、电脑互打、自适应布局和连锁建造范围；玩家 `/money` 与 `/fast`；F1 单位图鉴；三方部分建筑及坦克、火炮、主力无人机、维修车和采矿车图集；采矿/交付反馈、迷雾及小地图绘制优化。完整美术、动画和对局平衡仍在实施。

## 构建身份

- 打包时间 UTC：`2026-09-14T13:41:29.305863+00:00`。
- 基础提交：`31fe580f5b75d76819ac1007e4cc0d54d3ab95db`，包含工作区改动。
- 源码快照 SHA-256：`52e4cb2303a7835bb8e0cfbb2c045e363196e8db7b7643dcfa1931fe7da3d5ed`。
- ZIP SHA-256：`b8b0353c54965c792fee4c4da4b1d8d1cbb75438bfcabe88e749a944c44a5ea3`。
- 应用文件哈希：`dist/BUILD.json`。

## 已验证

项目导出、自检、签名及身份封存通过。最新 ZIP 独立解压、系统 PATH/无外部 .NET 环境下：2279 自检、界面相机、916 条中文零缺失、原有超级武器/空战/音频专项、22 个训练场景、海军训练、原生转向和地图预览通过。详见 [本包证据](playtests/latest-local-package/README.md)。

## 仍待验收

完整阵营平衡、全量美术与机械动画、实际玩家手测、当前完整长测与自然局性能仍未完成。签名是本地 ad-hoc；Developer ID、加固运行时、公证及 Gatekeeper 公开分发门槛未通过。Intel 实机、干净机器及 Windows 尚未验收，当前不支持真人联网。

[手测清单](PARTICIPANT_MANUAL_PLAYTEST.md) · [完整视觉与阵营方案](VISUAL_AND_THREE_FACTION_PLAN.md)

## 包后源码更新

源码已补齐 33 场三阵营通用训练验证，并修复主菜单共鸣摘要与语言切换；本页所列 ZIP 尚未包含这些后续修改，归档脚本的新三阵营门槛需在下次打包时复验。
