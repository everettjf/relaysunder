// ModelDecision.cs — 定义模型战术动作与批次返回值。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：Decision、BrainResult。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Collections.Generic;
namespace SignalFront;
/// <summary>携带单位身份、版本和动作的模型战术决策值。</summary>
public sealed record Decision(int Id,int Revision,string Action,int Target,string Reason);
/// <summary>一批模型决策及其运行反馈，供游戏线程一次性领取。</summary>
public sealed record BrainResult(List<Decision> Decisions,double Seconds,string Error,int PromptTokens=0,int OutputTokens=0,double PromptSeconds=0,double OutputSeconds=0);
