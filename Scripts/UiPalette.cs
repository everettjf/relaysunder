using Godot;
namespace SignalFront;

// Interface-only colors. Team colors and combat markers are intentionally independent.
internal static class UiPalette
{
    internal const string Surface="172a38", Raised="243e50", Hover="355a70", Border="658294";
    internal const string Text="edf5f7", Muted="b2c8d3", Orange="f1b85b", Signal="65d9db";
    internal const string Paper="dce8e9", PaperRaised="f1f6f5", Ink="203746", PaperMuted="49616d";
    internal static Color Panel=>new(Surface);
    internal static Color Foreground=>new(Text);
    internal static Color Secondary=>new(Muted);
    internal static Color Accent=>new(Orange);
    internal static Color Technology=>new(Signal);
}
