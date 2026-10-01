// BridgeTests.cs — 验证 revision 29 桥梁：按地图确定性架设、地面通行与船只通行、显式攻击与炮弹伤害、断桥坠毁与重新寻路、工程师修复、旧规则隔离、存档与回放。
// 学习顺序：Scripts/Simulation/Bridges.cs → 当前测试。
// 使用方式：自检入口以固定模拟步运行，不连接模型。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class BridgeTests
{
    private static void Step(Simulation s,int ticks){for(int i=0;i<ticks;i++)s.Tick(1f/30);}
    private static Simulation Map(int index,bool modern=true)
    {
        var s=new Simulation(index){ComputerEnabled=false};s.ModernControls=modern;s.Teams[0].Credits=5000;
        return s;
    }

    internal static void Run(Action<bool,string> check)
    {
        // Survey: which shipped maps carry bridges, and that the same map always gets the same ones.
        int bridged=-1,total=0;
        for(int i=0;i<Maps.All.Length;i++)
        {
            var s=Map(i);Step(s,2);
            total+=s.Bridges.Count;
            if(s.Bridges.Count>0&&bridged<0)bridged=i;
            if(s.Bridges.Count>0)GD.Print($"BRIDGES {Maps.All[i].Name}: {string.Join(" ",s.Bridges.Select(b=>$"{b.EndA}->{b.EndB}"))}");
        }
        check(bridged>=0,$"bridge: at least one shipped map gets bridges ({total} in all)");
        if(bridged<0)return;
        var old=Map(bridged,modern:false);old.ParticipantRulesRevision=0;Step(old,2);
        check(old.Bridges.Count==0&&!old.Rules.Bridges,"bridge: older rules place no bridges");
        var w=Map(bridged);Step(w,2);
        var again=Map(bridged);Step(again,2);
        check(again.Bridges.Select(b=>(b.EndA,b.EndB)).SequenceEqual(w.Bridges.Select(b=>(b.EndA,b.EndB))),"bridge: the same map gets the same bridges");
        var bridge=w.Bridges[0];
        check(bridge.Deck.All(c=>w.Water.Contains(c)&&w.Terrain(c))&&w.Terrain(bridge.EndA)&&w.Terrain(bridge.EndB),"bridge: deck cells are water that ground units may cross");
        check(w.FindPath(bridge.EndA,bridge.EndB).Count>0&&w.FindPath(bridge.EndA,bridge.EndB).Count<=bridge.Deck.Length+3,"bridge: a route uses the bridge as the short way across");
        check(w.BuildSiteRequirement(0,Kind.Wall,bridge.Deck[0])!="","bridge: nothing can be built on a deck");

        // A tank ordered across makes it to the far side.
        var tank=w.Spawn(0,Kind.Tank,bridge.EndA);
        w.Order(tank,"move",-1,bridge.EndB,"Cross",true);Step(w,30*12);
        check(tank.Position.DistanceTo(bridge.EndB)<1.5f,$"bridge: a tank drives across ({tank.Position} for {bridge.EndB})");

        // Fire on it: it falls, the deck becomes water again and a soldier standing on it is lost.
        var soldier=w.Spawn(0,Kind.Infantry,bridge.Deck[bridge.Deck.Length/2]);
        w.Order(soldier,"hold",-1,soldier.Position,"Stand",true);
        var gunner=w.Spawn(0,Kind.Tank,bridge.EndB);w.RefreshVision();
        check(w.AttackBridge(gunner,bridge.Id,out var refused),"bridge: a tank can be ordered to fire on a bridge "+refused);
        Step(w,30*90);
        check(!bridge.Intact&&!w.Terrain(bridge.Deck[0])&&!soldier.Alive,$"bridge: sustained fire brings the bridge down and drops its traffic (hp {bridge.Hp:F0})");
        check(w.FindPath(bridge.EndA,bridge.EndB).Count==0||w.FindPath(bridge.EndA,bridge.EndB).Count>bridge.Deck.Length+20,"bridge: with the bridge gone the short way across is closed");

        ulong hash=w.WorldHash();
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(w.Snapshot())));
        check(restored.WorldHash()==hash&&restored.Bridges.Count==w.Bridges.Count&&!restored.Terrain(bridge.Deck[0]),"bridge: bridges and their state survive save and load");

        // An engineer at either end rebuilds it.
        var engineer=w.Spawn(0,Kind.Engineer,(Vector2)bridge.EndA+new Vector2(.3f,.3f));
        check(w.EngineerCanTarget(0,bridge.Id),"bridge: an engineer may repair a fallen bridge");
        w.Order(engineer,"capture",bridge.Id,bridge.EndA,"Engineer repair",true);Step(w,30*3);
        check(bridge.Intact&&bridge.Hp==bridge.MaxHp&&w.Terrain(bridge.Deck[0])&&!w.Units.Contains(engineer),"bridge: the engineer rebuilds the bridge");

        // Shells landing on the deck damage it too.
        float before=bridge.Hp;
        w.DamageBridgesAt(bridge.Deck[0],.85f,100,1);
        check(bridge.Hp==before-100,"bridge: impacts on the deck damage it");

        int seed=bridged;
        var (log,report)=ReplayRunner.RecordAndVerify("bridge-attack",()=>{var r=Map(seed);Step(r,2);r.Spawn(1,Kind.Tank,r.Bridges[0].EndB);return r;},30*60,(world,tick)=>
        {
            if(tick!=10)return;
            var shooter=world.Units.First(u=>u.Team==1&&u.Kind==Kind.Tank&&u.Position.DistanceTo(world.Bridges[0].EndB)<.5f);
            new BattleCommands(world).Execute(new AttackBridgeCommand(1,shooter.Id,world.Bridges[0].Id),out _);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"bridge: bridge attacks replay exactly: "+report);
    }
}
