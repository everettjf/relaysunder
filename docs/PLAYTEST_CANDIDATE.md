# Orbiraze · 诸星裂境 — 当前 macOS 本地试玩包

应用：`dist/Orbiraze.app`。压缩包：`dist/Orbiraze-macOS-local.zip`。这是本地 ad-hoc 签名测试包，尚未公证或公开发布。

## 当前内容

三阵营与 2–6 方自定义对战已接入。每席位可选人（全局最多一位，也可无人）、Jev、Laya 或规则（普通、困难、残酷）；新配置默认「人 + 规则（普通）」。可按地图号码选择出生位置、设置联盟或纯 AI 观战。Jev 需 API key，Laya 需本地服务。操作见[自定义对战说明](CUSTOM_BATTLE_CONTROLLERS.md)。

## 构建身份

- 打包时间 UTC：`2026-09-25T05:03:53.788673+00:00`。
- 导出时基础提交：`1da8c70c2f3ba4cd4ce84b2ef78cd6b3517cfab6`，加上当时未提交的本次实现；随后实现提交为 `806526a`。包内 `BUILD.json` 如实记录 `dirty: true`，不能只用提交号代表包的源码快照。
- 导出时源码快照 SHA-256：`cb525a250e94de7a7ba1c1226652bac790bae425a1fc7c3f0fb7fd8509e80cc8`。
- ZIP SHA-256：`9f3b97827cad1cf37f15fcdd79ff8c64f12171034e685bbb0edd6f259e6d8be6`。
- 应用文件哈希见本地 `dist/BUILD.json`。

## 已验证

最终导出在包内通过 `TESTS_OK 2739`；独立解压 ZIP 后通过 `ARCHIVE_OK`，包括中文界面（1048 条翻译、148 个绑定控件）、音频、启动退出、39 组训练场景、海军训练、超级武器与空战审计。源码原生 `--participant-lobby-audit` 通过六席位、双语、出生位置交换、纯 AI 观战、模型重赛和玩家淘汰后观战等脚本流程；素材清单与 39 张地图预览校验通过。

## 尚需验收

真实 Jev 付费调用及真实 Laya 服务的对局尚未在本次实现上运行；伪造回复测试只证明席位隔离和命令流程。仍需真实玩家操作、不同窗口尺寸与长局性能、平衡、另一台干净 Mac 和 Intel 实机验证。公开发布还需签名、公证及相应发行门槛；当前不支持真人联网。

[手测清单](PARTICIPANT_MANUAL_PLAYTEST.md) · [发布验收清单](PARTICIPANT_RELEASE_CHECKLIST.md) · [旧双人包记录](playtests/previous-two-participant-package-record.md)
