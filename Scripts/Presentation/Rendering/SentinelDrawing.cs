// SentinelDrawing.cs — 绘制 Sentinel 阵列并计算点击轮廓。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SentinelHit、DrawSentinelArt。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// 本分文件负责：绘制 Sentinel 阵列并计算点击轮廓；与同名 partial 类型共享状态。
public partial class Main
{
    private static readonly Vector2[] sentinelVertices=new Vector2[96];
    private static readonly Color[] sentinelColors=new Color[96];
    private static readonly int[] sentinelIndices=new int[144];
    private static Vector2 SentinelPoint(float x,float y,float z)=>new(x-y,(x+y)*.55f-z);
    private static bool SentinelHit(Vector2 point)
    {
        bool Block(float x,float y,float z,float w,float d,float h)
        {
            var hull=Geometry2D.ConvexHull(new[]{SentinelPoint(x,y,z),SentinelPoint(x+w,y,z),
                SentinelPoint(x+w,y+d,z),SentinelPoint(x,y+d,z),SentinelPoint(x,y,z+h),
                SentinelPoint(x+w,y,z+h),SentinelPoint(x+w,y+d,z+h),SentinelPoint(x,y+d,z+h)});
            return Geometry2D.IsPointInPolygon(point,hull);
        }
        return Block(-17,-17,0,34,34,5)||Block(-10,-10,5,20,20,11)||
            Block(-4,-4,16,8,8,20)||Block(-19,-8,14,11,16,16)||Block(8,-8,14,11,16,16)||
            Block(-7,-7,36,14,14,5)||
            point.DistanceSquaredTo(Geometry2D.GetClosestPointToSegment(point,new(0,-41),new(0,-51)))<=4;
    }
    private void DrawSentinelArray(Unit unit,Vector2 origin,Color team)
        =>DrawSentinelArt(this,unit,origin,team,unit.Ready&&sim.BuildingEfficiency(unit)>0);
    internal static void DrawSentinelArt(CanvasItem canvas,Unit unit,Vector2 origin,Color team,bool active)
    {
        // Fixed isometric architecture keeps the twin launcher silhouette readable.
        Vector2 P(float x,float y,float z)=>origin+SentinelPoint(x,y,z);
        Color Shade(string hex)=>unit.Construction>0?new Color(hex).Darkened(.4f):new Color(hex);
        int face=0;
        void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int v=face*4,t=face++*6;
            sentinelVertices[v]=a;sentinelVertices[v+1]=b;sentinelVertices[v+2]=c;sentinelVertices[v+3]=d;
            for(int i=0;i<4;i++)sentinelColors[v+i]=color;
            sentinelIndices[t]=v;sentinelIndices[t+1]=v+1;sentinelIndices[t+2]=v+2;
            sentinelIndices[t+3]=v;sentinelIndices[t+4]=v+2;sentinelIndices[t+5]=v+3;
        }
        void Box(float x,float y,float z,float w,float d,float h)
        {
            Quad(P(x,y+d,z),P(x+w,y+d,z),P(x+w,y+d,z+h),P(x,y+d,z+h),Shade("998a71"));
            Quad(P(x+w,y,z),P(x+w,y+d,z),P(x+w,y+d,z+h),P(x+w,y,z+h),Shade("615d55"));
            Quad(P(x,y,z+h),P(x+w,y,z+h),P(x+w,y+d,z+h),P(x,y+d,z+h),Shade("e4d4b5"));
        }
        Box(-17,-17,0,34,34,5);
        Box(-10,-10,5,20,20,11);
        Box(-4,-4,16,8,8,20);
        // Armored vertical-launch magazines with recessed individual cell covers.
        for(int side=-1;side<=1;side+=2)
        {
            float x=side<0?-19:8;
            Box(x,-8,14,11,16,16);
            for(int row=0;row<3;row++)
            {
                float y=-6+row*4.5f;
                Quad(P(x+2,y,30.2f),P(x+9,y,30.2f),P(x+9,y+3,30.2f),P(x+2,y+3,30.2f),Shade("182c34"));
            }
        }
        // Faceted sensor crown replaces the old flat antenna symbol.
        Box(-7,-7,36,14,14,5);
        RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(),sentinelIndices,sentinelVertices,sentinelColors);
        // Recessed magazine panels and cooling slots break up the broad armor faces.
        for(int side=-1;side<=1;side+=2)
        {
            float x=side<0?-19:8;
            canvas.DrawLine(P(x+1,8.1f,29),P(x+10,8.1f,29),Shade("f3e6cd"),1.2f,true);
            canvas.DrawLine(P(x+1,8.1f,16),P(x+1,8.1f,28),Shade("514e49"),1.2f,true);
            canvas.DrawLine(P(x+10,8.1f,16),P(x+10,8.1f,28),Shade("bca887"),1.2f,true);
            for(int slot=0;slot<3;slot++)
                canvas.DrawLine(P(x+3,8.2f,18+slot*2),P(x+8,8.2f,18+slot*2),Shade("39454a"),1.4f,true);
            canvas.DrawLine(P(x+11.1f,-6,17),P(x+11.1f,6,17),Shade("c4b08e"),1.2f,true);
        }
        canvas.DrawLine(P(-17,8,25),P(-10,8,25),team,2,true);
        canvas.DrawLine(P(10,8,25),P(17,8,25),team,2,true);
        canvas.DrawLine(P(-6,7,38),P(6,7,38),Shade("142c35"),3,true);
        var light=active?team:new Color("4a585e");
        canvas.DrawLine(P(-4,7.2f,38),P(4,7.2f,38),light,1.5f,true);
        canvas.DrawLine(P(0,0,41),P(0,0,51),Shade("f0e3c9"),1.5f,true);
        canvas.DrawCircle(P(0,0,51),1.6f,light);
        canvas.DrawLine(P(-12,17,3),P(12,17,3),team,2,true);
    }
}
