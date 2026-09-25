// MapScenicPreviews.cs — 定位地图实景预览资源。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Main。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;

// Authoring command: capture the same battle renderer used by a match, with the same map data and
// environment resources. The map picker loads these deterministic images rather than maintaining a
// second, prettier illustration of terrain that the player will never see in a match.
public partial class Main
{
    private static readonly string[] ScenicViews={"spawn","center","landmark"};
    private static string ScenicPath(int index,int view)
        =>$"res://Assets/Previews/map-{index:D2}-{ScenicViews[view]}.png";

}
