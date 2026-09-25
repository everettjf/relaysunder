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
        if(OS.GetCmdlineUserArgs().Contains("--world-atlas-audit")){WorldAtlasAudit.Run(GetTree());return;}
        _=Tests.Run(GetTree(),OS.GetCmdlineUserArgs().Contains("--live-ollama"));
    }
}
