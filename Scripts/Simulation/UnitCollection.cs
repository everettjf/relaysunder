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
