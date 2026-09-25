// NavalModelAudit.cs — 运行海军模型控制场景并记录行为。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
/// <summary>运行海军模型控制场景并记录行为。</summary>
public static class NavalModelAudit
{
    public static async Task Run(SceneTree tree)
    {
        try
        {
            using var brain=new OllamaBrain();using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(90));
            foreach(bool basic in new[]{false,true})
            {
                var sim=new Simulation(2,Faction.Bastion,Faction.Veil,expandedMap:false){ComputerEnabled=false,Time=250};sim.MutableUnits.RemoveAll(u=>!u.Building);
                var ship=sim.Spawn(0,Kind.Tidebreaker,new(10,3));ship.AiLevel=basic?0:1;
                var enemy=sim.Spawn(1,Kind.Tidebreaker,new(14,3));sim.Spawn(1,Kind.Kestrel,new(11,3));sim.RefreshVision();sim.BeginAiRequest(ship);
                var reply=await brain.Decide("qwen2.5:7b",sim,new[]{ship},true,timeout.Token,includeReason:false,keyedOutput:true);
                if(reply.Error!=""||reply.Decisions.Count!=1)throw new Exception("Naval model contract failed: "+reply.Error);
                var d=reply.Decisions.Single();bool applied=sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true,out var rejection);
                GD.Print(JsonSerializer.Serialize(new{audit="NAVAL_MODEL",model="qwen2.5:7b",basic,reply.Seconds,reply.PromptTokens,reply.OutputTokens,d.Action,d.Target,applied,rejection,enemy=enemy.Id}));
                if(!applied)throw new Exception("Naval model returned illegal command: "+rejection);
                for(int i=0;i<60;i++)sim.Tick(1f/30);
                if(enemy.Hp==enemy.MaxHp||!sim.SeaWalkable(Simulation.Cell(ship.Position)))throw new Exception("Model-controlled ship failed surface engagement or water constraint");
            }
            var live=new Simulation(2,expandedMap:false){ComputerEnabled=false,Time=250};live.MutableUnits.RemoveAll(u=>!u.Building);
            var vessel=live.Spawn(0,Kind.Tidebreaker,new(10,3));live.RefreshVision();live.BeginAiRequest(vessel);
            var pending=brain.Decide("qwen2.5:7b",live,new[]{vessel},true,timeout.Token,includeReason:false,keyedOutput:true);
            var start=vessel.Position;live.Order(vessel,"move",-1,new(1,1),"Player overrides pending model",true);
            var goal=vessel.Goal;float began=live.Time;int ticks=0;
            var clock=System.Diagnostics.Stopwatch.StartNew();double previous=0,accumulator=0;
            while(!pending.IsCompleted)
            {
                await tree.ToSignal(tree.CreateTimer(.01),SceneTreeTimer.SignalName.Timeout);
                double now=clock.Elapsed.TotalSeconds;accumulator+=Math.Min(.1,now-previous);previous=now;
                while(accumulator>=1.0/30){live.TickHybridAi();live.Tick(1f/30);accumulator-=1.0/30;ticks++;}
            }
            var late=await pending;
            if(late.Error!=""||late.Decisions.Count!=1)throw new Exception("Live naval inference failed: "+late.Error);
            var decision=late.Decisions.Single();bool accepted=live.Apply(decision.Id,decision.Revision,decision.Action,decision.Target,decision.Reason,true,out var staleReason);
            if(accepted||staleReason!="Order revision changed"||ticks==0||vessel.Position.DistanceTo(start)<.01f||vessel.Source!="Player"||vessel.Goal!=goal)
                throw new Exception("Pending naval inference blocked simulation or replaced player movement");
            GD.Print(JsonSerializer.Serialize(new{audit="NAVAL_MODEL_IN_FLIGHT",late.Seconds,ticks,simulationAdvanced=live.Time-began,moved=vessel.Position.DistanceTo(start),accepted,staleReason}));
            GD.Print("NAVAL_MODEL_OK: two frozen engagement requests applied; third request ran alongside simulation and respected player override; bounded fixture, not full-match validation");tree.Quit();
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
}
