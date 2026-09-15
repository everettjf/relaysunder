using Godot;
namespace SignalFront;
public partial class Main
{
    private void DrawConstructionSite(Unit unit,Vector2 origin)
    {
        float progress=Mathf.Clamp(1-unit.Construction/Content.Get(unit.Kind).Seconds,0,1);
        var sprite=BuildingSprite(unit.Kind,unit.Faction);
        float width=sprite.Texture!=null?sprite.Bounds.Size.X*.42f:28;
        float height=sprite.Texture!=null?-sprite.Bounds.Position.Y*.8f:40;
        var amber=new Color("edc780");
        var left=origin+new Vector2(-width,0);var right=origin+new Vector2(width,0);
        foreach(var foot in new[]{left,right})
        {
            DrawLine(foot,foot-new Vector2(0,height),new Color(amber,.65f),1,true);
            DrawLine(foot-new Vector2(4,0),foot+new Vector2(4,0),amber,2,true);
            for(int level=10;level<height;level+=12)
                DrawLine(foot+new Vector2(-3,-level),foot+new Vector2(3,-level-4),amber,1,true);
        }
        // Assembly rail rises with construction progress; it disappears when ready.
        var lift=new Vector2(0,height*(.2f+.8f*progress));
        DrawLine(left-lift,right-lift,new Color(amber,.8f),1,true);
        DrawCircle(left-lift,2,amber);DrawCircle(right-lift,2,amber);
        DrawRect(new Rect2(origin+new Vector2(-24,10),new(48,4)),new Color("16252c"));
        DrawRect(new Rect2(origin+new Vector2(-24,10),new(48*progress,4)),amber);
    }
}
