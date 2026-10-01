// CrateTests.cs — 验证 revision 27 奖励箱：定时出现、确定性位置、四种奖励、空中单位不拾取、旧规则隔离、存档与回放。
// 学习顺序：Scripts/Simulation/Crates.cs → 当前测试。
// 使用方式：自检入口以固定模拟步运行，不连接模型。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class CrateTests
{
    private static Simulation World(int revision)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=revision};
        return s;
    }
    private static void Step(Simulation s,int ticks){for(int i=0;i<ticks;i++)s.Tick(1f/30);}
    // Put one crate of a chosen kind beside a fresh unit and let the unit take it.
    private static (Crate Crate,Unit Unit) Drop(Simulation s,CrateKind kind,Kind unitKind,Vector2 at)
    {
        var crate=new Crate(Simulation.CrateIdBase+900+s.Crates.Count,kind,at);s.Crates.Add(crate);
        var unit=s.Spawn(0,unitKind,at+new Vector2(.3f,0));
        return (crate,unit);
    }

    internal static void Run(Action<bool,string> check)
    {
        var old=World(26);Step(old,Simulation.FirstCrateTick+60);
        check(old.Crates.Count==0&&!old.Rules.BonusCrates,"crate: revision 26 drops no crates");
        var s=World(27);Step(s,Simulation.FirstCrateTick-10);
        check(s.Crates.Count==0,"crate: no crate before the first drop time");
        Step(s,20);
        check(s.Crates.Count==1,$"crate: the first crate drops at {Simulation.FirstCrateTick/30} s");
        var again=World(27);Step(again,Simulation.FirstCrateTick+10);
        check(again.Crates.Select(c=>(c.Kind,c.Position)).SequenceEqual(s.Crates.Select(c=>(c.Kind,c.Position))),"crate: the same match drops the same crate in the same place");
        var first=s.Crates[0];
        check(s.Walkable(Simulation.Cell(first.Position))&&s.Units.Where(u=>u.Kind==Kind.Base).All(b=>b.Position.DistanceTo(first.Position)>=8),"crate: crates land on open ground away from the cores");
        Step(s,Simulation.CrateIntervalTicks*8);
        check(s.Crates.Count>=2&&s.Crates.Count<=6&&s.CratesSpawned>=3,$"crate: more crates follow up to the cap ({s.Crates.Count} on the map)");

        var w=World(27);Step(w,2);var spot=w.Base(0).Position+new Vector2(5,5);
        float credits=w.Teams[0].Credits;
        var (money,_)=Drop(w,CrateKind.Money,Kind.Infantry,spot);Step(w,2);
        check(!w.Crates.Contains(money)&&w.Teams[0].Credits==credits+Simulation.CrateMoney&&w.CratePickups.Any(p=>p.Kind==CrateKind.Money&&p.Team==0),"crate: a money crate pays its taker's owner");
        var wounded=w.Spawn(0,Kind.Tank,spot+new Vector2(-2,1));wounded.Hp=20;
        Drop(w,CrateKind.Heal,Kind.Infantry,spot+new Vector2(0,2));Step(w,2);
        check(wounded.Hp==wounded.MaxHp,"crate: a heal crate repairs the owner's units nearby");
        var (_,rookie)=Drop(w,CrateKind.Veteran,Kind.Tank,spot+new Vector2(3,-2));Step(w,2);
        check(w.Rank(rookie)==1,"crate: a promotion crate makes the taker a veteran");
        var harvester=w.Spawn(0,Kind.Harvester,spot+new Vector2(-3,-3));credits=w.Teams[0].Credits;
        w.Crates.Add(new Crate(Simulation.CrateIdBase+990,CrateKind.Veteran,harvester.Position));Step(w,2);
        check(w.Teams[0].Credits>=credits+Simulation.CrateMoney,"crate: a unit that cannot rank takes money instead of a promotion");
        Drop(w,CrateKind.Reveal,Kind.Infantry,spot+new Vector2(4,3));Step(w,2);
        check(Enumerable.Range(0,w.Width).All(x=>w.Explored[0,x,w.Height/2]),"crate: a reveal crate uncovers the map for its taker");
        var air=w.Spawn(0,Kind.Wisp,spot+new Vector2(-5,2));
        var skyCrate=new Crate(Simulation.CrateIdBase+995,CrateKind.Money,air.Position);w.Crates.Add(skyCrate);Step(w,2);
        check(w.Crates.Contains(skyCrate),"crate: aircraft do not pick up crates");

        Step(s,3);ulong hash=s.WorldHash();
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(s.Snapshot())));
        check(restored.WorldHash()==hash&&restored.Crates.Count==s.Crates.Count&&restored.NextCrateTick==s.NextCrateTick,"crate: crates and the drop timer survive save and load");

        var (log,report)=ReplayRunner.RecordAndVerify("crate-pickup",()=>World(27),Simulation.FirstCrateTick+400,(world,tick)=>
        {
            if(tick!=Simulation.FirstCrateTick+5||world.Crates.Count==0)return;
            var crate=world.Crates[0];
            var walker=world.Units.Where(u=>u.Team==0&&!u.Building&&!u.Airborne&&u.Kind!=Kind.Harvester).OrderBy(u=>u.Position.DistanceSquaredTo(crate.Position)).FirstOrDefault();
            if(walker!=null)new BattleCommands(world).Execute(new PlayerUnitOrder(0,walker.Id,UnitAction.Move,-1,crate.Position,"Take crate"),out _);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"crate: crate drops and pickups replay exactly: "+report);
    }
}
