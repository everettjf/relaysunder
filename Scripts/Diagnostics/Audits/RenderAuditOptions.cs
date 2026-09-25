using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

internal sealed class RenderAuditOptions
{
    private readonly HashSet<string> flags;
    public bool Performance => flags.Contains("--render-performance");
    public bool NativeResolution => flags.Contains("--native-resolution");
    public bool FullArmies => flags.Contains("--full-armies");
    public bool TempestPerformance => flags.Contains("--tempest-performance");
    public int TerrainMap { get; } = -1;

    public RenderAuditOptions(IEnumerable<string> arguments)
    {
        flags=arguments.ToHashSet();
        var map=flags.FirstOrDefault(a=>a.StartsWith("--terrain-performance-map=",StringComparison.Ordinal));
        if(map==null)return;
        if(!int.TryParse(map["--terrain-performance-map=".Length..],out var index)||index<0||index>=Maps.All.Length)
            throw new ArgumentException("Invalid terrain performance map index");
        TerrainMap=index;
    }
}
