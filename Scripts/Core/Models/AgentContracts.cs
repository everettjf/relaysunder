// AgentContracts.cs — 定义外部代理候选、提交、回执与事件的数据契约。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：AgentCandidate、AgentDecision、AgentSubmission、AgentActionResult。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

namespace SignalFront;
/// <summary>服务端提供的有限合法候选；客户端通过候选标识选择动作。</summary>
public sealed record AgentCandidate(string Id,string Channel,string Label,string Action,Kind Kind,int Producer,int Target,float X,float Y,int[] Units,int[] Revisions);
/// <summary>发给代理的观察包，包含快照标识、tick 与当前合法候选。</summary>
public sealed record AgentDecision(string Snapshot,int Tick,object Observation,AgentCandidate[] Candidates);
/// <summary>代理向当前会话提交的决策数据。</summary>
public sealed record AgentSubmission(string RequestId,string Snapshot,string[] Choices);
/// <summary>一次代理动作的接受或拒绝结果。</summary>
public sealed record AgentActionResult(string Candidate,bool Applied,string Reason);
/// <summary>代理提交后的回执，用于关联实际处理结果。</summary>
public sealed record AgentReceipt(string RequestId,int Tick,AgentActionResult[] Results);
/// <summary>会话提供给外部代理的事件数据。</summary>
public sealed record AgentEvent(long Id,int Tick,string Action,bool Applied,string Detail);
