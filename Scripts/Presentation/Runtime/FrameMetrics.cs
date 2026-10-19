// FrameMetrics.cs — 持有游戏线程的帧耗时与分阶段分配统计。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：FrameMetrics。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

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
    // Submission time of each group inside the effects-and-fog draw phase, accumulated while measureDrawSubmission
    // is on, so a stress run can say which group fills that phase rather than reporting it as one number.
    public readonly System.Collections.Generic.Dictionary<string,double> effectDrawTotals=new();
    public void RecordEffectDraw(string group,ref long started)
    {
        long now=System.Diagnostics.Stopwatch.GetTimestamp();
        effectDrawTotals.TryGetValue(group,out double total);
        effectDrawTotals[group]=total+System.Diagnostics.Stopwatch.GetElapsedTime(started,now).TotalMilliseconds;
        started=now;
    }
    public readonly System.Collections.Generic.Dictionary<Kind,long> unitAllocTotals=new();
    public bool nativeMatchAudit;
    public int nativeSupportDecisions,nativeSupportApplied;
    public int nativeApplyReplies;
    public double nativeApplyMilliseconds,nativeApplyMaxMilliseconds;
    public System.Collections.Generic.HashSet<Kind>? missingBodyRenderers;
}
