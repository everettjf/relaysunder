// ComputerNavyTests.cs — 回归验证：判断海军经济条件并规划船厂与舰队生产。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：判断海军经济条件并规划船厂与舰队生产。</summary>
public static class ComputerNavyTests
{
    /// <summary>回归验证：判断海军经济条件并规划船厂与舰队生产；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        Simulation Ready(int map)
        {
            var s=new Simulation(map,expandedMap:false){Time=240};s.Teams[1].Credits=20000;
            s.Spawn(1,Kind.Factory,new(19,10));s.Spawn(1,Kind.Refinery,new(19,13));s.Spawn(1,Kind.Barracks,new(21,13));
            s.Spawn(1,Kind.PowerPlant,new(23,13));s.Spawn(1,Kind.PowerPlant,new(23,10));s.Spawn(1,Kind.PowerPlant,new(23,16));
            s.Spawn(1,Kind.Harvester,new(20,12));s.Spawn(1,Kind.DroneBay,new(18,8));return s;
        }
        foreach(var difficulty in Enum.GetValues<OpponentDifficulty>())
        {
            var natural=new Simulation(2,Faction.Bastion,Faction.Veil,expandedMap:false){Difficulty=difficulty};
            // Isolate natural economic progression: player does not develop, and cores
            // are replenished to prevent early victory ending the production sample.
            // No computer money, technology, units or production time are injected.
            for(int i=0;i<12600;i++)
            {
                natural.Base(0).Hp=natural.Base(0).MaxHp;natural.Base(1).Hp=natural.Base(1).MaxHp;
                natural.TickHybridAi();natural.Tick(1f/30);
            }
            GD.Print($"NAVAL_NATURAL {difficulty} time={natural.Time} credits={natural.Teams[1].Credits} reserved={natural.ReservedMobileCount(1)} units={string.Join(",",natural.Units.Where(u=>u.Team==1&&u.Alive).Select(u=>$"{u.Kind}:{u.Position}:{u.Construction}:q{u.Queue.Count}"))}");
            int target=difficulty==OpponentDifficulty.Relaxed?1:2;
            check(natural.Has(1,Kind.Shipyard)&&natural.Units.Count(u=>u.Team==1&&u.Kind==Kind.Tidebreaker&&u.Ready)==target,
                $"{difficulty} natural starting economy completes naval fleet within seven minutes");
            check(natural.ReservedMobileCount(1)<=Difficulties.Get(difficulty).ArmyTarget&&natural.Teams[1].Credits>=0,
                $"{difficulty} natural naval development respects army and credit limits");
        }
        var dry=Ready(0);check(dry.PlannedShipyard(1)==null,"computer skips navy on land-only map");
        var candidateProbe=Ready(2);
        foreach(bool expansion in new[]{false,true})foreach(bool relay in new[]{false,true})
        {
            candidateProbe.ExpandingBuildArea=expansion;candidateProbe.RelayOwner=relay?1:-1;
            bool fullScan=Enumerable.Range(0,candidateProbe.Width).Any(x=>Enumerable.Range(0,candidateProbe.Height)
                .Any(y=>candidateProbe.CanBuild(1,Kind.Shipyard,new(x,y))==""));
            bool bounded=candidateProbe.ComputerBuildCandidates(1,candidateProbe.Base(1).Position)
                .Any(p=>candidateProbe.CanBuild(1,Kind.Shipyard,p)=="");
            check(fullScan==bounded,$"shipyard planning preserves coastal availability: expansion={expansion}, relay={relay}");
        }
        candidateProbe.Rocks.UnionWith(candidateProbe.Water);
        check(candidateProbe.PlannedShipyard(1)==null,"shipyard planner rejects a sea with no traversable shore");
        var sim=Ready(2);check(sim.PlannedShipyard(1)==Kind.Shipyard,"established coastal economy plans shipyard");
        sim.Teams[1].Credits=749;check(sim.PlannedShipyard(1)==null,"naval construction preserves economic reserve");sim.Teams[1].Credits=20000;
        sim.Tick(.1f);
        var yard=sim.Units.SingleOrDefault(u=>u.Team==1&&u.Kind==Kind.Shipyard);
        check(yard!=null&&sim.Shoreline(Simulation.Cell(yard.Position)),"computer actually places shipyard on legal coast");
        check(sim.PlannedShipyard(1)==null,"computer does not duplicate unfinished shipyard");
        for(int i=0;i<2700;i++)sim.Tick(1f/30);
        var ships=sim.Units.Where(u=>u.Team==1&&u.Kind==Kind.Tidebreaker&&u.Ready).ToArray();
        check(ships.Length==2&&sim.CountWithQueues(1,Kind.Tidebreaker)==2,"computer completes two frigates and respects fleet cap");
        check(ships.All(u=>sim.SeaWalkable(Simulation.Cell(u.Position))),"computer-produced frigates remain on water");
        var raid=new Simulation(2,expandedMap:false){Time=240,ComputerEnabled=false};raid.MutableUnits.RemoveAll(u=>!u.Building);
        var frigate=raid.Spawn(1,Kind.Tidebreaker,new(21,3));
        var coastal=raid.Spawn(0,Kind.Refinery,new(6,6));raid.RefreshVision();
        check(!raid.CanSee(1,coastal),"naval patrol fixture begins with hidden coastal target");
        raid.ComputerEnabled=true;raid.TickHybridAi();
        check(frigate.Source=="Rules"&&frigate.Action=="move"&&frigate.Target==-1&&frigate.Path.All(p=>raid.SeaWalkable(Simulation.Cell(p))),"computer scouts coastline without hidden target coordinates");
        int revision=frigate.Revision;raid.TickHybridAi();check(frigate.Revision==revision,"ongoing naval reconnaissance keeps stable orders");
        // Suppress the economy director while retaining naval tactical behavior.
        raid.Teams[1].Credits=0;
        for(int i=0;i<1800&&coastal.Hp==coastal.MaxHp;i++){raid.TickHybridAi();raid.Tick(1f/30);}
        raid.TickHybridAi();
        check(coastal.Hp<coastal.MaxHp&&raid.CanSee(1,coastal)&&frigate.Action=="attack","computer frigate discovers and attacks coastal structure during real patrol");
        raid.Order(frigate,"move",-1,new(18,2),"Model maneuver");frigate.Source="Model";revision=frigate.Revision;
        raid.TickHybridAi();check(frigate.Source=="Model"&&frigate.Revision==revision,"naval patrol preserves explicit model maneuver");

        var explored=new Simulation(2,expandedMap:false){Time=180};explored.MutableUnits.RemoveAll(u=>!u.Building);explored.Teams[1].Credits=0;
        var patrol=explored.Spawn(1,Kind.Tidebreaker,new(21,3));
        var coastalTarget=explored.Spawn(0,Kind.Refinery,new(6,6));
        for(int x=0;x<explored.Width;x++)for(int y=0;y<explored.Height;y++)explored.Explored[1,x,y]=true;
        explored.RefreshVision();explored.TickHybridAi();
        check(patrol.Action=="move"&&patrol.Goal.X<10&&patrol.Path.All(p=>explored.SeaWalkable(Simulation.Cell(p))),"naval patrol: fully explored coast still launches a public-sector patrol at three minutes");
        for(int i=0;i<1800&&coastalTarget.Hp==coastalTarget.MaxHp;i++){explored.TickHybridAi();explored.Tick(1f/30);}
        check(coastalTarget.Hp<coastalTarget.MaxHp,"naval patrol: revealed-map frigate actually reaches and engages enemy coastline");
        check(!explored.CanSee(1,explored.Base(0))&&explored.Base(0).Hp==explored.Base(0).MaxHp,"naval patrol: explored inland core still requires current allied vision before firing");

    }
}
