// UnitCollection.cs — 提供成员只读且支持值类型枚举的单位视图，元素仍是实时单位。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：UnitCollection。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Collections;
using System.Collections.Generic;

namespace SignalFront;

// Read-only membership with a value-type enumerator for hot rendering and simulation loops.
// Unit values remain live; application queries provide isolated values for UI consumers.
public readonly struct UnitCollection : IReadOnlyList<Unit>
{
    private readonly List<Unit> units;
    internal UnitCollection(List<Unit> units)=>this.units=units;
    public int Count=>units.Count;
    public Unit this[int index]=>units[index];
    public List<Unit>.Enumerator GetEnumerator()=>units.GetEnumerator();
    IEnumerator<Unit> IEnumerable<Unit>.GetEnumerator()=>GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator()=>GetEnumerator();
}
