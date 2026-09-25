using Godot;

namespace SignalFront;

// Main-thread instrumentation is owned by the runtime, not by a diagnostic fixture.
internal sealed class FrameMetrics
{
    public bool measureDrawSubmission;
    // Main-thread allocation accounting by phase, enabled by --profile-allocations.
    public bool profileAllocations;
    public long allocProcessSim,allocProcessUi,allocProcessOther,allocDraw,allocFrames;
    public long allocDrawUnits,allocDrawFog;
    public long allocUiAudio,allocUiAlert,allocUiEconomy,allocUiSupport,allocUiAi;
    public long allocEconomyHeader,allocEconomyTrain,allocEconomyBuild,allocEconomyDetails;
    public double drawSubmissionMilliseconds;
    public int drawSubmissionCount;
    public Vector4 drawPhaseMilliseconds;
    public bool profileUnitDrawing;
    public readonly System.Collections.Generic.Dictionary<Kind,(double Milliseconds,int Draws)> unitDrawTotals=new();
    public readonly System.Collections.Generic.Dictionary<Kind,long> unitAllocTotals=new();
    public bool nativeMatchAudit;
    public int nativeSupportDecisions,nativeSupportApplied;
    public int nativeApplyReplies;
    public double nativeApplyMilliseconds,nativeApplyMaxMilliseconds;
    public System.Collections.Generic.HashSet<Kind>? missingBodyRenderers;
}
