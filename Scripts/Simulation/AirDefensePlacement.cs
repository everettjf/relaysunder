// AirDefensePlacement.cs — 为防空建筑提供候选位置。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：AirDefenseSites。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// 本分文件负责：为防空建筑提供候选位置；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    internal bool LegacyAirDefensePlacement;
    internal IEnumerable<Vector2> AirDefenseSites(int team,IEnumerable<Vector2> sites)
    {
        var core=Base(team);
        var approach=core.Position+(EnemyBase(team).Position-core.Position).Normalized()*5;
        var threats=Units.Where(u=>AreHostile(u.Team,team)&&u.Ready&&u.Airborne&&CanSee(team,u)).ToArray();
        var assets=Units.Where(u=>u.Team==team&&u.Ready&&u.Building&&u.Kind!=Kind.Wall).ToArray();
        float range=new Unit{Kind=Kind.Sentinel}.Range;
        return AirDefenseSiteRanker.Rank(sites,core,approach,threats,assets,
            range,site=>BuildSiteRequirement(team,Kind.Sentinel,site)=="",ClearShot);
    }
}
