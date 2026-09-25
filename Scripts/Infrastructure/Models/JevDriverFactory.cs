// JevDriverFactory.cs — 在组合边界连接抽象 Jev 驱动与具体 HTTP 客户端。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：JevDriverFactory。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Net.Http;
namespace SignalFront;

// Composition adapter for the concrete HTTP transport. The driver only consumes IJevClient.
public static class JevDriverFactory
{
    public static JevDriver Create(AgentSession session,string key,Func<double>? clock=null,HttpMessageHandler? handler=null,double intervalSeconds=1,AgentProvider provider=AgentProvider.Jev)
        =>new(session,new JevClient(key,handler,provider),clock,intervalSeconds,provider);
}
