// LocalCounterattackTests.cs — 验证受击警觉、追击边界、玩家优先与存档回放。
// 学习顺序：LocalCounterattack.cs → 当前夹具 → Tests.cs。
// 使用方式：游戏自检调用 Run；无模型服务，以固定模拟步验证实际移动和伤害。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class LocalCounterattackTests
{
    private static Simulation World(int revision=22)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true))
            {ComputerEnabled=false,ParticipantRulesRevision=revision};
        s.Rocks.Clear();s.Water.Clear();s.MutableUnits.Clear();
        s.Spawn(0,Kind.Base,new(1,1));s.Spawn(1,Kind.Base,new(22,18));
        return s;
    }
    private static (Simulation World,Unit Guard,Unit Enemy) Encounter(int revision=22,Kind kind=Kind.Tank)
    {
        var s=World(revision);var guard=s.Spawn(0,kind,new(8,8));
        var enemy=s.Spawn(1,Kind.Tank,new(8+guard.Range+1,8));
        enemy.Cooldown=100;enemy.Hp=10000;
        if(guard.Range>5)s.Spawn(0,Kind.Medic,enemy.Position+new Vector2(0,3));
        s.RefreshVision();return(s,guard,enemy);
    }
    private static void Step(Simulation s,int ticks)
    {for(int i=0;i<ticks;i++)s.Tick(1f/30);}
    internal static void Run(Action<bool,string> check)
    {
        var(s,guard,enemy)=Encounter();var origin=guard.Position;
        Step(s,30);
        check(guard.Position==origin&&guard.AlertUntil==0,"local alert: idle unit does not chase without a hit");
        s.ApplyDamage(guard,1,enemy.Team);
        GD.Print($"ALERT_NOTICE until={guard.AlertUntil} pos={guard.Position} source={guard.Source} visible={s.CanSee(0,enemy)} range={guard.Range} enemy={enemy.Position} hp={guard.Hp}");
        Step(s,180);
        GD.Print($"ALERT_RESULT until={guard.AlertUntil} pos={guard.Position} goal={guard.Goal} source={guard.Source} action={guard.Action} path={guard.Path.Count} enemyHp={enemy.Hp}");
        check(guard.Position.DistanceTo(origin)>.5f&&enemy.Hp<10000,"local alert: damaged idle tank approaches and fires");
        check(guard.Position.DistanceTo(origin)<=Simulation.CounterattackRadius+.01f,"local alert: approach remains within three tiles");
        s.ApplyDamage(guard,1,enemy.Team);
        check(guard.AlertOrigin==origin,"local alert: repeated hits never move the response origin");
        enemy.Position=new(22,14);s.RefreshVision();Step(s,240);
        check(guard.Position.DistanceTo(origin)<.65f&&guard.AlertUntil==0&&guard.Action=="hold","local alert: losing enemy returns to origin and settles");

        foreach(string action in new[]{"move","attack","hold"})
        {
            (s,guard,enemy)=Encounter();s.Order(guard,action,action=="attack"?enemy.Id:-1,new(8,14),"Player order",true);
            int revision=guard.Revision;s.ApplyDamage(guard,1,1);s.Tick(1f/30);
            check(guard.AlertUntil==0&&guard.Source=="Player"&&guard.Revision==revision,$"local alert: manual {action} retains priority");
        }
        (s,guard,enemy)=Encounter();guard.AiLevel=0;s.ApplyDamage(guard,1,1);Step(s,2);
        check(guard.Source=="Alert","local alert: basic AI also reacts");
        s.Order(guard,"move",-1,new(8,14),"Queued player order",true,queue:true);
        check(guard.AlertUntil==0&&guard.Source=="Player"&&guard.Goal==new Vector2(8,14),"local alert: queued player command immediately replaces reaction");

        (s,guard,enemy)=Encounter();s.ApplyDamage(guard,1,1);Step(s,2);
        s.ReturnToAutonomy(guard,"Control delegated");
        check(guard.AlertUntil==0&&guard.Source=="Pending"&&guard.Action=="hold"&&guard.Path.Count==0,
            "local alert: handing back control cancels the temporary route");
        (s,guard,enemy)=Encounter();s.ApplyDamage(guard,1,1);Step(s,2);guard.DisabledUntil=s.Time+10;Step(s,1);
        check(guard.AlertUntil==0&&guard.Source!="Alert"&&guard.Path.Count==0,"local alert: disabled unit cancels owned movement cleanly");
        foreach(int attacker in new[]{-1,0})
        {
            (s,guard,enemy)=Encounter();s.ApplyDamage(guard,1,attacker);Step(s,2);
            check(guard.AlertUntil==0,$"local alert: nonhostile damage {attacker} does not trigger pursuit");
        }
        (s,guard,enemy)=Encounter(21);s.ApplyDamage(guard,1,1);Step(s,90);
        check(guard.AlertUntil==0&&guard.Position==new Vector2(8,8),"local alert: revision 21 keeps historical behavior");
        ulong oldHash=s.WorldHash();guard.AlertUntil=5;guard.AlertOrigin=new(3,3);
        check(s.WorldHash()==oldHash,"local alert: legacy hash excludes new fields");
        (s,guard,enemy)=Encounter();enemy.Position=new(22,14);s.RefreshVision();s.ApplyDamage(guard,1,1);Step(s,90);
        check(guard.Position==new Vector2(8,8),"local alert: distant hidden attacker cannot lure a unit away");
        foreach(Kind kind in new[]{Kind.Harvester,Kind.Medic,Kind.Turret})
        {
            (s,guard,enemy)=Encounter(kind:kind);s.ApplyDamage(guard,1,1);Step(s,2);
            check(guard.AlertUntil==0&&guard.Position==new Vector2(8,8),$"local alert: {kind} preserves existing stationary or unarmed behavior");
        }
        foreach(Kind kind in new[]{Kind.Hornet,Kind.PrismTank,Kind.Skyhammer})
        {
            (s,guard,enemy)=Encounter(kind:kind);s.ApplyDamage(guard,1,1);Step(s,180);
            check(enemy.Hp<10000&&guard.Position.DistanceTo(new(8,8))<=3.01f,$"local alert: {kind} approaches and fires within the leash");
        }
        (s,guard,enemy)=Encounter();s.ApplyDamage(guard,1,1);Step(s,20);
        var saved=s.Snapshot();var direct=Simulation.Restore(saved);var decoded=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(saved)));
        var restored=decoded.Get(guard.Id)!;
        check(restored.AlertOrigin==guard.AlertOrigin&&restored.AlertUntil==guard.AlertUntil&&restored.Source=="Alert","local alert: save retains response origin and expiry");
        Step(direct,300);Step(decoded,300);
        check(direct.WorldHash()==decoded.WorldHash(),"local alert: serialized and direct restore evolve identically");
        check(direct.Get(guard.Id)!.AlertUntil==0&&direct.Get(guard.Id)!.Position.DistanceTo(new(8,8))<.65f,
            "local alert: expiry returns home without renewed damage");
        var invalid=s.Snapshot();invalid.Units.Single(u=>u.Id==guard.Id).AlertOrigin=new(-1000,8);
        bool rejected=false;
        try{SaveGame.Decode(SaveGame.Encode(invalid));}catch(System.IO.InvalidDataException){rejected=true;}
        check(rejected,"local alert: save rejects invalid active origin");
        (s,guard,enemy)=Encounter(kind:Kind.Tidebreaker);
        for(int x=4;x<22;x++)for(int y=4;y<14;y++)s.Water.Add(new(x,y));
        enemy.Kind=Kind.Tidebreaker;var navalOrigin=guard.Position;
        s.ApplyDamage(guard,1,1);Step(s,180);
        check(enemy.Hp<10000&&guard.Position.DistanceTo(navalOrigin)<=3.01f,"local alert: naval retaliation stays inside local sea routes");
        var (log,report)=ReplayRunner.RecordAndVerify("local alert",()=>
        {
            var (world,g,e)=Encounter();e.Position=new(8+g.Range-.2f,8);e.Cooldown=0;world.RefreshVision();return world;
        },360,(_,_)=>{},_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"local alert: combat-triggered response survives deterministic replay: "+report);
    }
}
