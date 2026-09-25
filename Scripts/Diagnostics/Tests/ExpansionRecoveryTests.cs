// ExpansionRecoveryTests.cs — 回归验证：通过正常建造与实际回收款恢复失去收入的扩张经济。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Fixture、Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：通过正常建造与实际回收款恢复失去收入的扩张经济。</summary>
internal static class ExpansionRecoveryTests
{
    internal static Simulation Fixture()
    {
        var sim=new Simulation(1){Time=400,RelayOwner=1};sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();
        foreach(var ore in sim.Ores)ore.Amount=0;sim.Ores[3].Amount=8000;
        sim.Spawn(1,Kind.PowerPlant,new(37,18));sim.Spawn(1,Kind.Refinery,new(39,21));
        sim.Spawn(1,Kind.Factory,new(37,15));sim.Spawn(1,Kind.Barracks,new(40,15));
        var miner=sim.Spawn(1,Kind.Harvester,new(40,22));
        sim.Order(miner,"harvest",sim.Ores[1].Id,sim.Ores[1].Position,"Existing mining cycle");miner.Source="Economy";
        sim.Teams[1].Credits=0;sim.RefreshVision();return sim;
    }
    /// <summary>回归验证：通过正常建造与实际回收款恢复失去收入的扩张经济；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        var sim=Fixture();
        var initial=sim.Units.Where(u=>u.Team==1&&u.Building).ToDictionary(u=>u.Id,u=>sim.SalvageValue(u));
        sim.Tick(.1f);
        int refund=sim.Units.Where(u=>!u.Alive&&initial.ContainsKey(u.Id)).Sum(u=>initial[u.Id]);
        check(sim.Teams[1].Earned==0&&sim.Teams[1].Spent==Content.Get(Kind.Refinery).Cost&&sim.Teams[1].Credits==refund-sim.Teams[1].Spent,
            "expansion recovery: construction is paid entirely by actual salvage refunds");
        sim=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        for(int i=0;i<150;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(sim.Units.Count(u=>u.Team==1&&u.Alive&&u.Kind==Kind.Refinery)==1&&sim.Teams[1].Spent==300,
            "expansion recovery: saved construction resumes without duplicate rebuilding or repeated liquidation");
        for(int i=0;i<2250;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        GD.Print($"EXPANSION_RECOVERY earned={sim.Teams[1].Earned} credits={sim.Teams[1].Credits} refineries="+
            string.Join(";",sim.Units.Where(u=>u.Team==1&&u.Alive&&u.Kind==Kind.Refinery).Select(u=>u.Position)));
        check(sim.Teams[1].Earned>=320&&sim.Units.Any(u=>u.Team==1&&u.Kind==Kind.Refinery&&u.Ready&&u.Position.DistanceTo(sim.Ores[3].Position)<5),
            "expansion recovery: zero-credit depleted home rebuilds a working forward economy using real salvage");
        for(int i=0;i<3000&&!sim.Finished;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        GD.Print($"EXPANSION_TECH time={sim.Time} factory={sim.Has(1,Kind.Factory)} earned={sim.Teams[1].Earned}");
        check(sim.Has(1,Kind.Factory),"expansion recovery: income recovery also restores operational vehicle production");

        void Preserved(Simulation world,string condition)
        {
            var structures=world.Units.Where(u=>u.Team==1&&u.Building).ToArray();
            world.Tick(.1f);
            check(structures.All(u=>u.Alive)&&world.Teams[1].Spent==0,
                "expansion recovery: no liquidation "+condition);
        }
        var rights=Fixture();rights.RelayOwner=-1;rights.Tick(.1f);
        check(!rights.Units.Any(u=>u.Team==1&&u.Kind==Kind.Refinery&&u.Construction>0)&&
            rights.Units.Any(u=>u.Team==1&&u.Kind==Kind.Barracks&&u.Queue.Any(q=>q.Kind==Kind.Infantry)),
            "expansion recovery: missing rights funds a capturer instead of illegal forward construction");
        var unknown=Fixture();unknown.RelayOwner=-1;Array.Clear(unknown.Explored);Preserved(unknown,"for an unscouted remote field");
        var poor=Fixture();poor.MutableUnits.RemoveAll(u=>u.Kind is Kind.Factory or Kind.Barracks);Preserved(poor,"when refunds cannot fund a working replacement");
        var restricted=Fixture();restricted.Units.Single(u=>u.Kind==Kind.Harvester).HarvestRadius=1;Preserved(restricted,"when worker settings cannot service the planned field");
        var productive=Fixture();productive.Ores[1].Amount=8000;productive.RefreshVision();Preserved(productive,"while the existing mining area still has ore");
        var cargo=Fixture();cargo.Units.Single(u=>u.Kind==Kind.Harvester).Cargo=80;Preserved(cargo,"while a worker is carrying income home");
        var threatened=Fixture();threatened.Spawn(0,Kind.Atlas,new(26,15));threatened.RefreshVision();Preserved(threatened,"inside an observed hostile firing sector");
        var sealedField=Fixture();
        foreach(var d in new[]{Vector2I.Left,Vector2I.Right,Vector2I.Up,Vector2I.Down})sealedField.Rocks.Add(Simulation.Cell(sealedField.Ores[3].Position)+d);
        Preserved(sealedField,"when the known field is unreachable");
    }
}
