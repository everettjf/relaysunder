using Godot;
namespace SignalFront;

// Interface-only colors. Team colors and combat markers are intentionally independent.
internal static class UiPalette
{
    internal const string Surface="493b37", Raised="59463e", Hover="705348", Border="af9685";
    internal const string Text="fff3df", Muted="dfc8b6", Orange="f47b35", Signal="27d9f2";
    internal const string Paper="f2e4ce", PaperRaised="fff5e5", Ink="382b29", PaperMuted="69564b";
    internal static Color Panel=>new(Surface);
    internal static Color Foreground=>new(Text);
    internal static Color Secondary=>new(Muted);
    internal static Color Accent=>new(Orange);
    internal static Color Technology=>new(Signal);
}
