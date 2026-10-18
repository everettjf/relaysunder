// FocusedOrderTests.cs — 验证 revision 30 的红警式命令手感：显式攻击专一追击、强制向友军开火、攻城单位炮击地面、放建筑只让受影响单位重寻路、攻击移动到达后续接 Shift 路点，以及旧规则隔离、存档与回放。
// 学习顺序：Scripts/Simulation/ForcedFire.cs → Scripts/Simulation.cs（TickUnit、TickUnitMovement）→ Scripts/Simulation/SimulationPathfinding.cs（RepathAroundStructures）→ 当前测试。
// 使用方式：自检入口以固定模拟步运行；每条规则同时对比 revision 29 的旧行为，不连接模型。
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
internal static class FocusedOrderTests
{
    // Open ground with the two cores far out of the way; each scenario places its own units.
    private static Simulation World(int revision,Vector2? home=null)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=revision};
        s.Rocks.Clear();s.Water.Clear();s.MutableUnits.Clear();
        s.Spawn(0,Kind.Base,home??new(1,1));s.Spawn(1,Kind.Base,new(60,60));s.Teams[0].Credits=5000;return s;
    }
    private static void Step(Simulation s,int ticks){for(int i=0;i<ticks;i++)s.Tick(1f/30);}
    private static HashSet<int> Ids(params Unit[] units)=>units.Select(u=>u.Id).ToHashSet();

    // A tank is told to attack a rifle squad eight tiles away while a tougher decoy tank sits in range beside it.
    private static (float Moved,bool PreyKilled,bool DecoyHit,string Action) FocusChase(int revision)
    {
        var s=World(revision);
        var hunter=s.Spawn(0,Kind.Tank,new(10,20));
        var decoy=s.Spawn(1,Kind.Tank,new(12.5f,20));decoy.Hp=decoy.MaxHp*500;decoy.Cooldown=1000;
        var prey=s.Spawn(1,Kind.Infantry,new(18,20));prey.Cooldown=1000;
        s.RefreshVision();
        var start=hunter.Position;
        new BattleSession{World=s}.Orders.Issue(0,Ids(hunter),prey.Position,prey.Id,-1,false,false,false);
        Step(s,300);
        var result=(hunter.Position.DistanceTo(start),!prey.Alive,decoy.Hp<decoy.MaxHp*500,"");
        // An attack order completes once its target is dead and nothing is left in range (the decoy keeps the
        // hunter shooting until it is gone, exactly like an idle unit would).
        decoy.Hp=0;Step(s,5);
        return (result.Item1,result.Item2,result.Item3,hunter.Action);
    }

    // Ctrl/Cmd on an own unit: the selection fires on it, except the unit itself.
    private static (bool Hurt,int TargetRevision) ForceFire(int revision)
    {
        var s=World(revision);
        var tank=s.Spawn(0,Kind.Tank,new(10,20));var friend=s.Spawn(0,Kind.Infantry,new(12,20));friend.Cooldown=1000;
        int targetRevision=friend.Revision;
        new BattleSession{World=s}.Orders.Issue(0,Ids(tank,friend),friend.Position,friend.Id,-1,false,false,false,forceFire:true);
        Step(s,90);
        return (friend.Hp<friend.MaxHp,friend.Revision-targetRevision);
    }

    // Twenty tanks drive east in five rows; a power plant is placed on the route of the bottom row only.
    private static (int LostRoute,int Unchanged,int Crossing,bool Avoids,string Message) Placement(int revision)
    {
        var s=World(revision,home:new(20,22));
        var tanks=Enumerable.Range(0,20).Select(i=>s.Spawn(0,Kind.Tank,new(4+i%4*2,8+i/4*2))).ToArray();
        s.RefreshVision();
        foreach(var tank in tanks)s.Order(tank,"move",-1,tank.Position+new Vector2(30,0),"Player order",true);
        Step(s,30);
        var site=new Vector2(20,16);
        var crossing=tanks.Where(t=>t.Path.Any(p=>Simulation.Cell(p)==Simulation.Cell(site))).ToArray();
        var others=tanks.Except(crossing).ToArray();
        var before=others.ToDictionary(t=>t.Id,t=>(t.Path.Count,t.Path.Count>0?t.Path[0]:Vector2.Zero));
        bool built=s.Build(0,Kind.PowerPlant,site,out var message);
        if(!built)return (-1,-1,crossing.Length,false,message);
        int lost=tanks.Count(t=>t.Path.Count==0);
        int unchanged=others.Count(t=>before[t.Id]==(t.Path.Count,t.Path.Count>0?t.Path[0]:Vector2.Zero));
        Step(s,60);
        bool avoids=crossing.All(t=>t.Path.Count>0&&t.Path.All(p=>Simulation.Cell(p)!=Simulation.Cell(site)));
        return (lost,unchanged,crossing.Length,avoids,message);
    }

    // Attack-move to a point with a rifle squad in range of it, then a Shift-queued move further on.
    private static (Vector2 Position,int Queued,bool EnemyDead,string Action) QueuedAdvance(int revision,bool enemy)
    {
        var s=World(revision);
        var tank=s.Spawn(0,Kind.Tank,new(6,20));
        Unit? victim=enemy?s.Spawn(1,Kind.Infantry,new(16,20)):null;if(victim!=null)victim.Cooldown=1000;
        s.RefreshVision();
        var orders=new BattleSession{World=s}.Orders;
        orders.Issue(0,Ids(tank),new(14,20),-1,-1,false,false,true);
        orders.Issue(0,Ids(tank),new(14,28),-1,-1,false,true,false);
        Step(s,900);
        return (tank.Position,tank.Orders.Count,victim is not {Alive:true},tank.Action);
    }

    internal static void Run(Action<bool,string> check)
    {
        check(!World(29).Rules.FocusedAttack&&!World(29).Rules.LocalPlacementRepath&&!World(29).Rules.QueuedAdvance,"focus: revision 29 keeps the old command rules");
        check(World(30).Rules.FocusedAttack&&World(30).Rules.LocalPlacementRepath&&World(30).Rules.QueuedAdvance,"focus: revision 30 enables the focused command rules");
        check(new Simulation(0,Faction.Bastion,Faction.Veil){ModernControls=true}.Rules.FocusedAttack&&!new Simulation(0,Faction.Bastion,Faction.Veil).Rules.FocusedAttack,
            "focus: a quick skirmish with current controls gets the rules; a legacy world does not");
        check(new Simulation(participants:MatchParticipants.FreeForAll(2,true),adaptiveParticipantLayout:true).ParticipantRulesRevision>=30,"focus: a new custom battle starts at revision 30 or later");

        // 1. An explicit attack order stays on its target.
        var oldChase=FocusChase(29);var newChase=FocusChase(30);
        GD.Print($"FOCUS_CHASE r29 moved={oldChase.Moved:F2} killed={oldChase.PreyKilled} decoyHit={oldChase.DecoyHit} action={oldChase.Action}; r30 moved={newChase.Moved:F2} killed={newChase.PreyKilled} decoyHit={newChase.DecoyHit} action={newChase.Action}");
        check(oldChase.Moved<1&&!oldChase.PreyKilled&&oldChase.DecoyHit,$"focus: revision 29 stops at the first enemy in range and never reaches its target (moved {oldChase.Moved:F2})");
        check(newChase.Moved>4&&newChase.PreyKilled&&newChase.Action=="hold",$"focus: revision 30 closes in on the ordered target and completes the order once it dies (moved {newChase.Moved:F2}, {newChase.Action})");
        check(newChase.DecoyHit,"focus: revision 30 still fires at an enemy in passing while it chases");

        // 2. Force fire on an own unit.
        var oldForce=ForceFire(29);var newForce=ForceFire(30);
        check(!oldForce.Hurt,"focus: revision 29 never fires on a friendly unit");
        check(newForce.Hurt&&newForce.TargetRevision==0,"focus: revision 30 Ctrl/Cmd fires on an own unit and never orders the target against itself");

        // 3. Ground attack for siege units only.
        {
            var s=World(30);
            // Ground sight is 5.5 tiles: the point five tiles out is explored and inside the crawler's 6.5 range.
            var gun=s.Spawn(0,Kind.Artillery,new(11,20));var tank=s.Spawn(0,Kind.Tank,new(10,23));
            // A structure takes every shell where it stands; a squad would charge the crawler after the first hit.
            var victim=s.Spawn(1,Kind.PowerPlant,new(16,20));
            s.RefreshVision();
            var point=new Vector2(16,20.4f);
            var orders=new BattleSession{World=s}.Orders;
            var issued=orders.Issue(0,Ids(gun,tank),point,-1,-1,false,false,false,forceFire:true);
            check(issued.Accepted==1&&issued.GroundFireRefused==1&&gun.Action=="attack-ground"&&tank.Action=="hold",
                $"focus: ground fire is accepted for the siege crawler and refused for the tank ({issued.Accepted} accepted, {issued.GroundFireRefused} refused)");
            check(!s.Order(tank,"attack-ground",-1,point,"Player order",true),"focus: a tank cannot be ordered to fire at the ground even directly");
            check(!s.CanAttackGround(gun,new(50,20))&&!s.CanAttackGround(gun,gun.Position+new Vector2(1,0)),"focus: ground fire needs an explored point outside the minimum range");
            Step(s,150);
            check(victim.Hp<victim.MaxHp&&gun.Position.DistanceTo(new(11,20))<.1f&&gun.Action=="attack-ground",$"focus: the crawler shells the point from where it stands and keeps the order (victim {victim.Hp:F0}/{victim.MaxHp:F0})");
            // A restored world runs the computer seats again; keep the target standing where the shells land.
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(s.Snapshot())));restored.ComputerEnabled=false;
            var restoredGun=restored.Get(gun.Id)!;var restoredVictim=restored.Get(victim.Id)!;float hpBefore=restoredVictim.Hp;
            Step(restored,150);
            check(restoredGun.Action=="attack-ground"&&restoredVictim.Hp<hpBefore,$"focus: a saved ground attack restores and keeps firing ({restoredGun.Action}, victim {hpBefore:F0} -> {restoredVictim.Hp:F0})");
            var old=World(29);
            var oldGun=old.Spawn(0,Kind.Artillery,new(11,20));old.Spawn(1,Kind.PowerPlant,new(16,20));old.RefreshVision();
            var oldIssued=new BattleSession{World=old}.Orders.Issue(0,Ids(oldGun),point,-1,-1,false,false,false,forceFire:true);
            check(oldIssued.Accepted==0&&oldIssued.GroundFireRefused==1&&!old.Rules.FocusedAttack,"focus: revision 29 refuses ground fire");
            check(UnitActions.TryParse("attack-ground",out var parsed)&&parsed==UnitAction.AttackGround&&UnitActions.ToWire(UnitAction.AttackGround)=="attack-ground","focus: attack-ground is a stable wire action");
        }

        // 4. Placing a structure re-plans only the routes through it.
        var oldPlacement=Placement(29);var newPlacement=Placement(30);
        GD.Print($"PLACEMENT r29 lost={oldPlacement.LostRoute} unchanged={oldPlacement.Unchanged} crossing={oldPlacement.Crossing} msg={oldPlacement.Message}; r30 lost={newPlacement.LostRoute} unchanged={newPlacement.Unchanged} crossing={newPlacement.Crossing} avoids={newPlacement.Avoids} msg={newPlacement.Message}");
        check(oldPlacement.LostRoute>=0&&newPlacement.LostRoute>=0,"focus: the power plant can be placed on the bottom row's route: "+newPlacement.Message);
        check(oldPlacement.Crossing>0&&newPlacement.Crossing>0,"focus: the placement scenario has tanks routed through the site");
        check(oldPlacement.LostRoute>=8&&oldPlacement.Unchanged<oldPlacement.Crossing+newPlacement.Unchanged,$"focus: revision 29 placement clears the routes of units that miss the search budget ({oldPlacement.LostRoute} of 20 without a route)");
        check(newPlacement.LostRoute==0&&newPlacement.Unchanged==20-newPlacement.Crossing,$"focus: revision 30 placement leaves every unaffected route untouched ({newPlacement.Unchanged} unchanged, {newPlacement.LostRoute} lost)");
        check(newPlacement.Avoids,"focus: revision 30 re-plans the crossing routes around the new structure");

        // 5. A Shift-queued order follows an attack-move.
        foreach(bool enemy in new[]{false,true})
        {
            var oldAdvance=QueuedAdvance(29,enemy);var newAdvance=QueuedAdvance(30,enemy);
            GD.Print($"QUEUED_ADVANCE enemy={enemy} r29 at={oldAdvance.Position} queued={oldAdvance.Queued} {oldAdvance.Action}; r30 at={newAdvance.Position} queued={newAdvance.Queued} {newAdvance.Action} enemyDead={newAdvance.EnemyDead}");
            check(oldAdvance.Position.DistanceTo(new(14,20))<1.5f&&oldAdvance.Queued==1,$"focus: revision 29 attack-move never hands over to the queued order (enemy {enemy})");
            check(newAdvance.Position.DistanceTo(new(14,28))<1&&newAdvance.Queued==0&&newAdvance.Action=="hold"&&newAdvance.EnemyDead,$"focus: revision 30 attack-move reaches its point, clears the range and continues with the queued move (enemy {enemy}, at {newAdvance.Position})");
        }

        // 6. Everything above replays exactly.
        var (log,report)=ReplayRunner.RecordAndVerify("focused-orders",()=>
        {
            var world=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=30};
            world.Teams[0].Credits=5000;
            var home=world.Base(0).Position;
            var forward=world.HomeForward(0);
            Vector2 Open(Vector2 p)=>Enumerable.Range(0,12).Select(d=>p+forward*d).First(q=>world.Walkable(Simulation.Cell(q))&&!world.Units.Any(u=>u.Position.DistanceTo(q)<1.5f));
            world.Spawn(0,Kind.Tank,Open(home+forward*4));
            world.Spawn(0,Kind.Artillery,Open(home+forward*5+new Vector2(forward.Y,-forward.X)*2));
            world.Spawn(0,Kind.Infantry,Open(home+forward*6));
            world.Spawn(1,Kind.Infantry,Open(home+forward*9));
            return world;
        },420,(world,tick)=>
        {
            var orders=new BattleSession{World=world}.Orders;
            var tank=world.Units.First(u=>u.Team==0&&u.Kind==Kind.Tank);var gun=world.Units.First(u=>u.Team==0&&u.Kind==Kind.Artillery);
            // The map seeds each side with its own squads; take the ones placed by the fixture, nearest the crawler.
            var ownSquad=world.Units.Where(u=>u.Team==0&&u.Kind==Kind.Infantry).OrderBy(u=>u.Position.DistanceSquaredTo(gun.Position)).FirstOrDefault();
            var enemy=world.Units.Where(u=>u.Team==1&&u.Kind==Kind.Infantry).OrderBy(u=>u.Position.DistanceSquaredTo(gun.Position)).FirstOrDefault();
            if(tick==0&&enemy!=null)orders.Issue(0,Ids(tank),enemy.Position,enemy.Id,-1,false,false,false);
            // Vision is first refreshed inside the first tick, so the ground point is explored from tick 1 on.
            if(tick==30&&enemy!=null)orders.Issue(0,Ids(gun),enemy.Position+new Vector2(.3f,0),-1,-1,false,false,false,forceFire:true);
            if(tick==120&&ownSquad!=null)orders.Issue(0,Ids(tank),ownSquad.Position,ownSquad.Id,-1,false,false,false,forceFire:true);
            if(tick==200){orders.Issue(0,Ids(tank),tank.Position+world.HomeForward(0)*3,-1,-1,false,false,true);orders.Issue(0,Ids(tank),tank.Position-world.HomeForward(0)*3,-1,-1,false,true,false);}
            if(tick==240)new BattleCommands(world).Execute(new BuildCommand(0,Kind.PowerPlant,world.Base(0).Position+new Vector2(-world.HomeForward(0).Y,world.HomeForward(0).X)*4),out _);
        },_=>{},hybridRuleLayer:false);
        check(log.Entries.Any(e=>e.Action=="attack-ground")&&log.Entries.Any(e=>e.Action=="attack")&&log.Entries.Any(e=>e.Action=="advance")&&log.Entries.Any(e=>e.Action.StartsWith("build:",StringComparison.Ordinal))&&report.Contains("REPLAY_MATCH_OK"),
            "focus: revision 30 focused attacks, ground fire, forced fire, queued advance and placement replay exactly: "+report+" / "+string.Join(",",log.Entries.Select(e=>e.Tick+":"+e.Action)));
    }
}
