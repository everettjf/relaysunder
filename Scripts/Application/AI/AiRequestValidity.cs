using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace SignalFront;

public static class AiRequestValidity
{
    public static bool AllObsolete(Simulation sim,IReadOnlyDictionary<int,int> revisions)=>
        revisions.Count>0&&revisions.All(pair=>sim.Get(pair.Key) is not { } unit||unit.Revision!=pair.Value||sim.Time<unit.LockUntil);
}
