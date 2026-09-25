// RepairLinkTests.cs — 回归验证维修连接的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证维修连接的正常路径与边界条件。</summary>
public static class RepairLinkTests
{
    /// <summary>回归验证维修连接的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        foreach(int revision in new[]{19,20})foreach(bool building in new[]{false,true})
        {
            var sim=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=revision};
            sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
            var rover=sim.Spawn(0,Kind.Medic,new(10,10));rover.Faction=Faction.Bastion;
            var target=sim.Spawn(0,building?Kind.PowerPlant:Kind.Tank,new(11,10));
            var source=sim.Spawn(1,Kind.Artillery,new(16,10));source.Faction=Faction.Resonance;
            source.Cooldown=100;target.Cooldown=100;target.PulseUntil=10;target.PulseSource=source.Id;target.PulseCenter=target.Position;
            if(building)target.DisabledUntil=10;
            sim.Teams[0].Credits=100;sim.Order(rover,"repair",target.Id,target.Position,"Reset audit",true);sim.RefreshVision();
            var saved=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
            sim.Tick(1f/30);saved.Tick(1f/30);
            check((building?target.DisabledUntil<=sim.Time:!sim.ArtilleryPulseActive(target))==(revision>=20),"engineering reset clears full-health targets only under new rules");
            check(sim.Teams[0].Credits==(revision>=20?97:100)&&target.Hp==target.MaxHp,"engineering reset spends one repair cycle without healing");
            check(sim.WorldHash()==saved.WorldHash(),"engineering reset actual tick survives save restoration");
        }
        foreach(string boundary in new[]{"damage","credits","cooldown","range","rock","foreign","air","unfinished","old","veil","order","area"})
        {
            var sim=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=20,Time=3};
            sim.Rocks.Clear();var rover=sim.Spawn(0,Kind.Medic,new(10,10));rover.Faction=Faction.Bastion;
            var target=sim.Spawn(0,Kind.PowerPlant,new(11,10));target.DisabledUntil=10;target.Hp-=20;
            rover.Action="repair";sim.Teams[0].Credits=100;
            if(boundary=="credits")sim.Teams[0].Credits=2;
            if(boundary=="cooldown")rover.Cooldown=1;
            if(boundary=="range")target.Position=new(18,10);
            if(boundary=="rock")sim.Rocks.Add(new(11,10));
            if(boundary=="foreign")target.Team=1;
            if(boundary=="air")target.Kind=Kind.Hornet;
            if(boundary=="unfinished")target.Construction=10;
            if(boundary=="old")sim.ParticipantRulesRevision=19;
            if(boundary=="veil")rover.Faction=Faction.Veil;
            if(boundary=="order")rover.Action="move";
            if(boundary=="area")sim.Supports.Add(new(1,sim.Base(1).Id,target.Position,Faction.Resonance,2.5f));
            float hp=target.Hp,credits=sim.Teams[0].Credits;
            bool success=boundary is "damage" or "area";
            check(sim.TryEngineeringReset(rover,target)==success,"engineering reset boundary: "+boundary);
            check(target.Hp==hp&&sim.Teams[0].Credits==credits-(success?3:0),"engineering reset preserves health and rejected payments: "+boundary);
            if(boundary=="area")check(sim.Supports.Count==1,"engineering reset cannot erase continuing suppression fields");
            if(success){target.DisabledUntil=10;check(!sim.TryEngineeringReset(rover,target)&&target.DisabledUntil==10,"engineering reset grants no immunity or free second repair");}
        }
        {
            var sim=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=20};sim.Rocks.Clear();
            var rover=sim.Spawn(0,Kind.Medic,new(10,10));rover.Faction=Faction.Bastion;rover.Source="Pending";
            var target=sim.Spawn(0,Kind.PowerPlant,new(11,10));target.DisabledUntil=10;sim.Teams[0].Credits=100;
            sim.TickHybridAi();
            check(rover.Action=="repair"&&rover.Target==target.Id,"local support chooses full-health shutdown target without a model");
        }
        foreach(int mobileRevision in new[]{18,19})
        {
            var setup=new MatchParticipants(MatchParticipants.FreeForAll(2,true).Players.Select(p=>p with{Faction=Faction.Veil}));
            var sim=new Simulation(participants:setup){ComputerEnabled=false,ParticipantRulesRevision=mobileRevision};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
            var rover=sim.Spawn(0,Kind.Medic,new(10,10));var target=sim.Spawn(0,Kind.Tank,new(12,10));target.Hp-=60;
            sim.Teams[0].Credits=100;sim.Order(target,"move",-1,new(18,10),"Player convoy",true);
            sim.Order(rover,"repair",target.Id,target.Position,"Player mobile repair",true);sim.RefreshVision();
            var saved=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));var start=rover.Position;var goal=rover.Goal;int orderRevision=rover.Revision;
            sim.Tick(1f/30);saved.Tick(1f/30);
            check((rover.Position.DistanceTo(start)>0)==(mobileRevision>=19)&&target.Hp>target.MaxHp-60,"Veil rover actually repairs and follows only in new rules");
            bool same=sim.WorldHash()==saved.WorldHash();for(int tick=0;tick<60;tick++){sim.Tick(1f/30);saved.Tick(1f/30);same&=sim.WorldHash()==saved.WorldHash();}
            check(same&&rover.Revision==orderRevision&&rover.Source=="Player","mobile repair preserves player control and saved movement");
            if(mobileRevision<19)continue;
            rover.Action="move";check(!sim.FollowRepairTarget(rover,target,.1f),"mobile repair cannot replace a movement order");rover.Action="repair";
            rover.Position=new(10.49f,10);target.Position=new(12.49f,10);target.Path.Clear();target.Path.Add(new(18,10));sim.Rocks.Add(new(11,10));
            check(!sim.FollowRepairTarget(rover,target,.1f),"mobile repair follows ground terrain restrictions");sim.Rocks.Clear();
            target.Path.Clear();check(!sim.FollowRepairTarget(rover,target,.1f),"mobile repair stops following stationary target");
        }
        foreach(int revision in new[]{17,18})foreach(float credits in new[]{3f,4f,20f})
        {
            var sim=new Simulation(playerFaction:Faction.Resonance){ComputerEnabled=false,ParticipantRulesRevision=revision};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
            var rover=sim.Spawn(0,Kind.Medic,new(11,12));var primary=sim.Spawn(0,Kind.Tank,new(12,12));primary.Hp-=30;
            var neighbors=Enumerable.Range(0,3).Select(i=>sim.Spawn(0,Kind.Tank,new(12,12.3f+i*.3f))).ToArray();foreach(var u in neighbors)u.Hp-=30;
            var foreign=sim.Spawn(1,Kind.Tank,new(12,12.5f));foreign.Hp-=30;
            var plane=sim.Spawn(0,Kind.Hornet,new(12,12.5f));plane.Hp-=30;
            var building=sim.Spawn(0,Kind.PowerPlant,new(12,12.5f));building.Hp-=30;
            foreach(var u in sim.Units)u.Cooldown=100;rover.Cooldown=0;sim.Teams[0].Credits=credits;
            sim.Order(rover,"repair",primary.Id,primary.Position,"Link audit",true);sim.RefreshVision();
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
            sim.Tick(1f/30);restored.Tick(1f/30);
            float extra=revision>=18?Math.Min(9,(credits-3)*3):0;
            check(Math.Abs(primary.Hp-(primary.MaxHp-21))<.001f,"repair links preserve primary repair amount");
            check(Math.Abs(neighbors.Sum(u=>u.Hp-(u.MaxHp-30))-extra)<.001f&&neighbors[2].Hp==neighbors[2].MaxHp-30,"repair links heal at most two extras within available budget and saved rules");
            check(Math.Abs(sim.Teams[0].Credits-(credits-3-extra/3))<.001f&&sim.Teams[0].Credits>=0,"repair links charge proportional credits without overdrawing");
            check(new[]{foreign,plane,building}.All(u=>u.Hp==u.MaxHp-30),"repair links exclude foreign owners aircraft and buildings");
            check(sim.WorldHash()==restored.WorldHash(),"repair links actual tick survives save restoration");
        }
        foreach(string scenario in new[]{"nearly-full","full-primary","outside-primary","outside-rover","rock"})
        {
            var sim=new Simulation(playerFaction:Faction.Resonance){ComputerEnabled=false,ParticipantRulesRevision=18};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
            var rover=sim.Spawn(0,Kind.Medic,new(10,10));var primary=sim.Spawn(0,Kind.Tank,new(11,10));primary.Hp-=20;
            var extra=sim.Spawn(0,Kind.Tank,new(11,11));extra.Hp-=1;
            if(scenario=="full-primary")primary.Hp=primary.MaxHp;
            if(scenario=="outside-primary")extra.Position=new(10,11.1f);
            if(scenario=="outside-rover"){primary.Position=new(12,10);extra.Position=new(13,10);}
            if(scenario=="rock"){extra.Position=new(10.2f,11);sim.Rocks.Add(new(10,11));}
            foreach(var unit in sim.Units)unit.Cooldown=100;rover.Cooldown=0;sim.Teams[0].Credits=20;
            sim.Order(rover,"repair",primary.Id,primary.Position,"Repair boundary",true);
            if(scenario=="rock")check(!sim.ClearShot(rover.Position,extra.Position)&&sim.ClearShot(rover.Position,primary.Position),"repair boundary fixture blocks extra line only");
            sim.Tick(1f/30);
            bool linked=scenario=="nearly-full";
            check(extra.Hp==(linked?extra.MaxHp:extra.MaxHp-1),"repair links respect full primary range terrain and exact missing health");
            float spent=scenario=="full-primary"?0:3+(linked?1f/3:0);
            check(Math.Abs(sim.Teams[0].Credits-(20-spent))<.001f,"repair link charges only the actual extra health restored");
        }
    }
}
