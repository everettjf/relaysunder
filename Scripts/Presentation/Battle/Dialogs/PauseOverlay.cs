// PauseOverlay.cs — 绘制暂停时覆盖在战场上的提示。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawPauseOverlay。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：绘制暂停时覆盖在战场上的提示；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly StyleBoxFlat pauseCardStyle=InterfaceSurface(UiPalette.Paper,UiPalette.PaperBorder,8);
    private Rect2 PauseBounds=>new(0,0,BattleRight,BattleBottom);
    private Rect2 PauseResumeBounds=>new(PauseBounds.GetCenter()-new Vector2(160,49),new Vector2(320,98));
    private void DrawPauseOverlay()
    {
        var bounds=PauseBounds;
        DrawRect(bounds,new Color(new Color(UiPalette.Surface),.58f));
        var center=bounds.GetCenter();
        var card=PauseResumeBounds;
        DrawStyleBox(pauseCardStyle,card);
        void CenterText(string text,float y,int size,Color color)
        {
            float width=font.GetStringSize(text,HorizontalAlignment.Left,-1,size).X;
            DrawString(font,new Vector2(center.X-width*.5f,y),text,HorizontalAlignment.Left,-1,size,color);
        }
        CenterText(Loc.T("BATTLE PAUSED"),center.Y-8,21,new Color(UiPalette.Ink));
        CenterText(Loc.T("Click here to resume, or Esc for the menu"),center.Y+19,12,new Color(UiPalette.PaperMuted));
    }
}
