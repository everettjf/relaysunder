// FactionTechnology.cs — 按阵营能力规划电脑科技与超级武器设施。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ComputerPlan、PlannedFactionSuperweapon。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
namespace SignalFront;
/// <summary>电脑超级武器建设规划的值表示。</summary>
public readonly record struct SuperweaponPlan(Kind Kind,float EarliestTime);
/// <summary>按阵营能力规划电脑科技与超级武器设施。</summary>
public static class FactionTechnology
{
    private static readonly SuperweaponPlan[] bastion={new(Kind.StormConduit,420),new(Kind.FieldEmitter,480)};
    private static readonly SuperweaponPlan[] veil={new(Kind.MissileSilo,420),new(Kind.ChronoChamber,480)};
    private static readonly SuperweaponPlan[] resonance={new(Kind.SignalSpire,420)};
    public static ReadOnlySpan<SuperweaponPlan> ComputerPlan(Faction faction)=>faction switch
    {
        Faction.Bastion=>bastion,
        Faction.Resonance=>resonance,
        Faction.Veil or Faction.Legacy=>veil,
        _=>ReadOnlySpan<SuperweaponPlan>.Empty
    };
}
// 本分文件负责：按阵营能力规划电脑科技与超级武器设施；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    internal Kind? PlannedFactionSuperweapon(int team)
    {
        if(CountWithQueues(team,Kind.Harvester)<2)return null;
        foreach(var plan in FactionTechnology.ComputerPlan(Teams[team].Faction))
        {
            var variant=FactionRoster.Get(Teams[team].Faction,plan.Kind);
            if(Time<=plan.EarliestTime||!variant.Available||Teams[team].Credits<variant.Economy.Cost+400||
                Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==plan.Kind))continue;
            return plan.Kind;
        }
        return null;
    }
}
