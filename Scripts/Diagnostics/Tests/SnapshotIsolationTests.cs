// SnapshotIsolationTests.cs — 回归验证快照隔离的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SignalFront;

/// <summary>回归验证快照隔离的正常路径与边界条件。</summary>
public static class SnapshotIsolationTests
{
    /// <summary>回归验证快照隔离的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var world=new Simulation { ComputerEnabled=false };
        var carrier=world.Spawn(0,Kind.Lifter,new Vector2(8,8));
        var rider=world.Spawn(0,Kind.Infantry,new Vector2(8,8));
        world.MutableUnits.Remove(rider);
        carrier.Passengers.Add(rider);
        rider.Path.Add(new Vector2(9,9));
        rider.Orders.Add(new QueuedOrder("move",-1,new Vector2(10,10)));
        var factory=world.Spawn(0,Kind.Factory,new Vector2(7,7));
        factory.Queue.Add(new Production(Kind.Tank) { Remaining=7 });
        var snapshot=world.Snapshot();
        string captured=SaveGame.Encode(snapshot);
        carrier.Hp-=10;
        rider.Hp-=5;
        rider.Path.Clear();
        rider.Orders[0].Goal=new Vector2(11,11);
        factory.Queue[0].Remaining=1;
        world.Teams[0].Credits+=500;
        world.Ores[0].Amount-=100;
        check(SaveGame.Encode(snapshot)==captured,"snapshot owns units, cargo, orders, queues, economy and ore independently");

        var first=Simulation.Restore(snapshot);
        var second=Simulation.Restore(snapshot);
        check(SaveGame.Encode(snapshot)==captured,"restore does not mutate its source snapshot or revision");
        check(!ReferenceEquals(first.Get(carrier.Id),second.Get(carrier.Id)),"each restore creates a separate world");
        first.Get(carrier.Id)!.Passengers[0].Hp=1;
        first.Get(factory.Id)!.Queue[0].Remaining=2;
        first.Teams[0].Credits=0;
        first.Ores[0].Amount=0;
        check(second.Get(carrier.Id)!.Passengers[0].Hp==snapshot.Units.Single(u=>u.Id==carrier.Id).Passengers[0].Hp&&
            second.Get(factory.Id)!.Queue[0].Remaining==7&&second.Teams[0].Credits==snapshot.Teams[0].Credits&&
            second.Ores[0].Amount==snapshot.Ores[0].Amount,"restored worlds do not share nested mutable state");
        check(SaveGame.Encode(snapshot)==captured,"restored mutations leave reusable snapshot intact");

        // The DTO must preserve the existing JSON contract, including nested passengers.
        var runtime=JsonSerializer.SerializeToNode(carrier,SaveGame.Options);
        var wire=JsonSerializer.SerializeToNode(UnitSnapshot.Capture(carrier),SaveGame.Options);
        check(JsonNode.DeepEquals(runtime,wire),"unit snapshot preserves the archived wire contract");
        check(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(world.Teams[0],SaveGame.Options),
            JsonSerializer.SerializeToNode(EconomySnapshot.Capture(world.Teams[0]),SaveGame.Options)),"economy snapshot preserves the archived wire contract");

        var live=new Simulation { ComputerEnabled=false };
        for(int tick=0;tick<45;tick++)live.Tick(1f/30);
        var saved=live.Snapshot();
        var direct=Simulation.Restore(saved);
        var serialized=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(saved)));
        for(int tick=0;tick<180;tick++){direct.Tick(1f/30);serialized.Tick(1f/30);}
        check(direct.WorldHash()==serialized.WorldHash(),"direct and serialized restore evolve identically");
    }
}
