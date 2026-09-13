using Godot;
namespace SignalFront;

// Interface-only colors. Team colors and combat markers are intentionally independent.
internal static class UiPalette
{
    internal const string Surface="26313b", Raised="34414c", Hover="43515e", Border="8998a5";
    internal const string Text="edf1f3", Muted="b6c0c8", Orange="f47b35", Signal="27d9f2";
    internal const string Paper="edf1f3", PaperRaised="ffffff", Ink="26313b", PaperMuted="52616d";
    internal static Color Panel=>new(Surface);
    internal static Color Foreground=>new(Text);
    internal static Color Secondary=>new(Muted);
    internal static Color Accent=>new(Orange);
    internal static Color Technology=>new(Signal);
}
