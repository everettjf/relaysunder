// CellSet.cs — 带版本号的格子集合：Simulation.Rocks 的容器，每次成员变化递增版本，使依赖岩石布局的缓存能精确失效。
// 学习顺序：Scripts/Core/Maps.cs → 当前契约 → Scripts/Simulation/Vision.cs（视线缓存）→ Scripts/Simulation.cs（Rocks）。
// 使用方式：成员语义与 HashSet<Vector2I> 一致（Add/Remove/Clear/UnionWith/ExceptWith/SetEquals、枚举顺序同底层集合）；读取 Version 判断自上次以来是否有任何变化。
// 阅读入口：CellSet、Version。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections;
using System.Collections.Generic;

namespace SignalFront;

// A hash set of cells that counts its own mutations. Rock cover is map data that a few events edit (a demolished
// office clears its footprint, a restored save replaces the set), and the vision pass caches line-of-sight
// results against it: the version is what lets that cache be exact rather than guessed. Enumeration is the
// backing set's, so a saved game lists rocks in the same order it always did.
public sealed class CellSet : IReadOnlyCollection<Vector2I>
{
    private readonly HashSet<Vector2I> cells=new();
    // Incremented by every call that changes membership; unchanged by no-op adds and removes.
    public int Version{get;private set;}
    public int Count=>cells.Count;
    public bool Contains(Vector2I cell)=>cells.Contains(cell);
    public bool Add(Vector2I cell){if(!cells.Add(cell))return false;Version++;return true;}
    public bool Remove(Vector2I cell){if(!cells.Remove(cell))return false;Version++;return true;}
    public void Clear(){if(cells.Count==0)return;cells.Clear();Version++;}
    public void UnionWith(IEnumerable<Vector2I> other){foreach(var cell in other)Add(cell);}
    public void ExceptWith(IEnumerable<Vector2I> other){foreach(var cell in other)Remove(cell);}
    public bool SetEquals(IEnumerable<Vector2I> other)=>cells.SetEquals(other);
    public HashSet<Vector2I>.Enumerator GetEnumerator()=>cells.GetEnumerator();
    IEnumerator<Vector2I> IEnumerable<Vector2I>.GetEnumerator()=>GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator()=>GetEnumerator();
}
