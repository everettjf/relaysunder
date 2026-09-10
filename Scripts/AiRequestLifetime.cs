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
public partial class Main
{
    private CancellationTokenSource? requestCancellation;
    private Dictionary<int,int> requestRevisions=new();
    private bool obsoleteRequestCancelled;
    private void ResetTrackedRequest()
    {
        requestCancellation?.Cancel();requestCancellation?.Dispose();requestCancellation=null;
        requestRevisions.Clear();obsoleteRequestCancelled=false;
    }
    private CancellationToken BeginTrackedRequest(Unit[] units)
    {
        ResetTrackedRequest();
        requestCancellation=CancellationTokenSource.CreateLinkedTokenSource(session.Token);
        requestRevisions=units.ToDictionary(u=>u.Id,u=>u.Revision);obsoleteRequestCancelled=false;
        return requestCancellation.Token;
    }
    private void CancelObsoleteRequest()
    {
        // Main thread only: no background access to the mutable simulation.
        if(pending is { IsCompleted:false }&&!obsoleteRequestCancelled&&AiRequestValidity.AllObsolete(sim,requestRevisions))
        {obsoleteRequestCancelled=true;requestCancellation?.Cancel();}
    }
}
