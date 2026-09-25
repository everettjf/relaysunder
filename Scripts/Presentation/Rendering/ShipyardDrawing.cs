// ShipyardDrawing.cs — 按岸线方向绘制船厂结构。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ShipyardDirection、ShipyardPoint、DrawShipyard。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// 本分文件负责：按岸线方向绘制船厂结构；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly Vector2[] shipyardBlockVertices=new Vector2[12];
    private static readonly int[] ShipyardBlockIndices={0,1,2,0,2,3,4,5,6,4,6,7,8,9,10,8,10,11};
    private static readonly Color[] ShipyardBlockColors={
        new("536f77"),new("536f77"),new("536f77"),new("536f77"),
        new("243b47"),new("243b47"),new("243b47"),new("243b47"),
        new("a4b6b2"),new("a4b6b2"),new("a4b6b2"),new("a4b6b2")};
    private Vector2 ShipyardDirection(Unit yard)
    {
        var toward=sim.SeaApproach(yard.Position,yard.Position)-yard.Position;
        return toward.LengthSquared()<.01f?Vector2.Up:toward.Normalized();
    }
    private static Vector2 ShipyardPoint(Vector2 toward,float x,float y,float z=0)
    {
        var v=new Vector2(-toward.Y,toward.X)*x+toward*y;
        return new Vector2(v.X-v.Y,(v.X+v.Y)*.57f-z);
    }
    private void DrawShipyard(Unit yard,Vector2 origin,Color team)
    {
        var toward=ShipyardDirection(yard);
        Vector2 P(float x,float y,float z=0)
            =>origin+ShipyardPoint(toward,x,y,z);
        var armor=new Color("a4b6b2");var wall=new Color("536f77");var dark=new Color("243b47");
        bool powered=yard.Ready&&sim.BuildingEfficiency(yard)>0;
        var light=powered?team.Lightened(.25f):new Color("42515b");
        void Block(float x,float y,float width,float depth,float height,float bottom=0)
        {
            shipyardBlockVertices[0]=P(x,y,bottom);shipyardBlockVertices[1]=P(x+width,y,bottom);
            shipyardBlockVertices[2]=P(x+width,y,height);shipyardBlockVertices[3]=P(x,y,height);
            shipyardBlockVertices[4]=P(x+width,y,bottom);shipyardBlockVertices[5]=P(x+width,y+depth,bottom);
            shipyardBlockVertices[6]=P(x+width,y+depth,height);shipyardBlockVertices[7]=P(x+width,y,height);
            shipyardBlockVertices[8]=P(x,y,height);shipyardBlockVertices[9]=P(x+width,y,height);
            shipyardBlockVertices[10]=P(x+width,y+depth,height);shipyardBlockVertices[11]=P(x,y+depth,height);
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),ShipyardBlockIndices,shipyardBlockVertices,ShipyardBlockColors);
        }
        Block(-20,-16,40,22,5);
        // Recessed assembly deck and inset service rails remain readable at game scale.
        DrawColoredPolygon(new[]{P(-11,-10,5.1f),P(11,-10,5.1f),P(11,5,5.1f),P(-11,5,5.1f)},dark);
        foreach(float x in new[]{-9f,9f})DrawLine(P(x,-8,5.2f),P(x,4,5.2f),wall,2,true);
        // Twin piers frame a clear launch/repair channel toward the water.
        Block(-20,6,7,28,4);Block(13,6,7,28,4);
        foreach(float x in new[]{-16f,16f})
        {
            DrawLine(P(x,8,5),P(x,31,5),dark,4,true);
            DrawLine(P(x,8,5),P(x,31,5),light,1.3f,true);
            for(int y=9;y<32;y+=7)
            {
                DrawLine(P(x-2,y,4.2f),P(x+2,y,4.2f),wall,1,true);
                DrawCircle(P(x,y,5.2f),1.1f,light);
            }
        }
        Block(-17,-13,18,14,22);
        Block(-15,-11,14,10,24,22);
        DrawLine(P(-15,-13,17),P(-2,-13,17),dark,5,true);
        DrawLine(P(-15,-13,17),P(-2,-13,17),light,2,true);
        for(int x=-14;x<-2;x+=4)DrawLine(P(x,-13,15),P(x,-13,19),wall,1,true);
        Block(5,-12,11,12,10);
        foreach(float x in new[]{7f,10f,13f})DrawLine(P(x,-10,11),P(x,-2,11),dark,1.5f,true);
        DrawLine(P(-8,-6,22),P(-8,-6,32),dark,2,true);
        DrawCircle(P(-8,-6,32),2,light);
        float scan=powered?sim.Time*.7f:0;
        var scanner=new Vector2(Mathf.Cos(scan)*5,Mathf.Sin(scan)*5);
        DrawLine(P(-8-scanner.X,-6-scanner.Y,30),P(-8+scanner.X,-6+scanner.Y,30),armor,2,true);
        // Gantry and suspended servicing head.
        foreach(float x in new[]{-17f,17f})
        {
            DrawLine(P(x,14,4),P(x,14,32),dark,6,true);
            DrawLine(P(x,14,4),P(x,14,32),wall,3,true);
        }
        DrawLine(P(-17,14,32),P(17,14,32),dark,7,true);
        DrawLine(P(-17,14,33),P(17,14,33),armor,4,true);
        // Braced gantry with a moving electromagnetic servicing carriage.
        for(int x=-15;x<15;x+=6)
            DrawLine(P(x,14,30),P(x+4,14,34),wall,1,true);
        float carriage=powered?Mathf.Sin(sim.Time*.45f)*8:0;
        DrawLine(P(carriage-3,14,32),P(carriage+3,14,32),light,3,true);
        DrawLine(P(carriage,14,32),P(carriage,14,19),new Color("66828b"),1.5f,true);
        DrawCircle(P(carriage,14,18),3,dark);
        DrawArc(P(carriage,14,18),3,0,Mathf.Tau,12,light,1,true);
        foreach(float x in new[]{-16f,16f})DrawCircle(P(x,32,5),1.5f,new Color("ffe0a0"));
    }
}
