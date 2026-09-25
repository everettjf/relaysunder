using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class PlayerBaseDefenseTests
{
    internal static void Run(Action<bool,string> check)
    {
        var s=new Simulation(expandedMap:false){ComputerEnabled=false,Time=200};s.Rocks.Clear();s.MutableUnits.RemoveAll(u=>!u.Building);
        var guard=s.Spawn(0,Kind.Tank,new(2,15));guard.Source="Rally";guard.Action="move";
        var basic=s.Spawn(0,Kind.Tank,new(2,14));basic.AiLevel=0;
        var manual=s.Spawn(0,Kind.Tank,new(3,14));s.Order(manual,"hold",-1,manual.Position,"Player hold",true);
        var model=s.Spawn(0,Kind.Tank,new(4,14));s.Order(model,"hold",-1,model.Position,"Model sector guard");
        var enemy=s.Spawn(1,Kind.Tank,new(6,10));s.RefreshVision();int revision=guard.Revision;
        s.TickHybridAi();
        check(guard.Action=="attack"&&guard.Source=="Rules"&&guard.Target==enemy.Id,"player defense: idle tactical rally unit responds to visible core raid");
        check(basic.Action=="hold"&&manual.Source=="Player"&&model.Source=="Ollama","player defense: basic level, player hold and model task retain control");
        check(!s.Apply(guard.Id,revision,"hold",-1,"stale reply",true),"player defense: stale model result cannot erase local response");
        var start=guard.Position;
        // Allow the actual grid route at tank speed, rather than assuming a
        // straight-line approach reaches firing range in four seconds.
        for(int i=0;i<360&&enemy.Hp==enemy.MaxHp;i++){s.TickHybridAi();s.Tick(1f/30);}
        GD.Print($"PLAYER_DEFENSE_ENGAGEMENT start={start} position={guard.Position} action={guard.Action} path={guard.Path.Count} enemyHp={enemy.Hp}");
        check(guard.Position.DistanceTo(start)>.5f&&enemy.Hp<enemy.MaxHp,"player defense: actual movement and fire engage the raider");
        enemy.Position=new(22,2);s.RefreshVision();s.Time+=.6f;s.TickHybridAi();
        check(guard.Action=="hold"&&guard.Target==-1&&guard.Path.Count==0,"player defense: losing visible base contact stops pursuit");
    }
}
