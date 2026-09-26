# 窗口放大与诊断资源释放

日期：2026-09-26。源码后续批次；尚未并入不可变的 v9 测试包。

用户反馈默认窗口偏小。正常项目启动仍为全屏；v9 长局压力测试另行固定为 1280×800。玩家切换到窗口模式时，现在使用当前显示器可用区域宽高的 95%，并居中；此前为 85% 区域内固定 16:10。保留系统栏空间，画布沿用响应式 expand 布局。

修改：`Scripts/Presentation/Battle/Dialogs/WindowModeTransition.cs`。

原生 UI 审计首次通过布局断言，但退出报告两组窗口/画布资源泄漏。定位到 `UiLayoutAudit.cs` 创建的两个未挂入场景的 OptionButton：仅 Dispose 托管绑定没有清理内部原生弹窗。改为 try/finally 中 Free 整个节点层级，失败路径也执行释放。该修复属于诊断工具，不以此宣称游戏长局卡顿已修好。

验证：

- `dotnet build --no-restore --nologo`：0 错误，1 条 NU1900 警告（网络无法查询 NuGet 漏洞信息）。
- 原生 `--ui-layout-audit`：退出码 0，DISPLAY_TRANSITION_OK、RESIZE_LAYOUT_OK、UI_LAYOUT_OK。
- 实际窗口尺寸覆盖 1920×1080、2560×1080、1600×1200、1280×1024、1024×768；检查控件边界、战场面积和下令坐标映射。
- 修复后日志无 ERROR:/WARNING:/Exception，之前的 RID/ObjectDB 泄漏报错消失。模拟模型连接失败的 OLLAMA_ERROR 为原有审计夹具输出。
- `git diff --check` 通过。

日志：`.build-cache/window-size-native.log`（修复前）、`.build-cache/ui-cleanup-native.log`（修复后）、`.build-cache/ui-cleanup-build.log`。

这些构建和界面审计与 v9 长局测试重叠，且改变前台焦点；该长局测试不能当作隔离环境下的前台帧率基准。长局逻辑停顿在本轮构建之前已经出现，尚未定位完成。
