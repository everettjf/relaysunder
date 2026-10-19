// MovementFeelTests.cs — 验证 revision 31 的红警式移动手感：车辆转向速率与原地调头、短加速斜坡、玩家车辆路线拉直、斜向等速、建筑按占地阻挡与出口/交货/放置的边缘起算，以及旧规则隔离、存档与回放。
// 学习顺序：Scripts/Simulation/VehicleMotion.cs → Scripts/Simulation/StructureFootprints.cs → Scripts/Simulation.cs（TickUnitMovement）→ Scripts/Simulation/SimulationPathfinding.cs（SmoothPath、Approach）→ 当前测试。
// 使用方式：自检入口以固定模拟步运行；每条规则同时对比 revision 30 的旧行为，不连接模型。
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
internal static class MovementFeelTests
{
    // Open ground, eight-way routes (the player default), cores out of the way; each scenario places its own units.
    private static Simulation World(int revision,Vector2? home=null)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=revision,EightWayRoutes=true};
        s.Rocks.Clear();s.Water.Clear();s.MutableUnits.Clear();
        s.Spawn(0,Kind.Base,home??new(1,1));s.Spawn(1,Kind.Base,new(60,60));s.Teams[0].Credits=5000;return s;
    }
    private static void Step(Simulation s,int ticks){for(int i=0;i<ticks;i++)s.Tick(1f/30);}
    private static bool InBlock(Vector2I cell,Vector2 centre)=>Math.Abs(cell.X-Simulation.Cell(centre).X)<=1&&Math.Abs(cell.Y-Simulation.Cell(centre).Y)<=1;

    // A tank facing east is ordered due south: a quarter turn before it can drive.
    private static (float MovedEarly,float FacingDot,float ThrottleEarly,float ThrottleLate,float Moved) Turn(int revision)
    {
        var s=World(revision);
        var tank=s.Spawn(0,Kind.Tank,new(10,20));s.RefreshVision();
        s.Order(tank,"move",-1,new(10,28),"Player order",true);
        Step(s,5);float movedEarly=tank.Position.DistanceTo(new(10,20));
        Step(s,7);float throttleEarly=tank.Throttle;
        Step(s,30);
        return (movedEarly,tank.Facing.Normalized().Dot(Vector2.Down),throttleEarly,tank.Throttle,tank.Position.DistanceTo(new(10,20)));
    }

    internal static void Run(Action<bool,string> check)
    {
        var old=World(30);var current=World(31);
        check(!old.Rules.VehicleTurning&&!old.Rules.StraightRoutes&&!old.Rules.EuclideanSpeed&&!old.Rules.StructureFootprints,"motion: revision 30 keeps the old movement rules");
        check(current.Rules.VehicleTurning&&current.Rules.StraightRoutes&&current.Rules.EuclideanSpeed&&current.Rules.StructureFootprints,"motion: revision 31 enables the movement rules");
        check(new Simulation(0,Faction.Bastion,Faction.Veil){ModernControls=true}.Rules.VehicleTurning&&!new Simulation(0,Faction.Bastion,Faction.Veil).Rules.StructureFootprints,
            "motion: a quick skirmish with current controls gets the rules; a legacy world does not");
        check(new Simulation(participants:MatchParticipants.FreeForAll(2,true),adaptiveParticipantLayout:true).ParticipantRulesRevision>=31,"motion: a new custom battle starts at revision 31 or later");

        // 1. Rate of turn and the ramp.
        var oldTurn=Turn(30);var newTurn=Turn(31);
        GD.Print($"TURN r30 early={oldTurn.MovedEarly:F3} dot={oldTurn.FacingDot:F2} moved={oldTurn.Moved:F2}; r31 early={newTurn.MovedEarly:F3} throttle={newTurn.ThrottleEarly:F2}->{newTurn.ThrottleLate:F2} dot={newTurn.FacingDot:F2} moved={newTurn.Moved:F2}");
        check(oldTurn.MovedEarly>.1f&&oldTurn.ThrottleLate==0,$"motion: revision 30 drives off on the first tick with no throttle state (moved {oldTurn.MovedEarly:F3})");
        check(newTurn.MovedEarly<.001f,$"motion: revision 31 pivots on the spot before a quarter turn (moved {newTurn.MovedEarly:F3} in five ticks)");
        check(newTurn.ThrottleEarly>0&&newTurn.ThrottleEarly<1&&newTurn.ThrottleLate==1,$"motion: the throttle ramps from the end of the turn to full speed ({newTurn.ThrottleEarly:F2} then {newTurn.ThrottleLate:F2})");
        check(newTurn.FacingDot>.98f&&newTurn.Moved>1&&newTurn.Moved<oldTurn.Moved,$"motion: after the turn the tank faces south and is under way, a little behind the old rules ({newTurn.Moved:F2} vs {oldTurn.Moved:F2})");
        check(Simulation.TurnRate(Kind.Atlas)<Simulation.TurnRate(Kind.Tank)&&Simulation.TurnRate(Kind.Tank)<Simulation.TurnRate(Kind.Medic),"motion: heavy launchers turn slower than tanks, which turn slower than the rover");
        {
            // A turreted hull keeps its heading while it shoots; the crawler still turns to face its target.
            var s=World(31);
            var tank=s.Spawn(0,Kind.Tank,new(10,20));var victim=s.Spawn(1,Kind.Infantry,new(10,23));victim.Cooldown=1000;victim.Hp=victim.MaxHp*50;
            s.RefreshVision();Step(s,30);
            check(victim.Hp<victim.MaxHp*50&&tank.Facing.Normalized().Dot(Vector2.Right)>.98f,"motion: revision 31 tank fires south with its hull still facing east");
            var gun=s.Spawn(0,Kind.Artillery,new(30,20));var target=s.Spawn(1,Kind.PowerPlant,new(30,25));s.RefreshVision();Step(s,60);
            check(gun.Facing.Normalized().Dot(Vector2.Down)>.98f,"motion: the siege crawler turns to face what it shells");
        }
        {
            // Infantry keeps turning on the spot, and the throttle rides through a save.
            var s=World(31);
            var squad=s.Spawn(0,Kind.Infantry,new(10,20));var tank=s.Spawn(0,Kind.Tank,new(14,20));s.RefreshVision();
            s.Order(squad,"move",-1,new(10,28),"Player order",true);s.Order(tank,"move",-1,new(22,20),"Player order",true);
            Step(s,2);
            check(squad.Position.DistanceTo(new(10,20))>.05f&&squad.Facing.Normalized().Dot(Vector2.Down)>.98f,"motion: infantry turns at once and walks off");
            Step(s,20);
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(s.Snapshot())));
            check(tank.Throttle==1&&restored.Get(tank.Id)!.Throttle==1&&restored.Rules.VehicleTurning,"motion: a saved drive restores at full throttle under the same rules");
        }

        // 2. A player's vehicle route is straightened; a diagonal is walked at full speed.
        foreach(int revision in new[]{30,31})
        {
            var s=World(revision);
            var tank=s.Spawn(0,Kind.Tank,new(10,20));var squad=s.Spawn(0,Kind.Infantry,new(10,30));s.RefreshVision();
            s.Order(tank,"move",-1,new(18,28),"Player order",true);s.Order(squad,"move",-1,new(18,38),"Player order",true);
            Step(s,1);
            int waypoints=tank.Path.Count;
            Step(s,59);float walked=squad.Position.DistanceTo(new(10,30));
            GD.Print($"ROUTE r{revision} waypoints={waypoints} squadWalked={walked:F2}");
            if(revision==30)check(waypoints>=6&&walked>1.5f&&walked<2.4f,$"motion: revision 30 plans a staircase around hulls ({waypoints} waypoints) and slows a diagonal to its staircase time ({walked:F2})");
            else check(waypoints<=2&&walked>2.4f&&walked<3.4f,$"motion: revision 31 straightens the player's vehicle route ({waypoints} waypoints) and walks the diagonal at full speed ({walked:F2})");
        }

        // 3. Structures block their footprint.
        {
            var centre=new Vector2(20,20);
            foreach(int revision in new[]{30,31})
            {
                var s=World(revision,home:new(20,30));
                var factory=s.Spawn(0,Kind.Factory,centre);var turret=s.Spawn(0,Kind.Turret,new(28,20));
                var tank=s.Spawn(0,Kind.Tank,new(16,20));s.RefreshVision();
                bool corner=s.Walkable(new Vector2I(19,19)),edge=s.Walkable(new Vector2I(21,20)),beyond=s.Walkable(new Vector2I(22,20)),turretSide=s.Walkable(new Vector2I(29,20));
                s.Order(tank,"move",-1,new(24,20),"Player order",true);Step(s,1);
                bool through=tank.Path.Any(p=>InBlock(Simulation.Cell(p),centre));
                GD.Print($"FOOTPRINT r{revision} corner={corner} edge={edge} beyond={beyond} through={through} path={string.Join(" ",tank.Path.Select(p=>Simulation.Cell(p)))}");
                if(revision==30)check(corner&&edge&&beyond&&turretSide&&through&&!s.Walkable(Simulation.Cell(centre)),"motion: revision 30 blocks the centre cell only and routes along the factory wall");
                else check(!corner&&!edge&&beyond&&turretSide&&!through&&tank.Path.Count>0,"motion: revision 31 blocks the factory's 3x3 footprint, leaves the turret to one cell and routes around the block");
                Step(s,300);
                check(tank.Position.DistanceTo(new(24,20))<1.2f&&!InBlock(Simulation.Cell(tank.Position),centre),$"motion: the tank arrives beyond the factory (revision {revision}, at {tank.Position})");
                _=factory;_=turret;
            }
        }
        {
            // Exits, delivery, engineers and placement measure from the footprint's edge.
            var s=World(31,home:new(20,22));
            var factory=s.Spawn(0,Kind.Factory,new(26,22));var refinery=s.Spawn(0,Kind.Refinery,new(20,16));s.Spawn(0,Kind.PowerPlant,new(26,16));
            var ore=new Ore(900,new(14,16));s.Ores.Add(ore);
            var miner=s.Spawn(0,Kind.Harvester,new(14,17));miner.Cargo=160;
            s.RefreshVision();
            check(s.Enqueue(0,Kind.Tank,factory.Id,out var message),"motion: the factory accepts a job: "+message);
            Step(s,600);
            var born=s.Units.FirstOrDefault(u=>u.Kind==Kind.Tank&&u.Team==0);
            check(born!=null&&!InBlock(Simulation.Cell(born.Position),factory.Position)&&born.Position.DistanceTo(factory.Position)>2.5f,
                $"motion: a produced tank leaves from beyond the factory footprint ({born?.Position})");
            check(s.Order(miner,"harvest",ore.Id,ore.Position,"mine",true),"motion: the loaded miner takes a harvest order");
            Step(s,600);
            check(s.Teams[0].Earned>0&&!InBlock(Simulation.Cell(miner.Position),refinery.Position),$"motion: the miner delivers at the refinery's edge without entering it (earned {s.Teams[0].Earned}, at {miner.Position})");
            var engineer=s.Spawn(0,Kind.Engineer,new(26,28));refinery.Hp=refinery.MaxHp*.4f;s.RefreshVision();
            check(s.Order(engineer,"capture",refinery.Id,refinery.Position,"repair",true),"motion: an engineer takes a repair order on an own structure");
            Step(s,600);
            check(refinery.Hp==refinery.MaxHp,$"motion: the engineer repairs the refinery from its edge ({refinery.Hp:F0}/{refinery.MaxHp:F0})");
            // Sites within the core's own build radius, so visibility plays no part in the verdicts.
            var squad=s.Spawn(0,Kind.Infantry,new(23,26));s.Water.Add(new Vector2I(17,26));s.RefreshVision();
            string occupied=s.BuildSiteRequirement(0,Kind.Barracks,new(23,27)),flooded=s.BuildSiteRequirement(0,Kind.Factory,new(16,26)),clear=s.BuildSiteRequirement(0,Kind.Barracks,new(16,23));
            check(occupied=="Area occupied."&&flooded=="Invalid terrain."&&clear=="",
                $"motion: placement refuses a footprint with a unit on it or water under it and accepts clear ground ({occupied} / {flooded} / {clear})");
            var legacy=World(30,home:new(20,22));legacy.Spawn(0,Kind.Infantry,new(23,26));legacy.Water.Add(new Vector2I(17,26));legacy.RefreshVision();
            string legacyOccupied=legacy.BuildSiteRequirement(0,Kind.Barracks,new(23,27)),legacyFlooded=legacy.BuildSiteRequirement(0,Kind.Factory,new(16,26));
            check(legacyOccupied==""&&legacyFlooded=="",$"motion: revision 30 placement still checks the centre cell only ({legacyOccupied} / {legacyFlooded})");
            _=squad;
        }

        // 4. Everything above replays exactly.
        var (log,report)=ReplayRunner.RecordAndVerify("movement-feel",()=>
        {
            var world=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=31,EightWayRoutes=true};
            world.Teams[0].Credits=5000;
            var home=world.Base(0).Position;var forward=world.HomeForward(0);var side=new Vector2(forward.Y,-forward.X);
            Vector2 Open(Vector2 p)=>Enumerable.Range(0,12).Select(d=>p+forward*d).First(q=>world.Walkable(Simulation.Cell(q))&&!world.Units.Any(u=>u.Position.DistanceTo(q)<1.5f));
            world.Spawn(0,Kind.Tank,Open(home+forward*5));
            world.Spawn(0,Kind.Tank,Open(home+forward*5+side*2));
            world.Spawn(0,Kind.Infantry,Open(home+forward*7));
            return world;
        },420,(world,tick)=>
        {
            var orders=new BattleSession{World=world}.Orders;
            var forward=world.HomeForward(0);var side=new Vector2(forward.Y,-forward.X);
            var tanks=world.Units.Where(u=>u.Team==0&&u.Kind==Kind.Tank).Select(u=>u.Id).ToHashSet();
            var squad=world.Units.Where(u=>u.Team==0&&u.Kind==Kind.Infantry).Select(u=>u.Id).ToHashSet();
            if(tick==0)orders.Issue(0,tanks,world.Base(0).Position-forward*3,-1,-1,false,false,false);
            if(tick==90)orders.Issue(0,tanks,world.Base(0).Position+forward*6+side*6,-1,-1,false,false,false);
            if(tick==120)orders.Issue(0,squad,world.Base(0).Position+forward*8-side*5,-1,-1,false,false,false);
            if(tick==200)new BattleCommands(world).Execute(new BuildCommand(0,Kind.PowerPlant,world.Base(0).Position+side*5),out _);
        },_=>{},hybridRuleLayer:false);
        check(log.Entries.Count(e=>e.Action=="move")>=3&&log.Entries.Any(e=>e.Action.StartsWith("build:",StringComparison.Ordinal))&&report.Contains("REPLAY_MATCH_OK"),
            "motion: revision 31 turning, straight routes, diagonal speed and footprints replay exactly: "+report+" / "+string.Join(",",log.Entries.Select(e=>e.Tick+":"+e.Action)));
    }
}
