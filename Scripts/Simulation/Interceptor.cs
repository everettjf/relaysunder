// Interceptor.cs — 为拦截机维护本地常驻任务。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickInterceptorStandingOrder。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：为拦截机维护本地常驻任务；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private void TickInterceptorStandingOrder(Unit unit,bool critical)
    {
        if(unit.Kind!=Kind.Kestrel||critical)return;
        bool intercept=unit.Source=="Rules"&&unit.Action=="attack";
        bool idle=unit.Action=="hold"&&unit.Source is "Pending" or "Rules";
        bool rallied=unit.Source=="Rally"&&unit.Action=="move"&&unit.Path.Count==0;
        if(!intercept&&!idle&&!rallied)return;
        var current=Get(unit.Target);
        if(intercept&&current!=null&&AreHostile(current.Team,unit.Team)&&current.Airborne&&CanSee(unit.Team,current)&&unit.Position.DistanceTo(current.Position)<=6)return;
        InterceptVisibleAircraft(unit,intercept,rallied);
    }
    // Split from the per-tick checks above so they allocate nothing: the query's lambdas capture the unit, and
    // C# allocates that capture on entry to the method that declares it.
    private void InterceptVisibleAircraft(Unit unit,bool intercept,bool rallied)
    {
        var target=Units.Where(enemy=>enemy.Ready&&AreHostile(enemy.Team,unit.Team)&&enemy.Airborne&&CanSee(unit.Team,enemy)&&unit.Position.DistanceTo(enemy.Position)<=6)
            .OrderByDescending(enemy=>enemy.Kind==Kind.Hornet).ThenBy(enemy=>unit.Position.DistanceSquaredTo(enemy.Position)).ThenBy(enemy=>enemy.Id).FirstOrDefault();
        if(target!=null)
        {
            Order(unit,"attack",target.Id,target.Position,"Intercept visible hostile aircraft");unit.Source="Rules";
        }
        else if(intercept||rallied)RuleOrder(unit,"hold",unit.Position,"Air patrol: holding current sector");
    }
}
