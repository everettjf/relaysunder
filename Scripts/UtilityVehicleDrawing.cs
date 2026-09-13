using Godot;
namespace SignalFront;
public partial class Main
{
    private readonly Vector2[] utilityBoxVertices=new Vector2[12];
    private readonly Color[] utilityBoxColors=new Color[12];
    private static readonly int[] UtilityBoxIndices={0,1,2,0,2,3,4,5,6,4,6,7,8,9,10,8,10,11};
    private readonly Vector2[] utilityFaceVertices=new Vector2[4];
    private readonly Color[] utilityFaceColors=new Color[4];
    private static readonly int[] UtilityFaceIndices={0,1,2,0,2,3};
    private void DrawUtilityVehicle(Unit unit,Vector2 position,Color team)
    {
        var forward=unit.Facing.Normalized();if(forward.LengthSquared()<.1f)forward=Vector2.Right;
        var side=new Vector2(-forward.Y,forward.X);
        Vector2 P(float x,float y,float height=0)
        {
            var v=forward*x+side*y;return position+new Vector2(v.X-v.Y,(v.X+v.Y)*.57f-height);
        }
        void Face(Color color,Vector2 a,Vector2 b,Vector2 c,Vector2? d=null)
        {
            utilityFaceVertices[0]=a;utilityFaceVertices[1]=b;utilityFaceVertices[2]=c;utilityFaceVertices[3]=d??c;
            for(int i=0;i<4;i++)utilityFaceColors[i]=color;
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),UtilityFaceIndices,utilityFaceVertices,utilityFaceColors);
        }
        void Box(float x,float y,float width,float depth,float bottom,float top,Color color)
        {
            // Choose the two camera-facing walls after rotating the vehicle.
            // Fixed local walls exposed hollow boxes in the opposite headings.
            float nearY=side.X+side.Y>=0?y+depth:y;
            float nearX=forward.X+forward.Y>=0?x+width:x;
            utilityBoxVertices[0]=P(x,nearY,bottom);utilityBoxVertices[1]=P(x+width,nearY,bottom);
            utilityBoxVertices[2]=P(x+width,nearY,top);utilityBoxVertices[3]=P(x,nearY,top);
            utilityBoxVertices[4]=P(nearX,y,bottom);utilityBoxVertices[5]=P(nearX,y+depth,bottom);
            utilityBoxVertices[6]=P(nearX,y+depth,top);utilityBoxVertices[7]=P(nearX,y,top);
            utilityBoxVertices[8]=P(x,y,top);utilityBoxVertices[9]=P(x+width,y,top);
            utilityBoxVertices[10]=P(x+width,y+depth,top);utilityBoxVertices[11]=P(x,y+depth,top);
            for(int i=0;i<12;i++)utilityBoxColors[i]=i<4?color.Darkened(.3f):i<8?color.Darkened(.48f):color;
            // Explicit triangles also handle faces projected edge-on at diagonal headings.
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),UtilityBoxIndices,utilityBoxVertices,utilityBoxColors);
        }
        bool mining=unit.Kind==Kind.Harvester;
        // Protected crawler pods and articulated tread shoes remain readable at game zoom.
        foreach(int sign in new[]{-1,1})
        {
            Box(-13,sign<0?-10:7,26,3,0,4,new Color("303330"));
            DrawLine(P(-12,sign*8.5f,4.5f),P(12,sign*8.5f,4.5f),new Color("829298"),1.2f,true);
            for(int x=-11;x<=11;x+=4)
                DrawLine(P(x,sign*7.2f,4.6f),P(x,sign*9.6f,4.6f),new Color("4f646d"),1.2f,true);
        }
        Box(-12,-7,25,14,2,6,new Color("b1a38b"));
        DrawMultiline(new[]{P(-10,-6,6.2f),P(11,-6,6.2f),P(-10,6,6.2f),P(11,6,6.2f)},new Color("e5d7ba"),1,true);
        Box(3,-6,9,12,6,10,new Color("465962"));
        var armor=new Color(mining?"d7bc86":"e3dccb");
        Face(armor.Darkened(.22f),P(3,-6,9),P(13,-6,9),P(10,-5,13),P(5,-5,13));
        Face(armor.Darkened(.3f),P(13,-6,9),P(13,6,9),P(10,5,13),P(10,-5,13));
        Face(armor.Darkened(.12f),P(13,6,9),P(3,6,9),P(5,5,13),P(10,5,13));
        Face(armor.Darkened(.35f),P(3,6,9),P(3,-6,9),P(5,-5,13),P(5,5,13));
        Face(armor,P(5,-5,13),P(10,-5,13),P(10,5,13),P(5,5,13));
        // Broad sloped glazing, divider and reflected sky replace the flat cabin block.
        Face(new Color("193b4b"),P(10.6f,-4.5f,12),P(12.5f,-3.8f,9.7f),P(12.5f,3.8f,9.7f),P(10.6f,4.5f,12));
        DrawLine(P(10.6f,-4.3f,12.2f),P(10.6f,4.3f,12.2f),new Color("8baeb7"),.8f,true);
        DrawLine(P(10.6f,0,12.3f),P(12.5f,0,9.8f),new Color("849797"),.8f,true);
        Box(5,-3,3,6,13,13.7f,new Color("63787f"));
        DrawLine(P(5,-5,13.5f),P(9,-5,13.5f),team,2,true);
        foreach(int sign in new[]{-1,1})
        {
            DrawLine(P(13,sign*4,6),P(13,sign*5.5f,6),new Color("d4edf0"),1.7f,true);
            DrawLine(P(-12,sign*5,5),P(-12,sign*6,5),new Color("cf7551"),1.2f,true);
        }
        if(mining)
        {
            Box(-11,-6,13,12,6,8,new Color("34464e"));
            // Recessed mineral hopper with structural rails and discrete ore pieces.
            Face(new Color("202e35"),P(-10,-5,8.2f),P(1,-5,8.2f),P(1,5,8.2f),P(-10,5,8.2f));
            int pieces=Mathf.CeilToInt(8*Mathf.Clamp(unit.Cargo/160f,0,1));
            for(int i=0;i<pieces;i++)
            {
                float x=-8+(i%4)*2.5f,y=-2.5f+(i/4)*5,h=9+(i%3)*.6f;
                var a=P(x-1.7f,y-1.8f,8.5f);var b=P(x+1.7f,y-1.8f,8.5f);
                var c=P(x+1.7f,y+1.8f,8.5f);var d=P(x-1.7f,y+1.8f,8.5f);var tip=P(x,y,h+2);
                Face(new Color("e1c184"),a,b,tip);
                Face(new Color("9d743e"),b,c,tip);
                Face(new Color("c79b55"),c,d,tip);
                Face(new Color("f0d299"),d,a,tip);
            }
            Box(-12,-7,15,1.5f,6,10,new Color("ab9879"));
            Box(-12,5.5f,15,1.5f,6,10,new Color("ab9879"));
            for(int x=-10;x<=0;x+=5)
                DrawMultiline(new[]{P(x,-7,7),P(x,-7,10.4f),P(x,7,7),P(x,7,10.4f)},team.Darkened(.15f),1.4f,true);
            DrawMultiline(new[]{P(13,-5,4),P(18,-5,2),P(13,5,4),P(18,5,2),P(18,-5,2),P(18,5,2)},new Color("d6b77d"),2,true);
            DrawRect(new Rect2(position+new Vector2(-10,12),new(20,2)),new Color("2d3945"));
            DrawRect(new Rect2(position+new Vector2(-10,12),new(20*Mathf.Clamp(unit.Cargo/160f,0,1),2)),new Color("e7b967"));
        }
        else
        {
            Box(-10,-5,11,10,6,10,new Color("536e83"));
            Box(-10,-6,3,2,8,12,new Color("8d9f9f"));
            DrawMultiline(new[]{P(-9,4,10.4f),P(-2,4,10.4f),P(-9,-4,10.4f),P(-2,-4,10.4f)},team,1.1f,true);
            DrawMultiline(new[]{P(-8,0,11),P(-2,0,11),P(-5,-3,11),P(-5,3,11)},new Color("e7f0f4"),2,true);
            DrawMultiline(new[]{P(0,5,6),P(-2,5,18),P(-2,5,18),P(8,5,16)},new Color("a1b8c8"),2.5f,true);
            DrawLine(P(-1,5,8),P(0,5,15),new Color("384c58"),1.2f,true);
            DrawCircle(P(-2,5,18),1.8f,new Color("3c5561"));
            DrawCircle(P(-2,5,18),.8f,new Color("c2ceca"));
            DrawCircle(P(8,5,16),2,new Color("2b414c"));
            DrawCircle(P(8,5,16),1.2f,team.Lightened(.3f));
        }
    }
}
