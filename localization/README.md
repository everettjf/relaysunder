# 本地化文件说明

`zh_Hans.json` 是英文原文到简体中文的翻译表。先读 `Scripts/Core/TranslationCatalog.cs` 的回退行为，再读 `Scripts/Presentation/Shared/Localization.cs` 的加载流程与 `LocalizationUI.cs` 的控件绑定。完整维护规则见 [LOCALIZATION](../docs/LOCALIZATION.md)。

JSON 不支持注释；本说明承担该文件的阅读引导。英文键必须与调用方源字符串精确一致，保留换行、占位符及其顺序，不能只因为是英文就把键改成中文。`FieldManualContent.cs` 的整页文本也是键，调整空白或排版可能需要同步翻译。不要添加重复键、空翻译或以伪注释字段存放说明。

新增文本时同时补充翻译，并运行 `python3 tools/verify_locale.py`；字体覆盖检查需要 fontTools。随后在实际界面切换语言，检查动态文本、按钮宽度、换行与 CJK 字形。测试数据或诊断日志中的英文不自动等同于需要翻译的产品文案。

公开专有名称 `RelaySunder` 在两种语言中保持相同拼写。菜单键 `RelaySunder` 与战斗侧栏键 `RELAYSUNDER` 的中文表值都精确写为 `RelaySunder`；校验器只对这两个键放行，不将其他英文界面文案视为已翻译。
