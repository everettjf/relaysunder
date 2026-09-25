using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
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

    public List<Decision> Decode(string content) => decode(content);
}
