// ShellEvasion.cs — 为单位选择避开来袭炮弹的局部移动。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TryEvadeShell。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：为单位选择避开来袭炮弹的局部移动；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private bool TryEvadeShell(Unit unit)
    {
#if DIAGNOSTICS
        long started=StepMeasured==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        try{return TryEvadeShellCore(unit);}
        finally{MeasureStepPhase("hybridShellEvasion",ref started);}
#else
        return TryEvadeShellCore(unit);
#endif
    }
    // Every unit asks this every tick, and almost always no shell is about to land on it. The test runs as a
    // plain loop so that common case allocates nothing; the closures, threat array and destination query
    // below are only built once a hostile, visible shell is landing within .85 of the unit.
    private bool TryEvadeShellCore(Unit unit)
    {
        if(Shells.Count==0||unit.AiLevel==0||unit.Airborne)return false;
        bool landing=false;
        foreach(var s in Shells)
            if(AreHostile(s.Team,unit.Team)&&s.Impact>Time&&IsVisible(unit.Team,s.To)&&unit.Position.DistanceTo(s.To)<=.85f){landing=true;break;}
        return landing&&EvadeLandingShell(unit);
    }
    private bool EvadeLandingShell(Unit unit)
    {
        var threats=Shells.Where(s=>AreHostile(s.Team,unit.Team)&&s.Impact>Time&&IsVisible(unit.Team,s.To)).ToArray();
        if(RuleRetreatInProgress(unit))return true;
        var destinations=from x in Enumerable.Range(-2,5)
                         from y in Enumerable.Range(-2,5)
                         let point=Cell(unit.Position)+new Vector2I(x,y)
                         where CanMoveTo(unit,point)&&threats.All(s=>((Vector2)point).DistanceTo(s.To)>1.1f)
                         orderby ((Vector2)point).DistanceSquaredTo(unit.Position),point.X,point.Y
                         select (Vector2)point;
        foreach(var destination in destinations)
        {
            if(FindPath(unit.Position,destination,unit.Seaborne).Count==0)continue;
            bool resume=IsComputer(unit.Team)&&unit.Source=="Rules"&&unit.Action=="advance";
            RuleOrder(unit,"retreat",destination,"Emergency: evade incoming artillery");
            unit.ResumeGroundAdvance=resume;return true;
        }
        return false;
    }
    // Allocation-free: is a live, visible hostile shell landing strictly within `radius` of the unit? Same
    // predicate, order and short-circuit as the Shells.Any lambdas it replaces in the per-unit rules, which
    // allocated a closure on every call.
    private bool HostileShellWithin(Unit unit,float radius)
    {
        foreach(var s in Shells)
            if(AreHostile(s.Team,unit.Team)&&s.Impact>Time&&IsVisible(unit.Team,s.To)&&unit.Position.DistanceTo(s.To)<radius)return true;
        return false;
    }
}
