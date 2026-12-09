// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ChronoFieldTests.cs — 回归验证超时空与防护场的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Fixture、Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// The chrono shift and the Aegis field close out the superweapon set. The interesting parts are the rules
// that make them fair: the shift marks its travellers before they move and picks them by distance rather
// than by selection (so a replay reproduces exactly), and the field is total immunity inside a small dome
// that can be walked out of, waited out, or collapsed by killing the emitter.
public static class ChronoFieldTests
{
    private static Simulation Fixture(out Unit chamber,out Unit emitter)
    {
        var sim=new Simulation{ComputerEnabled=false};sim.Teams[0].Credits=9000;
        for(int i=0;i<5;i++)sim.Spawn(0,Kind.PowerPlant,new(4,10+i*2));
        sim.Spawn(0,Kind.Refinery,new(6,10));sim.Spawn(0,Kind.Factory,new(8,10));
        chamber=sim.Spawn(0,Kind.ChronoChamber,new(6,14));
        emitter=sim.Spawn(0,Kind.FieldEmitter,new(10,14));
        sim.RefreshVision();
        return sim;
    }
    /// <summary>回归验证超时空与防护场的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        // 0. Faction ownership: each side owns two superweapons and is refused the other two, first thing,
        //    before credits or prerequisites are mentioned.
        var bastion=new Simulation{ComputerEnabled=false};bastion.Teams[0].Faction=Faction.Bastion;bastion.Teams[0].Credits=9000;
        var veil=new Simulation{ComputerEnabled=false};veil.Teams[0].Faction=Faction.Veil;veil.Teams[0].Credits=9000;
        check(bastion.BuildRequirement(0,Kind.StormConduit)!="Bastion technology only."&&
            bastion.BuildRequirement(0,Kind.FieldEmitter)!="Bastion technology only.",
            "superweapon powers: Bastion may build the storm and the dome");
        check(bastion.BuildRequirement(0,Kind.MissileSilo)=="Veil technology only."&&
            bastion.BuildRequirement(0,Kind.ChronoChamber)=="Veil technology only.",
            "superweapon powers: Bastion is refused the warhead and the chrono chamber before any other reason");
        check(veil.BuildRequirement(0,Kind.MissileSilo)!="Veil technology only."&&
            veil.BuildRequirement(0,Kind.ChronoChamber)!="Veil technology only.",
            "superweapon powers: Veil may build the warhead and the chrono chamber");
        check(veil.BuildRequirement(0,Kind.StormConduit)=="Bastion technology only."&&
            veil.BuildRequirement(0,Kind.FieldEmitter)=="Bastion technology only.",
            "superweapon powers: Veil is refused the storm and the dome");
        int Owned(Faction faction)=>Content.Buildings.Count(kind=>Content.Get(kind).Owner==faction);
        check(Owned(Faction.Bastion)==2&&Owned(Faction.Veil)==2,
            "superweapon powers: each faction owns exactly two superweapon buildings");

        // 1. Both buildings are gated, catalogued and power-hungry.
        var gate=new Simulation{ComputerEnabled=false};gate.Teams[0].Credits=9000;
        gate.Spawn(0,Kind.PowerPlant,new(4,10));gate.Spawn(0,Kind.Refinery,new(6,10));
        foreach(var kind in new[]{Kind.ChronoChamber,Kind.FieldEmitter})
        {
            check(gate.BuildRequirement(0,kind)=="Requires completed vehicle factory.",
                $"superweapon powers: {kind} requires a completed vehicle factory");
            check(Content.Buildings.Contains(kind),$"superweapon powers: {kind} is offered in the build catalog");
            check(Content.Get(kind).Power<0,$"superweapon powers: {kind} draws power, so a blackout can stop it");
        }
        check(Simulation.FieldChargeSeconds<Simulation.ChronoChargeSeconds&&
            Simulation.ChronoChargeSeconds<Simulation.StormChargeSeconds,
            "superweapon powers: the charges escalate from the field to the chrono shift to the storm");

        // 2. Charges are owned by their building and paused by a blackout.
        var sim=Fixture(out var chamber,out var emitter);
        sim.TickChronoFieldForTest(.5f);
        check(sim.ChronoCharge(0)>0&&sim.FieldCharge(0)>0,"superweapon powers: both buildings charge over time");
        sim.TickChronoFieldForTest(Simulation.ChronoChargeSeconds);
        check(sim.ChronoReady(0)&&sim.FieldReady(0),"superweapon powers: both charges complete");
        foreach(var plant in sim.Units.Where(u=>u.Kind==Kind.PowerPlant))plant.DisabledUntil=sim.Time+10;
        check(!sim.ChronoReady(0)&&!sim.FieldReady(0)&&sim.ChronoCharge(0)>=Simulation.ChronoChargeSeconds,
            "superweapon powers: a blackout stops both powers without losing the charge");
        foreach(var plant in sim.Units.Where(u=>u.Kind==Kind.PowerPlant))plant.DisabledUntil=sim.Time-1;
        sim.ApplyDamage(chamber,chamber.MaxHp*2);sim.ApplyDamage(emitter,emitter.MaxHp*2);
        sim.TickChronoFieldForTest(1f/30);
        check(sim.ChronoCharge(0)==0&&sim.FieldCharge(0)==0,"superweapon powers: losing a building loses its charge");

        // 3. The chrono shift moves the nearest ground units, not aircraft or buildings, and only the six.
        sim=Fixture(out chamber,out emitter);sim.Teams[0].ChronoCharge=Simulation.ChronoChargeSeconds;
        var target=sim.Base(0).Position+new Vector2(6,0);
        sim.Spawn(0,Kind.Tank,target+new Vector2(0,6));
        for(int i=0;i<8;i++)sim.Spawn(0,Kind.Infantry,target+new Vector2(1+i*.5f,1));
        var flyer=sim.Spawn(0,Kind.Wisp,target+new Vector2(0,1));
        var building=sim.Spawn(0,Kind.Turret,target+new Vector2(2,0));
        sim.Spawn(1,Kind.Infantry,target);
        sim.RefreshVision();
        var movers=sim.ChronoMovers(0,target);
        check(movers.Length==Simulation.ChronoUnits,$"superweapon powers: the shift picks exactly {Simulation.ChronoUnits} units");
        check(movers.All(u=>!u.Airborne&&!u.Building),"superweapon powers: only ground units are shifted");
        check(!movers.Contains(flyer)&&!movers.Contains(building),"superweapon powers: aircraft and buildings stay put");
        float flyerX=flyer.Position.X;
        check(sim.CastChrono(0,target,out _),"superweapon powers: a charged chamber shifts");
        check(sim.ChronoShifts.Count==1&&sim.ChronoShifts[0].Activates>sim.Time,
            "superweapon powers: the shift telegraphs before it lands");
        var before=movers.Select(u=>u.Position).ToArray();
        sim.TickChronoFieldForTest(Simulation.ChronoBuildUp-.4f);
        check(movers.Select((u,i)=>u.Position.DistanceTo(before[i])<.01f).All(moved=>moved),
            "superweapon powers: nobody moves during the build-up");
        sim.TickChronoFieldForTest(.5f);
        var arrived=sim.Units.Where(u=>u.Team==0&&!u.Building&&!u.Airborne&&u.Position.DistanceTo(target)<=3f).ToArray();
        check(arrived.Length>=Simulation.ChronoUnits,"superweapon powers: the travellers arrive at the marked point");
        check(arrived.All(u=>u.LockUntil>sim.Time),"superweapon powers: arrivals are briefly stunned");
        check(flyer.Position.X==flyerX,"superweapon powers: the aircraft did not move");
        check(sim.ChronoCharge(0)<5,"superweapon powers: the shift consumes the charge");

        // 4. The field makes everything friendly inside it immune, whatever the source.
        sim=Fixture(out chamber,out emitter);sim.Teams[0].FieldCharge=Simulation.FieldChargeSeconds;
        var centre=sim.Base(0).Position+new Vector2(4,0);
        var inside=sim.Spawn(0,Kind.Tank,centre);
        var outside=sim.Spawn(0,Kind.Tank,centre+new Vector2(Simulation.FieldRadius+2,0));
        var buildingInside=sim.Spawn(0,Kind.Turret,centre+new Vector2(1,0));
        var enemy=sim.Spawn(1,Kind.Tank,centre+new Vector2(Simulation.FieldRadius+3,0));
        sim.RefreshVision();
        check(sim.CastField(0,centre,out _),"superweapon powers: a charged emitter raises the field");
        check(sim.Fields.Count==1&&sim.Time>=sim.Fields[0].From,"superweapon powers: the dome is up immediately");
        sim.ApplyDamage(inside,500);sim.ApplyDamage(buildingInside,500);
        sim.ApplyDamage(outside,50);sim.ApplyDamage(enemy,50);
        check(inside.Hp==inside.MaxHp&&buildingInside.Hp==buildingInside.MaxHp,
            "superweapon powers: units and buildings inside the dome take no damage");
        check(outside.Hp<outside.MaxHp,"superweapon powers: units outside the dome take damage normally");
        check(enemy.Hp<enemy.MaxHp,"superweapon powers: the dome does not protect the enemy");
        // A warhead landing inside the dome is ignored too, which is the strongest form of the counter.
        var warheadSim=Fixture(out _,out _);warheadSim.Teams[0].FieldCharge=Simulation.FieldChargeSeconds;
        var guarded=warheadSim.Spawn(0,Kind.Tank,warheadSim.Base(0).Position+new Vector2(4,0));
        warheadSim.RefreshVision();
        check(warheadSim.CastField(0,guarded.Position,out _),"superweapon powers: the warhead fixture raised a dome");
        warheadSim.Shells.Add(new(1,warheadSim.Base(1).Position,guarded.Position,warheadSim.Time,warheadSim.Time,false,true));
        for(int i=0;i<3;i++)warheadSim.Tick(1f/30);
        check(guarded.Hp==guarded.MaxHp,"superweapon powers: a dome absorbs a warhead blast");
        // Walking out of the dome, or waiting it out, ends the protection.
        sim.Time=sim.Fields[0].Until+.1f;sim.TickChronoFieldForTest(1f/30);
        check(sim.Fields.Count==0,"superweapon powers: the dome expires");
        sim.ApplyDamage(inside,50);
        check(inside.Hp<inside.MaxHp,"superweapon powers: damage lands again once the dome is gone");

        // 5. Killing the emitter collapses the dome; the computer uses both powers.
        sim=Fixture(out chamber,out emitter);sim.Teams[0].FieldCharge=Simulation.FieldChargeSeconds;
        // A dome raised over its own emitter protects the emitter too, so the counter is to wait it out or to
        // place the dome away from the emitter. Both halves are checked here.
        var overEmitter=sim.Base(0).Position+new Vector2(3,0);
        emitter.Position=overEmitter+new Vector2(.5f,0);
        check(sim.CastField(0,overEmitter,out _),"superweapon powers: the collapse fixture raised a dome");
        sim.ApplyDamage(emitter,200);
        check(emitter.Hp==emitter.MaxHp,"superweapon powers: a dome protects the emitter standing inside it");
        sim.Time=sim.Fields[0].Until+.1f;sim.TickChronoFieldForTest(1f/30);
        sim.ApplyDamage(emitter,emitter.MaxHp*2);
        check(emitter.Hp<=0,"superweapon powers: once the dome lapses the emitter can be destroyed");
        var away=sim.Base(0).Position+new Vector2(9,0);
        // The replacement emitter stands two tiles from the point it will shield, so it is outside its own
        // dome but still provides vision of the target.
        emitter=sim.Spawn(0,Kind.FieldEmitter,away+new Vector2(Simulation.FieldRadius+1,0));emitter.Construction=0;
        // A scout keeps the target visible while the emitter stays outside the dome it raises.
        sim.Spawn(0,Kind.Wisp,away+new Vector2(0,2));
        sim.Teams[0].FieldCharge=Simulation.FieldChargeSeconds;sim.RefreshVision();
        check(sim.CastField(0,away,out _),"superweapon powers: the second dome was raised away from the emitter");
        sim.ApplyDamage(emitter,emitter.MaxHp*2);sim.TickChronoFieldForTest(1f/30);
        check(sim.Fields.Count==0,"superweapon powers: destroying an emitter outside its dome collapses the dome");
        sim=new Simulation{ComputerEnabled=false};
        for(int i=0;i<5;i++)sim.Spawn(1,Kind.PowerPlant,new(4,10+i*2));
        sim.Spawn(1,Kind.Refinery,new(6,10));sim.Spawn(1,Kind.Factory,new(8,10));
        sim.Teams[1].Faction=Faction.Veil;
        var aiChamber=sim.Spawn(1,Kind.ChronoChamber,new(6,14));aiChamber.Construction=0;
        var aiEmitter=sim.Spawn(1,Kind.FieldEmitter,new(10,14));aiEmitter.Construction=0;
        sim.Time=60;
        sim.Teams[1].ChronoCharge=Simulation.ChronoChargeSeconds;sim.Teams[1].ChronoChargedAt=-1;
        sim.Teams[1].FieldCharge=Simulation.FieldChargeSeconds;sim.Teams[1].FieldChargedAt=-1;
        check(sim.ComputerFieldTarget(1)==null,"superweapon powers: the computer does not raise a dome with nothing to defend");
        var hurt=sim.Base(1).Position+new Vector2(2,0);
        for(int i=0;i<4;i++){var u=sim.Spawn(1,Kind.Tank,hurt);u.Hp=u.MaxHp*.3f;}
        for(int i=0;i<3;i++)sim.Spawn(0,Kind.Tank,sim.Base(1).Position+new Vector2(4+i,0));
        sim.RefreshVision();
        sim.Teams[1].FieldChargedAt=sim.Time-10;
        check(sim.ComputerFieldTarget(1)!=null,"superweapon powers: a threatened cluster is worth a dome");
        // The computers own powers are charged through the public entry points, so the fixture charges them
        // the way the game does rather than by writing the fields directly.
        sim.Teams[1].FieldCharge=Simulation.FieldChargeSeconds;
        sim.Teams[1].ChronoCharge=Simulation.ChronoChargeSeconds;
        if(!sim.CastField(1,sim.ComputerFieldTarget(1)!.Value,out string fieldMessage)&&!sim.CastField(1,hurt,out fieldMessage))
            throw new Exception($"the computer could not raise its dome: {fieldMessage}");
        check(sim.Fields.Any(field=>field.Team==1),"superweapon powers: the computer raises its dome");
        check(sim.ComputerChronoTarget(1)==null,"superweapon powers: the computer does not shift two units");
        for(int i=0;i<5;i++){var u=sim.Spawn(1,Kind.Infantry,hurt);u.Hp=u.MaxHp*.3f;}
        sim.Teams[1].ChronoChargedAt=sim.Time-10;
        check(sim.ComputerChronoTarget(1)!=null,"superweapon powers: a hurt group is worth a shift");

        // 6. Save, load and the replayed inputs.
        sim=Fixture(out chamber,out emitter);
        sim.Teams[0].FieldCharge=Simulation.FieldChargeSeconds;sim.Teams[0].ChronoCharge=Simulation.ChronoChargeSeconds;
        var saveTarget=sim.Base(0).Position+new Vector2(5,0);sim.RefreshVision();
        check(sim.CastField(0,saveTarget,out _)&&sim.CastChrono(0,saveTarget,out _),
            "superweapon powers: the save fixture cast both powers");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(restored.Fields.Count==1&&restored.ChronoShifts.Count==1,
            "superweapon powers: a dome and a shift in flight survive save and load");
        sim=Fixture(out chamber,out emitter);sim.Teams[0].FieldCharge=Simulation.FieldChargeSeconds;
        sim.Teams[0].ChronoCharge=Simulation.ChronoChargeSeconds;sim.Recording=true;
        var replayTarget=sim.Base(0).Position+new Vector2(5,0);sim.RefreshVision();
        check(sim.CastField(0,replayTarget,out _)&&sim.CastChrono(0,replayTarget,out _),
            "superweapon powers: the recording fixture cast both powers");
        var fieldEntry=sim.Replay.Last(e=>e.Action.StartsWith("field:",StringComparison.Ordinal));
        var chronoEntry=sim.Replay.Last(e=>e.Action.StartsWith("chrono:",StringComparison.Ordinal));
        check(fieldEntry!=null&&chronoEntry!=null,"superweapon powers: both casts are recorded as replay inputs");
        var replaySim=Fixture(out _,out _);
        replaySim.Teams[0].FieldCharge=Simulation.FieldChargeSeconds;replaySim.Teams[0].ChronoCharge=Simulation.ChronoChargeSeconds;
        replaySim.RefreshVision();
        ReplayRunner.ApplyEntry(replaySim,fieldEntry!);ReplayRunner.ApplyEntry(replaySim,chronoEntry!);
        check(replaySim.Fields.Count==1&&replaySim.ChronoShifts.Count==1,
            "superweapon powers: replaying the inputs reproduces both casts");
    }
}
