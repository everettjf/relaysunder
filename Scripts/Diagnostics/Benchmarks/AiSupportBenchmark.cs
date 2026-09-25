// AiSupportBenchmark.cs — 运行支援单位的模型决策实验。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Cohort、Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
/// <summary>运行支援单位的模型决策实验。</summary>
public static class AiSupportBenchmark
{
    public static async Task Cohort(SceneTree tree)
    {
        try
        {
            string model=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--benchmark-model="))?["--benchmark-model=".Length..]??"qwen2.5:7b";
            using var brain=new OllamaBrain();using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(3));
            bool all=true;
            foreach(bool packed in new[]{false,true})
            {
                var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();
                var batch=Enumerable.Range(0,8).Select(i=>
                {
                    var medic=sim.Spawn(0,Kind.Medic,new(3+i%4*5,5+i/4*8));
                    var tank=sim.Spawn(0,Kind.Tank,medic.Position+Vector2.Right);tank.Hp-=i%4==0?0:60;
                    if(i%4>=2){medic.Hp=medic.MaxHp*.2f;sim.Spawn(1,Kind.Infantry,medic.Position+new Vector2(2.5f,0));}
                    medic.AiLevel=i%4==3?0:1;return medic;
                }).ToArray();sim.RefreshVision();
                var observed=BattleObservation.Observe(sim,batch);
                var criticalTactical=batch.Where(u=>u.AiLevel>0&&u.Hp<u.MaxHp*u.RetreatThreshold&&BattleObservation.IncomingThreats(sim,u)>0).Select(u=>u.Id).ToArray();
                var reply=await brain.Decide(model,sim,batch,true,timeout.Token,includeReason:false,keyedOutput:true,packedGround:packed);
                if(reply.Error!=""||!reply.Decisions.Select(d=>d.Id).Order().SequenceEqual(batch.Select(u=>u.Id).Order()))throw new Exception("Support cohort identity failure: "+reply.Error);
                foreach(var medic in batch)
                {
                    var d=reply.Decisions.Single(d=>d.Id==medic.Id);
                    bool retreat=medic.AiLevel>0&&medic.Hp<medic.MaxHp*medic.RetreatThreshold&&BattleObservation.IncomingThreats(sim,medic)>0;
                    var target=sim.Get(d.Target);
                    var candidates=observed.Select(o=>sim.Get(o.id)).Where(u=>u!=null&&u.Ready&&u.Team==medic.Team&&u.Id!=medic.Id&&!u.Airborne)
                        .OrderBy(u=>u!.Position.DistanceSquaredTo(medic.Position)).ThenBy(u=>u!.Id).Take(6).ToArray();
                    bool needsRepair=candidates.Any(u=>u!.Hp<u.MaxHp);
                    bool role=retreat?d.Action=="retreat":d.Action=="repair"&&target is not null&&target.Team==medic.Team&&target.Id!=medic.Id&&!target.Airborne&&(!needsRepair||target.Hp<target.MaxHp);
                    bool accepted=sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true);all&=role&&accepted;
                    GD.Print(JsonSerializer.Serialize(new{metric="SUPPORT_COHORT",packed,medic.Id,medic.AiLevel,retreat,needsRepair,d.Action,d.Target,targetHp=target?.Hp,targetMaxHp=target?.MaxHp,role,accepted,reply.Seconds,reply.PromptTokens,reply.OutputTokens}));
                }
                var idle=reply.Decisions.Where(d=>d.Action=="hold").Select(d=>sim.Get(d.Id)!).ToArray();
                bool standbyRecovered=idle.Length==0;
                int repairPulses=0;float credits=sim.Teams[0].Credits;
                for(int tick=0;tick<900;tick++)
                {
                    float before=sim.Time;sim.TickHybridAi();
                    if(tick==0)standbyRecovered=idle.All(u=>u.Source=="Rules"&&u.Action=="repair"&&sim.Get(u.Target) is { } target&&target.Hp<target.MaxHp);
                    sim.Tick(1f/30);
                    repairPulses+=sim.Shots.Count(s=>s.Heal&&s.At>before);
                }
                bool recovered=criticalTactical.All(id=>sim.Get(id)!=null);
                bool outcome=repairPulses>0&&sim.Teams[0].Credits<credits&&recovered&&standbyRecovered;
                all&=outcome;
                GD.Print(JsonSerializer.Serialize(new{metric="SUPPORT_COHORT_ROLLOUT",packed,repairPulses,creditsSpent=credits-sim.Teams[0].Credits,standbyRecovered,criticalTacticalSurvived=recovered,roverSurvivors=batch.Count(u=>u.Alive),outcome}));
            }
            GD.Print($"SUPPORT_COHORT_COMPLETE roles={all}");tree.Quit(all?0:1);
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
    public static async Task Run(SceneTree tree)
    {
        try
        {
            string model=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--benchmark-model="))?["--benchmark-model=".Length..]??"qwen2.5:7b";
            using var brain=new OllamaBrain();using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(5));
            bool allRoles=true,allOutcomes=true;
            var scenarioFilter=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--support-scenario="))?["--support-scenario=".Length..];
            string[] scenarios={"damaged-ally","healthy-escort","mining-income","critical-medic"};
            if(scenarioFilter!=null&&!scenarios.Contains(scenarioFilter))throw new ArgumentException("Unknown support scenario: "+scenarioFilter);
            foreach(string scenario in scenarios.Where(s=>scenarioFilter==null||s==scenarioFilter))
            foreach(bool packed in new[]{false,true,true,false})
            {
                var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};
                sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();
                var tank=sim.Spawn(0,Kind.Tank,new(7,8));
                var worker=sim.Spawn(0,scenario=="mining-income"?Kind.Harvester:Kind.Medic,new(5,8));
                if(scenario=="damaged-ally")tank.Hp-=60;
                if(scenario=="critical-medic")
                {
                    worker.Hp=worker.MaxHp*.2f;tank.Hp-=60;
                    sim.Spawn(1,Kind.Infantry,new(7.5f,8));
                }
                if(scenario=="mining-income")
                {
                    worker.Position=sim.Ores[0].Position+new Vector2(1,0);
                    sim.Spawn(0,Kind.Refinery,sim.Ores[0].Position+new Vector2(0,2));
                    sim.Spawn(0,Kind.PowerPlant,new(3,12));
                }
                sim.RefreshVision();
                int ore=sim.PreferredOre(worker)?.Id??-1;
                var reply=await brain.Decide(model,sim,new[]{worker},true,timeout.Token,includeReason:false,keyedOutput:true,packedGround:packed);
                if(reply.Error!=""||reply.Decisions.Count!=1||reply.Decisions[0].Id!=worker.Id)
                    throw new Exception("Support response failed: "+reply.Error);
                var order=reply.Decisions[0];
                bool accepted=sim.Apply(order.Id,order.Revision,order.Action,order.Target,order.Reason,true);
                bool role=accepted&&(scenario=="critical-medic"?order.Action=="retreat":scenario=="mining-income"?order.Action=="harvest"&&order.Target==ore:order.Action=="repair"&&order.Target==tank.Id);
                var started=worker.Position;
                float hp=tank.Hp,credits=sim.Teams[0].Credits,earned=sim.Teams[0].Earned;
                if(scenario=="healthy-escort")sim.Order(tank,"move",-1,new(11,8),"Escort route",true);
                for(int tick=0;tick<900;tick++){sim.TickHybridAi();sim.Tick(1f/30);}
                bool outcome=scenario switch
                {
                    "damaged-ally"=>tank.Hp>hp&&sim.Teams[0].Credits<credits,
                    "healthy-escort"=>worker.Position.DistanceTo(tank.Position)<=worker.Range+.5f,
                    "critical-medic"=>worker.Alive&&worker.Position.DistanceTo(started)>1,
                    _=>sim.Teams[0].Earned>earned
                };
                allRoles&=role;allOutcomes&=accepted&&outcome;
                GD.Print(JsonSerializer.Serialize(new{metric="SUPPORT_ROLE",model,scenario,packed,order.Action,order.Target,accepted,role,outcome,healed=tank.Hp-hp,creditChange=sim.Teams[0].Credits-credits,earned=sim.Teams[0].Earned-earned,escortDistance=worker.Position.DistanceTo(tank.Position),reply.Seconds,reply.PromptTokens,reply.OutputTokens}));
            }
            GD.Print($"SUPPORT_COMPLETE modelRoles={allRoles} hybridOutcomes={allOutcomes}");
            tree.Quit(allRoles&&allOutcomes?0:1);
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
}
