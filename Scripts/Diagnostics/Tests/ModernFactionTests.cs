// ModernFactionTests.cs — 回归验证现代阵营的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;
/// <summary>回归验证现代阵营的正常路径与边界条件。</summary>
public static class ModernFactionTests
{
    /// <summary>回归验证现代阵营的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        check((int)Faction.Legacy==0&&(int)Faction.Bastion==1&&(int)Faction.Veil==2,"saved faction IDs remain stable");
        foreach(var faction in Enum.GetValues<Faction>())foreach(var kind in Enum.GetValues<Kind>())
        {
            var variant=FactionRoster.Get(faction,kind);
            check(variant.Roles!=UnitRole.None&&variant.Health>0&&variant.Range>=variant.MinRange&&
                ReferenceEquals(variant,FactionRoster.Get(faction,kind)),"roster covers each stable unit with valid cached capabilities");
        }
        check(!FactionRoster.Get(Faction.Veil,Kind.StormConduit).Available&&FactionRoster.Get(Faction.Bastion,Kind.StormConduit).Available&&
            FactionRoster.Get(Faction.Legacy,Kind.StormConduit).Available,"roster preserves exclusive technology and legacy scenarios");
        foreach(var faction in Factions.Playable)
            check(Factions.FromChoice(Factions.ChoiceOf(faction))==faction&&Factions.DefaultOpponent(faction)!=Faction.Legacy,
                "playable faction selection roundtrips and chooses a playable opponent");
        var sim=new Simulation(2,Faction.Bastion,Faction.Veil,expandedMap:false){ComputerEnabled=false};
        foreach(var kind in new[]{Kind.Tidebreaker,Kind.Atlas})
        {
            var a=sim.Spawn(0,kind,kind==Kind.Tidebreaker?new(6,3):new(6,9));
            var b=sim.Spawn(1,kind,kind==Kind.Tidebreaker?new(16,3):new(16,9));
            check(Math.Abs(a.MaxHp-Content.Get(kind).Health*1.15f)<.01f&&a.Hp==a.MaxHp&&b.MaxHp==Content.Get(kind).Health,$"{kind} Bastion armor applies at spawn without granting Veil extra health");
            check(Math.Abs(b.Speed-a.Speed*1.15f)<.001f,$"{kind} Veil retains distinct mobility advantage");
        }
        var air=sim.Spawn(0,Kind.Kestrel,new(5,5));
        check(air.MaxHp==Content.Get(Kind.Kestrel).Health,"Bastion surface armor does not silently buff aircraft");
        var saved=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        foreach(var u in sim.Units)
            check(saved.Get(u.Id)!.MaxHp==u.MaxHp&&saved.Get(u.Id)!.Hp==u.Hp&&saved.Get(u.Id)!.Speed==u.Speed,"faction attributes survive modern-unit save round trip");
    }
}
