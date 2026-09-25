// ShellEvasionTests.cs — 回归验证：为单位选择避开来袭炮弹的局部移动。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
/// <summary>回归验证：为单位选择避开来袭炮弹的局部移动。</summary>
public static class ShellEvasionTests
{
    /// <summary>回归验证：为单位选择避开来袭炮弹的局部移动；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        foreach(Faction? sourceFaction in new Faction?[]{null,Faction.Resonance,Faction.Bastion})
        {
            var impact=new Simulation(){ComputerEnabled=false};impact.MutableUnits.RemoveAll(u=>!u.Building);
            var victim=impact.Spawn(0,Kind.Tank,new(12,12));impact.Order(victim,"hold",-1,victim.Position,"Impact test",true);
            impact.Shells.Add(new(1,new(16,12),victim.Position,0,.5f,SourceFaction:sourceFaction));
            var saved=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(impact.Snapshot())));
            check(saved.Shells.Single().SourceFaction==sourceFaction,"shell faction survives mid-flight save restore");
            float before=victim.Hp;for(int tick=0;tick<20;tick++){impact.Tick(1f/30);saved.Tick(1f/30);}
            check(Math.Abs(before-victim.Hp-(sourceFaction==Faction.Resonance?27:30))<.001f,"shell impact uses recorded faction while legacy shells preserve damage");
            check(impact.WorldHash()==saved.WorldHash(),"faction shell impact remains deterministic after load");
        }
        foreach(int railRevision in new[]{11,12})
        {
            var rail=new Simulation(playerFaction:Faction.Veil){ComputerEnabled=false,ParticipantRulesRevision=railRevision};rail.Rocks.Clear();rail.MutableUnits.RemoveAll(u=>!u.Building);
            var gun=rail.Spawn(0,Kind.Artillery,new(12,12));gun.Deployed=2;
            var target=rail.Spawn(1,Kind.Harvester,new(16,12));var bystander=rail.Spawn(1,Kind.Harvester,new(16,12.4f));
            rail.Order(gun,"attack",target.Id,target.Position,"Rail test",true);gun.Deployed=2;rail.RefreshVision();
            check((rail.UnitRoleDescription(Faction.Veil,Kind.Artillery)==Combat.Role(Kind.Artillery))==(railRevision<12),
                "precision siege role text replaces delayed-shell description only for new Veil rules");
            check(rail.UnitRoleDescription(Faction.Bastion,Kind.Artillery)==Combat.Role(Kind.Artillery),"other factions retain delayed artillery description");
            float targetHp=target.Hp,bystanderHp=bystander.Hp;rail.Tick(1f/30);
            check(railRevision==12?target.Hp<targetHp&&bystander.Hp==bystanderHp&&rail.Shells.Count==0:target.Hp==targetHp&&rail.Shells.Count==1,
                "Veil precision siege hits only its target immediately while archived artillery retains delayed shell");
        }
        foreach(int armorRevision in new[]{11,12})
        {
            var duel=new Simulation(playerFaction:Faction.Veil,enemyFaction:Faction.Bastion){ComputerEnabled=false,ParticipantRulesRevision=armorRevision};duel.Rocks.Clear();duel.MutableUnits.RemoveAll(u=>!u.Building);
            var armorBattery=duel.Spawn(0,Kind.Artillery,new(12,12));var armored=duel.Spawn(1,Kind.Tank,new(16,12));
            duel.Order(armorBattery,"attack",armored.Id,armored.Position,"Armor interaction",true);armorBattery.Deployed=2;
            duel.Order(armored,"hold",-1,armored.Position,"Armor interaction",true);armored.BraceTimer=1.5f;duel.RefreshVision();
            float before=armored.Hp;for(int tick=0;tick<40;tick++)duel.Tick(1f/30);
            check(Math.Abs(before-armored.Hp-(armorRevision==12?24:30))<.001f,
                "precision artillery direct hit respects stationary armor while legacy area shell bypasses it");
        }
        var obstructed=new Simulation(playerFaction:Faction.Veil){ComputerEnabled=false,ParticipantRulesRevision=12};obstructed.Rocks.Clear();obstructed.MutableUnits.RemoveAll(u=>!u.Building);
        var blockedGun=obstructed.Spawn(0,Kind.Artillery,new(12,12));var blockedTarget=obstructed.Spawn(1,Kind.Harvester,new(16,12));
        obstructed.Rocks.Add(new(14,12));obstructed.Order(blockedGun,"hold",-1,blockedGun.Position,"Rail obstruction",true);blockedGun.Deployed=2;obstructed.RefreshVision();
        float blockedHp=blockedTarget.Hp;obstructed.Tick(1f/30);
        check(blockedTarget.Hp==blockedHp&&blockedGun.LastVisualShotAt<obstructed.Time,"precision rail cannot fire through blocking terrain");
        foreach(int pulseRevision in new[]{12,13})
        {
            var pulse=new Simulation(playerFaction:Faction.Resonance){ComputerEnabled=false,ParticipantRulesRevision=pulseRevision};pulse.Rocks.Clear();pulse.MutableUnits.RemoveAll(u=>!u.Building);
            var pulseGun=pulse.Spawn(0,Kind.Artillery,new(12,12));var pulseVictim=pulse.Spawn(1,Kind.Tank,new(16,12));
            var focusAlly=pulse.Spawn(0,Kind.Tank,new(12,13));
            pulse.Order(pulseGun,"attack",pulseVictim.Id,pulseVictim.Position,"Pulse test",true);pulseGun.Deployed=2;
            pulse.Order(pulseVictim,"hold",-1,pulseVictim.Position,"Pulse target",true);pulse.RefreshVision();
            for(int tick=0;tick<40;tick++)pulse.Tick(1f/30);
            check(pulseRevision==13?pulse.ArtilleryPulseActive(pulseVictim)&&pulse.WeaponRecoveryRate(pulseVictim)==.75f:!pulse.ArtilleryPulseActive(pulseVictim),
                "Resonance artillery impact applies temporary disruption only under new rules");
            if(pulseRevision<13)continue;
            check(pulse.ResonanceFocusActive(focusAlly,pulseVictim),"artillery disruption creates a friendly tank focus window");
            var pulseSaved=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(pulse.Snapshot())));
            check(pulseSaved.WorldHash()==pulse.WorldHash()&&pulseSaved.ArtilleryPulseActive(pulseSaved.Get(pulseVictim.Id)!),"active artillery disruption survives save and hash roundtrip");
            var pulseFactory=pulse.Spawn(0,Kind.Factory,new(10,10));pulse.Spawn(0,Kind.PowerPlant,new(9,10));pulse.Spawn(0,Kind.PowerPlant,new(9,11));
            pulse.Supports.Add(new(0,pulseFactory.Id,pulseVictim.Position,Faction.Resonance,pulse.Time));
            check(pulse.WeaponRecoveryRate(pulseVictim)==.5f,"support suppression replaces weaker artillery disruption instead of multiplying");
            pulse.Supports.Add(new(0,pulseFactory.Id,pulseVictim.Position,Faction.Resonance,pulse.Time,true));
            check(pulse.WeaponRecoveryRate(pulseVictim)==.25f,"signal storm takes strongest rate without stacking artillery slow");pulse.Supports.Clear();
            foreach(var excludedKind in new[]{Kind.Hornet,Kind.Harvester,Kind.PowerPlant})
            {
                var excluded=pulse.Spawn(1,excludedKind,new(20,20));excluded.PulseSource=pulseGun.Id;excluded.PulseUntil=pulse.Time+2;excluded.PulseCenter=excluded.Position;
                check(!pulse.ArtilleryPulseActive(excluded)&&pulse.WeaponRecoveryRate(excluded)==1,"artillery disruption excludes air unarmed and building targets even with stored pulse state");
            }
            var pulseFriendly=pulse.Spawn(0,Kind.Tank,new(20,21));pulseFriendly.PulseSource=pulseGun.Id;pulseFriendly.PulseUntil=pulse.Time+2;pulseFriendly.PulseCenter=pulseFriendly.Position;
            check(!pulse.ArtilleryPulseActive(pulseFriendly),"artillery disruption never affects source owner units");
            float sourceHp=pulseGun.Hp;pulseGun.Hp=0;
            check(!pulse.ArtilleryPulseActive(pulseVictim),"destroying artillery immediately ends its lingering disruption");pulseGun.Hp=sourceHp;
            pulseVictim.Position+=Vector2.Right;
            check(!pulse.ArtilleryPulseActive(pulseVictim),"leaving impact area immediately counters artillery disruption");pulseVictim.Position-=Vector2.Right;
            pulseGun.DisabledUntil=pulse.Time+5;
            check(!pulse.ArtilleryPulseActive(pulseVictim)&&!pulse.ResonanceFocusActive(focusAlly,pulseVictim),"disabling source artillery cancels disruption and focus");pulseGun.DisabledUntil=0;
            pulse.Time=pulseVictim.PulseUntil;
            check(!pulse.ArtilleryPulseActive(pulseVictim),"artillery disruption expires without removing player control");
        }
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
        var tactical=sim.Spawn(0,Kind.Infantry,new(8,8));tactical.AiLevel=1;
        var basic=sim.Spawn(0,Kind.Infantry,new(8,12));basic.AiLevel=0;
        var manual=sim.Spawn(0,Kind.Infantry,new(12,8));
        sim.Order(manual,"hold",-1,manual.Position,"Player hold",true);
        foreach(var unit in new[]{tactical,basic,manual})sim.Shells.Add(new(1,new(16,8),unit.Position,0,1.2f));
        sim.RefreshVision();int old=tactical.Revision;sim.TickHybridAi();
        check(tactical.Action=="retreat"&&tactical.Source=="Rules","shell evasion: tactical unit reacts to visible impact");
        check(basic.Action=="hold"&&manual.Source=="Player","shell evasion: basic level and manual control are respected");
        check(!sim.Apply(tactical.Id,old,"hold",-1,"stale",true),"shell evasion: stale reply cannot cancel dodge");
        int revision=tactical.Revision;sim.TickHybridAi();
        check(tactical.Revision==revision,"shell evasion: active dodge does not churn orders");
        for(int i=0;i<40;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(tactical.Hp==tactical.MaxHp&&basic.Hp<basic.MaxHp&&manual.Hp<manual.MaxHp,"shell evasion: actual movement avoids damage while stationary units are hit");
        var siege=new Simulation(expandedMap:false){ComputerEnabled=false};siege.Rocks.Clear();siege.MutableUnits.RemoveAll(u=>!u.Building);
        var battery=siege.Spawn(0,Kind.Artillery,new(8,10));
        siege.Spawn(0,Kind.Wisp,new(11,10));
        var tower=siege.Spawn(1,Kind.PhotonArray,new(14,10));
        siege.Spawn(1,Kind.PowerPlant,new(18,15));siege.RefreshVision();
        for(int i=0;i<660;i++)siege.Tick(1f/30);
        check(!tower.Alive&&battery.Hp==battery.MaxHp,"siege counter: scouted artillery destroys powered photon array outside beam range");
        var mining=new Simulation(expandedMap:false){ComputerEnabled=false};mining.Rocks.Clear();
        var miner=mining.Units.First(u=>u.Team==0&&u.Kind==Kind.Harvester);
        miner.AiLevel=1;miner.Position=new(2,4);miner.Path.Clear();miner.Cargo=80;
        mining.Spawn(0,Kind.Refinery,new(2,6));mining.RefreshVision();
        mining.Shells.Add(new(1,new(8,4),miner.Position,0,1.2f));mining.TickHybridAi();
        check(miner.Action=="retreat"&&miner.Cargo==80,"shell evasion: miner retains cargo during dodge");
        mining=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(mining.Snapshot())));
        miner=mining.Get(miner.Id)!;
        for(int i=0;i<900;i++){mining.TickHybridAi();mining.Tick(1f/30);}
        check(miner.Action=="harvest"&&miner.Source=="Economy"&&mining.Teams[0].Earned>0,"shell evasion: saved miner resumes work and delivers cargo without model");
        var attack=new Simulation(expandedMap:false){Time=200};attack.Rocks.Clear();attack.MutableUnits.RemoveAll(u=>!u.Building);
        var raider=attack.Spawn(1,Kind.Tank,new(12,10));
        attack.Order(raider,"advance",-1,attack.Base(0).Position,"Standing mission");raider.Source="Rules";
        attack.Shells.Add(new(0,new(6,10),raider.Position,200,201.2f));attack.RefreshVision();attack.TickHybridAi();
        check(raider.ResumeGroundAdvance&&raider.Action=="retreat","shell evasion: standing ground mission is remembered");
        attack=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(attack.Snapshot())));raider=attack.Get(raider.Id)!;
        attack.ComputerEnabled=false;
        for(int i=0;i<90;i++){attack.TickHybridAi();attack.Tick(1f/30);}
        attack.ComputerEnabled=true;attack.TickHybridAi();
        check(raider.Action=="advance"&&!raider.ResumeGroundAdvance,"shell evasion: saved strike mission resumes after dodge");
        raider.ResumeGroundAdvance=true;attack.Order(raider,"hold",-1,raider.Position,"Player hold",true);
        check(!raider.ResumeGroundAdvance,"shell evasion: explicit new order cancels pending mission resume");
    }
}
