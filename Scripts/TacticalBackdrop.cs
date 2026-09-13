using Godot;
namespace SignalFront;
public partial class Main
{
    private void DrawTacticalBackdrop()
    {
        // Screen-space cartographic texture distinguishes off-map space from letterboxing.
        // Warm dusk atlas, matching the cover without placing bright clouds behind units.
        for(float y=0;y<ScreenSize.Y;y+=16)
            DrawRect(new Rect2(0,y,ScreenSize.X,16),new Color("93634e").Lerp(new Color("514640"),y/Mathf.Max(1,ScreenSize.Y)));

        var line=new Color("b9917040");
        for(float x=0;x<ScreenSize.X;x+=64)DrawLine(new(x,0),new(x,ScreenSize.Y),line,1);
        for(float y=0;y<ScreenSize.Y;y+=64)DrawLine(new(0,y),new(ScreenSize.X,y),line,1);
        for(float x=32;x<BattleRight;x+=128)
            for(float y=32;y<ScreenSize.Y;y+=128)
            {
                DrawLine(new(x-3,y),new(x+3,y),new Color("cfab8050"),1);
                DrawLine(new(x,y-3),new(x,y+3),new Color("cfab8050"),1);
            }
        if(running)
        {
            DrawRect(new Rect2(20,14,BattleRight-36,64),new Color("171c25"));
            DrawLine(new(20,78),new(BattleRight-16,78),new Color("354254"),1);
            DrawLine(new(20,14),new(20,78),new Color("91bcf3"),2);
        }
    }
}
