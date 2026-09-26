// BattleSelection.cs — 持有选择、编组与清理操作的界面状态。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Clear。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Collections.Generic;

namespace SignalFront;

/// <summary>持有选择、编组与清理操作的界面状态。</summary>
internal sealed class BattleSelection
{
    public HashSet<int> Units { get; } = new();
    public Dictionary<int,int[]> Groups { get; } = new();
    public int OfficeId {get;set;}=-1; // Separate ID domain; never pass office IDs to unit commands.
    public void ClearTargets(){Units.Clear();OfficeId=-1;}
    public void Clear()
    {
        ClearTargets();
        Groups.Clear();
    }
}
