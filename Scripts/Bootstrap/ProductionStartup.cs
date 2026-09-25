using Godot;

namespace SignalFront;

// Production skips the diagnostic startup dispatcher. Local test exports opt in explicitly.
public partial class Main
{
    private bool TryRunPreloadDiagnostics()
    {
        BrandDataMigration.CopyLegacyUserData();
        return false;
    }
    private bool TryRunLoadedDiagnostics()=>false;
    private bool TryAuditFactionArtLoad()=>false;
}
