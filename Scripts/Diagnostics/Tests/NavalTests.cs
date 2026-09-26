// NavalTests.cs — 回归验证海军规则的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证海军规则的正常路径与边界条件。</summary>
public static class NavalTests
{
    /// <summary>回归验证海军规则的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var approach=new Simulation(2,expandedMap:false){ComputerEnabled=false};
        approach.Water.Clear();approach.Rocks.Clear();
        foreach(var cell in new[]{new Vector2I(2,2),new Vector2I(2,3),new Vector2I(3,2),new Vector2I(3,3)})approach.Water.Add(cell);
        check(approach.SeaApproach(new(2,2),new(3,3))==new Vector2(2,2),"sea approach retains exact legal goal during fleet refresh");
        check(approach.SeaApproach(new(2.5f,2.5f),new(3,3))==new Vector2(3,3),"fractional sea goal retains source-distance tie breaker");
        check(approach.SeaApproach(new(2.5f,2.5f),new(2.5f,2.5f))==new Vector2(2,2),"fractional sea goal retains X/Y tie breakers");
        approach.Rocks.Add(new(2,2));
        check(approach.SeaApproach(new(2,2),new(3,3))==new Vector2(2,3),"blocked exact sea goal still selects a legal alternative");
        approach.Water.Clear();
        check(approach.SeaApproach(new(2,2),new(8,9))==new Vector2(8,9),"empty sea retains original fallback position");
        var sim=new Simulation(2,expandedMap:false){ComputerEnabled=false};sim.Teams[0].Credits=10000;
        check(sim.Water.Count==120&&!sim.Terrain(new(5,3))&&sim.SeaWalkable(new(5,3)),"coastal map separates water from ground terrain");
        check(sim.CanBuild(0,Kind.Shipyard,new(1,5)).Contains("factory"),"shipyard requires factory technology");
        sim.Spawn(0,Kind.Factory,new(4,10));sim.Spawn(0,Kind.PowerPlant,new(4,13));
        check(sim.CanBuild(0,Kind.Shipyard,new(1,8)).Contains("shoreline"),"inland shipyard placement rejected");
        check(sim.Build(0,Kind.Shipyard,new(1,5),out _),"shipyard can actually be built on reachable coast");
        var yard=sim.Units.Single(u=>u.Kind==Kind.Shipyard);
        check(sim.SeaWalkable(Simulation.Cell(yard.Rally)),"shipyard default rally points into water");
        for(int i=0;i<630;i++)sim.Tick(1f/30);
        check(yard.Ready&&sim.Enqueue(0,Kind.Tidebreaker,yard.Id,out _),"completed shipyard accepts frigate production");
        for(int i=0;i<630;i++)sim.Tick(1f/30);
        var ship=sim.Units.SingleOrDefault(u=>u.Kind==Kind.Tidebreaker);
        check(ship!=null&&sim.SeaWalkable(Simulation.Cell(ship.Position)),"frigate launches into sea after actual production");
        if(ship==null)return;
        sim.Order(ship,"move",-1,new(18,12),"Coastal transit",true);
        check(sim.SeaWalkable(Simulation.Cell(ship.Goal))&&ship.Path.Count>0&&ship.Path.All(p=>sim.SeaWalkable(Simulation.Cell(p))),"land destination resolves to a water-only coastal route");
        bool stayedAtSea=true;for(int i=0;i<600;i++){sim.Tick(1f/30);stayedAtSea&=sim.SeaWalkable(Simulation.Cell(ship.Position));}
        check(stayedAtSea&&ship.Position.DistanceTo(ship.Goal)<.5f,"frigate completes transit without crossing land");
        check(sim.FindPath(new(5,8),new(5,2)).Count==0,"ground path cannot enter sea");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(restored.Water.SetEquals(sim.Water)&&restored.Get(ship.Id) is {Seaborne:true},"naval map and frigate survive save round trip");
        var escort=sim.Spawn(0,Kind.Tidebreaker,new(15,2));
        var formation=sim.FormationSlots(new[]{ship,escort,ship},new(12,9));
        check(formation.Count==2&&formation.Values.Distinct().Count()==2&&formation.Values.All(p=>sim.SeaWalkable(Simulation.Cell(p))),"naval formation assigns distinct water destinations for a land click");
        var guard=new Simulation(2,expandedMap:false){ComputerEnabled=false,Time=200};guard.MutableUnits.RemoveAll(u=>!u.Building);
        var defender=guard.Spawn(0,Kind.Tidebreaker,new(10,3));
        var hostile=guard.Spawn(1,Kind.Tidebreaker,new(13,3));
        guard.Spawn(1,Kind.Tank,new(10,5));guard.RefreshVision();guard.TickHybridAi();
        check(defender.Source=="Rules"&&defender.Target==hostile.Id,"frigate local guard prioritizes visible hostile ships");
        int revision=defender.Revision;guard.TickHybridAi();
        check(defender.Revision==revision,"naval guard retains target without order churn");
        float hp=hostile.Hp;guard.Tick(.1f);
        check(hostile.Hp<hp,"naval guard actually damages enemy vessel");
        guard.Order(defender,"hold",-1,defender.Position,"Player sector hold",true);guard.TickHybridAi();
        check(defender.Source=="Player"&&defender.Action=="hold","manual orders retain priority over naval guard");
        defender.LockUntil=0;defender.Source="Rules";hostile.Position=new(23,0);
        guard.MutableUnits.RemoveAll(u=>u.Kind==Kind.Tank);guard.RefreshVision();guard.TickHybridAi();
        check(defender.Action=="hold"&&defender.Target==-1,"naval guard does not acquire unseen targets");
        defender.AiLevel=1;guard.Shells.Add(new(1,new(18,3),defender.Position,guard.Time,guard.Time+3));
        guard.TickHybridAi();
        check(defender.Action=="retreat"&&defender.Path.Count>0&&defender.Path.All(p=>guard.SeaWalkable(Simulation.Cell(p)))&&defender.Goal.DistanceTo(defender.Position)>1.1f,"tactical frigate evades incoming shell along a safe water route");
        var invalid=sim.Snapshot();invalid.Units.Single(u=>u.Id==ship.Id).Position=new(10,10);
        bool rejected=false;try{SaveGame.Decode(SaveGame.Encode(invalid));}catch(InvalidDataException){rejected=true;}
        check(rejected,"save validation rejects frigate placed inland");
    }
}
