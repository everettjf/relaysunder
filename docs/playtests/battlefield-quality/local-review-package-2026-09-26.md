# 本地 macOS 候选应用与归档 — 2026-09-26

已从隔离源码副本导出当前游戏的诊断候选应用，并从 `/private/tmp` 启动，避免当前源码目录参与资源加载。包含高楼/驻军、空间选敌和新中英文手册。工作区原导出配置和已有 `dist` 应用没有被替换。

## 构建身份与产物

- 输入复制到 `.build-cache/unsigned-review-project`；1679 个源文件/资源逐文件记录 SHA-256，导出后与原工作区再次比较，无变化。
- 隔离预设从 macOS Local Test 派生，仅调整模板/输出路径并设置 `codesign/codesign=0`；公证仍关闭。`EnableDiagnostics=true`，实际执行 ExportRelease 导出，包含诊断入口。
- Apple Silicon 与 Intel 二进制及两份 .NET 8.0.31 运行时均在包内；本轮只运行 Apple Silicon。
- 应用：`.build-cache/Orbiraze-local-review-20260926/Orbiraze.app`。
- ZIP：`.build-cache/Orbiraze-local-review-20260926.zip`，约 230 MiB；SHA256SUMS 同目录。包含当前游玩说明、构建说明、源输入与应用文件摘要、素材/运行时许可及可选 Laya 启动器。
- 当前工具链完整清单见包内 BUILD.json；精简身份与结果见[汇总 JSON](local-review-package-2026-09-26.json)。

没有执行新应用签名、公证或上传。模板可执行文件仍带 Godot 原始嵌入签名；只读 codesign 输出显示 Info.plist 未绑定、无封装资源，因此不能声称本游戏应用已签名或通过分发检查。“unsigned-review”是本次关闭签名步骤的临时文件名，不表示删除了上游模板签名。

## 实际验证

以下均是导出后应用的结果，不借用源码运行的通过记录：

| 检查 | 结果 |
| --- | --- |
| 导入与双架构导出 | 退出 0，导出日志无 ERROR |
| 包内 `--self-test` | 退出 0，TESTS_OK 4984 |
| 包内 `--locale-audit` | 退出 0，1135 翻译键、181 绑定控件、六页手册双语恢复与字形检查通过 |
| 包内 `--camera-render-audit --building-state-render` | 退出 0；施工/工作/损坏及驻军窗火、记忆、命令、攻楼、坍塌等状态检查通过 |
| ZIP 完整性 | testzip 无损坏条目，所需说明和许可文件存在 |
| 解压后应用身份 | 378 个文件/符号链接与测试过的应用逐项相同 |
| 解压后正常确认退出 | `--quit-flow-audit` 退出 0，QUIT_CONFIRM_SENT；无 ERROR、ObjectDB 或音频保留警告 |

实际查看候选包输出的重伤驻军楼和中文选楼截图，楼体、容量与撤离控件正常出现。截图来自引擎视口，Mac 当时锁屏；不是系统输入或前台性能验收。

额外探针 `--headless --quit-after 5` 成功启动并退出 0，但报告 4 个 ObjectDB 实例未释放。强制早退没有通过无警告验收；随后检查正常退出路径无警告，不能据此抹去前者。Finder 启动、Gatekeeper、公证、Intel、其他机器、触控板和最终美术/音频均未在本轮验证。

日志 `.build-cache/unsigned-review-{import,export,self-test,locale,render,extracted-startup,extracted-quit}.log`；截图 `.build-cache/unsigned-review-captures/`。并行的后台耐久测试仍使用其启动时程序集，不将本轮导出和截图期间的帧耗时当作性能对照。
