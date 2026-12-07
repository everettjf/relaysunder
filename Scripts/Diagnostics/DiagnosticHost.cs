// DiagnosticHost.cs — 提供独立 Godot 自检场景入口。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：_Ready。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;

namespace SignalFront;

// Dedicated scene entry point: logic tests do not construct Main, load battle art or initialize audio.
public partial class DiagnosticHost : Node
{
    public override void _Ready()
    {
        SetProcess(false);
        GD.Print("DIAGNOSTIC_HOST: standalone logic tests");
        if(OS.GetCmdlineUserArgs().Contains("--ground-traffic-audit")){GroundTrafficAudit.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--ground-strike-audit")){GroundStrikeAudit.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--ra2-compatibility-audit")){RedAlert2CompatibilityAudit.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--world-atlas-audit")){WorldAtlasAudit.Run(GetTree());return;}
        if(OS.GetCmdlineUserArgs().Contains("--handmade-map-audit")){HandmadeMapAudit.Run(GetTree());return;}
        _=Tests.Run(GetTree(),OS.GetCmdlineUserArgs().Contains("--live-ollama"));
    }
}
