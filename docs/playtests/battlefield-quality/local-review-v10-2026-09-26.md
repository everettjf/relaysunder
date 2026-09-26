# 本地测试包 v10

2026-09-26。本地开发测试包，不是公开发布。

产物：`.build-cache/Orbiraze-local-review-20260926-v10.zip`，243056884 字节。
SHA256：`017ba37820f6ebdca4901363f268c77d53313c50cbb0285b2952ce572cd03753`。

本批改动：窗口模式使用当前屏幕可用区域的 95%，保持正常全屏启动；避免建楼刷新舰队时为合法整数水格扫描全海域；电脑建造和船厂规划只检查当前建造范围；诊断增加热点分段计时，修复临时弹窗释放。

## 独立包验证

- 在源码目录外运行，包内自检 TESTS_OK 5754。
- 原生 UI_LAYOUT_OK、DISPLAY_TRANSITION_OK、RESIZE_LAYOUT_OK；五种尺寸、侧栏控件与命令坐标通过。
- 双语 LOCALE_AUDIT_OK，1139 翻译键、183 绑定。
- 三个审计进程均退出 0；日志无 ERROR:/WARNING:/Exception/FAILED。
- ZIP CRC 通过；解压后 378 个应用文件、链接与模式吻合 BUILD.json；包含两种架构的 .NET 8.0.31 运行时及声明。
- 解压应用正常打开主菜单，并实际按 F11 切换到放大窗口。检查后 378 条应用身份仍一致。[实机窗口截图](window-v10-2026-09-26.png)。
- 1679 个导出输入对照源目录与隔离导出目录一致。707 个 Assets 输入与 v9 相同；没有在此包上重复进行全部美术截图验收。

配置为 ExportRelease、EnableDiagnostics=true；Apple Silicon 执行通过，Intel 仅导出。没有新增签名、公证或公开发布，未在其他机器或 Finder/Gatekeeper 验收。v9 ZIP 保留不变。

局部逻辑优化不等于完整画面、物理输入、音频、平衡和稳定 60 FPS 验收。详见[舰船目标刷新修复](sea-approach-2026-09-26.md)与[船厂规划长局复测](shipyard-planning-2026-09-26.md)。修复后 240 秒源码复测退出 0，但并行负载与焦点切换使它不适合作为隔离帧率基准。
