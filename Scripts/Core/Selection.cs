// Selection.cs — 按可见锚点距离及绘制顺序解决点击选择。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：Pick。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

/// <summary>按可见锚点距离及绘制顺序解决点击选择。</summary>
public static class Selection
{
    // A click chooses one closest visible anchor. Ties follow the visual stack.
    public static Unit? Pick(IEnumerable<Unit> units,Vector2 point,Func<Unit,Vector2> screen,float zoom=1)
        =>units.Where(u=>u.Alive&&screen(u).DistanceSquaredTo(point)<(u.Building?900:484)*zoom*zoom)
            .OrderBy(u=>screen(u).DistanceSquaredTo(point))
            .ThenByDescending(u=>u.Airborne)
            .ThenByDescending(u=>u.Position.X+u.Position.Y)
            .ThenByDescending(u=>u.Id).FirstOrDefault();
}
