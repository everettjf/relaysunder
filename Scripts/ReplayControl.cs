namespace SignalFront;
public sealed partial class Simulation
{
    public void ReturnToAutonomy(Unit unit,string reason)
    {
        if(Recording&&Participants!=null)
            Replay.Add(new(TickIndex,unit.Id,"release-control",-1,0,0,reason,false){Owner=unit.Team});
        unit.Revision++;unit.LockUntil=0;unit.Orders.Clear();unit.Source="Pending";unit.Reason=reason;
    }
}
