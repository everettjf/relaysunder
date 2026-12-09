// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// SuperweaponTests.cs — 回归验证超级武器的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Fixture、Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// The lightning storm is rules, and rules can be wrong in ways a screenshot cannot show: a charge that never
// fills, a building that is not actually required, a strike that hits aircraft, a counter that does not
// counter, a save that loses the charge, or a replay that diverges because the cast was never recorded. These
// checks run headless on a fixture so the audit has something to point at.
public static class SuperweaponTests
{
    private static Simulation Fixture(out Unit conduit,out Unit target)
    {
        var sim=new Simulation{ComputerEnabled=false};
        sim.Teams[0].Credits=5000;
        // A mature base: the conduit needs a completed factory, and the storm needs something to strike.
        sim.Spawn(0,Kind.PowerPlant,new(4,10));sim.Spawn(0,Kind.PowerPlant,new(4,12));sim.Spawn(0,Kind.PowerPlant,new(4,14));sim.Spawn(0,Kind.Refinery,new(6,10));sim.Spawn(0,Kind.Factory,new(8,10));
        conduit=sim.Spawn(0,Kind.StormConduit,new(6,14));conduit.Construction=0;
        target=sim.Spawn(1,Kind.Barracks,new(30,30));target.Construction=0;
        sim.Spawn(1,Kind.Infantry,new(30,31));
        sim.RefreshVision();
        sim.Teams[0].StormCharge=Simulation.StormChargeSeconds;
        return sim;
    }
    /// <summary>回归验证超级武器的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        // 1. The building is gated, and the gate is the factory.
        var gate=new Simulation{ComputerEnabled=false};gate.Teams[0].Credits=5000;
        gate.Spawn(0,Kind.PowerPlant,new(4,10));gate.Spawn(0,Kind.PowerPlant,new(4,12));gate.Spawn(0,Kind.PowerPlant,new(4,14));gate.Spawn(0,Kind.Refinery,new(6,10));
        check(gate.BuildRequirement(0,Kind.StormConduit)=="Requires completed vehicle factory.",
            "superweapon: the storm conduit requires a completed vehicle factory");
        gate.Spawn(0,Kind.Factory,new(8,10));
        check(gate.BuildRequirement(0,Kind.StormConduit)=="","superweapon: the gate opens once the factory stands");
        check(Content.Buildings.Contains(Kind.StormConduit),"superweapon: the conduit is offered in the build catalog");
        check(Content.Get(Kind.StormConduit).Power<0,"superweapon: the conduit draws power, so a blackout can stop it");

        // 2. The charge advances only while a powered conduit stands, and it restarts with a new building.
        var sim=new Simulation{ComputerEnabled=false};sim.Teams[0].Credits=5000;
        var plant=sim.Spawn(0,Kind.PowerPlant,new(4,10));sim.Spawn(0,Kind.PowerPlant,new(4,12));sim.Spawn(0,Kind.PowerPlant,new(4,14));sim.Spawn(0,Kind.Refinery,new(6,10));sim.Spawn(0,Kind.Factory,new(8,10));
        var conduit=sim.Spawn(0,Kind.StormConduit,new(6,14));
        for(int i=0;i<30;i++)sim.Tick(1f/30);
        check(sim.StormCharge(0)>0&&sim.StormCharge(0)<5,"superweapon: a completed conduit charges over time");
        check(!sim.StormReady(0),"superweapon: a fresh conduit is not ready");
        sim.Tick(Simulation.StormChargeSeconds);
        check(sim.StormReady(0),"superweapon: the charge completes after the full timer");
        foreach(var p in sim.Units.Where(u=>u.Kind==Kind.PowerPlant))p.DisabledUntil=sim.Time+10;
        check(!sim.StormReady(0)&&sim.StormCharge(0)>=Simulation.StormChargeSeconds,
            "superweapon: a blackout stops the storm without losing the charge");
        foreach(var p in sim.Units.Where(u=>u.Kind==Kind.PowerPlant))p.DisabledUntil=sim.Time-1;
        conduit.Hp=0;sim.ApplyDamage(conduit,1);
        sim.Tick(1f/30);
        check(sim.StormCharge(0)==0,"superweapon: losing the conduit loses the charge");
        var rebuilt=sim.Spawn(0,Kind.StormConduit,new(7,15));sim.Tick(1f/30);
        check(sim.StormCharge(0)<5&&!sim.StormReady(0),"superweapon: a replacement conduit starts the charge again");

        // 3. Casting: it costs the charge, needs visible terrain, and cannot be repeated while it runs.
        sim=new Simulation{ComputerEnabled=false};sim.Teams[0].Credits=5000;
        sim.Spawn(0,Kind.PowerPlant,new(4,10));sim.Spawn(0,Kind.PowerPlant,new(4,12));sim.Spawn(0,Kind.PowerPlant,new(4,14));sim.Spawn(0,Kind.Refinery,new(6,10));sim.Spawn(0,Kind.Factory,new(8,10));
        conduit=sim.Spawn(0,Kind.StormConduit,new(6,14));sim.RefreshVision();
        sim.Teams[0].StormCharge=Simulation.StormChargeSeconds;
        check(!sim.CastStorm(0,new Vector2(-5,-5),out _),"superweapon: the storm refuses an off-map target");
        var visible=sim.Base(0).Position+new Vector2(5,0);
        sim.Spawn(1,Kind.Infantry,visible);
        check(sim.CastStorm(0,visible,out _),"superweapon: a charged conduit casts the storm");
        check(sim.Storms.Count==1&&sim.StormCharge(0)==0,"superweapon: casting consumes the charge");
        check(!sim.CastStorm(0,visible,out _),"superweapon: an uncharged conduit cannot cast again");

        // 4. The strike: ground units and buildings take damage, aircraft do not, power is knocked out.
        sim=new Simulation{ComputerEnabled=false};sim.Teams[0].Credits=5000;
        sim.Spawn(0,Kind.PowerPlant,new(4,10));sim.Spawn(0,Kind.PowerPlant,new(4,12));sim.Spawn(0,Kind.PowerPlant,new(4,14));sim.Spawn(0,Kind.Refinery,new(6,10));sim.Spawn(0,Kind.Factory,new(8,10));
        conduit=sim.Spawn(0,Kind.StormConduit,new(6,14));sim.RefreshVision();
        var center=sim.Base(0).Position+new Vector2(6,0);
        var enemyPlant=sim.Spawn(1,Kind.PowerPlant,center);
        var enemyTroops=sim.Spawn(1,Kind.Infantry,center+new Vector2(1,0));
        var enemyTank=sim.Spawn(1,Kind.Tank,center+new Vector2(-1,1));
        var enemyAir=sim.Spawn(1,Kind.Hornet,center);
        var farTroops=sim.Spawn(1,Kind.Infantry,center+new Vector2(0,9));
        sim.RefreshVision();
        float plantHp=enemyPlant.Hp,troopHp=enemyTroops.Hp,tankHp=enemyTank.Hp,airHp=enemyAir.Hp,farHp=farTroops.Hp;
        sim.Teams[0].StormCharge=Simulation.StormChargeSeconds;
        if(!sim.CastStorm(0,center,out _))throw new Exception("storm did not cast in the strike fixture");
        check(sim.Storms[0].Activates>sim.Time,"superweapon: the strike telegraphs before it lands");
        check(enemyPlant.Hp==plantHp&&enemyTroops.Hp==troopHp,"superweapon: nothing is damaged during the build-up");
        for(int i=0;i<(int)((Simulation.StormBuildUp+Simulation.StormDuration+.2f)*30);i++)sim.Tick(1f/30);
        check(enemyPlant.Hp<plantHp,"superweapon: buildings inside the radius take damage");
        check(enemyTroops.Hp<=0,"superweapon: ground units inside the radius take heavy damage");
        check(enemyTank.Hp<tankHp,"superweapon: vehicles inside the radius take damage");
        check(enemyAir.Hp==airHp,"superweapon: aircraft fly through the storm untouched");
        check(farHp==farTroops.Hp,"superweapon: units outside the radius are unharmed");
        // Friendly units in the area are spared. Checked on its own fixture so no enemy fire can explain the
        // result: a storm that killed its own army would be a trap rather than a weapon.
        var own=new Simulation{ComputerEnabled=false};own.Teams[0].Credits=5000;
        own.Spawn(0,Kind.PowerPlant,new(4,10));own.Spawn(0,Kind.PowerPlant,new(4,12));own.Spawn(0,Kind.PowerPlant,new(4,14));
        own.Spawn(0,Kind.Refinery,new(6,10));own.Spawn(0,Kind.Factory,new(8,10));
        own.Spawn(0,Kind.StormConduit,new(6,14));
        var ownCenter=own.Base(0).Position+new Vector2(5,0);
        var ownTroops=own.Spawn(0,Kind.Infantry,ownCenter);float ownHp=ownTroops.Hp;
        own.RefreshVision();own.Teams[0].StormCharge=Simulation.StormChargeSeconds;
        if(!own.CastStorm(0,ownCenter,out _))throw new Exception("storm did not cast in the friendly-fire fixture");
        for(int i=0;i<(int)((Simulation.StormBuildUp+Simulation.StormDuration+.2f)*30);i++)own.Tick(1f/30);
        check(ownTroops.Hp==ownHp,"superweapon: the caster's own units in the area are unharmed");
        check(enemyPlant.DisabledUntil>sim.Time,"superweapon: power inside the radius is knocked out");
        check(sim.Storms.Count==0,"superweapon: the storm ends and clears itself");

        // 5. Counters: the strike stops the moment the conduit dies.
        sim=new Simulation{ComputerEnabled=false};sim.Teams[0].Credits=5000;
        sim.Spawn(0,Kind.PowerPlant,new(4,10));sim.Spawn(0,Kind.PowerPlant,new(4,12));sim.Spawn(0,Kind.PowerPlant,new(4,14));sim.Spawn(0,Kind.Refinery,new(6,10));sim.Spawn(0,Kind.Factory,new(8,10));
        conduit=sim.Spawn(0,Kind.StormConduit,new(6,14));sim.RefreshVision();
        var victim=sim.Spawn(1,Kind.Infantry,sim.Base(0).Position+new Vector2(5,0));float victimHp=victim.Hp;
        sim.RefreshVision();
        sim.Teams[0].StormCharge=Simulation.StormChargeSeconds;
        sim.CastStorm(0,victim.Position,out _);
        sim.ApplyDamage(conduit,conduit.MaxHp*2);sim.Tick(1f/30);
        for(int i=0;i<300;i++)sim.Tick(1f/30);
        check(sim.Storms.Count==0&&victim.Hp==victimHp,"superweapon: killing the conduit cancels the storm before it strikes");

        // 6. The computer uses it, and it waits for a cluster rather than firing at nothing.
        sim=new Simulation{ComputerEnabled=false};
        // The storm is Bastion technology, so the computer under test is Bastion.
        sim.Teams[1].Faction=Faction.Bastion;
        sim.Spawn(1,Kind.PowerPlant,new(4,10));sim.Spawn(1,Kind.PowerPlant,new(4,12));sim.Spawn(1,Kind.PowerPlant,new(4,14));sim.Spawn(1,Kind.Refinery,new(6,10));sim.Spawn(1,Kind.Factory,new(8,10));
        var aiConduit=sim.Spawn(1,Kind.StormConduit,new(6,14));sim.Teams[1].StormCharge=Simulation.StormChargeSeconds;
        // The clock is moved forward first: a charge cannot complete at t=0, so "completed ten seconds ago"
        // has to be a real time in the past (the field marks "not charged yet" with -1).
        sim.Time=60;
        sim.Teams[1].StormChargedAt=sim.Time;
        check(sim.ComputerStormTarget(1)==null,"superweapon: the computer waits after the charge completes");
        sim.Teams[1].StormChargedAt=sim.Time-10;
        var aiCenter=sim.Base(1).Position+new Vector2(2,0);
        var aiTarget=sim.Spawn(0,Kind.Tank,aiCenter);sim.Spawn(0,Kind.Tank,aiCenter+new Vector2(0,1));sim.Spawn(0,Kind.Tank,aiCenter+new Vector2(1,0));
        sim.RefreshVision();
        check(sim.ComputerStormTarget(1)!=null,"superweapon: a visible cluster is worth a storm");
        sim.Spawn(0,Kind.Harvester,sim.Base(1).Position+new Vector2(12,12));sim.Spawn(0,Kind.Harvester,sim.Base(1).Position+new Vector2(13,12));sim.Spawn(0,Kind.Harvester,sim.Base(1).Position+new Vector2(12,13));
        var lonely=sim.ComputerStormTarget(1);
        check(lonely!=null,"superweapon: the computer still finds the better cluster");
        sim.TickComputerStormForTest();
        check(sim.Storms.Count==1&&sim.Storms[0].Team==1,"superweapon: the computer casts its charged storm");

        // 7. Save and load keep the charge and the strike in flight.
        sim=new Simulation{ComputerEnabled=false};sim.Teams[0].Credits=5000;
        sim.Spawn(0,Kind.PowerPlant,new(4,10));sim.Spawn(0,Kind.PowerPlant,new(4,12));sim.Spawn(0,Kind.PowerPlant,new(4,14));sim.Spawn(0,Kind.Refinery,new(6,10));sim.Spawn(0,Kind.Factory,new(8,10));
        conduit=sim.Spawn(0,Kind.StormConduit,new(6,14));sim.RefreshVision();
        sim.Teams[0].StormCharge=123;sim.Teams[0].StormChargedAt=-1;
        var saveTarget=sim.Base(0).Position+new Vector2(5,0);sim.Spawn(1,Kind.Infantry,saveTarget);sim.RefreshVision();
        sim.Teams[0].StormCharge=Simulation.StormChargeSeconds;sim.CastStorm(0,saveTarget,out _);
        var encoded=SaveGame.Encode(sim.Snapshot());
        var restored=Simulation.Restore(SaveGame.Decode(encoded));
        check(Math.Abs(restored.StormCharge(0)-sim.StormCharge(0))<.01f&&restored.Storms.Count==1,
            "superweapon: the charge and the strike in flight survive a save and load");
        check(restored.Storms[0].Target.DistanceTo(sim.Storms[0].Target)<.01f,"superweapon: the marked target survives the round trip");

        // 8. The cast is an input, so a recorded match replays it.
        sim=new Simulation{ComputerEnabled=false};sim.Teams[0].Credits=5000;
        sim.Spawn(0,Kind.PowerPlant,new(4,10));sim.Spawn(0,Kind.PowerPlant,new(4,12));sim.Spawn(0,Kind.PowerPlant,new(4,14));sim.Spawn(0,Kind.Refinery,new(6,10));sim.Spawn(0,Kind.Factory,new(8,10));
        conduit=sim.Spawn(0,Kind.StormConduit,new(6,14));sim.RefreshVision();
        var replayTarget=sim.Base(0).Position+new Vector2(5,0);sim.Spawn(1,Kind.Infantry,replayTarget);sim.RefreshVision();
        sim.Teams[0].StormCharge=Simulation.StormChargeSeconds;sim.Recording=true;
        sim.CastStorm(0,replayTarget,out _);
        var stormEntry=sim.Replay.LastOrDefault(e=>e.Action.StartsWith("storm:",StringComparison.Ordinal));
        check(stormEntry!=null,"superweapon: the player's storm call is recorded as a replay input");
        var replaySim=new Simulation{ComputerEnabled=false};
        replaySim.Spawn(0,Kind.PowerPlant,new(4,10));replaySim.Spawn(0,Kind.PowerPlant,new(4,12));replaySim.Spawn(0,Kind.PowerPlant,new(4,14));
        replaySim.Spawn(0,Kind.Refinery,new(6,10));replaySim.Spawn(0,Kind.Factory,new(8,10));
        replaySim.Spawn(0,Kind.StormConduit,new(6,14));
        replaySim.Teams[0].StormCharge=Simulation.StormChargeSeconds;
        replaySim.RefreshVision();
        // The replayed input carries the exact target, so the same strike lands on the same ground.
        ReplayRunner.ApplyEntry(replaySim,stormEntry!);
        check(replaySim.Storms.Count==1&&replaySim.Storms[0].Target.DistanceTo(replayTarget)<.01f,
            "superweapon: replaying the input reproduces the same strike");
    }
}
