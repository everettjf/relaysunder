// AirDefenseSiteRanker.cs — 对防空候选位置按防护价值排序。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：Rank。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

/// <summary>对防空候选位置按防护价值排序。</summary>
internal static class AirDefenseSiteRanker
{
    /// <summary>先过滤合法位置，再依次优先保护核心、接近方向、可见威胁和已有资产；排序优先级属于规划行为。</summary>
    public static IEnumerable<Vector2> Rank(IEnumerable<Vector2> sites,Unit core,Vector2 approach,
        IReadOnlyList<Unit> threats,IReadOnlyList<Unit> assets,float range,
        Func<Vector2,bool> validSite,Func<Vector2,Vector2,bool> clearShot)
    {
        bool Covers(Vector2 site,Vector2 target)=>
            site.DistanceSquaredTo(target)<=range*range&&clearShot(site,target);
        return sites.Where(validSite)
            .Select(site=>new
            {
                Position=site,
                Core=Covers(site,core.Position),
                Approach=Covers(site,approach),
                Threats=threats.Count(target=>Covers(site,target.Position)),
                Assets=assets.Count(target=>Covers(site,target.Position))
            })
            .OrderByDescending(site=>site.Core)
            .ThenByDescending(site=>site.Approach)
            .ThenByDescending(site=>site.Threats)
            .ThenByDescending(site=>site.Assets)
            .ThenBy(site=>site.Position.DistanceSquaredTo(core.Position))
            .ThenBy(site=>site.Position.X)
            .ThenBy(site=>site.Position.Y)
            .Select(site=>site.Position);
    }
}
