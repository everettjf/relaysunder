// ResourceSetupTests.cs — 回归验证初始资源配置的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证初始资源配置的正常路径与边界条件。</summary>
public static class ResourceSetupTests
{
    /// <summary>回归验证初始资源配置的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        foreach(int credits in new[]{1200,5000,10000})
        {
            var world=new Simulation(startingCredits:credits,wideOreFields:true);
            check(world.Teams.All(t=>t.Credits==credits),$"setup: equal starting credits {credits}");
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(world.Snapshot())));
            check(restored.Teams.All(t=>t.Credits==credits)&&restored.Ores.All(o=>o.FieldRadius==3.2f)&&restored.WorldHash()==world.WorldHash(),$"setup: credits and ore footprints survive save {credits}");
        }
        var legacy=new Simulation();check(legacy.Teams.All(t=>t.Credits==1200)&&legacy.Ores.All(o=>o.FieldRadius==0),"setup: archived constructor retains compact deposits and original credits");
        for(int map=0;map<Maps.All.Length;map++)
        {
            var world=new Simulation(map,startingCredits:5000,wideOreFields:true);
            check(world.Ores.Count==Maps.Get(map,true).Ore.Length&&world.Ores.All(o=>world.Terrain(Simulation.Cell(o.Position))),$"ore fields: map {map} preserves reachable resource nodes");
            for(int owner=0;owner<2;owner++)
            {var miner=world.Units.First(u=>u.Team==owner&&u.Kind==Kind.Harvester);var ore=world.Ores.First(o=>o.Id==miner.Target);check(world.CanReachOre(miner,ore),$"ore fields: map {map} opening miner {owner} has a route");}
        }
        var wide=new Simulation(startingCredits:5000,wideOreFields:true);var first=wide.Ores[0];
        check(wide.CanBuild(0,Kind.PowerPlant,first.Position+Vector2.Right*2)!="","ore fields: construction respects the resource footprint");
        var (_,report)=ReplayRunner.RecordAndVerify("wide-ore-fields",()=>new Simulation(startingCredits:10000,wideOreFields:true),180,(_,_)=>{},s=>s.TickHybridAi());
        check(report.Contains("REPLAY_MATCH_OK"),"ore fields: funded match replays deterministically: "+report);
    }
}
