using Godot;
namespace SignalFront;
public partial class Main
{
    private void DrawTacticalBackdrop()
    {
        // Screen-space cartographic texture distinguishes off-map space from letterboxing.
        // Cool cartographic surround keeps legacy maps consistent with the battlefield palette.
        for(float y=0;y<ScreenSize.Y;y+=16)
            DrawRect(new Rect2(0,y,ScreenSize.X,16),new Color("304957").Lerp(new Color("172a38"),y/Mathf.Max(1,ScreenSize.Y)));

        var line=new Color("7fa7b326");
        for(float x=0;x<ScreenSize.X;x+=64)DrawLine(new(x,0),new(x,ScreenSize.Y),line,1);
        for(float y=0;y<ScreenSize.Y;y+=64)DrawLine(new(0,y),new(ScreenSize.X,y),line,1);
        for(float x=32;x<BattleRight;x+=128)
            for(float y=32;y<ScreenSize.Y;y+=128)
            {
                DrawLine(new(x-3,y),new(x+3,y),new Color("a1c3cf38"),1);
                DrawLine(new(x,y-3),new(x,y+3),new Color("a1c3cf38"),1);
            }
    }
}
