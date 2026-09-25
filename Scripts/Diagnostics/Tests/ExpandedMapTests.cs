// ExpandedMapTests.cs — 回归验证扩展地图的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Text.Json.Nodes;
namespace SignalFront;
/// <summary>回归验证扩展地图的正常路径与边界条件。</summary>
internal static class ExpandedMapTests
{
    /// <summary>回归验证扩展地图的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        for(int map=0;map<Maps.LegacyCount;map++)
        {
            var sim=new Simulation(map){ComputerEnabled=false};
            check(sim.Width==48&&sim.Height==36&&sim.Base(0).Position.DistanceTo(sim.Base(1).Position)==33,
                $"expanded map {map}: 1728 playable cells and 33-tile core separation");
            foreach(int team in new[]{0,1})
            {
                var start=sim.Units.First(u=>u.Team==team&&u.Kind==Kind.Infantry).Position;
                check(Simulation.PathLength(start,sim.FindPath(start,sim.Approach(sim.Base(1-team).Position,start)))>=29&&
                    sim.FindPath(start,sim.RelayPosition).Count>0&&sim.Ores.All(o=>sim.FindPath(start,o.Position).Count>0),
                    $"expanded map {map}/{team}: distant enemy, relay and every deposit have land routes");
                check(!sim.CanSee(team,sim.Base(1-team))&&sim.KnownOreAmount(team,sim.Ores[team])==8000,
                    $"expanded map {map}/{team}: own economy known; enemy core remains concealed");
            }
            sim.RelayOwner=0;sim.RefreshVision();
            check(sim.IsVisible(0,sim.RelayPosition)&&sim.Ores.Skip(2).All(o=>sim.InBuildArea(0,o.Position)),
                $"expanded map {map}: relay reveals its actual sector and enables forward ore construction");
            if(map==2)
                check(Simulation.PathLength(new(7,7),sim.FindPath(new(7,7),new(40,7),true))>=32f&&
                    sim.Units.Where(u=>!u.Seaborne).All(u=>sim.Terrain(Simulation.Cell(u.Position))),
                    "expanded coast: connected 48-tile sea and legal land starts");
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
            check(restored.ExpandedMap&&restored.Width==48&&restored.Height==36&&restored.RelayPosition==sim.RelayPosition&&
                restored.Base(1).Position==sim.Base(1).Position&&restored.IsVisible(0,sim.RelayPosition),
                $"expanded map {map}: save roundtrip retains geometry, starts and relay vision");
            var economy=new Simulation(map);
            for(int tick=0;tick<4500;tick++){economy.TickHybridAi();economy.Tick(1f/30);}
            GD.Print($"EXPANDED_ECONOMY map={map} earned={economy.Teams[1].Earned} produced={economy.Teams[1].Produced} units="+
                string.Join(";",economy.Units.Where(u=>u.Team==1&&u.Alive&&(u.Building||u.Kind==Kind.Harvester)).Select(u=>$"{u.Kind}:{u.Position}:{u.Goal}:cargo{u.Cargo}:path{u.Path.Count}:{u.Reason}")));
            check(economy.Teams[1].Earned>=1600&&economy.Teams[1].Produced>=8&&economy.Has(1,Kind.Factory),
                $"expanded map {map}: opponent delivers ore and produces a paid army by 150 seconds");
            var old=new Simulation(map,expandedMap:false);
            var json=JsonNode.Parse(SaveGame.Encode(old.Snapshot()))!;
            json["Version"]=2;json.AsObject().Remove("ExpandedMap");
            var legacy=Simulation.Restore(SaveGame.Decode(json.ToJsonString()));
            check(!legacy.ExpandedMap&&legacy.Width==24&&legacy.Height==20&&legacy.Base(1).Position==new Vector2(21,10)&&
                legacy.RelayPosition==new Vector2(12,10)&&legacy.Water.SetEquals(old.Water),
                $"legacy map {map}: v2 save restores exact compact terrain and coordinates");
        }
    }
}
