// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// WarheadTests.cs — 回归验证：推进战术弹头飞行、爆炸与辐射区域。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Fixture、Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// The tactical warhead is the superweapon whose counter is a weapon rather than a building: the missile is a
// real object in flight, so an Aegis can shoot it down before it lands. These checks cover the gate, the
// charge, the flight, interception, the blast profile by distance and by layer, the radiation, the counters,
// the computer's use of it, save/load and the replayed input.
public static class WarheadTests
{
    private static Simulation Fixture(out Unit silo)
    {
        var sim=new Simulation{ComputerEnabled=false};sim.Teams[0].Credits=8000;
        // Four plants: the silo draws 175 and the interception fixture adds an Aegis on top.
        for(int i=0;i<4;i++)sim.Spawn(0,Kind.PowerPlant,new(4,10+i*2));
        sim.Spawn(0,Kind.Refinery,new(6,10));sim.Spawn(0,Kind.Factory,new(8,10));
        silo=sim.Spawn(0,Kind.MissileSilo,new(6,14));
        sim.RefreshVision();
        return sim;
    }
    /// <summary>回归验证：推进战术弹头飞行、爆炸与辐射区域；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        // 1. The same prerequisite field gates the silo, and it is offered in the catalog.
        var gate=new Simulation{ComputerEnabled=false};gate.Teams[0].Credits=8000;
        gate.Spawn(0,Kind.PowerPlant,new(4,10));gate.Spawn(0,Kind.Refinery,new(6,10));
        check(gate.BuildRequirement(0,Kind.MissileSilo)=="Requires completed vehicle factory.",
            "warhead: the missile silo requires a completed vehicle factory");
        check(Content.Buildings.Contains(Kind.MissileSilo),"warhead: the silo is offered in the build catalog");
        check(Content.Get(Kind.MissileSilo).Power<0,"warhead: the silo draws power, so a blackout can stop it");
        check(Simulation.NukeChargeSeconds>Simulation.StormChargeSeconds,
            "warhead: the warhead takes longer to charge than the storm");

        // 2. Charge ownership, blackout pause and the counter.
        var sim=Fixture(out var silo);
        for(int i=0;i<30;i++)sim.Tick(1f/30);
        check(sim.NukeCharge(0)>0&&!sim.NukeReady(0),"warhead: a completed silo charges over time");
        sim.Tick(Simulation.NukeChargeSeconds);
        check(sim.NukeReady(0),"warhead: the charge completes after the full timer");
        // One plant lost is not a blackout with four standing; disable them all to cut the power.
        foreach(var plant in sim.Units.Where(u=>u.Kind==Kind.PowerPlant))plant.DisabledUntil=sim.Time+10;
        check(!sim.NukeReady(0)&&sim.NukeCharge(0)>=Simulation.NukeChargeSeconds,
            "warhead: a blackout stops the launch without losing the charge");
        foreach(var plant in sim.Units.Where(u=>u.Kind==Kind.PowerPlant))plant.DisabledUntil=sim.Time-1;
        sim.ApplyDamage(silo,silo.MaxHp*2);sim.Tick(1f/30);
        check(sim.NukeCharge(0)==0,"warhead: losing the silo loses the charge");

        // 3. Launch: the missile is a real, interceptable object for eight seconds.
        sim=Fixture(out silo);sim.Teams[0].NukeCharge=Simulation.NukeChargeSeconds;
        var target=sim.Base(0).Position+new Vector2(6,0);
        sim.Spawn(1,Kind.Tank,target);sim.RefreshVision();
        check(!sim.CastWarhead(0,new Vector2(-5,-5),out _),"warhead: the launch refuses an off-map target");
        check(sim.CastWarhead(0,target,out _),"warhead: a charged silo launches");
        var missile=sim.Shells.Single(s=>s.Warhead);
        check(missile.CruiseMissile,"warhead: the missile is a cruise missile, so missile defense can engage it");
        check(Math.Abs(missile.Impact-missile.Fired-Simulation.NukeFlightSeconds)<.01f,
            "warhead: the missile flies for eight seconds");
        check(sim.NukeCharge(0)==0&&!sim.CastWarhead(0,target,out _),"warhead: launching consumes the charge");
        check(sim.Shells.Any(s=>s.Warhead),"warhead: a launched warhead is in the air, not resolved instantly");

        // 4. Interception: a defended target shoots the missile down, so nothing detonates.
        sim=Fixture(out silo);sim.Teams[0].NukeCharge=Simulation.NukeChargeSeconds;
        var defended=sim.Base(1).Position;
        var defender=sim.Spawn(1,Kind.Tank,defended);
        for(int i=0;i<3;i++)sim.Spawn(1,Kind.PowerPlant,sim.Base(1).Position+new Vector2(3+i,3));
        var aegis=sim.Spawn(1,Kind.Aegis,sim.Base(1).Position+new Vector2(2,0));
        aegis.Construction=0;aegis.Cooldown=0;
        // The launcher needs vision of the target: a scout stands beside the enemy base.
        sim.Spawn(0,Kind.Wisp,sim.Base(1).Position+new Vector2(-2,0));
        sim.RefreshVision();
        check(sim.CastWarhead(0,defended,out _),"warhead: the interception fixture launched");
        // An interception flash only lives for a third of a second, so it is observed inside the loop.
        bool engaged=false;
        for(int i=0;i<(int)((Simulation.NukeFlightSeconds+.5f)*30);i++)
        {sim.Tick(1f/30);if(sim.Interceptions.Count>0)engaged=true;}
        check(engaged,"warhead: missile defense engaged the warhead");
        check(!sim.Shells.Any(s=>s.Warhead),"warhead: the intercepted missile is gone from the air");
        check(sim.Radiation.Count==0,"warhead: an intercepted warhead leaves no radiation");
        check(defender.Hp>0,"warhead: an intercepted warhead does no blast damage");

        // 5. The blast: 600 at the centre falling to 120 at the edge, air at half, radiation afterwards.
        sim=Fixture(out silo);sim.Teams[0].NukeCharge=Simulation.NukeChargeSeconds;
        var centre=sim.Base(0).Position+new Vector2(6,0);
        var atCentre=sim.Spawn(1,Kind.Tank,centre);
        var atEdge=sim.Spawn(1,Kind.Tank,centre+new Vector2(Simulation.NukeRadius-.5f,0));
        var outside=sim.Spawn(1,Kind.Tank,centre+new Vector2(Simulation.NukeRadius+2,0));
        var air=sim.Spawn(1,Kind.Hornet,centre);
        var airAtEdge=sim.Spawn(1,Kind.Hornet,centre+new Vector2(Simulation.NukeRadius-.5f,0));
        var own=sim.Spawn(0,Kind.Tank,centre);
        float outsideHp=outside.Hp,airHp=air.Hp,ownHp=own.Hp;
        float edgeGroundBefore=atEdge.MaxHp,edgeAirBefore=airAtEdge.Hp;
        atCentre.Hp=atCentre.MaxHp;atEdge.Hp=atEdge.MaxHp;sim.RefreshVision();
        check(sim.CastWarhead(0,centre,out _),"warhead: the blast fixture launched");
        for(int i=0;i<(int)((Simulation.NukeFlightSeconds+.2f)*30);i++)sim.Tick(1f/30);
        check(sim.Shells.All(s=>!s.Warhead),"warhead: the missile lands and detonates");
        check(atCentre.Hp<=0,"warhead: a ground unit at the centre is destroyed");
        check(atEdge.Hp<atEdge.MaxHp,"warhead: a ground unit near the edge is damaged");
        check(outside.Hp==outsideHp,"warhead: a ground unit outside the radius is unharmed");
        check(air.Hp<=0,"warhead: at the centre even half the blast destroys an aircraft");
        float edgeGroundDamage=edgeGroundBefore-atEdge.Hp,edgeAirDamage=edgeAirBefore-airAtEdge.Hp;
        check(edgeAirDamage>0&&Math.Abs(edgeGroundDamage-edgeAirDamage*2)<1f,
            $"warhead: aircraft at the edge take exactly half the ground damage ({edgeAirDamage:F0} vs {edgeGroundDamage:F0})");
        check(sim.Radiation.Count==1,"warhead: the blast leaves a radiation zone");
        check(own.Hp<ownHp,"warhead: unlike the storm, the warhead damages the launcher's own units too");
        float radHp=outside.Hp;
        sim.Spawn(1,Kind.Infantry,centre);var irradiated=sim.Units.Last(u=>u.Team==1&&u.Kind==Kind.Infantry);
        float irradiatedHp=irradiated.Hp;
        for(int i=0;i<(int)(Simulation.RadiationSeconds*30);i++)sim.Tick(1f/30);
        check(irradiated.Hp<irradiatedHp,"warhead: units inside the radiation zone keep taking damage");
        check(sim.Radiation.Count==0,"warhead: radiation expires");

        // 6. The computer uses it on a cluster, after a delay.
        sim=new Simulation{ComputerEnabled=false};
        for(int i=0;i<3;i++)sim.Spawn(1,Kind.PowerPlant,new(4,10+i*2));
        sim.Spawn(1,Kind.Refinery,new(6,10));sim.Spawn(1,Kind.Factory,new(8,10));
        sim.Teams[1].Faction=Faction.Veil;
        var aiSilo=sim.Spawn(1,Kind.MissileSilo,new(6,14));aiSilo.Construction=0;
        sim.Teams[1].NukeCharge=Simulation.NukeChargeSeconds;sim.Time=60;sim.Teams[1].NukeChargedAt=sim.Time;
        check(sim.ComputerWarheadTarget(1)==null,"warhead: the computer waits after the charge completes");
        sim.Teams[1].NukeChargedAt=sim.Time-10;
        var aiCentre=sim.Base(1).Position+new Vector2(2,0);
        sim.Spawn(0,Kind.Tank,aiCentre);sim.Spawn(0,Kind.Tank,aiCentre+new Vector2(0,1));
        sim.Spawn(0,Kind.Tank,aiCentre+new Vector2(1,0));sim.Spawn(0,Kind.Tank,aiCentre+new Vector2(1,1));
        sim.RefreshVision();
        check(sim.ComputerWarheadTarget(1)!=null,"warhead: a visible cluster is worth a warhead");
        sim.TickComputerWarheadForTest();
        check(sim.Shells.Any(s=>s.Warhead&&s.Team==1),"warhead: the computer launches its charged warhead");

        // 7. Save, load and the replayed input.
        sim=Fixture(out silo);sim.Teams[0].NukeCharge=Simulation.NukeChargeSeconds;
        var saveTarget=sim.Base(0).Position+new Vector2(6,0);sim.Spawn(1,Kind.Tank,saveTarget);sim.RefreshVision();
        check(sim.CastWarhead(0,saveTarget,out _),"warhead: the save fixture launched");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(restored.Shells.Count(s=>s.Warhead)==1,"warhead: a warhead in flight survives save and load");
        check(Math.Abs(restored.NukeCharge(0)-sim.NukeCharge(0))<.01f,"warhead: the charge survives save and load");

        sim=Fixture(out silo);sim.Teams[0].NukeCharge=Simulation.NukeChargeSeconds;sim.Recording=true;
        var replayTarget=sim.Base(0).Position+new Vector2(6,0);sim.Spawn(1,Kind.Tank,replayTarget);sim.RefreshVision();
        check(sim.CastWarhead(0,replayTarget,out _),"warhead: the recording fixture launched");
        var entry=sim.Replay.LastOrDefault(e=>e.Action.StartsWith("nuke:",StringComparison.Ordinal));
        check(entry!=null,"warhead: the launch is recorded as a replay input");
        var replaySim=Fixture(out _);replaySim.Teams[0].NukeCharge=Simulation.NukeChargeSeconds;replaySim.RefreshVision();
        ReplayRunner.ApplyEntry(replaySim,entry!);
        check(replaySim.Shells.Any(s=>s.Warhead),"warhead: replaying the input launches the same warhead");
    }
}
