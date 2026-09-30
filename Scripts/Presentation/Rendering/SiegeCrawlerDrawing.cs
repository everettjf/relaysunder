// SiegeCrawlerDrawing.cs — 绘制攻城载具装甲、线条与炮口。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SiegeMuzzleOffset、DrawSiegeLines、DrawSiegePlates、DrawSiegeCrawler。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;
// 本分文件负责：绘制攻城载具装甲、线条与炮口；与同名 partial 类型共享状态。
public partial class Main
{
    private static Vector2 SiegeMuzzleOffset(Vector2 facing)
    {
        facing=facing.Normalized();if(facing.LengthSquared()<.1f)facing=Vector2.Right;
        return new Vector2((facing.X-facing.Y)*33,(facing.X+facing.Y)*33*.57f-18);
    }
    private readonly Vector2[] siegePlatePoints=new Vector2[11];
    private readonly Color[] siegePlateColors=new Color[11];
    private static readonly int[] SiegePlateIndices={0,1,2,0,2,3,0,3,4,5,6,7,5,7,8,5,8,9,5,9,10};
    private readonly ProjectedQuadBatch siegeWalls=new(6);
    private readonly Vector2[] siegeLineFour=new Vector2[4],siegeLineSix=new Vector2[6];
    private void DrawSiegeLines(ReadOnlySpan<Vector2> points,Color color,float width,bool antialiased)
    {
        var buffer=points.Length==4?siegeLineFour:siegeLineSix;
        points.CopyTo(buffer);
        DrawMultiline(buffer,color,width,antialiased);
    }
    private void DrawSiegePlates(Color lower,ReadOnlySpan<Vector2> bottom,Color upper,ReadOnlySpan<Vector2> top)
    {
        for(int i=0;i<5;i++){siegePlatePoints[i]=bottom[i];siegePlateColors[i]=lower;}
        for(int i=0;i<6;i++){siegePlatePoints[i+5]=top[i];siegePlateColors[i+5]=upper;}
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),SiegePlateIndices,siegePlatePoints,siegePlateColors);
    }
    private void DrawSiegeCrawler(Unit unit,Vector2 position,Color team)
    {
        if(DrawFactionArtillery(unit,position,team))return;
        artilleryArtDrawCount++;
        var facing=VisualFacing(unit).Normalized();if(facing.LengthSquared()<.1f)facing=Vector2.Right;
        var side=new Vector2(-facing.Y,facing.X);
        Vector2 P(float x,float y,float height=0)
        {
            var v=facing*x+side*y;return position+new Vector2(v.X-v.Y,(v.X+v.Y)*.57f-height);
        }
        DrawSiegeLines(stackalloc Vector2[]{P(-16,-9,1),P(13,-9,1),P(-16,9,1),P(13,9,1)},UnitArtPalette.C253441,7,true);
        DrawSiegeLines(stackalloc Vector2[]{P(-14,-9,4),P(11,-9,4),P(-14,9,4),P(11,9,4)},UnitArtPalette.C6a8294,2,true);
        DrawSiegePlates(UnitArtPalette.C324657,stackalloc Vector2[]{P(-16,-7,3),P(12,-7,3),P(16,0,3),P(12,7,3),P(-16,7,3)},
            UnitArtPalette.Cb9ab91,stackalloc Vector2[]{P(-15,-7,7),P(10,-7,7),P(15,0,7),P(10,7,7),P(-15,7,7),P(-18,0,7)});
        DrawSiegeLines(stackalloc Vector2[]{P(-13,-8,8),P(-3,-8,8),P(-13,8,8),P(-3,8,8)},team,2.5f,true);
        DrawSiegeLines(stackalloc Vector2[]{P(-13,-4,8),P(-6,-4,8),P(-13,0,8),P(-6,0,8),P(-13,4,8),P(-6,4,8)},UnitArtPalette.C3d5364,2,true);
        DrawSiegePlates(UnitArtPalette.C354c60,stackalloc Vector2[]{P(-5,-5,8),P(6,-5,8),P(9,0,8),P(6,5,8),P(-5,5,8)},
            UnitArtPalette.Cddd1b6,stackalloc Vector2[]{P(-5,-5,15),P(4,-5,15),P(8,0,15),P(4,5,15),P(-5,5,15),P(-8,0,15)});
        void Wall(float ax,float ay,float bx,float by)
        {
            var normal=facing*(by-ay)-side*(bx-ax);
            if(normal.X+normal.Y<=0)return;
            siegeWalls.Add(normal.X>normal.Y?UnitArtPalette.C988a71:UnitArtPalette.C665e50,
                P(ax,ay,8),P(bx,by,8),P(bx,by,15),P(ax,ay,15));
        }
        Wall(-5,-5,4,-5);Wall(4,-5,8,0);Wall(8,0,4,5);
        Wall(4,5,-5,5);Wall(-5,5,-8,0);Wall(-8,0,-5,-5);
        siegeWalls.Flush(this);
        DrawLine(P(-5,-3,16),P(-5,3,16),team,2.5f,true);
        // Reinforced barrel sleeve and two exposed accelerator rails.
        DrawLine(P(2,0,14),P(33,0,18),UnitArtPalette.C283e51,7,true);
        DrawLine(P(3,0,16),P(30,0,20),UnitArtPalette.C91a9bb,3,true);
        DrawSiegeLines(stackalloc Vector2[]{P(10,-2,16),P(29,-2,20),P(10,2,16),P(29,2,20)},team,1.2f,true);
        DrawLine(P(30,-3,20),P(30,3,20),UnitArtPalette.Cd8e2e9,2.5f,true);
        var muzzle=position+SiegeMuzzleOffset(VisualFacing(unit));
        DrawLine(muzzle+(P(0,-2)-position),muzzle+(P(0,2)-position),UnitArtPalette.C172938,3,true);
    }
}
