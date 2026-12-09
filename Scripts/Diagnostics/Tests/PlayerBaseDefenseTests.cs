// PlayerBaseDefenseTests.cs — 回归验证：维护玩家本地基地防御反应。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：维护玩家本地基地防御反应。</summary>
internal static class PlayerBaseDefenseTests
{
    /// <summary>回归验证：维护玩家本地基地防御反应；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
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
        // Take a snapshot between periodic scans, then change visible contact in the restored world.
        // A restored guard must keep the current order until the same next scan as the live guard.
        var resumed=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(s.Snapshot())));
        resumed.Time+=.1f;resumed.Get(enemy.Id)!.Position=new(22,2);resumed.RefreshVision();resumed.TickHybridAi();
        check(resumed.Get(guard.Id)!.Target==enemy.Id,"player defense: mid-period snapshot preserves the next scan");
        resumed.Time+=.5f;resumed.TickHybridAi();
        check(resumed.Get(guard.Id)!.Target==-1,"player defense: restored guard releases lost contact at the next scan");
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
