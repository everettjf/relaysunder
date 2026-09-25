using System.Collections.Generic;

namespace SignalFront;

internal sealed class BattleSelection
{
    public HashSet<int> Units { get; } = new();
    public Dictionary<int,int[]> Groups { get; } = new();
    public void Clear()
    {
        Units.Clear();
        Groups.Clear();
    }
}
