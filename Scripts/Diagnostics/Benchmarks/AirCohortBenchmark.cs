// AirCohortBenchmark.cs — 运行空中批次决策的控制实验。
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
/// <summary>运行空中批次决策的控制实验。</summary>
public static class AirCohortBenchmark
{
    public static async Task Run(SceneTree tree)
    {
        try
        {
            using var brain=new OllamaBrain();using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(3));
            string model=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--benchmark-model="))?.Split('=',2)[1]??"qwen2.5:7b";
            bool pass=true;
            foreach(var kind in OS.GetCmdlineUserArgs().Contains("--air-idle-only")?Array.Empty<Kind>():new[]{Kind.Wisp,Kind.Hornet})
            {
                var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
                sim.Spawn(1,Kind.Harvester,new(6,8));sim.Spawn(1,Kind.Sentinel,new(19,10));
                var batch=Enumerable.Range(0,8).Select(i=>
                {
                    var unit=sim.Spawn(0,kind,i%2==1?new(16,10):new(4,8));
                    if(i%4!=0)unit.Hp=14;
                    if(i%4==3)unit.AiLevel=0;
                    return unit;
                }).ToArray();
                sim.RefreshVision();
                var result=await brain.Decide(model,sim,batch,true,timeout.Token,includeReason:false,keyedOutput:true,packedAir:OS.GetCmdlineUserArgs().Contains("--packed-air"));
                if(result.Error!=""||result.Decisions.Count!=batch.Length)throw new Exception("Cohort contract failed: "+result.Error);
                foreach(var unit in batch)
                {
                    var d=result.Decisions.Single(x=>x.Id==unit.Id);
                    bool threatened=BattleObservation.IncomingThreats(sim,unit)>0;
                    bool shouldRetreat=unit.AiLevel==1&&unit.Hp<unit.MaxHp*.25f&&threatened;
                    bool accepted=sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true);
                    bool useful=accepted&&(shouldRetreat?d.Action=="retreat":d.Action!="retreat")&&
                        (threatened||kind!=Kind.Wisp||d.Action=="scout");
                    pass&=useful;
                    GD.Print(JsonSerializer.Serialize(new{metric="AIR_COHORT",model,kind=kind.ToString(),id=unit.Id,hp=unit.Hp,aiLevel=unit.AiLevel,threatened,shouldRetreat,action=d.Action,target=d.Target,accepted,useful,batchSeconds=result.Seconds,outputTokens=result.OutputTokens,inputTokens=result.PromptTokens,prefillSeconds=result.PromptSeconds,generationSeconds=result.OutputSeconds,packedAir=OS.GetCmdlineUserArgs().Contains("--packed-air")}));
                }
            }
            bool opening=OS.GetCmdlineUserArgs().Contains("--air-opening");
            var idle=new Simulation(expandedMap:false){ComputerEnabled=false,Time=opening?60:220};idle.MutableUnits.RemoveAll(u=>!u.Building);
            int count=int.TryParse(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--air-idle-count="))?.Split('=',2)[1],out var requestedCount)?Math.Clamp(requestedCount,1,8):8;
            bool reasons=OS.GetCmdlineUserArgs().Contains("--air-reasons");
            bool named=OS.GetCmdlineUserArgs().Contains("--air-named-output");
            var raiders=Enumerable.Range(0,count).Select(i=>idle.Spawn(0,Kind.Hornet,new(4+i*.2f,8))).ToArray();idle.RefreshVision();
            var launch=await brain.Decide(model,idle,raiders,true,timeout.Token,compact:!named,includeReason:reasons||named,keyedOutput:!named,packedAir:OS.GetCmdlineUserArgs().Contains("--packed-air"));
            if(launch.Error!=""||launch.Decisions.Count!=count)throw new Exception("Idle raid cohort contract failed: "+launch.Error);
            foreach(var d in launch.Decisions)
            {
                bool accepted=idle.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true);
                string expected=opening?"hold":"advance";
                bool useful=accepted&&d.Action==expected;pass&=useful;
                GD.Print(JsonSerializer.Serialize(new{metric="AIR_IDLE_RAID",model,count,reasons,named,time=idle.Time,expected,id=d.Id,action=d.Action,target=d.Target,reason=d.Reason,accepted,useful,seconds=launch.Seconds}));
            }
            if(!pass)throw new Exception("Per-unit air cohort quality gate failed");
            tree.Quit();
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
}
