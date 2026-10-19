// UnitCollection.cs — 持有实时单位名册（列表加 ID 索引）并提供成员只读、支持值类型枚举的单位视图，元素仍是实时单位。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/StructureFootprints.cs → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；名册的每次增删都经过 UnitRoster，Simulation.Get 才能 O(1) 查找并让结构格快照失效。修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：UnitRoster、UnitCollection。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections;
using System.Collections.Generic;

namespace SignalFront;

// The live unit list and its id index, owned by Simulation and mutated only through this type.
// Game thread only. List order is the simulation's traversal order and part of the replay contract,
// so every operation keeps the exact order List<Unit> had. The index makes Simulation.Get a dictionary
// lookup instead of a scan over every unit: TickUnit resolves its target once per unit per tick, which
// at a six-way match's 384 units was 147k predicate calls a tick. Ids are expected to be unique; should a
// duplicate ever be added, the index keeps the first occurrence in list order, which is what the
// FirstOrDefault scan it replaces returned. Version counts every mutation so a snapshot built from the
// roster (the structure-cell set) can tell that membership changed without comparing contents.
internal sealed class UnitRoster : ICollection<Unit>
{
    private readonly List<Unit> units=new();
    private readonly Dictionary<int,Unit> byId=new();
    public int Version{get;private set;}
    // Backing list for the read-only view; never mutate it directly.
    internal List<Unit> Items=>units;
    public int Count=>units.Count;
    public bool IsReadOnly=>false;
    public Unit this[int index]=>units[index];
    public Unit? Find(int id)=>byId.TryGetValue(id,out var unit)?unit:null;
    public void Add(Unit unit){units.Add(unit);byId.TryAdd(unit.Id,unit);Version++;}
    public void AddRange(IEnumerable<Unit> range){foreach(var unit in range)Add(unit);}
    public bool Remove(Unit unit)
    {
        int index=units.IndexOf(unit);
        if(index<0)return false;
        units.RemoveAt(index);
        Unindex(unit);
        Version++;
        return true;
    }
    public int RemoveAll(Predicate<Unit> match)
    {
        int removed=units.RemoveAll(match);
        if(removed>0){Reindex();Version++;}
        return removed;
    }
    public void Clear(){units.Clear();byId.Clear();Version++;}
    public bool Contains(Unit unit)=>units.Contains(unit);
    public void CopyTo(Unit[] array,int arrayIndex)=>units.CopyTo(array,arrayIndex);
    public List<Unit>.Enumerator GetEnumerator()=>units.GetEnumerator();
    IEnumerator<Unit> IEnumerable<Unit>.GetEnumerator()=>GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator()=>GetEnumerator();
    // Removal is rare (transport boarding, office entry, an engineer consumed), so the duplicate-id rescan
    // it needs to keep first-occurrence semantics is paid only there.
    private void Unindex(Unit unit)
    {
        if(!byId.TryGetValue(unit.Id,out var indexed)||!ReferenceEquals(indexed,unit))return;
        byId.Remove(unit.Id);
        foreach(var other in units)if(other.Id==unit.Id){byId.Add(unit.Id,other);break;}
    }
    private void Reindex()
    {
        byId.Clear();
        foreach(var unit in units)byId.TryAdd(unit.Id,unit);
    }
}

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
