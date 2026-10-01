// RadarAndOreTests.cs — 验证 revision 25：雷达站决定玩家地图、电力不足时离线、矿藏按品位再生，以及旧规则与存档/回放隔离。
// 学习顺序：Scripts/Simulation/RadarAndOre.cs → 当前测试。
// 使用方式：自检入口以固定模拟步运行，不连接模型。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class RadarAndOreTests
{
    private static Simulation World(int revision)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=revision};
        s.Teams[0].Credits=5000;return s;
    }
    private static void Step(Simulation s,int ticks){for(int i=0;i<ticks;i++)s.Tick(1f/30);}
    internal static void Run(Action<bool,string> check)
    {
        var old=World(24);
        check(old.RadarOnline(0)&&old.BuildRequirement(0,Kind.Radar)=="Radar station is not part of these rules.","radar: revision 24 keeps the map and has no radar station");
        var s=World(25);
        check(!s.RadarOnline(0)&&s.BuildRequirement(0,Kind.Radar)=="Requires completed refinery.","radar: revision 25 starts without a map; the radar station needs a refinery");
        s.Spawn(0,Kind.Refinery,s.Base(0).Position+new Vector2(-4,-3));
        check(s.BuildRequirement(0,Kind.Radar)=="","radar: with a refinery the radar station can be built");
        var radar=s.Spawn(0,Kind.Radar,s.Base(0).Position+new Vector2(4,-3));
        for(int i=0;i<2;i++)s.Spawn(0,Kind.PowerPlant,s.Base(0).Position+new Vector2(-4+i*2,4));
        check(radar.Ready&&s.RadarOnline(0),"radar: a completed, powered radar station brings the map online");
        for(int i=0;i<6;i++)s.Spawn(0,Kind.Factory,s.Base(0).Position+new Vector2(6+i*2,6));
        check(s.Efficiency(0)<1&&!s.RadarOnline(0),"radar: a power shortage takes the map down");
        var quick=new Simulation(0,Faction.Bastion,Faction.Veil){ComputerEnabled=false,ModernControls=true};
        check(quick.Rules.RadarStation&&quick.Rules.OreRegrowth,"radar: a quick skirmish with current rules has radar and ore regrowth");

        // Ore regrowth: a field below its starting size grows by its grade's rate every second, up to the start.
        var grow=World(25);var still=World(24);
        // No miners, so the only change to a field is regrowth.
        foreach(var miner in grow.Units.Concat(still.Units).Where(u=>u.Kind==Kind.Harvester))miner.Hp=0;
        var ore=grow.Ores.First(o=>o.Grade==OreGrade.Standard);var oldOre=still.Ores.First(o=>o.Grade==OreGrade.Standard);
        ore.Amount=100;oldOre.Amount=100;
        Step(grow,300);Step(still,300);
        check(ore.Amount==100+10*Simulation.StandardRegrowth,$"ore: a standard field regrows {Simulation.StandardRegrowth} a second (now {ore.Amount})");
        check(oldOre.Amount==100,"ore: revision 24 ore does not regrow");
        var rich=grow.Ores.FirstOrDefault(o=>o.Grade==OreGrade.Rich);
        if(rich!=null){rich.Amount=Simulation.OreCapacity(rich)-2;Step(grow,90);check(rich.Amount==Simulation.OreCapacity(rich),"ore: regrowth stops at the field's starting size");}
        ulong hash=grow.WorldHash();
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(grow.Snapshot())));
        check(restored.WorldHash()==hash&&restored.Ores.First(o=>o.Id==ore.Id).Amount==ore.Amount,"ore: regrown amounts survive save and load");
        var (log,report)=ReplayRunner.RecordAndVerify("ore-regrowth",()=>{var w=World(25);foreach(var o in w.Ores)o.Amount=Math.Min(o.Amount,500);w.Tick(1f/30);return w;},400,(_,_)=>{},_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"ore: regrowth replays exactly: "+report);
    }
}
