// ModelDecisionView.cs — 在场景中安排单批模型请求并应用已授权结果。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ApplyCompletedDecision、ScheduleDecision。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace SignalFront;

// 本分文件负责：在场景中安排单批模型请求并应用已授权结果；与同名 partial 类型共享状态。
public partial class Main
{
    private void ResetTrackedRequest()=>modelDecisions.Reset();
    private void CancelObsoleteRequest()=>modelDecisions.CancelObsolete(sim);
    private void ApplyCompletedDecision()
    {
        if(!modelDecisions.TryTakeCompleted(out var response))return;
        nextAiDiagnosticsAt=0;
        requests++;
        inFlight=Array.Empty<int>();
        if(!obsoleteRequestCancelled&&response.Error=="")
        {
            lastInference=response;
            inferenceSamples.Enqueue(response.Seconds);
            while(inferenceSamples.Count>64)inferenceSamples.Dequeue();
        }
        if(obsoleteRequestCancelled)
        {
            cancelledObsoleteCalls++;
            status="Obsolete request cancelled / replanning";
            GD.Print("OLLAMA_OBSOLETE_CANCELLED");
        }
        else if(response.Error!="")
        {
            failedCalls++;
            consecutiveModelFailures=Math.Min(4,consecutiveModelFailures+1);
            modelRetryAt=sim.Time+Math.Min(30,5*(1<<(consecutiveModelFailures-1)));
            status="Model offline / local rules active";
            lastEvent="Model unavailable. Local reactions and your orders remain active.";
            GD.Print("OLLAMA_ERROR "+response.Error);
        }
        else
        {
            bool recovered=consecutiveModelFailures>0;
            consecutiveModelFailures=0;
            modelRetryAt=0;
            if(recovered)lastEvent="Model reconnected. Hybrid tactics restored.";
            long applyBegan=metrics.nativeMatchAudit?System.Diagnostics.Stopwatch.GetTimestamp():0;
            int acceptedCount=0;
            foreach(var decision in response.Decisions)
            {
                string rejection="Request context changed";
                bool accepted=modelDecisions.TryAuthorize(decision.Id,decision.Revision,out int owner)&&
                    BattleCommands.TryDecodeAction(decision.Action,out var action)&&
                    battle.Commands.Execute(new ModelUnitOrder(owner,decision.Id,decision.Revision,action,decision.Target,decision.Reason),out rejection);
                AuditSupportDecision(decision,accepted);
                if(accepted)acceptedCount++;
                else GD.Print($"OLLAMA_REJECT unit={decision.Id} action={decision.Action} target={decision.Target} reason={rejection}");
            }
            if(metrics.nativeMatchAudit)
            {
                double milliseconds=System.Diagnostics.Stopwatch.GetElapsedTime(applyBegan).TotalMilliseconds;
                metrics.nativeApplyReplies++;
                metrics.nativeApplyMilliseconds+=milliseconds;
                metrics.nativeApplyMaxMilliseconds=Math.Max(metrics.nativeApplyMaxMilliseconds,milliseconds);
            }
            rejectedOrders+=response.Decisions.Count()-acceptedCount;
            status=$"Received {acceptedCount} / {response.Seconds:F1}s";
            GD.Print($"OLLAMA_APPLIED {acceptedCount} latency={response.Seconds:F1} inputTokens={response.PromptTokens} outputTokens={response.OutputTokens} prefill={response.PromptSeconds:F2}s generation={response.OutputSeconds:F2}s total={sim.Applied}");
        }
        nextDecision=sim.Time+(obsoleteRequestCancelled?0:decisionInterval);
    }

    private void ScheduleDecision()
    {
        if(!LegacyModelDiagnostics||sim.Participants!=null||model==RulesOnlyModel||sim.Finished||airControlsFixture||
           drillMode||(tutorial!=null&&tutorial.Stage!=10)||pending!=null||
           sim.Time<nextDecision||sim.Time<modelRetryAt)return;
        bool adaptive=!OS.GetCmdlineUserArgs().Contains("--fixed-batches");
        bool supportCohorts=OS.GetCmdlineUserArgs().Contains("--support-cohorts");
        var batch=AiScheduling.Next(sim,adaptive,supportCohorts);
        if(batch.Length==0){nextDecision=sim.Time+1;return;}
        foreach(var unit in batch)
        {
            GD.Print($"OLLAMA_REQUEST unit={unit.Id} kind={unit.Kind} team={unit.Team} at={sim.Time:F1} schedulingAge={AiScheduling.Age(unit,sim.Time):F1} priority={AiScheduling.Priority(unit,sim.Time):F1} trigger={sim.AiReviewReason(unit)}");
        }
        inFlight=batch.Select(unit=>unit.Id).ToArray();
        inferenceStarted=Time.GetTicksMsec();
        nextAiDiagnosticsAt=0;
        modelDecisions.Start(sim,batch,session.Token,token=>brain.Decide(model,sim,batch,true,token,
            includeReason:false,
            leanFacts:OS.GetCmdlineUserArgs().Contains("--lean-facts"),
            keyedOutput:adaptive,
            packedGround:supportCohorts&&adaptive&&batch.All(unit=>unit.Kind==Kind.Medic)));
        status="Local rules active / awaiting model...";
    }

}
