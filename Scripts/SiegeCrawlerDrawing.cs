using Godot;
namespace SignalFront;
public partial class Main
{
    private static Vector2 SiegeMuzzleOffset(Vector2 facing)
    {
        facing=facing.Normalized();if(facing.LengthSquared()<.1f)facing=Vector2.Right;
        return new Vector2((facing.X-facing.Y)*33,(facing.X+facing.Y)*33*.57f-18);
    }
    private void DrawSiegeCrawler(Unit unit,Vector2 position,Color team)
    {
        var facing=unit.Facing.Normalized();if(facing.LengthSquared()<.1f)facing=Vector2.Right;
        var side=new Vector2(-facing.Y,facing.X);
        Vector2 P(float x,float y,float height=0)
        {
            var v=facing*x+side*y;return position+new Vector2(v.X-v.Y,(v.X+v.Y)*.57f-height);
        }
        DrawMultiline(new[]{P(-16,-9,1),P(13,-9,1),P(-16,9,1),P(13,9,1)},new Color("253441"),7,true);
        DrawMultiline(new[]{P(-14,-9,4),P(11,-9,4),P(-14,9,4),P(11,9,4)},new Color("6a8294"),2,true);
        DrawColoredPolygon(new[]{P(-16,-7,3),P(12,-7,3),P(16,0,3),P(12,7,3),P(-16,7,3)},new Color("324657"));
        DrawColoredPolygon(new[]{P(-15,-7,7),P(10,-7,7),P(15,0,7),P(10,7,7),P(-15,7,7),P(-18,0,7)},new Color("b9ab91"));
        DrawMultiline(new[]{P(-13,-8,8),P(-3,-8,8),P(-13,8,8),P(-3,8,8)},team,2.5f,true);
        DrawMultiline(new[]{P(-13,-4,8),P(-6,-4,8),P(-13,0,8),P(-6,0,8),P(-13,4,8),P(-6,4,8)},new Color("3d5364"),2,true);
        DrawColoredPolygon(new[]{P(-5,-5,8),P(6,-5,8),P(9,0,8),P(6,5,8),P(-5,5,8)},new Color("354c60"));
        DrawColoredPolygon(new[]{P(-5,-5,15),P(4,-5,15),P(8,0,15),P(4,5,15),P(-5,5,15),P(-8,0,15)},new Color("ddd1b6"));
        void Wall(float ax,float ay,float bx,float by)
        {
            var normal=facing*(by-ay)-side*(bx-ax);
            if(normal.X+normal.Y<=0)return;
            DrawProjectedQuad(this,normal.X>normal.Y?new Color("988a71"):new Color("665e50"),
                P(ax,ay,8),P(bx,by,8),P(bx,by,15),P(ax,ay,15));
        }
        Wall(-5,-5,4,-5);Wall(4,-5,8,0);Wall(8,0,4,5);
        Wall(4,5,-5,5);Wall(-5,5,-8,0);Wall(-8,0,-5,-5);
        DrawLine(P(-5,-3,16),P(-5,3,16),team,2.5f,true);
        // Reinforced barrel sleeve and two exposed accelerator rails.
        DrawLine(P(2,0,14),P(33,0,18),new Color("283e51"),7,true);
        DrawLine(P(3,0,16),P(30,0,20),new Color("91a9bb"),3,true);
        DrawMultiline(new[]{P(10,-2,16),P(29,-2,20),P(10,2,16),P(29,2,20)},team,1.2f,true);
        DrawLine(P(30,-3,20),P(30,3,20),new Color("d8e2e9"),2.5f,true);
        var muzzle=position+SiegeMuzzleOffset(unit.Facing);
        DrawLine(muzzle+(P(0,-2)-position),muzzle+(P(0,2)-position),new Color("172938"),3,true);
    }
}
