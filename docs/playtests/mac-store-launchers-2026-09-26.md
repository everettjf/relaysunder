# macOS 沙盒与跨平台启动器验证 · 2026-09-26

基线：main `05ff5d0`；验证对象为 `codex/cross-platform-launch-mac-store` 本次未提交改动。环境为 Apple Silicon Mac、Godot 4.7.2 .NET、.NET 8 目标框架。临时详细日志位于 `/tmp/store-*.log`，不作为可移植仓库附件。

## 实际完成

- `./run-macos.command --windowed --resolution 1440x900 --quit-after 30`：构建、导入和 Metal 原生游戏启动成功，退出码 0。
- Debug 构建无警告、无错误；Godot 完整自检退出码 0，`TESTS_OK 5900`。
- 文本架构检查及 Roslyn Debug/生产双配置检查通过；文档及 314 项参数索引检查通过。
- Python 工具测试 23 项，22 项通过，PowerShell 帮助测试因本机没有 PowerShell 跳过。
- 本地化表检查通过（1261 项，待翻译 0）；缺少 fontTools，未执行字形覆盖检查。
- `./export-mac-app-store.command --diagnostics` 生成本地 ad-hoc 签名沙盒包，实际执行 `--mac-store-audit`：容器路径、禁止未授权目录写入、AI 取消/允许/更换目的地、地图备份恢复均通过。
- `--store-file-panel` 通过真实 macOS 原生保存面板接收到外部目标授权，保存及后续再次保存成功，输出 `MAC_STORE_FILE_PANEL_OK`。此记录确认面板回调结果，不声称自动化工具完成了面板点击。
- `--store-network-probe` 对临时 localhost HTTP 模型夹具完成模型列表及地图生成请求，验证 24 格水域结果；输出 `MAC_STORE_AUDIT_OK`。夹具服务测试后关闭。未连接真实 Ollama 或付费服务。
- 最终默认导出为排除诊断代码的生产候选 `.app`，包含许可文件。实际代码签名与 8 项权限检查通过，包括 sandbox、出站网络、用户选中文件读写、禁止监听网络和调试权限。
- 最终生产候选原生启动并显示主菜单，限时运行退出码 0。新增隐私说明对话框的最终人工点击验收尚未完成，不能把主菜单截图视为该对话框验收。

## 验证边界与上架前置条件

- Windows 启动器已添加 Windows CI 实际启动检查；本次本机无法执行 Windows 原生测试，CI 结果需单独查阅。
- 本地 ad-hoc 沙盒验证不等于 Mac App Store 签名包或 App Review 通过。正式签名路径需要注册 Bundle ID、Team ID、应用/安装器证书和 provisioning profile；本次未使用这些账户材料，未签发商店包、未上传、未公证。
- 仓库基线存在 `MAP_PREVIEWS_STALE` 发布素材门禁，正式 `--store` 导出会先验证该门禁；仍需更新预览并补齐商店截图、公开隐私政策/支持网址及 App Store Connect 信息。
- 本地 ad-hoc .NET 测试需要关闭 library validation；正式商店配置保留 library validation。正式证书下的运行仍需重新验证。

复现命令及商店配置见 [Mac App Store 指南](../MAC_APP_STORE.md)。
