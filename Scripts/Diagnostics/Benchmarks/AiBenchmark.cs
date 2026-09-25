// AiBenchmark.cs — 运行 AI 协议、兵种与策略请求的控制实验。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Fixture、SharedFacts、Batches、AirRoles。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
/// <summary>运行 AI 协议、兵种与策略请求的控制实验。</summary>
public static class AiBenchmark
{
    private static string Model=>OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--benchmark-model="))?.Substring("--benchmark-model=".Length)??"qwen2.5:7b";
    private static (Simulation Sim,Unit[] Batch) Fixture(int phase,bool dense)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Spawn(0,Kind.Rocket,new(3,8));sim.Spawn(0,Kind.Artillery,new(3,11));sim.RefreshVision();
        var batch=sim.Units.Where(u=>!u.Building&&u.Team==0).OrderByDescending(u=>u.Kind is Kind.Rocket or Kind.Artillery or Kind.Harvester).Take(4).ToArray();
        sim.Time=phase;
        if(phase>0){var tank=sim.Spawn(0,Kind.Tank,new(17,10));tank.Hp=100;var medic=sim.Spawn(0,Kind.Medic,new(16,10));var rocket=sim.Spawn(0,Kind.Rocket,new(17,9));var siege=sim.Spawn(0,Kind.Artillery,new(16,11));batch=new[]{tank,medic,rocket,siege};sim.RefreshVision();}
        if(dense){foreach(int team in new[]{0,1})while(sim.MobileCount(team)<24)sim.Spawn(team,Kind.Infantry,new(phase==0?(team==0?4:19):(team==0?16:19),8+sim.MobileCount(team)%4));sim.RefreshVision();}
        return (sim,batch);
    }
    public static async Task SharedFacts(SceneTree tree)
    {
        try
        {
            using var brain=new OllamaBrain();using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(4));
            var kindArg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--shared-facts-kind="));
            Kind? cohortKind=kindArg==null?null:kindArg.Split('=')[1] switch{"tank"=>Kind.Tank,"artillery"=>Kind.Artillery,_=>throw new Exception("Expected tank or artillery")};
            bool allValid=true;
            bool criticalCase=cohortKind!=null||OS.GetCmdlineUserArgs().Contains("--shared-facts-critical");
            foreach(bool homogeneous in criticalCase?new[]{true}:new[]{false,true})
            foreach(bool shared in new[]{false,true,true,false})
            {
                var (sim,roles)=Fixture(220,true);
                var batch=homogeneous?sim.Units.Where(u=>u.Team==0&&u.Kind==Kind.Infantry).Take(8).ToArray():roles;
                if(cohortKind is { } kind)
                {
                    sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
                    batch=Enumerable.Range(0,8).Select(i=>sim.Spawn(0,kind,new Vector2(17,8+i%4))).ToArray();
                    for(int i=0;i<batch.Length;i++){batch[i].Faction=i<4?Faction.Bastion:Faction.Veil;batch[i].Hp=batch[i].MaxHp;}
                    for(int i=0;i<4;i++)sim.Spawn(1,Kind.Infantry,new Vector2(19,8+i));
                }
                if(criticalCase)
                {
                    for(int i=0;i<batch.Length;i++)
                    {
                        batch[i].Position=new Vector2(17,8+i%4);
                        batch[i].Hp=batch[i].MaxHp*(i%4>=2?.2f:1);
                        batch[i].AiLevel=i%4==3?0:1;
                    }
                    sim.RefreshVision();
                }
                var expectedRetreat=batch.ToDictionary(u=>u.Id,u=>u.AiLevel>0&&u.Hp<u.MaxHp*u.RetreatThreshold&&BattleObservation.IncomingThreats(sim,u)>0);
                var reply=await brain.Decide(Model,sim,batch,true,timeout.Token,includeReason:false,keyedOutput:true,sharedFacts:shared);
                bool valid=reply.Error==""&&reply.Decisions.Count==batch.Length;
                foreach(var d in reply.Decisions)valid&=sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true);
                bool roleValid=!criticalCase||reply.Decisions.All(d=>(d.Action=="retreat")==expectedRetreat[d.Id]);
                bool objectiveValid=cohortKind!=Kind.Artillery||reply.Decisions.All(d=>expectedRetreat[d.Id]||d.Action=="attack"&&d.Target==sim.Base(1).Id);
                allValid&=valid&&roleValid&&objectiveValid;
                GD.Print(JsonSerializer.Serialize(new{metric="SHARED_FACTS",cohortKind=cohortKind?.ToString(),homogeneous,criticalCase,shared,valid,roleValid,objectiveValid,reply.Seconds,reply.PromptTokens,reply.PromptSeconds,reply.OutputTokens,decisions=reply.Decisions,error=reply.Error}));
                if(!valid)throw new Exception("Shared facts response failed application");
                Rollout(sim,batch,$"shared={shared} homogeneous={homogeneous}");
            }
            tree.Quit(allValid?0:1);
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
    public static async Task Batches(SceneTree tree)
    {
        try
        {
            using var brain=new OllamaBrain();using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(8));
            bool allValid=true;bool keyed=OS.GetCmdlineUserArgs().Contains("--keyed-output");
            foreach(int size in new[]{4,8,8,4})
            {
                var (sim,roles)=Fixture(220,true);
                var army=roles.Concat(sim.Units.Where(u=>u.Team==0&&!u.Building&&u.Alive&&!roles.Contains(u)).OrderBy(u=>u.Id)).ToArray();
                int accepted=0,requested=0;double seconds=0;int input=0,output=0;
                foreach(var batch in army.Chunk(size))
                {
                    var result=await brain.Decide(Model,sim,batch,true,timeout.Token,includeReason:false,keyedOutput:keyed);
                    requested+=batch.Length;seconds+=result.Seconds;input+=result.PromptTokens;output+=result.OutputTokens;
                    foreach(var d in result.Decisions)
                    {
                        bool ok=sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true);if(ok)accepted++;
                        GD.Print($"BATCH_ORDER size={size} id={d.Id} role={sim.Get(d.Id)?.Kind} action={d.Action} target={d.Target} accepted={ok}");
                    }
                    GD.Print(System.Text.Json.JsonSerializer.Serialize(new{metric="BATCH_CALL",model=Model,keyed,size,requested,accepted,seconds=result.Seconds,cumulativeSeconds=seconds,input=result.PromptTokens,output=result.OutputTokens,error=result.Error}));
                    if(result.Error!="")throw new Exception("Batch inference failed: "+result.Error);
                }
                GD.Print(System.Text.Json.JsonSerializer.Serialize(new{metric="ARMY_BATCH_RESULT",model=Model,keyed,size,requested,accepted,seconds,input,output}));
                if(accepted==army.Length)Rollout(sim,army,$"army / batch-{size}");
                allValid&=accepted==army.Length;
            }
            tree.Quit(allValid?0:1);
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
    public static async Task AirRoles(SceneTree tree)
    {
        try
        {
            using var brain=new OllamaBrain();using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(2));
            foreach(bool threatened in new[]{false,true})
            {
                var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};
                foreach(var u in sim.Units.Where(u=>!u.Building))u.Hp=0;
                var drone=sim.Spawn(0,Kind.Wisp,threatened?new(16,10):new(4,8));
                if(threatened){drone.Hp=14;var defense=sim.Spawn(1,Kind.Sentinel,new(19,10));defense.Cooldown=2;}
                sim.RefreshVision();
                var reply=await brain.Decide(Model,sim,new[]{drone},true,timeout.Token,includeReason:false,keyedOutput:true);
                if(reply.Error!=""||reply.Decisions.Count!=1)throw new Exception("Air inference failed: "+reply.Error);
                var d=reply.Decisions.Single();bool accepted=sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true);
                GD.Print(System.Text.Json.JsonSerializer.Serialize(new{metric="AIR_DECISION",threatened,action=d.Action,target=d.Target,accepted,seconds=reply.Seconds}));
                if(!accepted||d.Action!=(threatened?"retreat":"scout"))throw new Exception("Air role objective not selected");
                Rollout(sim,new[]{drone},threatened?"wisp / threat":"wisp / scout");
            }
            foreach(bool threatened in new[]{false,true})
            {
                var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};sim.Rocks.Clear();
                foreach(var u in sim.Units.Where(u=>!u.Building))u.Hp=0;
                var drone=sim.Spawn(0,Kind.Hornet,new(4,8));
                var target=sim.Spawn(1,Kind.Harvester,new(6,8));
                if(threatened){drone.Hp=14;var defense=sim.Spawn(1,Kind.Sentinel,new(7,8));defense.Cooldown=2;}
                sim.RefreshVision();
                var reply=await brain.Decide(Model,sim,new[]{drone},true,timeout.Token,includeReason:false,keyedOutput:true);
                if(reply.Error!=""||reply.Decisions.Count!=1)throw new Exception("Hornet inference failed: "+reply.Error);
                var d=reply.Decisions.Single();bool accepted=sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true);
                float before=target.Hp;
                for(int frame=0;frame<150;frame++)sim.Tick(1f/30);
                GD.Print(System.Text.Json.JsonSerializer.Serialize(new{metric="HORNET_DECISION",threatened,action=d.Action,target=d.Target,accepted,seconds=reply.Seconds,enemyDamage=before-target.Hp,droneHp=drone.Hp}));
                if(!accepted||(threatened?(d.Action!="retreat"||!drone.Alive):target.Hp>=before))throw new Exception("Hornet model mission failed actual combat objective");
            }
            tree.Quit();
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
    public static void Audit(SceneTree tree)
    {
        var (sim,batch)=Fixture(220,true);
        var observed=BattleObservation.Observe(sim,batch).Select(o=>o.id).ToHashSet();
        foreach(var u in batch)
        {
            var visible=sim.Units.Where(v=>v.Alive&&v.Team!=u.Team&&sim.CanSee(u.Team,v)).ToArray();
            var shootable=visible.Where(v=>u.Armed&&u.Position.DistanceTo(v.Position)>=u.MinRange&&u.Position.DistanceTo(v.Position)<=u.Range&&sim.ClearWeaponLine(u,v)).ToArray();
            GD.Print(System.Text.Json.JsonSerializer.Serialize(new{role=u.Kind.ToString(),id=u.Id,walkable=sim.Terrain(Simulation.Cell(u.Position)),visibleEnemies=visible.Select(v=>v.Id),shootable=shootable.Select(v=>v.Id),observedShootable=shootable.Where(v=>observed.Contains(v.Id)).Select(v=>v.Id),visibleBuildings=visible.Where(v=>v.Building).Select(v=>v.Id),observedBuildings=visible.Where(v=>v.Building&&observed.Contains(v.Id)).Select(v=>v.Id)}));
        }
        tree.Quit();
    }
    private static void Rollout(Simulation sim,Unit[] batch,string strategy)
    {
        float started=sim.Time;
        var initialHp=sim.Units.ToDictionary(u=>u.Id,u=>u.Hp);
        float startingCredits=sim.Teams[0].Credits;
        int shells=0;float travel=0;
        for(int frame=0;frame<450;frame++)
        {
            float previousTime=sim.Time;
            var positions=batch.ToDictionary(u=>u.Id,u=>u.Position);
            sim.Tick(1f/30);
            shells+=sim.Shells.Count(s=>s.Team==0&&s.Fired>previousTime);
            travel+=batch.Sum(u=>u.Position.DistanceTo(positions[u.Id]));
        }
        float Loss(int team)=>sim.Units.Where(u=>u.Team==team).Sum(u=>Math.Max(0,initialHp[u.Id]-Math.Max(0,u.Hp)));
        GD.Print(System.Text.Json.JsonSerializer.Serialize(new{
            metric="AI_COMBAT_ROLLOUT",strategy,simulationSeconds=sim.Time-started,
            playerNetHpLost=Loss(0),enemyNetHpLost=Loss(1),
            batchSurvivors=batch.Count(u=>u.Alive),batchHp=batch.Sum(u=>Math.Max(0,u.Hp)),
            enemyCoreHp=Math.Max(0,sim.Base(1).Hp),playerShellsFired=shells,
            batchTravel=travel,playerCreditsSpent=startingCredits-sim.Teams[0].Credits,
            finished=sim.Finished,winner=sim.Finished?sim.Winner:-1
        }));
    }
    public static void Strategies(SceneTree tree)
    {
        try
        {
            foreach(string strategy in new[]{"hold","retreat-tank","focus-core","retreat-and-focus"})
            {
                var (sim,batch)=Fixture(220,true);
                foreach(var unit in batch)
                {
                    string action="hold";int target=-1;
                    if(unit.Kind==Kind.Medic){action="repair";target=batch[0].Id;}
                    if(unit.Kind==Kind.Tank&&strategy.Contains("retreat"))action="retreat";
                    if(unit.Kind==Kind.Artillery&&strategy.Contains("focus")){action="attack";target=sim.Base(1).Id;}
                    if(!sim.Apply(unit.Id,unit.Revision,action,target,"Benchmark comparison",true))
                        throw new Exception("Comparison order rejected: "+strategy+" / "+unit.Kind);
                }
                Rollout(sim,batch,strategy);
            }
            tree.Quit();
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
    private static (Simulation Sim,Unit Unit) RoleFixture(string scenario)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};
        foreach(var u in sim.Units.Where(u=>!u.Building))u.Hp=0;
        var unit=sim.Spawn(0,scenario.StartsWith("critical")?Kind.Tank:Kind.Artillery,new(16,10));
        if(unit.Kind==Kind.Tank){unit.Hp=unit.MaxHp*.2f;sim.Spawn(1,Kind.Rocket,new(scenario=="critical-escape"?19:18,10));}
        sim.RefreshVision();return (sim,unit);
    }
    public static void RoleControls(SceneTree tree)
    {
        try
        {
            foreach(string action in new[]{"hold","retreat"})
            {
                var (sim,unit)=RoleFixture("critical-escape");
                if(!sim.Apply(unit.Id,unit.Revision,action,-1,"Explicit comparison",true))throw new Exception("Control order rejected");
                Rollout(sim,new[]{unit},"critical-escape / explicit "+action);
                if(unit.Alive!=(action=="retreat"))throw new Exception("Escape control fixture does not distinguish survival");
            }
            tree.Quit();
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
    public static async Task PackedGroundArmy(SceneTree tree)
    {
        try
        {
            using var brain=new OllamaBrain();using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(6));
            bool allValid=true;
            foreach(bool packed in new[]{false,true,true,false})
            {
                var (sim,roles)=Fixture(220,true);
                var army=roles.Concat(sim.Units.Where(u=>u.Team==0&&!u.Building&&u.Alive&&!roles.Contains(u)).OrderBy(u=>u.Id)).ToArray();
                double seconds=0;int accepted=0,input=0,output=0;
                foreach(var batch in army.Chunk(8))
                {
                    var reply=await brain.Decide(Model,sim,batch,true,timeout.Token,includeReason:false,keyedOutput:true,packedGround:packed);
                    if(reply.Error!=""||reply.Decisions.Count!=batch.Length||!reply.Decisions.Select(d=>d.Id).Order().SequenceEqual(batch.Select(u=>u.Id).Order()))
                        throw new Exception("Mixed army missing or invalid decisions: "+reply.Error);
                    foreach(var order in reply.Decisions)
                    {
                        bool ok=sim.Apply(order.Id,order.Revision,order.Action,order.Target,order.Reason,true);if(ok)accepted++;
                        GD.Print(JsonSerializer.Serialize(new{metric="GROUND_ARMY_ORDER",packed,order.Id,kind=sim.Get(order.Id)?.Kind.ToString(),order.Action,order.Target,accepted=ok}));
                    }
                    seconds+=reply.Seconds;input+=reply.PromptTokens;output+=reply.OutputTokens;
                }
                GD.Print(JsonSerializer.Serialize(new{metric="GROUND_ARMY_RESULT",model=Model,packed,requested=army.Length,accepted,seconds,input,output}));
                allValid&=accepted==army.Length;
                if(accepted==army.Length)Rollout(sim,army,$"ground transport / packed={packed}");
            }
            GD.Print("GROUND_ARMY_COMPLETE legal="+allValid+"; rollout outcomes must be reviewed before promotion");tree.Quit(allValid?0:1);
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
    public static async Task PackedGround(SceneTree tree)
    {
        try
        {
            using var brain=new OllamaBrain();using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(4));
            foreach(string scenario in new[]{"critical-tank","critical-escape","isolated-artillery"})
            foreach(bool packed in new[]{false,true,true,false})
            {
                var (sim,unit)=RoleFixture(scenario);
                var response=await brain.Decide(Model,sim,new[]{unit},true,timeout.Token,includeReason:false,keyedOutput:true,packedGround:packed);
                if(response.Error!=""||response.Decisions.Count!=1)throw new Exception("Ground transport response failed: "+response.Error);
                var order=response.Decisions.Single();bool accepted=sim.Apply(order.Id,order.Revision,order.Action,order.Target,order.Reason,true);
                GD.Print(JsonSerializer.Serialize(new{metric="PACKED_GROUND",model=Model,scenario,packed,order.Action,order.Target,accepted,response.Seconds,response.PromptTokens,response.OutputTokens,response.PromptSeconds,response.OutputSeconds}));
                if(!accepted||scenario.StartsWith("critical")&&order.Action!="retreat")throw new Exception("Ground transport regressed legal/survival behavior");
                if(scenario=="isolated-artillery"&&order.Action is not ("attack" or "hold"))throw new Exception("Ground transport regressed siege firing decision");
                Rollout(sim,new[]{unit},$"packed={packed} / {scenario}");
                if(scenario=="critical-escape"&&!unit.Alive)throw new Exception("Ground transport lost demonstrated escape survival");
            }
            GD.Print("PACKED_GROUND_COMPLETE role-quality checks passed; no native throughput or promotion claimed");tree.Quit();
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
    public static async Task Roles(SceneTree tree)
    {
        try
        {
            using var brain=new OllamaBrain();using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(3));
            foreach(string scenario in new[]{"critical-tank","critical-escape","isolated-artillery"})
            foreach(bool reasons in new[]{true,false})
            {
                var (sim,unit)=RoleFixture(scenario);
                var observation=BattleObservation.Observe(sim,new[]{unit});
                GD.Print(System.Text.Json.JsonSerializer.Serialize(new{metric="ROLE_FIXTURE",scenario,hp=unit.Hp,maxHp=unit.MaxHp,criticalHealth=unit.Hp<unit.MaxHp*.25f,incomingThreats=BattleObservation.IncomingThreats(sim,unit),terrain=sim.Terrain(Simulation.Cell(unit.Position)),observed=observation,coreClearShot=sim.ClearShot(unit.Position,sim.Base(1).Position)}));
                var result=await brain.Decide(Model,sim,new[]{unit},true,timeout.Token,true,true,reasons,leanFacts:OS.GetCmdlineUserArgs().Contains("--lean-facts"),keyedOutput:OS.GetCmdlineUserArgs().Contains("--keyed-output"));
                if(result.Error!=""||result.Decisions.Count!=1)throw new Exception("Role inference failed: "+result.Error);
                var order=result.Decisions.Single();
                bool accepted=sim.Apply(order.Id,order.Revision,order.Action,order.Target,order.Reason,true);
                GD.Print(System.Text.Json.JsonSerializer.Serialize(new{metric="ROLE_DECISION",model=Model,scenario,reasons,action=order.Action,target=order.Target,accepted,seconds=result.Seconds}));
                if(!accepted)throw new Exception("Role order rejected");
                Rollout(sim,new[]{unit},scenario+(reasons?" / reasons":" / action-only"));
            }
            tree.Quit();
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
    public static async Task Run(SceneTree tree,bool inputComparison=false,bool reasonComparison=false,bool factsComparison=false)
    {
        try
        {
            using var brain=new OllamaBrain();using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(4));
            bool allValid=true;
            foreach(int phase in new[]{0,220})
            foreach(bool compact in new[]{false,true,true,false})
            {
                var (sim,batch)=Fixture(phase,inputComparison||reasonComparison||factsComparison);
                var result=await brain.Decide(Model,sim,batch,true,timeout.Token,factsComparison||inputComparison||reasonComparison||compact,factsComparison||reasonComparison||inputComparison&&compact,!factsComparison&&(!reasonComparison||!compact),leanFacts:factsComparison&&compact);
                int accepted=0;foreach(var d in result.Decisions){bool ok=sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true);if(ok)accepted++;GD.Print($"BENCH_ORDER role={sim.Get(d.Id)?.Kind} action={d.Action} target={d.Target} accepted={ok}");}
                GD.Print($"AI_BENCH model={Model} factsComparison={factsComparison} reasonComparison={reasonComparison} inputComparison={inputComparison} phase={phase} compact={compact} seconds={result.Seconds:F2} valid={accepted}/4 promptTokens={result.PromptTokens} outputTokens={result.OutputTokens} promptSeconds={result.PromptSeconds:F2} outputSeconds={result.OutputSeconds:F2} error={result.Error}");
                if((reasonComparison||factsComparison)&&phase>0&&accepted==batch.Length)
                {
                    Rollout(sim,batch,factsComparison?(compact?"lean-facts":"full-facts"):(compact?"action-only":"reason-codes"));
                }
                allValid&=accepted==4;
                if(result.Error!="")throw new Exception("Benchmark network/format failed");
            }
            tree.Quit(allValid?0:1);
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
}
