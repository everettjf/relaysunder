// ResponsiveMovementTests.cs — 验证 revision 24 的路线刷新：等待预算时保留路线、按单位错开刷新，以及移动方式随存档和回放保存。
// 学习顺序：SimulationPathfinding.cs（RequestPath、DrainRepaths）→ RuleCapabilities.cs → 当前测试。
// 使用方式：自检入口以固定模拟步运行；同时对比 revision 23 旧行为，不连接模型。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class ResponsiveMovementTests
{
    private static Simulation World(int revision)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=revision};
        s.Rocks.Clear();s.Water.Clear();s.MutableUnits.Clear();
        s.Spawn(0,Kind.Base,new(1,1));s.Spawn(1,Kind.Base,new(60,60));return s;
    }

    // Twenty tanks cross open ground together and form up. Grid routes cost Manhattan time, so the rear of the
    // group needs about 45 seconds; after 80 seconds every unit should have finished its order.
    private static (int Idle,int Near,float[] Refresh) GroupMove(int revision)
    {
        var s=World(revision);
        var tanks=Enumerable.Range(0,20).Select(i=>s.Spawn(0,Kind.Tank,new(6+i%5*2,6+i/5*2))).ToArray();
        var battle=new BattleSession{World=s};
        var target=new Vector2(34,30);
        battle.Orders.Issue(0,tanks.Select(u=>u.Id).ToHashSet(),target,-1,-1,false,false,false);
        var refresh=tanks.Select(u=>u.RepathAt).ToArray();
        for(int tick=0;tick<2400;tick++)s.Tick(1f/30);
        return (tanks.Count(u=>u.CurrentAction==UnitAction.Hold),tanks.Count(u=>u.Position.DistanceTo(target)<7),refresh);
    }

    // Thirty moving tanks all due for a route refresh on the same tick: only eight searches fit in the budget.
    private static (int Waiting,int WaitingWithRoute) RefreshBurst(int revision)
    {
        var s=World(revision);
        var tanks=Enumerable.Range(0,30).Select(i=>s.Spawn(0,Kind.Tank,new(4+i%6*2,20+i/6*2))).ToArray();
        foreach(var tank in tanks)s.Order(tank,"move",-1,tank.Position+new Vector2(30,0),"Player order",true);
        for(int tick=0;tick<60;tick++)s.Tick(1f/30);
        foreach(var tank in tanks)tank.RepathAt=s.Time;
        s.Tick(1f/30);
        var waiting=tanks.Where(u=>s.PathPending(u)).ToArray();
        return (waiting.Length,waiting.Count(u=>u.Path.Count>0));
    }

    internal static void Run(Action<bool,string> check)
    {
        var old=GroupMove(23);var current=GroupMove(24);
        GD.Print($"RESPONSIVE_MOVEMENT after 80s finished r23={old.Idle} r24={current.Idle} of 20; near r23={old.Near} r24={current.Near}");
        check(current.Idle>=18&&current.Idle>old.Idle,$"movement: revision 24 formation finishes the order ({current.Idle}/20 vs revision 23 {old.Idle}/20)");
        check(current.Near==20,$"movement: revision 24 brings the whole group to the destination ({current.Near}/20)");
        check(current.Refresh.Distinct().Count()>1&&old.Refresh.Distinct().Count()==1,"movement: revision 24 spreads refresh timers across the group; revision 23 keeps one shared timer");
        var burstOld=RefreshBurst(23);var burstNew=RefreshBurst(24);
        GD.Print($"RESPONSIVE_MOVEMENT refresh burst waiting r23={burstOld.Waiting} (with route {burstOld.WaitingWithRoute}) r24={burstNew.Waiting} (with route {burstNew.WaitingWithRoute})");
        check(burstOld.Waiting>0&&burstOld.WaitingWithRoute==0,"movement: revision 23 units waiting for a refresh stand still without a route");
        check(burstNew.Waiting>0&&burstNew.WaitingWithRoute==burstNew.Waiting,"movement: revision 24 units keep walking their route while a refresh waits for budget");

        // The movement mode belongs to the world and travels with saves and replays.
        bool preference=Simulation.EightWayMovement;
        try
        {
            Simulation.EightWayMovement=true;
            var s=World(24);
            check(s.EightWayRoutes,"movement: a new world takes the player's eight-way preference");
            Simulation.EightWayMovement=false;
            var saved=SaveGame.Encode(s.Snapshot());
            check(Simulation.Restore(SaveGame.Decode(saved)).EightWayRoutes,"movement: a save restores its own movement mode, not the viewer's setting");
            var archived=s.Snapshot();archived.EightWayRoutes=null;
            check(!Simulation.Restore(archived).EightWayRoutes,"movement: an archived record without the field keeps following the viewer's setting");
        }
        finally{Simulation.EightWayMovement=preference;}

        // The replay fixture keeps the map's own terrain: saves carry rocks but water comes from the map, so a
        // world with cleared lakes would not be the world the recording restores.
        var (log,report)=ReplayRunner.RecordAndVerify("responsive-movement",()=>
        {
            var world=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=24};
            var home=world.Base(0).Position;
            var cells=Enumerable.Range(-6,13).SelectMany(x=>Enumerable.Range(-6,13).Select(y=>home+new Vector2(x,y)))
                .Where(p=>p.DistanceTo(home)>=3&&world.Walkable(Simulation.Cell(p))&&!world.Units.Any(u=>u.Position.DistanceTo(p)<2))
                .OrderBy(p=>p.DistanceSquaredTo(home)).ThenBy(p=>p.X).ThenBy(p=>p.Y).ToList();
            var placed=new System.Collections.Generic.List<Vector2>();
            foreach(var cell in cells){if(placed.All(p=>p.DistanceTo(cell)>=2))placed.Add(cell);if(placed.Count==12)break;}
            foreach(var cell in placed)world.Spawn(0,Kind.Tank,cell);
            return world;
        },600,(world,tick)=>
        {
            if(tick!=0)return;
            var home=world.Base(0).Position;
            var goal=Enumerable.Range(8,10).Select(d=>home+new Vector2(d,d*.6f)).First(p=>world.Walkable(Simulation.Cell(p)));
            var battle=new BattleSession{World=world};
            battle.Orders.Issue(0,world.Units.Where(u=>u.Team==0&&u.Kind==Kind.Tank).Select(u=>u.Id).ToHashSet(),goal,-1,-1,false,false,false);
        },_=>{},hybridRuleLayer:false);
        check(log.Entries.Count>0&&report.Contains("REPLAY_MATCH_OK"),"movement: revision 24 group movement replays exactly: "+report);
    }
}
