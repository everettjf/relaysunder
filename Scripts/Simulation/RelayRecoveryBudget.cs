// RelayRecoveryBudget.cs — 通过保留关键经济设施和回收可选建筑筹措中继恢复预算。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：FundRelayRecovery。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Linq;
namespace SignalFront;
// 本分文件负责：通过保留关键经济设施和回收可选建筑筹措中继恢复预算；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    internal bool FundRelayRecovery(int team=1)
    {
        if(Finished||ReservedMobileCount(team)>=ArmyCap||!NeedsRelayMiningRecovery(team)||Teams[team].Credits>=Content.Get(Kind.Infantry).Cost)return false;
        var barracks=Units.FirstOrDefault(u=>u.Team==team&&u.Ready&&u.Kind==Kind.Barracks&&u.Queue.Count<5);
        if(barracks==null||Units.Any(u=>u.Team==team&&u.Alive&&
            ((u.Kind is Kind.Infantry or Kind.Rocket)&&u.Hp>=u.MaxHp*(u.Action=="retreat"?System.Math.Max(.6f,u.RetreatThreshold):u.RetreatThreshold)||
             u.Queue.Any(q=>q.Kind is Kind.Infantry or Kind.Rocket))))return false;
        // Keep economy, power, barracks and threatened defenses. Replacing a
        // specialist facility is preferable to waiting forever without income.
        var threats=Units.Where(u=>AreHostile(u.Team,team)&&u.Ready&&u.Armed&&CanSee(team,u)).ToArray();
        var sale=Units.Where(u=>u.Team==team&&u.Ready&&u.Kind is Kind.Sentinel or Kind.Aegis or Kind.PhotonArray or Kind.Turret or Kind.DroneBay or Kind.Factory)
            .Where(u=>!threats.Any(t=>t.Position.DistanceTo(u.Position)<=t.Range+2))
            .Where(u=>SalvageValue(u)+Teams[team].Credits>=Content.Get(Kind.Infantry).Cost)
            .OrderBy(u=>u.Kind is Kind.Factory or Kind.DroneBay?1:0).ThenBy(u=>SalvageValue(u)).ThenBy(u=>u.Id).FirstOrDefault();
        if(sale==null)return false;
        if(!SellBuilding(sale,out _))return false;
        return Enqueue(team,Kind.Infantry,barracks.Id,out _);
    }
}
