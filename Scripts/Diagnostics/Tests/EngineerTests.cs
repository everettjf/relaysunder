// EngineerTests.cs — 验证 revision 26：科技设施放置、油井收益、医院治疗、工程师占领/修理与消耗、电脑工程师、旧规则隔离、存档与回放。
// 学习顺序：Scripts/Simulation/TechSites.cs → 当前测试。
// 使用方式：自检入口以固定模拟步运行，不连接模型。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class EngineerTests
{
    private static Simulation World(int revision,bool computer=false)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=computer,ParticipantRulesRevision=revision};
        s.Teams[0].Credits=5000;return s;
    }
    private static void Step(Simulation s,int ticks){for(int i=0;i<ticks;i++)s.Tick(1f/30);}
    private static Unit Walk(Simulation s,int team,Vector2 near)=>s.Spawn(team,Kind.Engineer,near);

    internal static void Run(Action<bool,string> check)
    {
        var old=World(25);Step(old,2);
        check(old.TechSites.Count==0&&old.RecruitmentRequirement(0,Kind.Engineer,-1)!=""&&!old.Rules.Engineers,"engineer: revision 25 has no engineers or tech sites");
        var s=World(26);Step(s,2);
        int derricks=s.TechSites.Count(t=>t.Kind==TechKind.OilDerrick),hospitals=s.TechSites.Count(t=>t.Kind==TechKind.Hospital);
        GD.Print($"TECH_SITES {string.Join(" ",s.TechSites.Select(t=>$"{t.Kind}@{t.Position}"))}");
        check(derricks>=2&&hospitals==1,$"engineer: revision 26 places tech sites ({derricks} derricks, {hospitals} hospital)");
        var again=World(26);Step(again,2);
        check(again.TechSites.Select(t=>(t.Kind,t.Position)).SequenceEqual(s.TechSites.Select(t=>(t.Kind,t.Position))),"engineer: tech sites are placed the same way every time");
        check(s.TechSites.All(t=>s.Walkable(Simulation.Cell(t.Position))&&s.Units.Where(u=>u.Building).All(b=>b.Position.DistanceTo(t.Position)>=4)),"engineer: tech sites stand on open ground clear of structures");

        // Capturing a derrick pays its owner every second.
        var derrick=s.TechSites.First(t=>t.Kind==TechKind.OilDerrick);
        var engineer=Walk(s,0,derrick.Position+new Vector2(1,0));
        s.Order(engineer,"capture",derrick.Id,derrick.Position,"Engineer capture",true);
        Step(s,15);
        check(derrick.Owner==0&&!s.Units.Contains(engineer)&&!s.Destructions.Any(d=>d.Id==engineer.Id),"engineer: reaching a derrick captures it and the engineer goes inside (not a casualty)");
        float credits=s.Teams[0].Credits;Step(s,300);
        check(s.Teams[0].Credits>=credits+9*Simulation.DerrickIncomePerSecond,$"engineer: a held derrick pays {Simulation.DerrickIncomePerSecond} a second");

        // The hospital heals the owner's infantry nearby.
        var hospital=s.TechSites.First(t=>t.Kind==TechKind.Hospital);hospital.Owner=0;
        var patient=s.Spawn(0,Kind.Infantry,hospital.Position+new Vector2(2,1));patient.Hp=10;
        Step(s,150);
        check(patient.Hp>=10+4*Simulation.HospitalHealPerSecond,$"engineer: a held field hospital heals nearby infantry (hp {patient.Hp:F0})");

        // Structures: capture a hostile factory, repair a damaged own one, never take a command core.
        var c=World(26);Step(c,2);
        var factory=c.Spawn(1,Kind.Barracks,c.Base(0).Position+new Vector2(6,6));factory.Queue.Add(new(Kind.Infantry));
        var raider=Walk(c,0,factory.Position+new Vector2(1.5f,0));
        c.Order(raider,"capture",factory.Id,factory.Position,"Engineer capture",true);Step(c,30);
        check(factory.Team==0&&factory.Queue.Count==0&&!c.Units.Contains(raider),"engineer: an engineer captures a hostile structure and its old queue is dropped");
        var own=c.Spawn(0,Kind.PowerPlant,c.Base(0).Position+new Vector2(-6,6));own.Hp=40;
        var fixer=Walk(c,0,own.Position+new Vector2(1.5f,0));
        c.Order(fixer,"capture",own.Id,own.Position,"Engineer repair",true);Step(c,30);
        check(own.Hp==own.MaxHp&&!c.Units.Contains(fixer),"engineer: an engineer fully repairs a damaged friendly structure");
        check(!c.EngineerCanTarget(0,c.Base(1).Id),"engineer: a command core cannot be captured");

        ulong hash=c.WorldHash();
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(c.Snapshot())));
        check(restored.WorldHash()==hash&&restored.TechSites.Count==c.TechSites.Count&&restored.TechSitesPlaced,"engineer: tech sites and ownership survive save and load");

        // The computer sends an engineer to a tech site it knows about.
        var ai=World(26,computer:true);
        Step(ai,2);
        foreach(var site in ai.TechSites)for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++)
            ai.Explored[1,Math.Clamp((int)site.Position.X+x,0,ai.Width-1),Math.Clamp((int)site.Position.Y+y,0,ai.Height-1)]=true;
        ai.Spawn(1,Kind.Barracks,ai.Base(1).Position+new Vector2(-3,3));ai.Teams[1].Credits=3000;
        ai.Time=125;Step(ai,30*90);
        check(ai.Units.Any(u=>u.Team==1&&u.Kind==Kind.Engineer)||ai.TechSites.Any(t=>t.Owner==1),"engineer: the computer recruits an engineer for a known tech site");

        var (log,report)=ReplayRunner.RecordAndVerify("engineer-capture",()=>{var w=World(26);w.Spawn(0,Kind.Engineer,w.Base(0).Position+new Vector2(3,3));return w;},900,(world,tick)=>
        {
            if(tick!=5)return;
            var site=world.TechSites.OrderBy(t=>t.Position.DistanceSquaredTo(world.Base(0).Position)).First();
            var walker=world.Units.First(u=>u.Kind==Kind.Engineer);
            new BattleCommands(world).Execute(new PlayerUnitOrder(0,walker.Id,UnitAction.Capture,site.Id,site.Position,"Engineer capture"),out _);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"engineer: capture orders and tech-site income replay exactly: "+report);
    }
}
