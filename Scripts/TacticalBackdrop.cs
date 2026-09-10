using Godot;
namespace SignalFront;
public partial class Main
{
    private void DrawTacticalBackdrop()
    {
        // Screen-space cartographic texture distinguishes off-map space from letterboxing.
        DrawRect(new Rect2(Vector2.Zero,ScreenSize),new Color("171e29"));
        var line=new Color("1e2734");
        for(float x=0;x<ScreenSize.X;x+=64)DrawLine(new(x,0),new(x,ScreenSize.Y),line,1);
        for(float y=0;y<ScreenSize.Y;y+=64)DrawLine(new(0,y),new(ScreenSize.X,y),line,1);
        for(float x=32;x<BattleRight;x+=128)
            for(float y=32;y<ScreenSize.Y;y+=128)
            {
                DrawLine(new(x-3,y),new(x+3,y),new Color("283548"),1);
                DrawLine(new(x,y-3),new(x,y+3),new Color("283548"),1);
            }
        if(running)
        {
            DrawRect(new Rect2(20,14,BattleRight-36,64),new Color("171c25"));
            DrawLine(new(20,78),new(BattleRight-16,78),new Color("354254"),1);
            DrawLine(new(20,14),new(20,78),new Color("91bcf3"),2);
        }
    }
}
