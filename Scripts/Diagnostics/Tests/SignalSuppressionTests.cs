// SignalSuppressionTests.cs — 回归验证：从已保存支援效果推导压制、共振与武器恢复修正。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：从已保存支援效果推导压制、共振与武器恢复修正。</summary>
public static class SignalSuppressionTests
{
    /// <summary>回归验证：从已保存支援效果推导压制、共振与武器恢复修正；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var approachWorld=new Simulation(playerFaction:Faction.Resonance){ComputerEnabled=false,ParticipantRulesRevision=17,Time=3};
        approachWorld.Rocks.Clear();approachWorld.MutableUnits.RemoveAll(u=>!u.Building);
        var approachSource=approachWorld.Spawn(0,Kind.Factory,new(9,9));
        approachWorld.Spawn(0,Kind.PowerPlant,new(8,9));approachWorld.Spawn(0,Kind.PowerPlant,new(8,10));
        var approachPlane=approachWorld.Spawn(0,Kind.Hornet,new(12,12));var approachTarget=approachWorld.Spawn(1,Kind.Tank,new(15.2f,12));
        approachWorld.Supports.Add(new(0,approachSource.Id,approachTarget.Position,Faction.Resonance,2.5f));
        approachWorld.Order(approachPlane,"advance",-1,new(5,12),"Rules mission");approachPlane.Source="Rules";
        foreach(var unit in approachWorld.Units)unit.Cooldown=100;approachPlane.Cooldown=0;approachWorld.RefreshVision();
        check(approachWorld.NearbyAirFocusTarget(approachPlane)==approachTarget,"healthy rule aircraft finds nearby active focus window");
        foreach(var sourceName in new[]{"Player","Ollama"}){approachPlane.Source=sourceName;check(approachWorld.NearbyAirFocusTarget(approachPlane)==null,"air focus approach preserves explicit human and model orders");}approachPlane.Source="Rules";
        approachPlane.Action="retreat";check(approachWorld.NearbyAirFocusTarget(approachPlane)==null,"air focus approach never overrides retreat");approachPlane.Action="advance";
        approachPlane.Hp=approachPlane.MaxHp*.4f;check(approachWorld.NearbyAirFocusTarget(approachPlane)==null,"damaged aircraft does not chase focus window");approachPlane.Hp=approachPlane.MaxHp;
        var antiAir=approachWorld.Spawn(1,Kind.Sentinel,new(16,12));approachWorld.RefreshVision();
        check(approachWorld.NearbyAirFocusTarget(approachPlane)==null,"visible anti-air coverage prevents focus approach");antiAir.Hp=0;
        approachWorld.ParticipantRulesRevision=16;check(approachWorld.NearbyAirFocusTarget(approachPlane)==null,"archived rules retain original aircraft mission");approachWorld.ParticipantRulesRevision=17;
        var approachSaved=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(approachWorld.Snapshot())));var originalGoal=approachPlane.Goal;int originalRevision=approachPlane.Revision;
        bool approachHashes=true;for(int tick=0;tick<30;tick++){approachWorld.Tick(1f/30);approachSaved.Tick(1f/30);approachHashes&=approachWorld.WorldHash()==approachSaved.WorldHash();}
        check(approachPlane.Position.X>12&&approachTarget.Hp<approachTarget.MaxHp&&approachWorld.RaiderFocusShots.Count>0,"rule aircraft actually approaches and fires into active focus window");
        check(approachHashes&&approachPlane.Goal==originalGoal&&approachPlane.Revision==originalRevision,"temporary focus approach preserves standing mission and every saved tick");
        foreach(int airRevision in new[]{15,16})foreach(string phase in new[]{"warning","active","disabled","expired"})
        {
            var airWorld=new Simulation(playerFaction:Faction.Resonance){ComputerEnabled=false,ParticipantRulesRevision=airRevision,Time=phase=="warning"?1:phase=="expired"?11:3};
            airWorld.Rocks.Clear();airWorld.MutableUnits.RemoveAll(u=>!u.Building);
            var airSource=airWorld.Spawn(0,Kind.Factory,new(10,10));
            airWorld.Spawn(0,Kind.PowerPlant,new(9,10));airWorld.Spawn(0,Kind.PowerPlant,new(9,11));
            var raider=airWorld.Spawn(0,Kind.Hornet,new(12,12));var target=airWorld.Spawn(1,Kind.Tank,new(14,12));
            airWorld.Supports.Add(new(0,airSource.Id,target.Position,Faction.Resonance,2.5f));
            if(phase=="disabled")airSource.DisabledUntil=10;
            foreach(var unit in airWorld.Units)unit.Cooldown=100;raider.Cooldown=0;
            airWorld.Order(raider,"attack",target.Id,target.Position,"Air focus test",true);airWorld.RefreshVision();
            var savedAir=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(airWorld.Snapshot())));
            float expected=Combat.Damage(raider,target)*(airRevision>=16&&phase=="active"?1.5f:1);
            airWorld.Tick(1f/30);savedAir.Tick(1f/30);
            check(Math.Abs(target.MaxHp-target.Hp-expected)<.001f,"Resonance aircraft actual shot respects focus activation source and archived rules");
            check(savedAir.WorldHash()==airWorld.WorldHash(),"air focus actual damage is deterministic after saved restoration");
            foreach(var kind in new[]{Kind.Harvester,Kind.Hornet,Kind.PowerPlant})
            {
                var excluded=airWorld.Spawn(1,kind,target.Position);
                check(!airWorld.ResonanceFocusActive(raider,excluded),"air focus excludes unarmed air and building targets");
            }
        }
        check((int)Faction.Resonance==3,"Resonance uses a new saved ID without reinterpreting Legacy");
        var sim=new Simulation(playerFaction:Faction.Resonance,enemyFaction:Faction.Veil){ComputerEnabled=false};
        var factory=sim.Spawn(0,Kind.Factory,new(5,5));
        sim.Spawn(0,Kind.PowerPlant,new(4,5));sim.Spawn(0,Kind.PowerPlant,new(3,5));
        var enemy=sim.Spawn(1,Kind.Tank,new(6,6));var ally=sim.Spawn(0,Kind.Tank,new(5,6));
        var air=sim.Spawn(1,Kind.Hornet,new(6,6));var unarmed=sim.Spawn(1,Kind.Harvester,new(6,6));
        sim.Teams[0].Credits=2000;sim.Teams[0].SupportReadyAt=0;sim.RefreshVision();
        var log=new ReplayLog{Version=2,InitialSnapshot=SaveGame.Encode(sim.Snapshot())};
        var playback=ReplayRunner.CreateWorld(log);sim.Recording=true;
        check(sim.CastSupport(0,new(6,6),out _)&&sim.Teams[0].Credits==1600,"Resonance support pays the normal support cost");
        foreach(var entry in sim.Replay)ReplayRunner.ApplyEntry(playback,entry);
        check(playback.WorldHash()==sim.WorldHash(),"Resonance support command replays to identical state");
        check(sim.WeaponRecoveryRate(enemy)==1,"signal suppression gives a 2.5-second warning without early effect");
        sim.ParticipantRulesRevision=8;
        check(!sim.ResonanceFocusActive(ally,enemy),"signal focus respects warning phase");
        sim.Time=3;
        check(sim.WeaponRecoveryRate(enemy)==.5f&&sim.WeaponRecoveryRate(ally)==1&&sim.WeaponRecoveryRate(air)==1&&sim.WeaponRecoveryRate(unarmed)==1,
            "suppression affects only hostile armed surface units");
        check(sim.ResonanceFocusActive(ally,enemy)&&Math.Abs(sim.DirectFireDamage(ally,enemy)-Combat.Damage(ally,enemy)*1.25f)<.001f,"Resonance tank exploits active allied suppression window");
        check(!sim.ResonanceFocusActive(ally,air)&&!sim.ResonanceFocusActive(ally,unarmed),"signal focus does not grant air or economy target bonus");
        sim.ParticipantRulesRevision=7;check(!sim.ResonanceFocusActive(ally,enemy),"old rules retain original direct damage");sim.ParticipantRulesRevision=8;
        enemy.Position=new(9,6);check(sim.WeaponRecoveryRate(enemy)==1,"leaving the marked area immediately ends suppression");enemy.Position=new(6,6);
        enemy.Cooldown=10;ally.Cooldown=10;
        sim.Tick(.1f);
        check(Math.Abs(enemy.Cooldown-9.95f)<.001f&&Math.Abs(ally.Cooldown-9.9f)<.001f,
            "simulation tick applies slower hostile weapon recovery without slowing friendly weapons");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(restored.WorldHash()==sim.WorldHash()&&restored.WeaponRecoveryRate(restored.Get(enemy.Id)!)==.5f,
            "active suppression survives save restore without hidden timers");
        factory.Hp=0;check(sim.WeaponRecoveryRate(enemy)==1,"destroying the source immediately ends suppression");factory.Hp=factory.MaxHp;
        factory.DisabledUntil=10;check(!sim.ResonanceFocusActive(ally,enemy),"disabled source cancels tank focus bonus");check(sim.WeaponRecoveryRate(enemy)==1,"disabling the source counters suppression");factory.DisabledUntil=0;
        sim.Time=10.5f;check(sim.WeaponRecoveryRate(enemy)==1,"signal suppression expires after eight active seconds");
        check(!sim.CastSupport(0,new(6,6),out _),"signal support cannot bypass its 90-second cooldown");
        check(ally.Variant.Weapon.VehicleDamage<FactionRoster.Get(Faction.Legacy,Kind.Tank).Weapon.VehicleDamage,
            "Resonance control comes with reduced direct vehicle firepower");
        check(!FactionRoster.Get(Faction.Resonance,Kind.MissileSilo).Available&&!FactionRoster.Get(Faction.Resonance,Kind.StormConduit).Available,
            "Resonance does not inherit either existing faction's exclusive superweapons");
        foreach(var faction in Enum.GetValues<Faction>())
        {
            var economy=new Simulation(playerFaction:faction){ComputerEnabled=false,Time=500};
            economy.Teams[0].Credits=10000;
            economy.Spawn(0,Kind.Harvester,new(5,5));economy.Spawn(0,Kind.Harvester,new(6,5));
            var planned=economy.PlannedFactionSuperweapon(0);
            check(faction==Faction.Resonance?planned==Kind.SignalSpire:planned==(faction==Faction.Bastion?Kind.StormConduit:Kind.MissileSilo),
                "computer superweapon planning preserves existing priorities without giving Resonance foreign technology");
        }
        foreach(bool alliedSource in new[]{true,false})
        {
            var setup=alliedSource?MatchParticipants.OneAgainstComputers(2):MatchParticipants.FreeForAll(3,true);
            setup=new MatchParticipants(setup.Players.Select(p=>p with{Faction=p.Id==0?Faction.Veil:Faction.Resonance}));
            var linked=new Simulation(participants:setup){ComputerEnabled=false,ParticipantRulesRevision=8,Time=3};
            var source=linked.Spawn(2,Kind.Factory,new(12,12));
            linked.Spawn(2,Kind.PowerPlant,new(13,12));linked.Spawn(2,Kind.PowerPlant,new(14,12));
            var shooter=linked.Spawn(1,Kind.Tank,new(10,10));shooter.Faction=Faction.Resonance;
            var victim=linked.Spawn(0,Kind.Tank,new(11,10));
            linked.Supports.Add(new(2,source.Id,victim.Position,Faction.Resonance,2.5f));
            check(linked.ResonanceFocusActive(shooter,victim)==alliedSource,"tank focus uses allied source but never unrelated third-party suppression");
            linked.ParticipantRulesRevision=13;
            var pulseSource=linked.Spawn(2,Kind.Artillery,new(12,13));
            linked.Supports.Clear();victim.PulseSource=pulseSource.Id;victim.PulseCenter=victim.Position;victim.PulseUntil=linked.Time+2;
            check(linked.ArtilleryPulseActive(victim)&&linked.ResonanceFocusActive(shooter,victim)==alliedSource,"artillery focus distinguishes allied source from third party in three-owner match");
            shooter.PulseSource=pulseSource.Id;shooter.PulseCenter=shooter.Position;shooter.PulseUntil=linked.Time+2;
            check(linked.ArtilleryPulseActive(shooter)!=alliedSource,"artillery disruption excludes allied owners but permits hostile third party");
            var pulseRestore=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(linked.Snapshot())));
            check(pulseRestore.WorldHash()==linked.WorldHash()&&pulseRestore.ResonanceFocusActive(pulseRestore.Get(shooter.Id)!,pulseRestore.Get(victim.Id)!)==alliedSource,"three-owner artillery focus alliance survives saved game");
            linked.ParticipantRulesRevision=16;
            var focusAircraft=linked.Spawn(1,Kind.Hornet,new(10,11));
            check(linked.ResonanceFocusActive(focusAircraft,victim)==alliedSource,"aircraft exploits allied artillery disruption but not third-party disruption");
            linked.Supports.Add(new(2,source.Id,victim.Position,Faction.Resonance,2.5f));
            float airMultiplier=alliedSource?1.5f:1;
            check(Math.Abs(linked.DirectFireDamage(focusAircraft,victim)-Combat.Damage(focusAircraft,victim)*airMultiplier)<.001f,"aircraft focus does not stack shell and support multipliers");
            var airRestore=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(linked.Snapshot())));
            check(airRestore.WorldHash()==linked.WorldHash()&&airRestore.ResonanceFocusActive(airRestore.Get(focusAircraft.Id)!,airRestore.Get(victim.Id)!)==alliedSource,"aircraft allied shell and support focus survives save restoration");
            pulseSource.DisabledUntil=10;source.DisabledUntil=10;
            check(!linked.ResonanceFocusActive(focusAircraft,victim),"disabling both allied sources ends aircraft focus immediately");
            pulseSource.DisabledUntil=0;source.DisabledUntil=0;linked.Supports.Clear();
            victim.PulseUntil=0;shooter.PulseUntil=0;linked.ParticipantRulesRevision=8;
            linked.Supports.Add(new(2,source.Id,victim.Position,Faction.Resonance,2.5f));
            if(!alliedSource)continue;
            linked.Supports.Add(linked.Supports[0]);
            check(Math.Abs(linked.DirectFireDamage(shooter,victim)-Combat.Damage(shooter,victim)*1.25f)<.001f,"overlapping allied fields never stack tank focus damage");
            victim.Position+=new Vector2(2.81f,0);
            check(!linked.ResonanceFocusActive(shooter,victim),"crossing field boundary immediately removes tank focus");
            victim.Position-=new Vector2(2.81f,0);
            var linkedRestore=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(linked.Snapshot())));
            check(linkedRestore.ResonanceFocusActive(linkedRestore.Get(shooter.Id)!,linkedRestore.Get(victim.Id)!),"allied focus capability persists through save restore");
            linked.Time=10.5f;
            check(!linked.ResonanceFocusActive(shooter,victim),"focus ends exactly at suppression expiry");
        }
        // Advance both restored worlds through expiry; derived effects must neither diverge nor linger.
        var other=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(restored.Snapshot())));
        for(int tick=0;tick<300;tick++){restored.Tick(1f/30);other.Tick(1f/30);}
        check(restored.WorldHash()==other.WorldHash()&&restored.Supports.Count==0,"suppression expiry ticks deterministically after load");
    }
}
