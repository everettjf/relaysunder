# 当前本地测试包 v2

后续已由 [v3](local-review-v3-2026-09-26.md) 替代；以下保留 v2 当时的构建与验证记录。

2026-09-26，替代本轮任务先前的本地评审 ZIP。包含楼体高度分档、街区通道与斑马线、驻军外观和战斗、雨景/夜景及军用单位光照，以及 AI 机动兵力再分配、安全撤离和动态路径修复。仍为未发布的诊断候选包。

## 可试玩产物

- ZIP：`.build-cache/Orbiraze-local-review-20260926-v2.zip`，240,736,447 字节，约 230 MiB。
- SHA-256：`a8c0b91dd36bfce852fb537a2b531585636616e0e095286fd5056e987dab48c0`；同名 `.sha256` 文件可独立核对。
- 包含 `Orbiraze.app`、中文使用说明、PLAYER_GUIDE、源码构建说明、BUILD.json、许可文件与可选 Laya 启动器。源输入摘要、应用字节摘要和已验收范围记录在 BUILD.json；[精简证据](local-review-v2-2026-09-26.json)不复制完整清单。

## 构建与身份

复制当前工作区的 1,679 个源码/资源文件到独立的 `.build-cache/unsigned-review-project-v2`，未修改工作区原导出预设或旧候选包。使用 Godot 4.7.2 .NET、ExportRelease、EnableDiagnostics=true，导出前后原文件和暂存副本逐项 SHA-256 一致。

导出预设明确关闭签名与公证。只读 codesign 检查显示仍是 Godot 模板的嵌入签名，Info.plist 未绑定、无封装资源；不能称为本游戏已完成签名或分发验收。Apple Silicon 与 Intel 二进制及 .NET 8.0.31 运行时均已包含，运行时声明按实际版本复制。本轮只执行 Apple Silicon。

## 从导出程序取得的验证

所有程序测试的工作目录均为 `/private/tmp`，不指定源码工程路径。没有把源码构建的测试通过数冒充包内结果。

| 项目 | 实际结果 |
| --- | --- |
| 导入 / 导出 | 退出 0，日志无引擎错误或警告 |
| 包内自检 | 退出 0，TESTS_OK 5008 |
| 包内语言检查 | 退出 0，1139 翻译键、183 绑定控件、六页双语手册与字形检查通过 |
| 包内夜景 | 退出 0，36 张截图；三张沿海图、三阵营六类单位、两档缩放、办公楼点击/窗口与侦察记忆检查通过 |
| 包内雨景 | 退出 0，15 张截图；雨滴边界、湿路、减少动态、未知区域、点击/哈希与双语设置检查通过 |
| ZIP 完整性 | testzip 无损坏条目，说明和两架构运行时许可存在 |
| 解压程序 | 放到 `/private/tmp/ra7-review-v2-20260926`；378 个文件/符号链接的内容及权限与包内 BUILD.json 一致 |
| 正常退出 | 解压程序 `--quit-flow-audit` 退出 0，QUIT_CONFIRM_SENT；无 ERROR、WARNING、ObjectDB、Exception 或 FAILED；退出后应用内容摘要仍一致 |

实际查看了包内生成的[夜景城市](package-v2-night-2026-09-26.png)和[中文设置](package-v2-settings-2026-09-26.png)。夜景、雨景默认关闭且互斥；设置与支持地图见包内说明。

日志为 `.build-cache/review-v2-{import,export,self-test,locale,night,rain,signature,extracted-quit}.log`。截图保存在 `review-v2-night-captures` 和 `review-v2-rain-captures`。没有重复已知会产生资源释放警告的强制早退探针。

## 仍未完成

Finder/Gatekeeper、Intel 与其他机器、此包的前台帧率及物理输入、最终美术音频和多样本平衡尚未验收。长局仍有其他车辆拥堵候选，见[长局轨迹](office-long-paths-2026-09-26.md)。没有签名、公证、上传或公开发布；本测试包就绪不代表完整优化计划已经完成。
