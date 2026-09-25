// JevContracts.cs — 定义 Jev 选择请求响应和客户端接口。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：JevChoice、JevReply、AgentProvider、IJevClient。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
/// <summary>Jev 返回的单通道选择，包含候选 ID、置信度和概率分布。</summary>
public sealed record JevChoice(string Channel,string Id,double Confidence,Dictionary<string,double> Probabilities);
/// <summary>Jev 服务返回的选择结果。</summary>
public sealed record JevReply(string Model,JevChoice[] Choices,int Tokens,double Milliseconds,string Error);
/// <summary>外部代理服务的供应商分类。</summary>
public enum AgentProvider { Jev, Laya }
/// <summary>可取消的外部选择接口，应用层不依赖具体 HTTP 实现。</summary>
public interface IJevClient : IDisposable
{
    Task<JevReply> Choose(AgentDecision packet,CancellationToken cancellation);
}
