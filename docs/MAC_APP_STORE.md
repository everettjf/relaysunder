# Mac App Store 适配与候选导出

普通版本使用 `./run`（macOS）或双击 `run.cmd`（Windows）。商店渠道有独立的 `mac_app_store` 导出 feature：普通对局保持离线；地图编辑器仍支持可选 Ollama / OpenAI-compatible，战斗 AI 保留可选 Jev。需要额外 Python/MLX 运行环境的 Laya 在商店版隐藏，旧席位配置按现有平台规则回退；历史回放内容不改写。

## 已实现的沙盒行为

- 应用只申请沙盒、出站网络和用户选择文件读写权限，不申请网络监听或整个 Downloads/Desktop 权限。Godot .NET 所需 JIT 权限随导出生成；正式签名保留 library validation，本地 ad-hoc 测试候选因运行时签名使用例外。
- 设置、草稿、存档与回放使用 Godot `user://` 容器目录。商店版不自动迁移容器外旧数据，不读取 `~/.zshrc` 或环境中的战斗密钥。
- 地图保存/打开与回放导出使用 macOS 原生文件面板。用户选中的地图备份位于容器 `maps/file-backups`；不会要求创建容器外相邻 `.tmp/.bak`。外部文件先完整编码再覆盖，容器备份可恢复中断写入；这一授权文件保存流程不宣称具有同目录原子替换保证。容器内自动恢复草稿仍使用原子替换。
- 商店版首次发送地图提示词/布局或战斗观察前说明服务目的地并取得会话授权；更换目的地重新征求许可，取消不发请求。普通离线玩法不需要密钥或授权。高级设置的“隐私与 AI”提供应用内数据说明。
- 不启动外部本地模型进程，不为单人 Jev 模式开放开发 HTTP 控制端口。重新连接或恢复对局也经过授权入口，并复核当前世界。

## 本机沙盒候选

需要 Godot **4.7.2 .NET**、.NET SDK 8+、Python 3、Xcode 命令行工具以及官方 macOS 导出模板。模板缓存为 `.build-cache/macos.zip`；首次可用现有 `export-macos.command <官方 export_templates.tpz>` 提取。还需已还原的 `osx-arm64` / `osx-x64` .NET 8 运行时包，以嵌入许可声明。

```sh
./export-mac-app-store.command
python3 tools/verify_macos_store.py
```

默认导出 `dist/mac-app-store/RelaySunder.app`，使用独立 `local.rs.relaysunder.storetest` 标识、App Sandbox 和 ad-hoc 测试签名，排除诊断代码。此包不能提交商店。脚本复制最小源码工程到临时目录并在那里注入导出设置，保留原工程配置；导出日志和源码身份记录在输出目录。许可声明嵌入 `Licenses` 资源。

本地审计才使用 `--diagnostics`：包含 `--mac-store-audit` 容器写入、容器外拒绝、备份恢复、渠道功能和 AI 授权检查；`--store-file-panel` 在此审计中打开真实原生保存面板，选择一个测试文件后验证保存和再次覆盖；`--store-network-probe` 连接 **127.0.0.1:18379** 的测试服务验证出站网络（`/api/tags` 返回 audit 模型，`/api/chat` 返回两个 3×4 对称水域编辑操作），不使用真实密钥。这些参数不包含在默认生产导出中。

```sh
./export-mac-app-store.command --diagnostics
./dist/mac-app-store/RelaySunder.app/Contents/MacOS/RelaySunder -- --mac-store-audit
./dist/mac-app-store/RelaySunder.app/Contents/MacOS/RelaySunder -- --mac-store-audit --store-file-panel
```

## 正式候选包

证书与 provisioning profile 由 Apple Developer / App Store Connect 账号提供。不能用本地测试标识代替已注册 App ID。参数 `--store` 启用正式 pkg 导出；`--bundle-id`、`--team-id`、`--identity`、`--installer-identity`、`--profile` 必须完整且相互匹配。`--version` 是商店版本，`--build-version` 是递增构建号；`--godot` 可覆盖引擎路径。诊断模式与正式商店模式互斥。

```sh
./export-mac-app-store.command --store \
  --bundle-id '<registered.bundle.id>' --team-id '<TEAMID>' \
  --identity 'Apple Distribution: <name> (<TEAMID>)' \
  --installer-identity '3rd Party Mac Developer Installer: <name> (<TEAMID>)' \
  --profile '/absolute/path/AppStore.provisionprofile' \
  --version 0.1.0 --build-version 1
```

正式路径先执行素材发布校验，再用 Godot 的 App Store 分发类型和 Xcode codesign/productbuild 生成 `dist/mac-app-store/RelaySunder.pkg`，检查 installer 签名。脚本不上传、不提交审核。`verify_macos_store.py --app <已展开的.app> --submission` 进一步拒绝 ad-hoc、缺少 profile/身份、禁用 library validation 的应用；这是静态检查，不是 Apple 审核结论。

## 提交前仍需完成

- 使用账号对应的正式签名、App ID、profile 在 TestFlight 或干净 Mac 上验证。开发机 ad-hoc 沙盒运行不替代这一步。
- 在最低声明 macOS 版本和实际 Intel 硬件（若继续分发 universal）验证；不能由 Apple Silicon 单机推断通过。
- 提供公开可访问的隐私政策 URL、支持联系方式、商店截图、年龄分级、加密出口信息和准确的数据披露。应用内说明是行为说明，不冒充已发布的完整法律政策。
- 审核备注解释离线入口、AI 可选、数据发送范围，并为审核提供可验证的 AI 功能条件。真实模型服务质量另测。
- 素材预览有源码哈希门禁；`MAP_PREVIEWS_STALE` 时需实际重新生成并记录预览，不能直接改摘要绕过。

官方依据：[Apple App Sandbox](https://developer.apple.com/documentation/security/app_sandbox)、[Godot 4.7 macOS 导出](https://docs.godotengine.org/en/4.7/tutorials/export/exporting_for_macos.html)、[原生 FileDialog 与书签](https://docs.godotengine.org/en/stable/classes/class_filedialog.html)、[Apple 审核规则](https://developer.apple.com/app-store/review/guidelines/)（2.4.5、5.1.2）。
