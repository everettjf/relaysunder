using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private static Vector2 TurretMuzzleOffset(Vector2 facing)
    {
        facing=facing.Normalized();if(facing.LengthSquared()<.1f)facing=Vector2.Right;
        return new((facing.X-facing.Y)*30,(facing.X+facing.Y)*30*.57f-39);
    }
    private static bool TurretGunHit(Unit unit,Vector2 point)
    {
        var pivot=new Vector2(0,-37);
        return point.DistanceSquaredTo(pivot)<225||point.DistanceSquaredTo(Geometry2D.GetClosestPointToSegment(point,pivot,TurretMuzzleOffset(unit.Facing)))<=25;
    }
    private void DrawDefenseTurret(Unit unit,Vector2 origin,Color team,Color tint)
        =>DrawDefenseTurretArt(this,turretPlatformTexture,unit,origin,team,tint);
    internal static void DrawDefenseTurretArt(CanvasItem canvas,Texture2D platform,Unit unit,Vector2 origin,Color team,Color tint)
    {
        canvas.DrawTextureRect(platform,new Rect2(origin+new Vector2(-42,-62),new Vector2(84,84)),false,tint);
        var forward=unit.Facing.Normalized();if(forward.LengthSquared()<.1f)forward=Vector2.Right;
        var side=new Vector2(-forward.Y,forward.X);
        Vector2 P(float x,float y,float height=0)
        {var v=forward*x+side*y;return origin+new Vector2(v.X-v.Y,(v.X+v.Y)*.57f-30-height);}
        Color Shade(string hex)=>new Color(hex)*tint;
        canvas.DrawColoredPolygon(new[]{P(-9,-6),P(7,-6),P(12,0),P(7,6),P(-9,6),P(-12,0)},Shade("303c46"));
        Vector2[] rim={new(-9,-6),new(7,-6),new(12,0),new(7,6),new(-9,6),new(-12,0)};
        foreach(int edge in Enumerable.Range(0,rim.Length).OrderBy(i=>P((rim[i].X+rim[(i+1)%6].X)*.5f,(rim[i].Y+rim[(i+1)%6].Y)*.5f).Y))
        {
            var a=rim[edge];var b=rim[(edge+1)%6];
            var worldEdge=forward*(b.X-a.X)+side*(b.Y-a.Y);
            var normal=new Vector2(worldEdge.Y,-worldEdge.X).Normalized();
            var surface=Shade("84908f").Darkened(Mathf.Clamp(.22f+normal.Dot(new Vector2(.6f,.8f))*.18f,0,.4f));
            canvas.DrawColoredPolygon(new[]{P(a.X,a.Y),P(b.X,b.Y),P(b.X,b.Y,7),P(a.X,a.Y,7)},surface);
        }
        canvas.DrawColoredPolygon(new[]{P(-9,-6,7),P(7,-6,7),P(12,0,7),P(7,6,7),P(-9,6,7),P(-12,0,7)},Shade("b9bcb7"));
        canvas.DrawLine(P(-9,6),P(-9,6,7),Shade("707c83"),2,true);
        canvas.DrawMultiline(new[]{P(-7,-4,8),P(-2,-4,8),P(-7,0,8),P(-2,0,8),P(-7,4,8),P(-2,4,8)},Shade("485762"),1.5f,true);
        canvas.DrawLine(P(3,0,8),origin+TurretMuzzleOffset(unit.Facing),Shade("273740"),6,true);
        canvas.DrawLine(P(5,0,10),P(28,0,11),Shade("b4c4ca"),2.3f,true);
        canvas.DrawMultiline(new[]{P(11,-2,10),P(26,-2,11),P(11,2,10),P(26,2,11)},team,1,true);
        canvas.DrawLine(P(-7,-5,8),P(3,-5,8),team,2,true);
        canvas.DrawCircle(P(5,4,9),1.5f,new Color("c9f0ef")*tint);
    }
}
