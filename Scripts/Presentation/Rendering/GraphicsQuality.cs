// GraphicsQuality.cs — 画质档位（标准 / 高）：高档开启 4× 二维多重采样抗锯齿并放宽次级粒子预算。
// 学习顺序：Scripts/Presentation/Audio/AudioFeedback.cs（SetupAudio、设置面板）→ 当前文件 → DestructionFeedbackView.cs（粒子预算）。
// 使用方式：设置面板选择档位后立即生效，"保存并关闭"写入 user://settings.cfg 的 display/graphics_quality。
// 只改表现：不进入模拟、哈希、存档或回放。命令行审计默认标准档以保持像素基线，--graphics-high 显式选高档。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;

// 本分文件负责：画质档位的读取、保存、界面与应用；与同名 partial 类型共享状态。
public partial class Main
{
    internal enum GraphicsQualityLevel { Standard, High }
    private GraphicsQualityLevel graphicsQuality=GraphicsQualityLevel.Standard;
    // MSAA for 2D exists only in the Metal/Vulkan renderers; the OpenGL compatibility renderer (Windows builds and
    // the fallback on old hardware) ignores it, so High there only raises the particle budget.
    private static bool Msaa2DAvailable=>RenderingServer.GetCurrentRenderingMethod()!="gl_compatibility";
    // Apple silicon renders the 4K battle with headroom (docs/RENDER_PERFORMANCE.md); everything else starts at
    // Standard and can opt in.
    private static GraphicsQualityLevel DefaultGraphicsQuality=>
        Msaa2DAvailable&&OS.GetName()=="macOS"&&Engine.GetArchitectureName()=="arm64"?GraphicsQualityLevel.High:GraphicsQualityLevel.Standard;
    /// <summary>Secondary particles (dust, sparks, debris) one frame may draw at the chosen quality.</summary>
    private int SecondaryParticleBudget=>graphicsQuality==GraphicsQualityLevel.High?SecondaryParticleLimit*2:SecondaryParticleLimit;
    private void LoadGraphicsQuality(ConfigFile config,bool commandLineRun)
    {
        if(commandLineRun)
            graphicsQuality=Array.IndexOf(OS.GetCmdlineUserArgs(),"--graphics-high")>=0?GraphicsQualityLevel.High:GraphicsQualityLevel.Standard;
        else
        {
            var saved=config.GetValue("display","graphics_quality",DefaultGraphicsQuality.ToString()).AsString();
            graphicsQuality=Enum.TryParse<GraphicsQualityLevel>(saved,out var level)?level:DefaultGraphicsQuality;
        }
        ApplyGraphicsQuality();
    }
    private void SaveGraphicsQuality(ConfigFile config)=>config.SetValue("display","graphics_quality",graphicsQuality.ToString());
    private void ApplyGraphicsQuality()
    {
        GetViewport().Msaa2D=graphicsQuality==GraphicsQualityLevel.High&&Msaa2DAvailable?Viewport.Msaa.Msaa4X:Viewport.Msaa.Disabled;
    }
    private void BuildGraphicsQualitySetting(Control box,float x,float y,float width)
    {
        LabelAt(box,"Graphics quality",new(x,y+2),new(120,24),12);
        var choice=new OptionButton{Name="GraphicsQuality",Position=new(x+125,y),Size=new(width-125,28),FocusMode=Control.FocusModeEnum.None};
        foreach(var option in new[]{"Standard","High"})choice.AddItem(Loc.T(option));
        choice.Selected=(int)graphicsQuality;
        choice.TooltipText=Loc.T("High smooths edges with 4x anti-aliasing and allows more dust, sparks and debris per frame. Standard suits older or Intel Macs. Applies immediately.");
        choice.ItemSelected+=index=>{graphicsQuality=(GraphicsQualityLevel)(int)index;ApplyGraphicsQuality();};
        box.AddChild(choice);
    }
}
