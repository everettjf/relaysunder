// AirFormationTests.cs — 回归验证空军编队的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证空军编队的正常路径与边界条件。</summary>
public static class AirFormationTests
{
    /// <summary>回归验证空军编队的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        foreach(int revision in new[]{14,15})foreach(var faction in new[]{Faction.Bastion,Faction.Veil,Faction.Resonance})
        {
            var setup=new MatchParticipants(MatchParticipants.FreeForAll(2,true).Players.Select(p=>p with{Faction=p.Id==0?faction:Faction.Veil}));
            var burst=new Simulation(participants:setup){ComputerEnabled=false,ParticipantRulesRevision=revision};burst.Rocks.Clear();burst.MutableUnits.RemoveAll(u=>!u.Building);
            var gun=burst.Spawn(0,Kind.Hornet,new(12,12));var primary=burst.Spawn(1,Kind.Harvester,new(14,12));
            var nearby=burst.Spawn(1,Kind.Infantry,new(14,12.4f));var rocket=burst.Spawn(1,Kind.Rocket,new(14,11.6f));
            var far=burst.Spawn(1,Kind.Infantry,new(14,13));var friendly=burst.Spawn(0,Kind.Infantry,new(14,12.3f));
            var vehicle=burst.Spawn(1,Kind.Tank,new(14,12.3f));var air=burst.Spawn(1,Kind.Wisp,new(14,12.3f));
            var building=burst.Spawn(1,Kind.PowerPlant,new(14,12.3f));
            foreach(var unit in burst.Units)unit.Cooldown=100;gun.Cooldown=0;
            burst.Order(gun,"attack",primary.Id,primary.Position,"Fragmentation audit",true);burst.RefreshVision();
            var replay=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(burst.Snapshot())));
            burst.Tick(1f/30);replay.Tick(1f/30);
            bool fragments=revision>=15&&faction==Faction.Bastion;
            check(primary.Hp<primary.MaxHp&&(nearby.Hp<nearby.MaxHp)==fragments&&(rocket.Hp<rocket.MaxHp)==fragments,"fragmentation actual fire hits nearby hostile infantry only under Bastion new rules");
            check(Math.Abs(primary.MaxHp-primary.Hp-Combat.Damage(gun,primary))<.001f&&(!fragments||Math.Abs(nearby.MaxHp-nearby.Hp-Combat.Damage(gun,nearby)*.5f)<.001f),"fragmentation applies half weapon damage without doubling primary hit");
            check(new[]{far,friendly,vehicle,air,building}.All(u=>u.Hp==u.MaxHp),"fragmentation excludes outside radius allies vehicles aircraft and buildings");
            check(burst.WorldHash()==replay.WorldHash(),"fragmentation firing restores deterministically from save");
        }
        var orbitSetup=new MatchParticipants(MatchParticipants.FreeForAll(2,true).Players.Select(p=>p with{Faction=p.Id==0?Faction.Veil:Faction.Bastion}));
        var orbit=new Simulation(participants:orbitSetup){ComputerEnabled=false,ParticipantRulesRevision=14};
        orbit.Rocks.Clear();orbit.MutableUnits.RemoveAll(u=>!u.Building);
        var runner=orbit.Spawn(1,Kind.Harvester,new(15,15));
        orbit.Order(runner,"move",-1,new(18,15),"Moving orbit target",true);
        var wing=Enumerable.Range(0,4).Select(i=>orbit.Spawn(0,Kind.Hornet,new Vector2(15,15)+Vector2.FromAngle(i*Mathf.Tau/4)*2)).ToArray();
        foreach(var plane in wing)orbit.Order(plane,"attack",runner.Id,runner.Position,"Player orbit wing",true);
        orbit.RefreshVision();var savedOrbit=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(orbit.Snapshot())));
        bool orbitDeterministic=true,orbitBounded=true;float maxFlightStep=0;
        for(int tick=0;tick<90;tick++)
        {
            var positions=wing.Select(u=>u.Position).ToArray();orbit.Tick(1f/30);savedOrbit.Tick(1f/30);
            orbitDeterministic&=orbit.WorldHash()==savedOrbit.WorldHash();orbitBounded&=wing.All(u=>orbit.InAirBounds(u.Position));
            for(int i=0;i<wing.Length;i++)maxFlightStep=Math.Max(maxFlightStep,positions[i].DistanceTo(wing[i].Position));
        }
        check(runner.Position.X>16&&runner.Hp<runner.MaxHp&&wing.All(u=>u.Alive),"orbit wing pursues and damages an actually moving ground target");
        check(orbitDeterministic&&orbitBounded&&maxFlightStep<.2f,"orbit wing has bounded flight steps and identical saved movement across every tick");
        var retreatSlots=orbit.FormationSlots(wing,new(8,8));
        foreach(var plane in wing)orbit.Order(plane,"retreat",-1,retreatSlots[plane.Id],"Player retreat wing",true);
        for(int tick=0;tick<300;tick++)orbit.Tick(1f/30);
        check(wing.All(u=>u.Alive&&u.Position.DistanceTo(retreatSlots[u.Id])<.35f&&u.Source=="Player"),"orbit wing obeys player retreat into separate formation slots");
        var boundaryPlane=wing[0];boundaryPlane.Action="attack";boundaryPlane.Cooldown=1;
        runner.Position=new(0,2);boundaryPlane.Position=new(.01f,1);
        // Choose the direction that would leave the west edge on this stable ID.
        if(boundaryPlane.Id%2==0)boundaryPlane.Position=new(.01f,3);
        var boundaryStart=boundaryPlane.Position;orbit.RefreshVision();
        check(!orbit.TryOrbitFireStep(boundaryPlane,runner,.1f)&&boundaryPlane.Position==boundaryStart,"orbit cannot rotate past map edge");
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.MutableUnits.RemoveAll(u=>!u.Building);
        var drones=Enumerable.Range(0,64).Select(i=>sim.Spawn(0,Kind.Wisp,new(4+i%8*.8f,4+i/8*.8f))).ToArray();
        var corner=sim.FormationSlots(drones,Vector2.Zero);
        check(corner.Count==64&&corner.Values.Distinct().Count()==64&&corner.Values.All(sim.InAirBounds),"air formation: full-cap swarm gets unique valid slots at map corner");
        var reversed=sim.FormationSlots(drones.Reverse().Concat(drones).ToArray(),Vector2.Zero);
        check(corner.All(pair=>reversed[pair.Key]==pair.Value),"air formation: assignment is stable under selection order and duplicate input");
        var destination=new Vector2(11.25f,10.2f);sim.Rocks.Add(Simulation.Cell(destination));
        check(sim.FormationSlots(new[]{drones[0]},destination)[drones[0].Id]==destination,"air formation: one aircraft retains exact fractional destination over rocks");
        var slots=sim.FormationSlots(drones,destination);
        foreach(var drone in drones)sim.Order(drone,"move",-1,slots[drone.Id],"Player swarm movement",true);
        for(int i=0;i<1200;i++)sim.Tick(1f/30);
        GD.Print("AIR_FORMATION_ARRIVAL "+System.Text.Json.JsonSerializer.Serialize(drones.Where(u=>u.Path.Count>0||u.Position.DistanceTo(slots[u.Id])>=.35f).Select(u=>new{u.Id,path=u.Path.Count,x=u.Position.X,y=u.Position.Y,gx=slots[u.Id].X,gy=slots[u.Id].Y,distance=u.Position.DistanceTo(slots[u.Id])})));
        check(drones.All(u=>u.Path.Count==0&&u.Position.DistanceTo(slots[u.Id])<.35f),"air formation: 64 aircraft complete actual flight into their assigned slots");
        check(drones.SelectMany((u,i)=>drones.Skip(i+1).Select(v=>u.Position.DistanceTo(v.Position))).Min()>.6f,"air formation: arriving swarm stays separated");
        foreach(var edge in new[]{Vector2.Zero,new Vector2(23.8f,19.8f)})
        {
            var edgeSlots=sim.FormationSlots(drones,edge);
            foreach(var drone in drones)sim.Order(drone,"move",-1,edgeSlots[drone.Id],"Player edge movement",true);
            for(int frame=0;frame<1500;frame++)sim.Tick(1f/30);
            check(drones.All(u=>sim.InAirBounds(u.Position)&&u.Path.Count==0&&u.Position.DistanceTo(edgeSlots[u.Id])<.35f),"air formation: full swarm completes edge-to-edge movement within bounds");
        }
        var airKinds=new[]{Kind.Kestrel,Kind.Hornet,Kind.Wisp,Kind.Skyhammer,Kind.Marauder,Kind.Lifter};
        for(int i=0;i<drones.Length;i++)drones[i].Kind=airKinds[i%airKinds.Length];
        var mixedSlots=sim.FormationSlots(drones,new Vector2(8,6));sim.Base(1).Hp=100000;
        foreach(var drone in drones)sim.Order(drone,"move",-1,mixedSlots[drone.Id],"Player mixed aircraft movement",true);
        for(int frame=0;frame<1500;frame++)sim.Tick(1f/30);
        GD.Print("MIXED_AIR_ARRIVAL "+System.Text.Json.JsonSerializer.Serialize(drones.Where(u=>u.Path.Count>0||u.Position.DistanceTo(mixedSlots[u.Id])>=.35f)
            .Select(u=>new{u.Id,kind=u.Kind.ToString(),u.Action,u.Reason,u.PassUntil,path=u.Path.Count,position=u.Position.ToString(),goal=u.Goal.ToString(),slot=mixedSlots[u.Id].ToString()})));
        check(drones.All(u=>u.Path.Count==0&&u.Position.DistanceTo(mixedSlots[u.Id])<.35f),"air formation: different aircraft speeds still complete a shared formation move");

    }
}
