// RenderAuditOptions.cs — 解析并校验渲染审计的模式、地图和采样选项。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：RenderAuditOptions。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

/// <summary>解析并校验渲染审计的模式、地图和采样选项。</summary>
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
