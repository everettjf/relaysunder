namespace SignalFront;

// State shared by the replay transport, timeline and diagnostics panels.
internal sealed class ReplayUiState
{
    public ReplaySession? Session;
    public int Speed=1;
    public bool Paused;
    public bool Scrubbing;
    public int ScrubTick;
    public int HoverTick=-1;
    public int DiagnosticTick=-1;
    public string Path="";
    public int ZoomLevel;
}
