using System.Collections.Generic;
namespace SignalFront;
public sealed record Decision(int Id,int Revision,string Action,int Target,string Reason);
public sealed record BrainResult(List<Decision> Decisions,double Seconds,string Error,int PromptTokens=0,int OutputTokens=0,double PromptSeconds=0,double OutputSeconds=0);
