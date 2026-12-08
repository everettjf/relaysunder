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
    // Canvas-local projection is static between topology/origin changes. Camera
    // pan/zoom is applied by the canvas transform, never baked into these arrays.
    private Vector2 coastProjectionOrigin=new(float.NaN,float.NaN);
    private bool waterLegacyPresentation;
    private readonly List<(Vector2 A,Vector2 B,Vector2 Inward)> quayEdges=new();
    private readonly Vector2[] quayQuad=new Vector2[4];
    // Shared by the water mesh and the later depth-sorted terrain faces. Moving
    // only water leaves unsmoothed land corners painting back over the shoreline.
    private Dictionary<Vector2,Vector2> coastSurfaceVertices=new();
    private Vector2 CoastSurfaceVertex(Vector2 point)=>
        !legacyTerrainBands&&waterWorldOwner==sim&&coastSurfaceVertices.TryGetValue(point,out var smooth)?smooth:point;

    // Rebuilt with the water mesh. Authored bridge banks survive a span collapse;
    // the deck and navigation continue to use the live bridge state.
    private Vector2? districtBank;
    private bool sandyDistrict;
    private readonly HashSet<Vector2I> bridgeBankCells=new();
    private void PrepareWaterfrontBanks()
    {
        var map=sim.Map;
        sandyDistrict=map.Name=="Verdant Coast";
        districtBank=map.Name switch
        {
            "Sunken Megalopolis"=>new Vector2(186.5f,161),
            "Verdant Coast"=>new Vector2(41,108.5f),
            _=>null
        };
        bridgeBankCells.Clear();
        foreach(var span in map.AuthoredBridges??Array.Empty<MapBridgeSpan>())
            foreach(var end in new[]{span.EndA,span.EndB})
                for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)
                    if(x*x+y*y<=5)bridgeBankCells.Add(end+new Vector2I(x,y));
    }
    private bool WaterfrontBank(Vector2 point)=>
        (districtBank is {} bank&&point.DistanceSquaredTo(bank)<=26*26)||bridgeBankCells.Contains(Simulation.Cell(point));
    private bool QuayAt(Vector2 point)=>
        (districtBank is {} bank&&point.DistanceSquaredTo(bank)<(sandyDistrict?9:49))||bridgeBankCells.Contains(Simulation.Cell(point));

    // Smooth only the shared visual boundary. Tile centers and simulation topology stay untouched.
    // Clamp displacement so narrow channels and shipyard placement remain legible.
    private void PrepareCoastPresentation()
    {
        quayEdges.Clear();
        var urbanCells=new HashSet<Vector2I>();
        // Harden only shore next to authored city footprints. This is surface art;
        // neither the navigable water cells nor the inland collision boundary move.
        foreach(var item in sim.Map.Landscape??Array.Empty<LandscapeObject>())
        {
            if(item.Kind<LandscapeObjectKind.Apartment)continue;
            var cell=Simulation.Cell(item.Position);
            for(int y=-2;y<item.Footprint.Y+2;y++)for(int x=-2;x<item.Footprint.X+2;x++)
                urbanCells.Add(cell+new Vector2I(x,y));
        }
        var neighbors=new Dictionary<Vector2,HashSet<Vector2>>();
        var normals=new Dictionary<Vector2,Vector2>();
        var edges=new List<(Vector2 A,Vector2 B,Vector2 Inward,bool Urban)>();
        foreach(var shore in waterShore)
        {
            var middle=(Vector2)shore.Tile+(Vector2)shore.Direction*.5f;
            var tangent=shore.Direction.X==0?new Vector2(.5f,0):new Vector2(0,.5f);
            var a=middle-tangent;var b=middle+tangent;
            edges.Add((a,b,shore.Direction,urbanCells.Contains(shore.Tile+shore.Direction)));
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
        coastSurfaceVertices=smoothed;
        if(!legacyTerrainBands)
            for(int i=0;i<waterWorld.Length;i++)
                if(smoothed.TryGetValue(waterWorld[i],out var point))waterWorld[i]=point;
        var points=new List<Vector2>();var colors=new List<Color>();var indices=new List<int>();
        var foam=new List<Vector2>();
        var sand=TerrainPalette.Shore(sim.Map.Style);
        foreach(var edge in edges)
        {
            var a=smoothed[edge.A];var b=smoothed[edge.B];
            var middle=(a+b)*.5f;
            bool waterfront=!legacyEnvironment&&WaterfrontBank(middle);
            bool promenade=waterfront&&QuayAt(middle);
            var na=normals[edge.A].Normalized();var nb=normals[edge.B].Normalized();
            if((edge.Urban||promenade)&&!legacyEnvironment)
            {
                quayEdges.Add((a,b,edge.Inward));
                continue;
            }
            int start=points.Count;
            // Continuous damp-to-dry bands share the same smoothed boundary as
            // water and terrain. A dark narrow contact replaces the luminous rim;
            // the outer shore fades out without covering another full land tile.
            bool beach=waterfront&&sandyDistrict;
            var dry=beach?new Color("e2c789"):sand;
            var wet=beach?new Color("916f49"):sand.Darkened(.48f);
            float width=beach?1.4f:1;
            points.AddRange(new[]{a,b,a+na*.18f,b+nb*.18f,a+na*(.52f*width),b+nb*(.52f*width),a+na*(.9f*width),b+nb*(.9f*width)});
            colors.AddRange(new[]{new Color(wet,beach?.87f:.56f),new Color(wet,beach?.87f:.56f),new Color(wet,beach?.65f:.38f),new Color(wet,beach?.65f:.38f),
                new Color(dry,beach?.72f:.24f),new Color(dry,beach?.72f:.24f),new Color(dry,0),new Color(dry,0)});
            for(int band=0;band<3;band++)
            {
                int at=start+band*2;
                indices.AddRange(new[]{at,at+1,at+3,at,at+3,at+2});
            }
            if(beach)
            {
                // The last sliver of wet sand lies under shallow water. Adjacent
                // edges share both endpoint normals, including below raised banks.
                int lip=points.Count;
                points.AddRange(new[]{a-na*.30f,b-nb*.30f,a,b});
                var submerged=new Color(wet.Lerp(new Color("82a89a"),.45f),.65f);
                colors.AddRange(new[]{new Color(submerged,0),new Color(submerged,0),submerged,submerged});
                indices.AddRange(new[]{lip,lip+1,lip+3,lip,lip+3,lip+2});
            }
            if(waterfront&&!beach)
            {
                // Face colours give each low riprap stone a lit crown and a wet
                // underside. Bake once with the shore, never consult gameplay RNG.
                int seed=TileHash((int)(2*edge.A.X),(int)(2*edge.A.Y),471)&int.MaxValue;
                var along=(b-a).Normalized();
                for(int stone=0;stone<3;stone++)
                {
                    float t=(stone+.28f+(seed>>(stone*3)&3)*.055f)/3;
                    var normal=na.Lerp(nb,t).Normalized();
                    var center=a.Lerp(b,t)+normal*(.05f+(seed>>(stone*4)&7)*.035f);
                    float radius=.12f+(seed>>(stone*3)&3)*.031f;
                    var rim=center+normal*radius;
                    int f=points.Count;
                    points.AddRange(new[]{center-along*radius,center-normal*radius*.76f,
                        center+along*radius*1.2f,rim,center+normal*.026f});
                    var light=new Color("b9ac8e").Darkened((seed>>(stone*3)&7)*.032f);
                    colors.AddRange(new[]{light.Darkened(.20f),light.Darkened(.46f),light.Darkened(.28f),light,light.Lightened(.085f)});
                    indices.AddRange(new[]{f,f+1,f+4,f+1,f+2,f+4,f+2,f+3,f+4,f+3,f,f+4});
                }
            }
            foam.Add(a);foam.Add(b);
        }
        coastWorld=points.ToArray();coastScreen=new Vector2[points.Count];coastColors=colors.ToArray();coastIndices=indices.ToArray();
        coastFoamWorld=foam.ToArray();coastFoamScreen=new Vector2[foam.Count];
        coastProjectionOrigin=new(float.NaN,float.NaN);
    }
    private void DrawContinuousCoast()
    {
        if(coastIndices.Length==0&&quayEdges.Count==0)return;
        bool projectCoast=coastProjectionOrigin!=origin;
#if DIAGNOSTICS
        projectCoast|=drawFullWaterReference;
#endif
        if(projectCoast)
        {
            for(int i=0;i<coastWorld.Length;i++)coastScreen[i]=Project(coastWorld[i]);
            for(int i=0;i<coastFoamWorld.Length;i++)coastFoamScreen[i]=Project(coastFoamWorld[i]);
            coastProjectionOrigin=origin;
        }
        if(coastIndices.Length>0)RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),coastIndices,coastScreen,coastColors);
        if(coastFoamScreen.Length>0)DrawMultiline(coastFoamScreen,new Color(.65f,.87f,.82f,.18f),.8f,true);
        foreach(var edge in quayEdges)
        {
            var a=Project(edge.A);var b=Project(edge.B);
            if(!EnvironmentOnScreen((a+b)*.5f,70))continue;
            // Camera-facing wall drops into water; rear banks show only their cap.
            // Keeping the wall within eight projected pixels avoids implying a new land tile.
            if(edge.Inward.X+edge.Inward.Y<0)
            {
                quayQuad[0]=a;quayQuad[1]=b;quayQuad[2]=b+new Vector2(0,8);quayQuad[3]=a+new Vector2(0,8);
                DrawColoredPolygon(quayQuad,new Color("47545b"));
                DrawLine(a+new Vector2(0,7),b+new Vector2(0,7),new Color("1b363f"),2,true);
                var joint=a.Lerp(b,.5f);
                DrawLine(joint+new Vector2(0,1),joint+new Vector2(0,7),new Color("323f45"),1,true);
            }
            quayQuad[0]=a;quayQuad[1]=b;
            quayQuad[2]=Project(edge.B+edge.Inward*.36f);quayQuad[3]=Project(edge.A+edge.Inward*.36f);
            DrawColoredPolygon(quayQuad,sim.Map.Style==TerrainStyle.Snow?new Color("cbd7d8"):new Color("a7a99d"));
            DrawLine(a,b,new Color("d2cbb3"),1.3f,true);
            if(WaterfrontBank(edge.A))
            {
                // Mortar divisions cross the cap. A rubbed copper mooring plate
                // every fourth block identifies the port even on the rear bank.
                var land=Project(edge.A+edge.Inward*.36f);
                DrawLine(a,land,new Color("565a52"),1,true);
                if((TileHash((int)(edge.A.X*2),(int)(edge.A.Y*2),917)&3)==0)
                {
                    var plate=a.Lerp(land,.55f);
                    DrawCircle(plate,2.5f,new Color("485858"));
                    DrawCircle(plate+new Vector2(-.5f,-.8f),1.5f,new Color("bfa575"));
                }
            }
        }
    }
}
