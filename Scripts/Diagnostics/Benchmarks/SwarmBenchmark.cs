// SwarmBenchmark.cs — 构建大规模部队并采样模拟负载。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：FullArmyFixture、Fixture、Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;

/// <summary>构建大规模部队并采样模拟负载。</summary>
public static class SwarmBenchmark
{
    internal static Simulation FullArmyFixture(bool autonomousScouts=false,bool defenseHeavy=false,bool expandedTheater=false,bool strikeAircraft=false)
    {
        var sim=new Simulation(expandedTheater?5:2,expandedMap:expandedTheater){ComputerEnabled=false,Time=250};
        sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();
        for(int team=0;team<2;team++)
        {
            float shift=expandedTheater?36:0,landShift=expandedTheater?20:0;
            float home=(team==0?4:19)+shift;
            sim.Spawn(team,Kind.PowerPlant,new(home,12+landShift));sim.Spawn(team,Kind.PowerPlant,new(home,14+landShift));
            sim.Spawn(team,Kind.Factory,new(home,10+landShift));sim.Spawn(team,Kind.DroneBay,new(home,8+landShift));
            sim.Spawn(team,Kind.Shipyard,new(home,expandedTheater?20:5));
            if(defenseHeavy)
            {
                for(int i=0;i<4;i++)sim.Spawn(team,Kind.PowerPlant,new((team==0?1:22)+shift,7+i*3+landShift));
                for(int i=0;i<8;i++)sim.Spawn(team,Kind.Sentinel,new((team==0?8+i%2*2:13+i%2*2)+shift,6+i/2*3+landShift));
            }
            for(int i=0;i<Simulation.UnitCap;i++)
            {
                Kind kind=i<16?Kind.Hornet:i<32?Kind.Kestrel:i<40?Kind.Wisp:i<56?(i%2==0?Kind.Tank:Kind.Rocket):Kind.Tidebreaker;
                if(strikeAircraft&&i<16)kind=(i%4) switch{0=>Kind.Hornet,1=>Kind.Skyhammer,2=>Kind.Marauder,_=>Kind.Lifter};
                float x=team==0?6+(i%4)*.65f:15-(i%4)*.65f;
                var position=new Vector2(x+shift,i>=56?(expandedTheater?16:1)+(i%4)*.8f:6+(i/4%4)*.9f+landShift);
                if(expandedTheater&&autonomousScouts&&kind==Kind.Wisp)
                    position=sim.Base(team).Position+new Vector2(i%4,i/4%2+4);
                var unit=sim.Spawn(team,kind,position);
                if(autonomousScouts&&kind==Kind.Wisp){unit.AiLevel=1;unit.Source="Pending";}
                else sim.Order(unit,"advance",-1,new Vector2((team==0?13:8)+shift,i>=56?(expandedTheater?17:2):8+landShift),"Full-army benchmark",true);
            }
        }
        sim.RefreshVision();return sim;
    }
    internal static (Simulation Sim,Unit[] Drones) Fixture(int count)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};
        sim.MutableUnits.RemoveAll(u=>!u.Building);
        for(int i=0;i<24;i++)sim.Spawn(1,i%3==0?Kind.Tank:Kind.Infantry,new(17+i%4,3+i/4));
        var drones=Enumerable.Range(0,count).Select(i=>sim.Spawn(0,i%2==0?Kind.Wisp:Kind.Hornet,new(4+(i%8)*.7f,5+(i/8)*.7f))).ToArray();
        sim.RefreshVision();return(sim,drones);
    }
    private static void Emit(object value)=>GD.Print(JsonSerializer.Serialize(value));
    public static async Task Run(SceneTree tree)
    {
        try
        {
            bool modelPass=OS.GetCmdlineUserArgs().Contains("--swarm-model");
            using var brain=new OllamaBrain();using var cancellation=new CancellationTokenSource(TimeSpan.FromMinutes(12));
            string model=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--benchmark-model="))?.Split('=',2)[1]??"qwen2.5:7b";
            foreach(int count in new[]{16,32,64})
            {
                var (sim,drones)=Fixture(count);
                for(int i=0;i<drones.Length;i++)sim.Order(drones[i],"move",-1,new(13+(i%4)*.8f,4+(i/4)*.6f),"Benchmark movement",true);
                for(int i=0;i<60;i++)sim.Tick(1f/30);
                var samples=new double[900];long allocated=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<samples.Length;i++)
                {
                    long start=Stopwatch.GetTimestamp();sim.Tick(1f/30);
                    samples[i]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                }
                allocated=GC.GetAllocatedBytesForCurrentThread()-allocated;Array.Sort(samples);
                Emit(new{metric="SWARM_SIM",drones=count,groundUnits=24,simulationSeconds=30,medianMs=samples[450],p95Ms=samples[854],maxMs=samples[^1],allocatedBytes=allocated,survivingDrones=drones.Count(u=>u.Alive),survivingEnemyGround=sim.MobileCount(1),renderingMeasured=false});
                if(!modelPass)continue;
                (sim,drones)=Fixture(count);
                int applied=0,errors=0,rejected=0,input=0;double first=0;var wall=Stopwatch.StartNew();
                foreach(var role in drones.GroupBy(u=>u.Kind))foreach(var batch in role.Chunk(8))
                {
                    foreach(var u in batch)sim.BeginAiRequest(u);
                    var result=await brain.Decide(model,sim,batch,true,cancellation.Token,includeReason:false,keyedOutput:true,packedAir:OS.GetCmdlineUserArgs().Contains("--packed-air"));
                    input+=result.PromptTokens;
                    if(result.Error!="")errors++;
                    foreach(var d in result.Decisions)
                        if(sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true))applied++;else rejected++;
                    if(first==0)first=wall.Elapsed.TotalSeconds;
                    Emit(new{metric="SWARM_BATCH",drones=count,role=role.Key.ToString(),requested=batch.Length,seconds=result.Seconds,completedAt=wall.Elapsed.TotalSeconds,inputTokens=result.PromptTokens,appliedSoFar=applied,error=result.Error});
                }
                Emit(new{metric="SWARM_MODEL_SWEEP",drones=count,model,applied,errors,rejected,firstBatchSeconds=first,allUnitsSeconds=wall.Elapsed.TotalSeconds,inputTokens=input,simulationFrozenDuringInference=true});
                if(applied!=count||errors!=0||rejected!=0)throw new Exception("Swarm first-sweep contract failure");
            }
            tree.Quit();
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
}
