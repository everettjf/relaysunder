# 最新三阵营 macOS 独立包验证

使用 macOS Local Test 预设导出 `/private/tmp/ra7-repair-export-check/Signal Front.app`，约 371 MiB，本地 ad-hoc 签名，`codesign --verify --deep --strict` 返回 0。未替换 dist，也未签名公证或上传。应用、PCK 和 DLL 哈希保留于 hashes.json；本记录不声称完成正式包的 build_identity 源快照封存流程。

直接从 `/private/tmp/ra7-repair-export-check` 工作目录运行包内 `Contents/MacOS/RA7 · Signal Front`，未传项目路径：

- `--headless -- --faction-art-load-audit`：九建筑及坦克/飞机/火炮/维修车各三套图集加载通过。
- `--headless -- --self-test`：2279 项通过。
- `-- --faction-aircraft-audit --capture-dir=/private/tmp/ra7-repair-export-check/captures`：实际飞机交战、维修链接和移动维修、三方工作反馈通过；442368 空军与 55296 维修图集透明命中检查通过。

已查看独立包截图 captures/repair-activity-0.png，确认三方维修车和工作反馈显示。测试进程全部退出 0。资源和代码已进入包内，但此检查不能证明全部美术质量、平衡、20 分钟性能、干净机器、Intel 硬件或 Windows 行为，完整目标仍在实施。
