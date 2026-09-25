using Godot;
using System;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private readonly StyleBoxFlat pauseCardStyle=InterfaceSurface(UiPalette.Paper,"b78052",8);
    private Rect2 PauseBounds=>new(0,0,BattleRight,BattleBottom);
    private Rect2 PauseResumeBounds=>new(PauseBounds.GetCenter()-new Vector2(160,49),new Vector2(320,98));
    private void DrawPauseOverlay()
    {
        var bounds=PauseBounds;
        DrawRect(bounds,new Color(.16f,.10f,.07f,.58f));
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
