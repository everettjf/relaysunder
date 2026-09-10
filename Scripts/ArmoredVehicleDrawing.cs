using Godot;
namespace SignalFront;
public partial class Main
{
    private static Vector2 TankMuzzleOffset(Vector2 facing)
    {
        facing=facing.Normalized();if(facing.LengthSquared()<.1f)facing=Vector2.Right;
        return new((facing.X-facing.Y)*24,(facing.X+facing.Y)*24*.57f-11);
    }
    private readonly Vector2[] tankHullVertices=new Vector2[30];
    private readonly Color[] tankHullColors=new Color[30];
    private readonly int[] tankHullIndices=new int[60];
    private readonly Vector2[] tankHullFace=new Vector2[6];
    private void DrawBattleTank(Unit unit,Vector2 position,Color teamColor)
    {
        var forward=unit.Facing.Normalized();
        if(forward.LengthSquared()<.1f)forward=Vector2.Right;
        var side=new Vector2(-forward.Y,forward.X);
        var screenForward=new Vector2(forward.X-forward.Y,(forward.X+forward.Y)*.57f);
        var screenSide=new Vector2(side.X-side.Y,(side.X+side.Y)*.57f);
        Vector2 P(float x,float y,float height=0)
        {
            return position+screenForward*x+screenSide*y-new Vector2(0,height);
        }
        int hullFace=0,indexCount=0;
        void HullFace(Color color,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Vector2 e,Vector2 f)
        {
            tankHullFace[0]=a;tankHullFace[1]=b;tankHullFace[2]=c;
            tankHullFace[3]=d;tankHullFace[4]=e;tankHullFace[5]=f;
            int offset=hullFace++*6;
            for(int i=0;i<6;i++){tankHullVertices[offset+i]=tankHullFace[i];tankHullColors[offset+i]=color;}
            // Use the same polygon triangulation as standalone polygon drawing, including oblique pod side faces.
            foreach(int index in Geometry2D.TriangulatePolygon(tankHullFace))tankHullIndices[indexCount++]=offset+index;
        }
        // Two protected drive pods give the hull a readable silhouette in every heading.
        for(int sign=-1;sign<=1;sign+=2)
        {
            float inner=sign*7,outer=sign*12;
            HullFace(new Color("172b33"),P(-14,inner,2),P(13,inner,2),P(17,outer,2),P(12,outer),P(-15,outer),P(-18,inner));
            HullFace(new Color("526a72"),P(-15,inner,5),P(12,inner,5),P(16,sign*10,5),P(12,outer,5),P(-14,outer,5),P(-17,sign*10,5));
        }
        HullFace(new Color("829798"),P(-14,-7,5),P(13,-7,5),P(18,0,5),P(13,7,5),P(-14,7,5),P(-17,0,5));
        // Preserve face order while submitting the hull as one colored triangle array.
        if(indexCount==tankHullIndices.Length)
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),tankHullIndices,tankHullVertices,tankHullColors);
        else if(indexCount>0)
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),tankHullIndices[..indexCount],tankHullVertices,tankHullColors);
        DrawMultiline(new[]{P(-12,-9,6),P(3,-9,6),P(-12,9,6),P(3,9,6)},teamColor,2.5f,true);
        // Recessed rear cooling deck, raised faceted turret and a split rail barrel.
        DrawMultiline(new[]{P(-12,-4,6),P(-7,-4,6),P(-12,0,6),P(-7,0,6),P(-12,4,6),P(-7,4,6)},new Color("273f49"),2,true);
        DrawColoredPolygon(new[]{P(-7,-5,8),P(6,-5,8),P(10,0,8),P(6,5,8),P(-7,5,8),P(-10,0,8)},new Color("314b57"));
        DrawColoredPolygon(new[]{P(-7,-5,11),P(5,-5,11),P(9,0,11),P(5,5,11),P(-7,5,11),P(-10,0,11)},new Color("bbc9c5"));
        DrawLine(P(-5,-3,12),P(-5,3,12),teamColor,3,true);
        DrawLine(P(4,0,11),position+TankMuzzleOffset(unit.Facing),new Color("243a46"),5,true);
        DrawMultiline(new[]{P(9,-1.2f,12),P(24,-1.2f,12),P(9,1.2f,12),P(24,1.2f,12)},new Color("9cbbbe"),1.2f,true);
        DrawLine(P(22,-1.1f,12),P(22,1.1f,12),teamColor,2,true);
    }
}
