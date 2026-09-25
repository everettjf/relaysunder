using System;
using System.Net.Http;
namespace SignalFront;

// Composition adapter for the concrete HTTP transport. The driver only consumes IJevClient.
public static class JevDriverFactory
{
    public static JevDriver Create(AgentSession session,string key,Func<double>? clock=null,HttpMessageHandler? handler=null,double intervalSeconds=1,AgentProvider provider=AgentProvider.Jev)
        =>new(session,new JevClient(key,handler,provider),clock,intervalSeconds,provider);
}
