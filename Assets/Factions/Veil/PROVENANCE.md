# 帷幕基地样板 v1

使用内置 image_gen 生成，提示词见 command-core-v1.prompt.txt。原样复制透明 PNG，无裁切或重绘。采用紧凑模块和倾斜装甲翼楼，非现有游戏资产。启用 mipmap 与透明边缘修复；当前为待验收样板。

## Vehicle factory v1

Generated with the built-in imagegen tool; original retained at `/Users/eevv/.codex/generated_images/01a09bb0-61d9-7643-a2f3-68a7b05e17bc/exec-94f607ba-5329-4a25-a5cd-96e4f5632a24.png`. Prompt: `vehicle-factory-v1.prompt.txt`. Original RGBA copied unchanged. Engine import: 512 maximum dimension, mipmaps, alpha border fix. Native normal/near comparison and sampled alpha picking verified; see docs/playtests/three-faction-buildings/results.json. Performance and full mouse selection remain pending.

Both core and factory import at maximum 512 px with mipmaps; full 1254 px RGBA originals remain unchanged in the repository.

## missile-silo-v1

Generated with built-in imagegen. Original: `/Users/eevv/.codex/generated_images/01a09bb0-61d9-7643-a2f3-68a7b05e17bc/exec-ab6562b2-f5ce-4a64-bfdf-9feb6411cbcf.png`; prompt: `missile-silo-v1.prompt.txt`. RGBA copied unchanged, engine import limited to 512 px with mipmaps and alpha-border fix. Native normal/near and powered-ready captures inspected; sampled alpha picking passed. See docs/playtests/three-faction-buildings/lineup-results.json. Full animation, interaction and performance acceptance pending.

## Colorful overhaul alpha cleanup (2026-09-20)

The selected colorful building replacements now use user-authorized alpha-only cleanup; earlier statements about unchanged generated PNGs describe the historical versions. RGB channels remain identical to their selected generated candidates. Source/output hashes, cleanup thresholds and reviewed interior-hole seeds are recorded in `docs/playtests/colorful-overhaul/alpha-cleanup.json`; authorization in `alpha-cleanup-authorization.md`. The full generation prompts for industrial/specialist buildings remain in the corresponding `industrial-prompts.json` and `superweapon-prompts.json`. Native picking and whole-scene review follow integration.
