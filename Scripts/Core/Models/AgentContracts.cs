namespace SignalFront;
public sealed record AgentCandidate(string Id,string Channel,string Label,string Action,Kind Kind,int Producer,int Target,float X,float Y,int[] Units,int[] Revisions);
public sealed record AgentDecision(string Snapshot,int Tick,object Observation,AgentCandidate[] Candidates);
public sealed record AgentSubmission(string RequestId,string Snapshot,string[] Choices);
public sealed record AgentActionResult(string Candidate,bool Applied,string Reason);
public sealed record AgentReceipt(string RequestId,int Tick,AgentActionResult[] Results);
public sealed record AgentEvent(long Id,int Tick,string Action,bool Applied,string Detail);
