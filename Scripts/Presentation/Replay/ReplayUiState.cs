// ReplayUiState.cs — 集中保存回放控件和传输操作共享的状态。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ReplayUiState。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

namespace SignalFront;

// State shared by the replay transport, timeline and diagnostics panels.
internal sealed class ReplayUiState
{
    public ReplaySession? Session;
    public int Speed=1;
    public bool Paused;
    public bool Scrubbing;
    public int ScrubTick;
    public int HoverTick=-1;
    public int DiagnosticTick=-1;
    public string Path="";
    public int ZoomLevel;
}
