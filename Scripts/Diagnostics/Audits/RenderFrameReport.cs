// RenderFrameReport.cs — 输出渲染采样报告，保持耗时与帧索引的关联。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Write。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

/// <summary>逐帧渲染采样容器；统计排序应使用副本以保留帧关联。</summary>
internal sealed class RenderFrameSamples(int count)
{
    public int Count { get; }=count;
    public double[] Durations { get; }=new double[count];
    public double[] Intervals { get; }=new double[count];
    public double[] Simulation { get; }=new double[count];
    public double[] Ui { get; }=new double[count];
    public double[] Draw { get; }=new double[count];
    public bool[] Collected { get; }=new bool[count];
    public long[] Allocated { get; }=new long[count];
}

/// <summary>输出渲染采样报告，保持耗时与帧索引的关联。</summary>
internal static class RenderFrameReport
{
    public static void Write(RenderFrameSamples timing,FrameMetrics metrics,bool endurance,bool runtimeCadence,
        double runtimeSimSeconds,int audioActiveFrames,int focusedSamples,Action<string>? output=null)
    {
        Action<string> print=output??(message=>GD.Print(message));
        int samples=timing.Count,median=(samples-1)/2,p95=(int)Math.Ceiling(samples*.95)-1;
        var completeIntervals=timing.Intervals;var durations=timing.Durations;
        var simulationCosts=timing.Simulation;var uiCosts=timing.Ui;var drawCosts=timing.Draw;
        var frameCollected=timing.Collected;var frameAllocated=timing.Allocated;
        int over33=completeIntervals.Count(ms=>ms>1000.0/30),over50=completeIntervals.Count(ms=>ms>50),over100=completeIntervals.Count(ms=>ms>100);
        // Fixture restore frames (snapshot rebuild) and report frames (percentile
        // print plus memory sampling) are harness overhead, not gameplay. Separate
        // them so a fixture cost is never reported as a player-facing hitch.
        var ordinaryIntervals=new List<(double Ms,int Frame)>();var restoreIntervals=new List<double>();var restoreReportIntervals=new List<double>();
        var collectedIntervals=new List<double>();var uncollectedIntervals=new List<double>();
        for(int i=0;i<samples;i++)
        {
            bool restore=samples>180&&i>0&&i%180==0;
            bool report=endurance&&i>0&&i%1800==0;
            if(restore&&report)restoreReportIntervals.Add(completeIntervals[i]);
            else if(restore)restoreIntervals.Add(completeIntervals[i]);
            else
            {
                ordinaryIntervals.Add((completeIntervals[i],i));
                if(frameCollected[i])collectedIntervals.Add(completeIntervals[i]);else uncollectedIntervals.Add(completeIntervals[i]);
            }
        }
        string IntervalSummary(IEnumerable<double> values)
        {
            var sorted=values.ToArray();
            if(sorted.Length==0)return "n=0";
            Array.Sort(sorted);
            int groupMedian=(sorted.Length-1)/2,groupP95=(int)Math.Ceiling(sorted.Length*.95)-1;
            return $"n={sorted.Length} medianMs={sorted[groupMedian]:F2} p95Ms={sorted[groupP95]:F2} maxMs={sorted[^1]:F2} over33={sorted.Count(v=>v>1000.0/30)} over50={sorted.Count(v=>v>50)} over100={sorted.Count(v=>v>100)}";
        }
        print($"RENDER_INTERVAL_ATTRIBUTION ordinary[{IntervalSummary(ordinaryIntervals.Select(s=>s.Ms))}] restoreOnly[{IntervalSummary(restoreIntervals)}] restoreReport[{IntervalSummary(restoreReportIntervals)}]; fixture restore/report frames separated from gameplay intervals");
        double meanOrdinaryAllocatedKB=ordinaryIntervals.Count==0?0:ordinaryIntervals.Average(s=>frameAllocated[s.Frame])/1024.0;
        double maxOrdinaryAllocatedKB=ordinaryIntervals.Count==0?0:ordinaryIntervals.Max(s=>frameAllocated[s.Frame])/1024.0;
        print($"RENDER_GC_ATTRIBUTION ordinaryWithGen0[{IntervalSummary(collectedIntervals)}] ordinaryWithoutGen0[{IntervalSummary(uncollectedIntervals)}] meanOrdinaryAllocatedKB={meanOrdinaryAllocatedKB:F1} maxOrdinaryAllocatedKB={maxOrdinaryAllocatedKB:F1}; a collection is the generation-0 count changing inside the interval, allocations are this thread only");
        if(metrics.profileAllocations)
        {
            double perFrame=Math.Max(1,metrics.allocFrames);
            double uiAudio=metrics.allocUiAudio/1024.0/perFrame,uiAlert=metrics.allocUiAlert/1024.0/perFrame,uiEconomy=metrics.allocUiEconomy/1024.0/perFrame,uiSupport=metrics.allocUiSupport/1024.0/perFrame,uiAi=metrics.allocUiAi/1024.0/perFrame;
            double uiOther=metrics.allocProcessUi/1024.0/perFrame,uiTotal=uiAudio+uiAlert+uiEconomy+uiSupport+uiAi+uiOther;
            print($"RENDER_ALLOC_PHASE processSimKB={metrics.allocProcessSim/1024.0/perFrame:F1} processUiKB={uiTotal:F1} processOtherKB={metrics.allocProcessOther/1024.0/perFrame:F1} drawKB={metrics.allocDraw/1024.0/perFrame:F1} drawUnitsKB={metrics.allocDrawUnits/1024.0/perFrame:F1} drawFogKB={metrics.allocDrawFog/1024.0/perFrame:F1} processFrames={metrics.allocFrames}; main-thread allocation per frame by phase, engine-internal work excluded");
            print($"RENDER_ALLOC_UI audioKB={uiAudio:F1} alertKB={uiAlert:F1} economyKB={uiEconomy:F1} supportKB={uiSupport:F1} aiDiagnosticsKB={uiAi:F1} otherKB={uiOther:F1}; split of the UI update phase, other is tutorial, naval training and selection bookkeeping");
            print($"RENDER_ALLOC_ECONOMY layoutAndHeaderKB={metrics.allocEconomyHeader/1024.0/perFrame:F1} trainButtonsKB={metrics.allocEconomyTrain/1024.0/perFrame:F1} buildButtonsKB={metrics.allocEconomyBuild/1024.0/perFrame:F1} detailsAndFeedKB={metrics.allocEconomyDetails/1024.0/perFrame:F1}; split of UpdateEconomyUI");
        }
        foreach(var hitch in ordinaryIntervals.Where(s=>s.Ms>1000.0/30).OrderByDescending(s=>s.Ms).Take(5))
            print($"RENDER_HITCH frame={hitch.Frame} ms={hitch.Ms:F2}; ordinary frame with no fixture restore or report in this interval");
        // Composition of the slowest ordinary frames: how much of the interval the two
        // measured callbacks explain and how much is scheduling, present/GPU wait or
        // engine work outside them. Printed before either cost array is sorted.
        foreach(var slow in ordinaryIntervals.OrderByDescending(s=>s.Ms).Take(5))
        {
            double slowProcess=simulationCosts[slow.Frame],slowDraw=drawCosts[slow.Frame];
            print($"RENDER_SLOW_FRAME frame={slow.Frame} intervalMs={slow.Ms:F2} processMs={slowProcess:F2} drawMs={slowDraw:F2} accountedMs={slowProcess+slowDraw:F2} restMs={slow.Ms-slowProcess-slowDraw:F2}; rest is scheduling, present/GPU wait and engine work outside the measured callbacks");
        }
        double ordinaryMeanProcess=ordinaryIntervals.Average(s=>simulationCosts[s.Frame]);
        double ordinaryMeanDraw=ordinaryIntervals.Average(s=>drawCosts[s.Frame]);
        print($"RENDER_FRAME_COMPOSITION ordinaryMeanProcessMs={ordinaryMeanProcess:F2} ordinaryMeanDrawMs={ordinaryMeanDraw:F2} ordinaryMeanIntervalMs={ordinaryIntervals.Average(s=>s.Ms):F2}; means over ordinary frames only");
        var doubleTick=ordinaryIntervals.Where(s=>simulationCosts[s.Frame]>5).ToArray();
        print($"RENDER_DOUBLE_TICK frames={doubleTick.Length} of {ordinaryIntervals.Count} meanIntervalMs={(doubleTick.Length==0?0:doubleTick.Average(s=>s.Ms)):F2} meanProcessMs={(doubleTick.Length==0?0:doubleTick.Average(s=>simulationCosts[s.Frame])):F2} meanDrawMs={(doubleTick.Length==0?0:doubleTick.Average(s=>drawCosts[s.Frame])):F2}; frames whose _Process exceeded 5 ms, which is the 30 Hz accumulator running two simulation steps in one frame");
        Array.Sort(completeIntervals);
        print($"RENDER_FOCUS focusedSamples={focusedSamples} samples={samples}");
        print($"RENDER_COMPLETE_INTERVAL samples={samples} medianMs={completeIntervals[median]:F2} p95Ms={completeIntervals[p95]:F2} maxMs={completeIntervals[^1]:F2} over33ms={over33} over50ms={over50} over100ms={over100}; successive FramePostDraw callbacks, includes restore/report/GC/scheduling, not display presentation timestamps");
        Array.Sort(durations);
        Array.Sort(simulationCosts);Array.Sort(uiCosts);
        if(runtimeCadence)
        {
            if(runtimeSimSeconds<=0||audioActiveFrames==0)throw new Exception("Runtime fixture did not exercise simulation and audio");
            print($"RUNTIME_CPU_PHASE processMedianMs={simulationCosts[median]:F3} processP95Ms={simulationCosts[p95]:F3} simulationSeconds={runtimeSimSeconds:F2} audioActiveFrames={audioActiveFrames} samples={samples}; normal _Process, wall delta, 30 Hz accumulator, full UI and quiet native audio, no model");
        }
        else
        print($"FRAME_CPU_PHASES simulationMedianMs={simulationCosts[median]:F3} simulationP95Ms={simulationCosts[p95]:F3} uiMedianMs={uiCosts[median]:F3} uiP95Ms={uiCosts[p95]:F3}; rendering callback and frame scheduling excluded from CPU phases");
    }
}
