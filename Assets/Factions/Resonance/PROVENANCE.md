# 共鸣基地样板 v1

使用内置 image_gen 生成；提示词见 command-core-v1.prompt.txt。生成结果原样复制，保留 RGBA 透明通道，无裁切或重绘。原始尺寸 1254×1254；导入启用 mipmap 和透明边缘修复。

此资产是原创环形指挥基地样板，不是既有游戏资产。当前接入共鸣基地绘制、施工轮廓与透明度命中测试。正常/近景画面和采样透明命中已验证，见 docs/playtests/three-faction-buildings/。完整玩家颜色识别、实际鼠标选择和整帧性能仍待验收；全部兵种换装尚未完成。

## Vehicle factory v1

Generated with the built-in imagegen tool; original retained at `/Users/eevv/.codex/generated_images/01a09bb0-61d9-7643-a2f3-68a7b05e17bc/exec-e23655d2-a59d-48f3-82f0-7a8273d4358f.png`. Prompt: `vehicle-factory-v1.prompt.txt`. Original RGBA copied unchanged. Engine import: 512 maximum dimension, mipmaps, alpha border fix. Native normal/near comparison and sampled alpha picking verified; see docs/playtests/three-faction-buildings/results.json. Performance and full mouse selection remain pending.

Both core and factory import at maximum 512 px with mipmaps; full 1254 px RGBA originals remain unchanged in the repository.

## signal-spire-v1

Generated with built-in imagegen. Original: `/Users/eevv/.codex/generated_images/01a09bb0-61d9-7643-a2f3-68a7b05e17bc/exec-b2dc09b4-3d56-48e5-a7e1-127a0d27f084.png`; prompt: `signal-spire-v1.prompt.txt`. RGBA copied unchanged, engine import limited to 512 px with mipmaps and alpha-border fix. Native normal/near and powered-ready captures inspected; sampled alpha picking passed. See docs/playtests/three-faction-buildings/lineup-results.json. Full animation, interaction and performance acceptance pending.

## Colorful overhaul alpha cleanup (2026-09-20)

The selected colorful building replacements now use user-authorized alpha-only cleanup; earlier statements about unchanged generated PNGs describe the historical versions. RGB channels remain identical to their selected generated candidates. Source/output hashes, cleanup thresholds and reviewed interior-hole seeds are recorded in `docs/playtests/colorful-overhaul/alpha-cleanup.json`; authorization in `alpha-cleanup-authorization.md`. The full generation prompts for industrial/specialist buildings remain in the corresponding `industrial-prompts.json` and `superweapon-prompts.json`. Native picking and whole-scene review follow integration.
