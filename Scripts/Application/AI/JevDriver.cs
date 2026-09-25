// JevDriver.cs — 轮询外部选择服务并在游戏线程消费结果，管理代理请求生命周期。
// 学习顺序：Scripts/Application/AI/TacticsRequestOptions.cs → TacticsRequestBuilder.cs → ParticipantModelRuntime.cs。
// 使用方式：在游戏线程捕获和应用状态；只把请求数据交给异步传输，结果须再次校验版本与所属方。
// 阅读入口：Tick。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
/// <summary>轮询外部选择服务并在游戏线程消费结果，管理代理请求生命周期。</summary>
public sealed class JevDriver : IDisposable
{
    public AgentSession Session { get; }
    private readonly IJevClient client;
    private readonly AgentProvider provider;
    public AgentProvider Provider=>provider;
    private readonly CancellationTokenSource cancellation=new();
    private Task<JevReply>? pending;
    private bool paused,pendingInvalidated;
    private AgentDecision? packet;
    private double next,started,totalLatency,lastDecisionAt;
    private string lastDecisionKey="";
    private readonly Func<double> now;
    public bool Paused { get=>paused; set {paused=value;if(value&&pending!=null)pendingInvalidated=true;} }
    public const int MaxCalls=10000,MaxInputTokens=20000000;
    public double IntervalSeconds {get;}
    public int Calls,Errors,Late,Applied,Rejected,Tokens;
    public string State="Ready",Model="jev-1.13.0",LastError="";
    public JevChoice[] Choices=Array.Empty<JevChoice>();
    public AgentCandidate[] Candidates=Array.Empty<AgentCandidate>();
    public double LastLatency;
    public double AverageLatency=>Calls-Errors>0?totalLatency/(Calls-Errors):0;
    public double DeadlineRemaining=>pending==null?0:Math.Max(0,8-(now()-started));
    public bool HasPending=>pending!=null;
    public JevDriver(AgentSession session,IJevClient client,Func<double>? clock=null,double intervalSeconds=1,AgentProvider provider=AgentProvider.Jev)
    {IntervalSeconds=double.IsFinite(intervalSeconds)?Math.Clamp(intervalSeconds,.5,3):1;Session=session;this.provider=provider;this.client=client;Model=provider==AgentProvider.Laya?"Laya MLX":"jev-1.13.0";now=clock??(()=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency);}
    public object Status()=>new{session=Session.Id,owner=Session.Owner,state=State,model=Model,intervalMs=IntervalSeconds*1000,requestLimit=MaxCalls,calls=Calls,errors=Errors,late=Late,applied=Applied,rejected=Rejected,inputTokens=Tokens,lastLatencyMs=LastLatency,averageLatencyMs=AverageLatency,lastError=LastError,paused=Paused,choices=Choices,candidates=Candidates,deadlineSeconds=DeadlineRemaining};
    public void Tick(bool gamePaused=false,bool allowRequest=true)
    {
        double time=now();if(gamePaused&&pending!=null)pendingInvalidated=true;
        if(pending?.IsCompleted==true)
        {
            var reply=pending.GetAwaiter().GetResult();pending=null;LastLatency=reply.Milliseconds;Tokens+=Math.Max(0,reply.Tokens);
            if(reply.Error!=""){Errors++;LastError=reply.Error;State="Retrying";next=time+Math.Min(30,2+Errors*2);}
            else
            {
                Model=reply.Model;LastError="";totalLatency+=reply.Milliseconds;Choices=reply.Choices;
                if(pendingInvalidated||gamePaused||Paused||!Session.Active||Session.World.TickIndex-packet!.Tick>15*30)
                {Late++;State="Decision expired";lastDecisionKey="";}
                else
                {
                    // Laya's choice confidence is not calibrated like Jev's; the legal
                    // candidate gate in AgentSession remains the authority for both.
                    var selected=reply.Choices.Where(c=>provider==AgentProvider.Laya||c.Confidence>=.15).Select(c=>c.Id).ToArray();
                    var receipt=Session.Submit(new(Guid.NewGuid().ToString("N"),packet!.Snapshot,selected));
                    Applied+=receipt.Results.Count(r=>r.Applied&&!r.Candidate.EndsWith("_wait"));Rejected+=receipt.Results.Count(r=>!r.Applied);State="Watching";
                }
            }
        }
        if(!Session.Active){State="Match ended";return;}
        if(Paused||gamePaused){State="Paused";return;}
        if(Calls>=MaxCalls||Tokens>=MaxInputTokens){State="Budget reached";return;}
        if(pending!=null||time<next||!allowRequest)return;
        var decisionKey=Session.DecisionStateKey();
        double refresh=Session.HasVisibleThreat()?1.5:4;
        if(decisionKey==lastDecisionKey&&time-lastDecisionAt<refresh){State="Watching";return;}
        packet=Session.Decide();Candidates=packet.Candidates;
        lastDecisionKey=decisionKey;lastDecisionAt=time;
        if(Candidates.All(c=>c.Action=="wait")){State="Watching";next=time+IntervalSeconds;return;}
        pendingInvalidated=false;Calls++;State="Deciding";started=time;next=time+IntervalSeconds;pending=client.Choose(packet,cancellation.Token);
    }
    public void Dispose(){cancellation.Cancel();client.Dispose();if(pending!=null)_=pending.ContinueWith(t=>{_ = t.Exception;},TaskContinuationOptions.OnlyOnFaulted);}
}
