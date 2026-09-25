using Godot;

namespace SignalFront;

// One external input, stamped with the tick it arrived on and enough information to replay it.
public sealed record ReplayEntry(int Tick,int UnitId,string Action,int Target,float GoalX,float GoalY,string Reason,bool Queued)
{
    public int Owner {get;init;}=-1;
    public bool ModelOrder {get;init;}
    public int Revision {get;init;}=-1;
    public ParticipantStrategy? Strategy {get;init;}
    public ParticipantModelUsage? Usage {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int[]? PassengerIds {get;init;}
}
