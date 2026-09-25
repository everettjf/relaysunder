// AiRecoveryAudit.cs — 审计 AI 单位能否从受阻或失效任务中恢复。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditAiRecovery。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：审计 AI 单位能否从受阻或失效任务中恢复；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditAiRecovery()
    {
        var oldWorld=sim;var oldModel=model;bool oldPaused=paused,oldPanel=aiPanel.Visible;
        try
        {
            ResetAiMetrics();sim=new Simulation{ComputerEnabled=false};model="audit-offline-model";paused=false;aiPanel.Visible=true;
            var unit=sim.Units.First(u=>u.Team==0&&!u.Building&&u.Armed);
            sim.Order(unit,"hold",-1,unit.Position,"Manual recovery audit",true);
            int revision=unit.Revision;
            foreach(int delay in new[]{5,10,20,30,30})
            {
                modelDecisions.Start(Array.Empty<Unit>(),System.Threading.CancellationToken.None,_=>Task.FromResult(new BrainResult(new(),0,"Simulated connection failure")));
                _Process(0);
                if(Math.Abs(modelRetryAt-sim.Time-delay)>.01f||pending!=null||!network.Text.Contains("MODEL OFFLINE")||
                    !aiStatusButton.Text.Contains("fallback")||!aiReport.Text.Contains("Local rules active"))
                    throw new Exception("Offline retry delay or fallback feedback incorrect");
                float before=sim.Time;_Process(1f/30+.001);
                if(sim.Time<=before||pending!=null||unit.Source!="Player"||unit.Revision!=revision)
                    throw new Exception("Offline recovery froze rules, retried early or replaced manual orders");
                nextDecision=0;_Process(0);
                if(pending!=null)throw new Exception("Ordinary scheduling bypassed retry cooldown");
                sim.Time=modelRetryAt;
            }
            paused=true;float frozen=sim.Time;_Process(.05);
            if(sim.Time!=frozen||pending!=null)throw new Exception("Paused game retried offline model");
            paused=false;
            modelDecisions.Start(Array.Empty<Unit>(),System.Threading.CancellationToken.None,_=>Task.FromResult(new BrainResult(new(),.1,"")));_Process(0);
            if(consecutiveModelFailures!=0||modelRetryAt!=0||!network.Text.Contains("HYBRID AI")||
                aiStatusButton.Text.Contains("fallback")||!lastEvent.Contains("reconnected")||unit.Revision!=revision)
                throw new Exception("Successful reply failed to restore hybrid state or preserve manual order");
            consecutiveModelFailures=3;modelRetryAt=999;ResetAiMetrics();
            if(consecutiveModelFailures!=0||modelRetryAt!=0)throw new Exception("New session retained offline cooldown");
            // Exercise closed-panel sampling without waiting on the wall clock or contacting a model.
            aiPanel.Visible=false;UpdateAiDiagnostics(1000);
            var fresh=sim.Spawn(0,Kind.Infantry,new(5,7));
            for(ulong instant=1001;instant<1250;instant++)UpdateAiDiagnostics(instant);
            if(eligibleSince.ContainsKey(fresh.Id))throw new Exception("Closed monitor rescanned before its sampling interval");
            UpdateAiDiagnostics(1250);
            if(!eligibleSince.ContainsKey(fresh.Id))throw new Exception("Monitor failed to sample newly eligible unit");
            fresh.Hp=0;UpdateAiDiagnostics(1500);
            if(eligibleSince.ContainsKey(fresh.Id))throw new Exception("Monitor retained a dead unit after refresh");
            ToggleAiMonitor();
            if(!aiPanel.Visible||nextAiDiagnosticsAt!=0)throw new Exception("Opening monitor does not request immediate refresh");
            ResetAiMetrics();var slowReply=new TaskCompletionSource<BrainResult>();modelDecisions.Start(Array.Empty<Unit>(),System.Threading.CancellationToken.None,_=>slowReply.Task);inferenceStarted=1000;
            var trackedSlowReply=pending;
            float pendingStart=sim.Time;int pendingRevision=unit.Revision;
            for(int frame=0;frame<60;frame++)_Process(1d/30);
            if(sim.Time<pendingStart+1.9f||pending!=trackedSlowReply||pending?.IsCompleted!=false||unit.Revision!=pendingRevision||unit.Source!="Player")
                throw new Exception("An unresolved model request blocked live simulation or changed a manual order");
            UpdateAiDiagnostics(10999);
            if(aiStatusButton.Text.Contains("delayed"))throw new Exception("Fast pending request labeled delayed");
            UpdateAiDiagnostics(11000);
            if(!aiStatusButton.Text.Contains("delayed")||!aiStatusButton.TooltipText.Contains("Local rules"))
                throw new Exception("Slow request missing actionable indicator");
            slowReply.SetResult(new BrainResult(new(),10,""));nextAiDiagnosticsAt=0;UpdateAiDiagnostics(11001);
            if(aiStatusButton.Text.Contains("delayed"))throw new Exception("Completed request retains slow-inference warning");
            modelDecisions.Reset();aiLongestQueueWait=31;UpdateAiStatus(11002);
            if(!aiStatusButton.Text.Contains("delayed"))throw new Exception("Long queue wait is hidden");
            consecutiveModelFailures=1;UpdateAiStatus(11002);
            if(!aiStatusButton.Text.Contains("fallback"))throw new Exception("Delay warning masks offline state");
            ResetAiMetrics();UpdateAiStatus(11003);
            if(aiStatusButton.Text.Contains("delayed"))throw new Exception("Session reset retained delay warning");
            Godot.GD.Print("AI_DELAY_FEEDBACK_OK pending threshold, completed reply, queue delay, offline priority and reset");
            Godot.GD.Print("AI_PENDING_SIMULATION_OK sixty live frames progress while the model task remains unresolved; manual order preserved");
            Godot.GD.Print("AI_MONITOR_CADENCE_OK closed monitor capped at 4 Hz; eligibility/death refreshed; opening bypasses cooldown");
            Godot.GD.Print("AI_RECOVERY_OK 5/10/20/30s capped backoff, live rules/manual orders, pause, recovery and session reset; injected responses, no HTTP");
        }
        finally{modelDecisions.Reset();sim=oldWorld;model=oldModel;paused=oldPaused;aiPanel.Visible=oldPanel;ResetAiMetrics();UpdateEconomyUI();UpdateAiDiagnostics();}
    }
}
