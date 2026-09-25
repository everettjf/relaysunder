// ComputerMedicalSupport.cs — 为受损军队安排付费医疗补充，避免被可选科技预算阻塞。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：RecruitRecoveryMedic。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Linq;
namespace SignalFront;
// 本分文件负责：为受损军队安排付费医疗补充，避免被可选科技预算阻塞；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    // Recovery of the existing army precedes optional technology saving. This uses
    // the ordinary paid production queue; no healing or resources are granted here.
    internal bool RecruitRecoveryMedic(int team,int armyLimit,int queueDepth)
    {
        if(CountWithQueues(team,Kind.Medic)>0||ReservedMobileCount(team)>=armyLimit)return false;
        var home=Base(team).Position;
        var patients=Units.Where(u=>u.Team==team&&u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne&&u.Armed&&
            u.Hp<u.MaxHp*.6f&&u.Position.DistanceSquaredTo(home)<=81).ToArray();
        if(patients.Length<3||Teams[team].Credits<Content.Get(Kind.Medic).Cost+90)return false;
        var factory=Units.FirstOrDefault(u=>u.Team==team&&u.Ready&&u.Kind==Kind.Factory&&u.Queue.Count<queueDepth);
        return factory!=null&&Enqueue(team,Kind.Medic,factory.Id,out _);
    }
}
