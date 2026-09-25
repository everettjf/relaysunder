// CoastPresentation.cs — 准备并绘制连续岸线表现。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：PrepareCoastPresentation、DrawContinuousCoast。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// 本分文件负责：准备并绘制连续岸线表现；与同名 partial 类型共享状态。
public partial class Main
{
    private Vector2[] coastWorld=Array.Empty<Vector2>(),coastScreen=Array.Empty<Vector2>();
    private Color[] coastColors=Array.Empty<Color>();
    private int[] coastIndices=Array.Empty<int>();
    private Vector2[] coastFoamWorld=Array.Empty<Vector2>(),coastFoamScreen=Array.Empty<Vector2>();
    private bool waterLegacyPresentation;

    // Smooth only the shared visual boundary. Tile centers and simulation topology stay untouched.
    // Clamp displacement so narrow channels and shipyard placement remain legible.
    private void PrepareCoastPresentation()
    {
        var neighbors=new Dictionary<Vector2,HashSet<Vector2>>();
        var normals=new Dictionary<Vector2,Vector2>();
        var edges=new List<(Vector2 A,Vector2 B)>();
        foreach(var shore in waterShore)
        {
            var middle=(Vector2)shore.Tile+(Vector2)shore.Direction*.5f;
            var tangent=shore.Direction.X==0?new Vector2(.5f,0):new Vector2(0,.5f);
            var a=middle-tangent;var b=middle+tangent;edges.Add((a,b));
            foreach(var (point,other) in new[]{(a,b),(b,a)})
            {
                if(!neighbors.TryGetValue(point,out var adjacent))neighbors[point]=adjacent=new();
                adjacent.Add(other);normals.TryGetValue(point,out var normal);
                normals[point]=normal+(Vector2)shore.Direction;
            }
        }
        var smoothed=neighbors.Keys.ToDictionary(p=>p,p=>p);
        for(int iteration=0;iteration<3;iteration++)
        {
            var next=new Dictionary<Vector2,Vector2>(smoothed);
            foreach(var pair in neighbors)
            {
                if(pair.Value.Count!=2)continue; // Preserve endpoints and ambiguous diagonal contacts.
                var mean=Vector2.Zero;foreach(var adjacent in pair.Value)mean+=smoothed[adjacent]*.5f;
                var candidate=smoothed[pair.Key].Lerp(mean,.65f);
                next[pair.Key]=pair.Key+(candidate-pair.Key).LimitLength(.35f);
            }
            smoothed=next;
        }
        if(!legacyTerrainBands)
            for(int i=0;i<waterWorld.Length;i++)
                if(smoothed.TryGetValue(waterWorld[i],out var point))waterWorld[i]=point;
        var points=new List<Vector2>();var colors=new List<Color>();var indices=new List<int>();
        var foam=new List<Vector2>();
        var sand=TerrainPalette.Shore(sim.Map.Style);
        foreach(var edge in edges)
        {
            var a=smoothed[edge.A];var b=smoothed[edge.B];
            var na=normals[edge.A].Normalized();var nb=normals[edge.B].Normalized();
            int start=points.Count;
            // Narrow wet edge fading into dry ground; no opaque tile-wide sand rectangles.
            points.AddRange(new[]{a,b,b+nb*.7f,a+na*.7f});
            colors.AddRange(new[]{new Color(sand,.62f),new Color(sand,.62f),new Color(sand,0),new Color(sand,0)});
            indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            foam.Add(a);foam.Add(b);
        }
        coastWorld=points.ToArray();coastScreen=new Vector2[points.Count];coastColors=colors.ToArray();coastIndices=indices.ToArray();
        coastFoamWorld=foam.ToArray();coastFoamScreen=new Vector2[foam.Count];
    }
    private void DrawContinuousCoast()
    {
        if(coastIndices.Length==0)return;
        for(int i=0;i<coastWorld.Length;i++)coastScreen[i]=Project(coastWorld[i]);
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),coastIndices,coastScreen,coastColors);
        for(int i=0;i<coastFoamWorld.Length;i++)coastFoamScreen[i]=Project(coastFoamWorld[i]);
        DrawMultiline(coastFoamScreen,new Color(.65f,.87f,.82f,.18f),.8f,true);
    }
}
