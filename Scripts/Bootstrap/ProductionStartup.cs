// ProductionStartup.cs — 提供生产构建的诊断入口空实现，与诊断版启动器互斥编译。
// 学习顺序：RA7.csproj → Scripts/Main.cs → 当前生产入口。
// 使用方式：由 EnableDiagnostics 编译条件选择，不应与 StartupDiagnostics 同时编译。
// 阅读入口：TryRunPreloadDiagnostics。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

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
