using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
public sealed record JevChoice(string Channel,string Id,double Confidence,Dictionary<string,double> Probabilities);
public sealed record JevReply(string Model,JevChoice[] Choices,int Tokens,double Milliseconds,string Error);
public enum AgentProvider { Jev, Laya }
public interface IJevClient : IDisposable
{
    Task<JevReply> Choose(AgentDecision packet,CancellationToken cancellation);
}
