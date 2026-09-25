// TacticsRequestOptions.cs — 校验战术协议选项组合，并封装不持有实时世界的待发送请求。
// 学习顺序：Scripts/Application/AI/TacticsRequestOptions.cs → TacticsRequestBuilder.cs → ParticipantModelRuntime.cs。
// 使用方式：在游戏线程捕获和应用状态；只把请求数据交给异步传输，结果须再次校验版本与所属方。
// 阅读入口：FromArguments、Validate。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
/// <summary>校验战术协议选项组合，并封装不持有实时世界的待发送请求。</summary>
public sealed record TacticsRequestOptions
{
    public bool Compact { get; init; } = true;
    public bool CompactWorld { get; init; } = true;
    public bool IncludeReason { get; init; } = true;
    public bool LeanFacts { get; init; }
    public bool KeyedOutput { get; init; }
    public bool PackedAir { get; init; }
    public bool PackedGround { get; init; }
    public bool SharedFacts { get; init; }
    public bool SupportFacts { get; init; }
    public bool SupportRolePrompt { get; init; }
    public bool SupportTaskFacts { get; init; }

    public static TacticsRequestOptions FromArguments(IEnumerable<string> arguments)
    {
        var flags = arguments.ToHashSet();
        return new()
        {
            SupportFacts = flags.Contains("--support-facts"),
            SupportRolePrompt = flags.Contains("--support-role-prompt"),
            SupportTaskFacts = flags.Contains("--support-task-facts") || flags.Contains("--support-cohorts")
        };
    }

    /// <summary>拒绝空批次、跨队批次及互相冲突的紧凑协议配置，避免发送无法可靠解码的请求。</summary>
    public void Validate(IReadOnlyList<Unit> batch)
    {
        if (batch.Count == 0 || batch.Any(u => u.Team != batch[0].Team))
            throw new ArgumentException("Mixed-team or empty AI batch rejected");
        if (KeyedOutput && !Compact)
            throw new ArgumentException("Keyed output requires compact format");
        if (PackedAir && (!KeyedOutput || IncludeReason || batch.Any(u => !u.Airborne)))
            throw new ArgumentException("Packed air requires keyed action-only air batches");
        if (PackedGround && (!KeyedOutput || IncludeReason || PackedAir || batch.Any(u => u.Airborne || u.Seaborne)))
            throw new ArgumentException("Packed ground requires keyed action-only ground batches");
    }
}

// The decoder captures request revisions and legal choices, never live units or the world.
public sealed class PreparedTacticsRequest(ModelRequest request, Func<string, List<Decision>> decode)
{
    public ModelRequest Request { get; } = request;

    /// <summary>使用构建请求时捕获的上下文解码；此步骤不代表动作已通过当前世界授权。</summary>
    public List<Decision> Decode(string content) => decode(content);
}
