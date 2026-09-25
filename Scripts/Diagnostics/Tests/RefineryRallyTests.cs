// RefineryRallyTests.cs — 回归验证：校验炼矿厂集结点并关联可达矿藏。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：校验炼矿厂集结点并关联可达矿藏。</summary>
internal static class RefineryRallyTests
{
    /// <summary>回归验证：校验炼矿厂集结点并关联可达矿藏；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        var s=new Simulation(expandedMap:false){ComputerEnabled=false};s.Rocks.Clear();s.MutableUnits.RemoveAll(u=>!u.Building);
        s.Ores.Clear();s.Ores.Add(new(10000,new(3,6)));s.Ores.Add(new(10001,new(7,8)));
        var refinery=s.Spawn(0,Kind.Refinery,new(3,8));s.Spawn(0,Kind.PowerPlant,new(5,11));
        s.RefreshVision();s.Teams[0].Credits=1000;
        check(s.SetRefineryRally(refinery,new(7,8),out _)&&refinery.MiningRally==10001,"refinery rally: valid ore assignment accepted");
        check(!s.SetRefineryRally(refinery,new(14,14),out _)&&refinery.MiningRally==10001,"refinery rally: invalid point preserves previous assignment");
        s.Enqueue(0,Kind.Harvester,refinery.Id,out _);
        for(int i=0;i<1800&&!s.Units.Any(u=>u.Kind==Kind.Harvester&&u.Cargo>0);i++)s.Tick(1f/30);
        check(s.Units.Any(u=>u.Kind==Kind.Harvester&&u.Target==10001&&u.Cargo>0),"refinery rally: actual paid worker mines specified field instead of nearest field");
        string json=SaveGame.Encode(s.Snapshot("Rules only (no model)",true,1));
        check(SaveGame.Decode(json).Units.Single(u=>u.Id==refinery.Id).MiningRally==10001,"refinery rally: assignment survives save round trip");
        var legacy=System.Text.Json.Nodes.JsonNode.Parse(json)!;
        foreach(var u in legacy["Units"]!.AsArray())u!.AsObject().Remove("MiningRally");
        check(SaveGame.Decode(legacy.ToJsonString()).Units.All(u=>u.MiningRally==-1),"refinery rally: older saves default to automatic mining");
        var corrupt=System.Text.Json.Nodes.JsonNode.Parse(json)!;
        foreach(var u in corrupt["Units"]!.AsArray())if(u!["Id"]!.GetValue<int>()==refinery.Id)u["MiningRally"]=999999;
        bool rejected=false;try{SaveGame.Decode(corrupt.ToJsonString());}catch(System.IO.InvalidDataException){rejected=true;}
        check(rejected,"refinery rally: invalid saved field reference is rejected");
        foreach(var d in new[]{Vector2I.Right,Vector2I.Down,Vector2I.Left,Vector2I.Up})s.Rocks.Add(Simulation.Cell(s.Ores[1].Position)+d);
        check(!s.SetRefineryRally(refinery,s.Ores[1].Position,out _)&&s.RefineryRallyOre(refinery)==null,"refinery rally: blocked field cannot receive new miners");
        s.Rocks.Clear();
        s.Ores[1].Amount=0;s.RefreshVision();
        check(s.RefineryRallyOre(refinery)==null,"refinery rally: depleted assignment falls back to automatic selection");
        check(s.SetRefineryRally(refinery,refinery.Position,out _)&&refinery.MiningRally==-1,"refinery rally: right-clicking refinery restores automatic mining");
    }
}
