// UiPalette.cs — 定义界面专用颜色，独立于队伍与战斗标记。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：UiPalette。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;

// Interface-only colors. Team colors and combat markers are intentionally independent.
internal static class UiPalette
{
    // Graphite for live battle controls; warm paper for setup and reading. Amber denotes
    // interaction, never allegiance. Keep text tokens separate from decorative accents.
    internal const string Surface="202321", Raised="2c302d", Hover="393e39", Border="484e47";
    internal const string Text="edece6", Muted="b4b8ae", Orange="d9ad65", Signal="d9ad65";
    internal const string Paper="e8e5dc", PaperRaised="f4f1e9", Ink="292d28", PaperMuted="60665b";
    internal const string PaperHover="dedbd1", PaperBorder="bbbcb1", PaperFocus="80602e";
    internal const string Selection="514632", PaperSelection="e3cda7";
    internal const string AccentHover="e7be7a", AccentPressed="c99a51", AccentDisabled="bdb29f";
    internal const string Warning="e3b779", PaperWarning="80521f", Danger="ef967d", PaperDanger="a43d2d";
    internal const string AlertSurface="382c28", AlertHover="49382f";
    internal static Color Panel=>new(Surface);
    internal static Color Foreground=>new(Text);
    internal static Color Secondary=>new(Muted);
    internal static Color Accent=>new(Orange);
    internal static Color Technology=>new(Signal);
}
