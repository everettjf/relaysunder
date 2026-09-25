// CaptureState.cs — 保存诊断截图所需的场景捕获状态。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Main。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

namespace SignalFront;
// 本分文件负责：保存诊断截图所需的场景捕获状态；与同名 partial 类型共享状态。
public partial class Main
{
    private bool terrainComparisonCapture;
    private bool airControlsFixture;
}
