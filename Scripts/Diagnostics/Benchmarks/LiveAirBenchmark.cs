// LiveAirBenchmark.cs — 通过真实模型服务运行空中单位控制实验。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;

/// <summary>通过真实模型服务运行空中单位控制实验。</summary>
public static class LiveAirBenchmark
{
    public static async Task Run(SceneTree tree)
    {
        try
        {
            bool packed=OS.GetCmdlineUserArgs().Contains("--packed-air");
            bool hybrid=OS.GetCmdlineUserArgs().Contains("--hybrid-ai");
            bool service=OS.GetCmdlineUserArgs().Contains("--service-bay");
            var (sim,drones)=SwarmBenchmark.Fixture(16);
            foreach(var ground in sim.Units.Where(u=>!u.Airborne&&!u.Building))sim.Order(ground,"hold",-1,ground.Position,"Benchmark stationary defenders",true);
            sim.Spawn(1,Kind.Sentinel,new(15,10));sim.RefreshVision();
            if(service){sim.Spawn(0,Kind.PowerPlant,new(2,3));sim.Spawn(0,Kind.DroneBay,new(6,8));sim.Teams[0].Credits=2000;}
            using var brain=new OllamaBrain();using var cancel=new CancellationTokenSource();
            Task<BrainResult>? pending=null;double next=0,previous=0,accumulator=0,maxAge=0,maxDueWait=0,maxInferenceSeconds=0;
            var pendingIds=new HashSet<int>();var dueSince=new Dictionary<int,float>();
            var lastHp=drones.ToDictionary(u=>u.Id,u=>u.Hp);var firstDamage=new Dictionary<int,float>();
            var lastRuleRevision=new Dictionary<int,int>();int ruleOrders=0;
            void Emit(object value)=>GD.Print(JsonSerializer.Serialize(value));
            int applied=0,rejected=0,errors=0,calls=0;var clock=Stopwatch.StartNew();
            while(clock.Elapsed.TotalSeconds<90&&!sim.Finished)
            {
                double now=clock.Elapsed.TotalSeconds;accumulator+=Math.Min(.1,now-previous);previous=now;
                while(accumulator>=1.0/30)
                {
                    if(hybrid)sim.TickHybridAi();
                    foreach(var unit in drones.Where(u=>u.Alive&&u.Source=="Rules"))
                    {
                        if(lastRuleRevision.TryGetValue(unit.Id,out int revision)&&revision==unit.Revision)continue;
                        lastRuleRevision[unit.Id]=unit.Revision;ruleOrders++;
                        Emit(new{metric="LIVE_AIR_RULE",id=unit.Id,simulationTime=sim.Time,action=unit.Action,serviceBay=unit.ServiceBay,hp=unit.Hp});
                    }
                    sim.Tick(1f/30);accumulator-=1.0/30;
                    foreach(var unit in drones.Where(u=>u.Hp<lastHp[u.Id]))
                    {
                        firstDamage.TryAdd(unit.Id,sim.Time);
                        Emit(new{metric="LIVE_AIR_DAMAGE",id=unit.Id,simulationTime=sim.Time,hpBefore=lastHp[unit.Id],hpAfter=unit.Hp,dead=!unit.Alive,inFlight=pendingIds.Contains(unit.Id),waiting=dueSince.ContainsKey(unit.Id),action=unit.Action});
                    }
                    foreach(var unit in drones)lastHp[unit.Id]=unit.Hp;
                }
                foreach(var unit in drones)
                {
                    bool due=sim.AiReviewReason(unit)!="";
                    if(due)maxAge=Math.Max(maxAge,AiScheduling.Age(unit,sim.Time));
                    if(due&&!pendingIds.Contains(unit.Id))
                    {dueSince.TryAdd(unit.Id,sim.Time);maxDueWait=Math.Max(maxDueWait,sim.Time-dueSince[unit.Id]);}
                    else dueSince.Remove(unit.Id);
                }
                if(pending?.IsCompleted==true)
                {
                    var result=await pending;pending=null;calls++;
                    maxInferenceSeconds=Math.Max(maxInferenceSeconds,result.Seconds);
                    if(result.Error!="")errors++;
                    foreach(var d in result.Decisions)
                    {
                        bool accepted=sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true,out var reason);
                        if(accepted)applied++;else rejected++;
                        Emit(new{metric="LIVE_AIR_DECISION",id=d.Id,simulationTime=sim.Time,action=d.Action,target=d.Target,accepted,rejection=reason,secondsSinceFirstDamage=firstDamage.TryGetValue(d.Id,out var hit)?sim.Time-hit:(float?)null});
                    }
                    pendingIds.Clear();
                    GD.Print(JsonSerializer.Serialize(new{metric="LIVE_AIR_BATCH",packed,wallSeconds=now,simulationTime=sim.Time,seconds=result.Seconds,applied,rejected,errors,survivingDrones=drones.Count(u=>u.Alive),maxSchedulingAge=maxAge}));
                    next=now+1;
                }
                if(pending==null&&now>=next)
                {
                    var batch=AiScheduling.Next(sim,true);
                    if(batch.Length>0)
                    {
                        foreach(var unit in batch)
                        {
                            Emit(new{metric="LIVE_AIR_REQUEST",id=unit.Id,simulationTime=sim.Time,hp=unit.Hp,action=unit.Action,trigger=sim.AiReviewReason(unit),urgent=AiScheduling.Urgent(sim,unit),batchSize=batch.Length,dueWaitSeconds=dueSince.TryGetValue(unit.Id,out var since)?sim.Time-since:0});
                            dueSince.Remove(unit.Id);pendingIds.Add(unit.Id);sim.BeginAiRequest(unit);
                        }
                        pending=brain.Decide("qwen2.5:7b",sim,batch,true,cancel.Token,includeReason:false,keyedOutput:true,packedAir:packed);
                    }
                    else next=now+1;
                }
                await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            }
            bool cancelledAtEnd=pending!=null;cancel.Cancel();if(pending!=null)await pending;
            GD.Print(JsonSerializer.Serialize(new{metric="LIVE_AIR_RESULT",packed,hybrid,service,ruleOrders,servicing=drones.Count(u=>u.Alive&&u.ServiceBay>=0),credits=sim.Teams[0].Credits,maxDueWaitSeconds=maxDueWait,maxInferenceSeconds,wallSeconds=clock.Elapsed.TotalSeconds,simulationSeconds=sim.Time-220,calls,applied,rejected,errors,maxSchedulingAge=maxAge,survivingDrones=drones.Count(u=>u.Alive),dronesNeverDecided=drones.Count(u=>u.Decisions==0),survivingEnemyGround=sim.MobileCount(1),cancelledAtEnd,finished=sim.Finished,simulationFrozenDuringInference=false,renderingMeasured=false}));
            tree.Quit(errors==0?0:1);
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
}
