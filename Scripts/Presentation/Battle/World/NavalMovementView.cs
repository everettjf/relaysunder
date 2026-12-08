// NavalMovementView.cs — 缓存分块水面、按视口更新波纹并绘制舰艇几何。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：PrepareWaterGeometry、DrawWater、FrigateHullTriangles、DrawFrigate。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：缓存并绘制水面和舰艇几何；与同名 partial 类型共享状态。
public partial class Main
{
    private Vector2[] waterVertices=System.Array.Empty<Vector2>();
    private Color[] waterColors=System.Array.Empty<Color>();
    private int[] waterIndices=System.Array.Empty<int>();
    private static readonly Vector2[] WaterCorners={new(-.5f,-.5f),new(.5f,-.5f),new(.5f,.5f),new(-.5f,.5f)};
    private Vector4 waterPhaseCosts;
    private Vector2[] waterWorld=System.Array.Empty<Vector2>();
    private Color[] waterBaseColors=System.Array.Empty<Color>();
    private readonly System.Collections.Generic.HashSet<Vector2I> cachedWater=new();
    private readonly System.Collections.Generic.List<(Vector2I Tile,Vector2I Direction)> waterShore=new();
    private static readonly Vector2I[] ShoreDirections={Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right};
    private Simulation? waterWorldOwner;
    private Vector2 waterProjectionOrigin=new(float.NaN,float.NaN);
    private readonly Vector2[] waterRipple=new Vector2[5];
    private Vector2[] waterRippleSegments=System.Array.Empty<Vector2>();
    private Color[] waterRippleColors=System.Array.Empty<Color>();
    // Renderer-owned chunks retain global vertex identities after shore smoothing.
    // Duplicate boundary vertices use identical coordinates/colors, so culling
    // cannot open seams or change collision. Rebuilt only with water topology.
    private sealed class WaterDrawChunk
    {
        public int[] SourceVertices=System.Array.Empty<int>(),Indices=System.Array.Empty<int>();
        // World-space texture coordinates for the sheen overlay (WaterSheen.cs); built on first use.
        public Vector2[]? Uvs;
        public Vector2I[] Tiles=System.Array.Empty<Vector2I>();
        public Vector2[] Vertices=System.Array.Empty<Vector2>();
        public Color[] Colors=System.Array.Empty<Color>();
        public Rect2 Bounds;
        public bool Visible;
    }
    private readonly System.Collections.Generic.List<WaterDrawChunk> waterChunks=new();
    private int waterVerticesShaded,waterTilesVisited,waterChunksDrawn;
#if DIAGNOSTICS
    private bool drawFullWaterReference;
#endif
    private void BuildWaterDrawChunks()
    {
        waterChunks.Clear();
        foreach(var group in sim.Water.Select((tile,index)=>(Tile:tile,Index:index)).GroupBy(p=>new Vector2I(p.Tile.X/16,p.Tile.Y/16)))
        {
            var source=new System.Collections.Generic.List<int>();
            var indices=new System.Collections.Generic.List<int>();
            var local=new System.Collections.Generic.Dictionary<int,int>();
            foreach(var tile in group)for(int corner=0;corner<6;corner++)
            {
                int global=waterIndices[tile.Index*6+corner];
                if(!local.TryGetValue(global,out int vertex))
                {vertex=source.Count;source.Add(global);local.Add(global,vertex);}
                indices.Add(vertex);
            }
            waterChunks.Add(new WaterDrawChunk{SourceVertices=source.ToArray(),Indices=indices.ToArray(),
                Tiles=group.Select(p=>p.Tile).ToArray(),Vertices=new Vector2[source.Count],Colors=new Color[source.Count]});
        }
    }
    private Color AnimatedWaterColor(int index,float waterTime)
    {
        var position=waterWorld[index];
        float swell=legacyTerrainBands
            ?Mathf.Sin(position.X*1.7f+position.Y*.8f-waterTime*.35f)*.035f+Mathf.Sin(position.X*.6f-position.Y*2.1f+waterTime*.23f)*.025f
            :Mathf.Sin(position.X*.32f+position.Y*.18f-waterTime*.35f)*.025f+Mathf.Sin(position.X*.16f-position.Y*.29f+waterTime*.23f)*.02f;
        return waterBaseColors[index].Lightened(swell);
    }
    // Rocks and occupied building lots remain land. Navigation eligibility must
    // not decide shoreline geometry or change it after an unseen destruction.
    private bool IsWaterBankLand(Vector2I cell)=>cell.X>=0&&cell.Y>=0&&cell.X<sim.Width&&cell.Y<sim.Height&&!sim.Water.Contains(cell);
    private void PrepareWaterGeometry()
    {
        // Saves, map changes and diagnostic edits can replace equal-sized water topology.
        // Collision-only changes do not invalidate this presentation cache.
        if(waterLegacyPresentation==legacyTerrainBands&&waterWorldOwner==sim&&cachedWater.SetEquals(sim.Water))return;
        waterLegacyPresentation=legacyTerrainBands;waterWorldOwner=sim;cachedWater.Clear();cachedWater.UnionWith(sim.Water);
        PrepareWaterfrontBanks();
        waterShore.Clear();
        var positions=new System.Collections.Generic.List<Vector2>();
        var baseColors=new System.Collections.Generic.List<Color>();
        var shared=new System.Collections.Generic.Dictionary<Vector2,int>();
        waterIndices=new int[sim.Water.Count*6];waterProjectionOrigin=new(float.NaN,float.NaN);
        var (deep,shelf)=TerrainPalette.Water(sim.Map.Style);
        int tileIndex=0;var quad=new int[4];
        foreach(var tile in sim.Water)
        {
            for(int cornerIndex=0;cornerIndex<WaterCorners.Length;cornerIndex++)
            {
                var position=(Vector2)tile+WaterCorners[cornerIndex];
                if(!shared.TryGetValue(position,out int vertex))
                {
                    float coast=0;
                    for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)
                    {
                        var cell=new Vector2I(Mathf.RoundToInt(position.X)+x,Mathf.RoundToInt(position.Y)+y);
                        if(IsWaterBankLand(cell))coast=Mathf.Max(coast,Mathf.Clamp(1-position.DistanceTo(cell)/2.2f,0,1));
                    }
                    vertex=positions.Count;shared.Add(position,vertex);
                    var color=deep.Lerp(shelf,coast);
                    if(!legacyTerrainBands&&!legacyEnvironment&&WaterfrontBank(position))
                    {
                        // Shade the existing shared mesh instead of overlapping ribbons.
                        // A bounded distance field makes shallow coves continuous at corners.
                        float distance=5;
                        var first=new Vector2I(Mathf.FloorToInt(position.X),Mathf.FloorToInt(position.Y));
                        for(int dy=-4;dy<=5;dy++)for(int dx=-4;dx<=5;dx++)
                        {
                            var cell=first+new Vector2I(dx,dy);
                            if(IsWaterBankLand(cell))distance=Mathf.Min(distance,position.DistanceTo(cell));
                        }
                        float shallow=1-Mathf.SmoothStep(.65f,4.8f,distance);
                        color=color.Lerp(new Color("5e9d90"),shallow*.85f);
                    }
                    positions.Add(position);baseColors.Add(color);
                }
                quad[cornerIndex]=vertex;
            }
            int t=tileIndex++*6;
            waterIndices[t]=quad[0];waterIndices[t+1]=quad[1];waterIndices[t+2]=quad[2];
            waterIndices[t+3]=quad[0];waterIndices[t+4]=quad[2];waterIndices[t+5]=quad[3];
            foreach(var direction in ShoreDirections)if(IsWaterBankLand(tile+direction))waterShore.Add((tile,direction));
        }
        waterWorld=positions.ToArray();waterBaseColors=baseColors.ToArray();
        PrepareCoastPresentation();
        waterVertices=new Vector2[waterWorld.Length];waterColors=new Color[waterWorld.Length];
        BuildWaterDrawChunks();
        waterRippleSegments=new Vector2[sim.Water.Count*8];waterRippleColors=new Color[sim.Water.Count*4];
    }
    private void DrawWater()
    {
        if(sim.Water.Count==0)return;
        float waterTime=reduceEnvironmentMotion?0:sim.Time;
        long waterStage=metrics.measureDrawSubmission?System.Diagnostics.Stopwatch.GetTimestamp():0;
        PrepareWaterGeometry();
        if(waterProjectionOrigin!=origin)
        {
            for(int i=0;i<waterWorld.Length;i++)waterVertices[i]=Project(waterWorld[i]);
            foreach(var chunk in waterChunks)
            {
                for(int i=0;i<chunk.SourceVertices.Length;i++)chunk.Vertices[i]=waterVertices[chunk.SourceVertices[i]];
                chunk.Bounds=new Rect2(chunk.Vertices[0],Vector2.Zero);
                foreach(var point in chunk.Vertices)chunk.Bounds=chunk.Bounds.Expand(point);
            }
            waterProjectionOrigin=origin;
        }
        // Use current camera bounds every frame, including after a pan or zoom.
        float margin=48*camera.Zoom;
        var view=new Rect2(new Vector2(-margin,-margin),ScreenSize+new Vector2(margin*2,margin*2));
        bool fullReference=false;
#if DIAGNOSTICS
        fullReference=drawFullWaterReference;
#endif
        waterVerticesShaded=0;waterTilesVisited=0;waterChunksDrawn=0;
        foreach(var chunk in waterChunks)
        {
            var a=CameraPoint(chunk.Bounds.Position);var b=CameraPoint(chunk.Bounds.End);
            chunk.Visible=view.Intersects(new Rect2(a,b-a));
            if(!chunk.Visible||fullReference)continue;
            for(int i=0;i<chunk.SourceVertices.Length;i++)chunk.Colors[i]=AnimatedWaterColor(chunk.SourceVertices[i],waterTime);
            waterVerticesShaded+=chunk.SourceVertices.Length;
        }
        if(fullReference)
        {
            for(int i=0;i<waterWorld.Length;i++)waterColors[i]=AnimatedWaterColor(i,waterTime);
            waterVerticesShaded=waterWorld.Length;
        }
        if(metrics.measureDrawSubmission){waterPhaseCosts.X=(float)System.Diagnostics.Stopwatch.GetElapsedTime(waterStage).TotalMilliseconds;waterStage=System.Diagnostics.Stopwatch.GetTimestamp();}
        if(fullReference)RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),waterIndices,waterVertices,waterColors);
        else foreach(var chunk in waterChunks)
        {
            if(!chunk.Visible)continue;
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),chunk.Indices,chunk.Vertices,chunk.Colors);
            waterChunksDrawn++;
        }
        if(!fullReference)DrawWaterSheen(waterTime);
        if(metrics.measureDrawSubmission){waterPhaseCosts.Y=(float)System.Diagnostics.Stopwatch.GetElapsedTime(waterStage).TotalMilliseconds;waterStage=System.Diagnostics.Stopwatch.GetTimestamp();}
        // Keep a generous margin around the viewport: shoreline strokes and ripples
        // can extend beyond a tile center. Panning/zooming always uses current bounds.
        if(!legacyTerrainBands)DrawContinuousCoast();
        else foreach(var shore in waterShore)
        {
            var p=Project(shore.Tile);
            if(!view.HasPoint(CameraPoint(p)))continue;
            var midpoint=(p+Project(shore.Tile+shore.Direction))*.5f;
            var edge=shore.Direction.X!=0?new Vector2(10.5f,-6):new Vector2(10.5f,6);
            DrawLine(midpoint-edge,midpoint+edge,new Color("456b69"),2,true);
            float foam=.16f+.1f*Mathf.Sin(waterTime*.7f+shore.Tile.X*.9f+shore.Tile.Y);
            DrawLine(midpoint-edge+new Vector2(0,1),midpoint+edge+new Vector2(0,1),new Color(.65f,.87f,.82f,foam),1,true);
        }
        if(metrics.measureDrawSubmission){waterPhaseCosts.Z=(float)System.Diagnostics.Stopwatch.GetElapsedTime(waterStage).TotalMilliseconds;waterStage=System.Diagnostics.Stopwatch.GetTimestamp();}
        int ripplePointCount=0,rippleColorCount=0;
        void AppendRipple(Vector2I tile)
        {
            waterTilesVisited++;
            if(!view.HasPoint(CameraPoint(Project(tile))))return;
            float phase=tile.X*2.39f+tile.Y*5.17f;
            float shimmer=Mathf.Pow(Mathf.Max(0,Mathf.Sin(phase+waterTime*.55f)),3);
            if(shimmer>.08f)
            {
                for(int i=0;i<waterRipple.Length;i++)
                {
                    float offset=(i-2)*.11f;
                    waterRipple[i]=Project((Vector2)tile+new Vector2(offset,-offset+.06f*Mathf.Sin(phase+i*.8f+waterTime*.4f)));
                }
                var color=new Color(.42f,.73f,.79f,.22f*shimmer);
                for(int i=0;i<waterRipple.Length-1;i++)
                {
                    waterRippleSegments[ripplePointCount++]=waterRipple[i];
                    waterRippleSegments[ripplePointCount++]=waterRipple[i+1];
                    waterRippleColors[rippleColorCount++]=color;
                }
            }
        }
        if(fullReference)foreach(var tile in sim.Water)AppendRipple(tile);
        else foreach(var chunk in waterChunks)
            if(chunk.Visible)foreach(var tile in chunk.Tiles)AppendRipple(tile);
        if(ripplePointCount>0)DrawMultilineColors(
            new System.ReadOnlySpan<Vector2>(waterRippleSegments,0,ripplePointCount),
            new System.ReadOnlySpan<Color>(waterRippleColors,0,rippleColorCount),.7f,true);
        if(metrics.measureDrawSubmission)waterPhaseCosts.W=(float)System.Diagnostics.Stopwatch.GetElapsedTime(waterStage).TotalMilliseconds;
    }
    private readonly Vector2[] frigateHullVertices=new Vector2[27];
    private readonly Color[] frigateHullColors=new Color[27];
    private static readonly int[] FrigateHullIndices=FrigateHullTriangles();
    private static int[] FrigateHullTriangles()
    {
        var indices=new System.Collections.Generic.List<int>();int offset=0;
        foreach(int count in new[]{7,7,7,6})
        {for(int i=1;i<count-1;i++){indices.Add(offset);indices.Add(offset+i);indices.Add(offset+i+1);}offset+=count;}
        return indices.ToArray();
    }
    private readonly ProjectedQuadBatch frigateBridgeBatch=new(3);
    private readonly Vector2[] frigateLaunchLines=new Vector2[8];
    // Match the quantized atlas frame. Shot endpoints retain aim after the ship moves.
    private Vector2 NavalMuzzleOffset(Vector2 heading,Faction faction,Kind ship=Kind.Tidebreaker)
    {
        if(factionAircraftAtlasEnabled&&factionRenderedBodies.TryGetValue((faction,ship),out var atlas)&&atlas.MuzzleOffsets is {} muzzles)
            return muzzles[TankDirectionIndex(heading,atlas.Directions)];
        if(heading.LengthSquared()<.001f)heading=Vector2.Right;
        heading=heading.Normalized();
        var screen=new Vector2(heading.X-heading.Y,(heading.X+heading.Y)*.57f);
        return screen*7-new Vector2(0,6)+screen.Normalized()*13;
    }
    private void DrawFrigate(Unit ship,Vector2 p,Color color)
    {
        var heading=ship.Path.Count>0&&(ship.Action is "move" or "retreat")?ship.Path[0]-ship.Position:VisualFacing(ship);
        if(heading.LengthSquared()<.001f)heading=Vector2.Right;
        heading=heading.Normalized();var lateral=new Vector2(-heading.Y,heading.X);
        Vector2 Screen(Vector2 v)=>new(v.X-v.Y,(v.X+v.Y)*.57f);
        Vector2 P(float x,float y,float z=0)=>p+Screen(heading*x+lateral*y)-new Vector2(0,z);
        var dark=new Color("29383e");var armor=new Color("d2c6ac");var trim=new Color("9b907b");
        void Face(int offset,Color fill,params Vector2[] points)
        {for(int i=0;i<points.Length;i++){frigateHullVertices[offset+i]=points[i];frigateHullColors[offset+i]=fill;}}
        Face(7,dark,P(23,0),P(12,-8),P(-19,-8),P(-24,-5),P(-24,5),P(-19,8),P(12,8));
        for(int i=0;i<7;i++){frigateHullVertices[i]=frigateHullVertices[i+7]+new Vector2(0,3);frigateHullColors[i]=new Color(0,.04f,.06f,.55f);}
        Face(14,armor,P(23,0,3),P(11,-7,3),P(-19,-7,3),P(-23,-4,3),P(-23,4,3),P(-19,7,3),P(11,7,3));
        Face(21,dark,P(14,0,3.2f),P(8,-5,3.2f),P(-19,-5,3.2f),P(-21,0,3.2f),P(-19,5,3.2f),P(8,5,3.2f));
        // Four convex planar faces, retaining shadow/hull/deck order in one submission.
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),FrigateHullIndices,frigateHullVertices,frigateHullColors);
        DrawLine(P(11,-7,3),P(-19,-7,3),trim,1,true);
        DrawLine(P(11,7,3),P(-19,7,3),color,1.5f,true);
        // Raised armored bridge, with glazed forward face and radar mast.
        // Select camera-facing walls after rotation; fixed local sides leave the
        // bridge open when the ship turns away from its initial heading.
        void BridgeWall(float ax,float ay,float bx,float by)
        {
            var normal=heading*(by-ay)-lateral*(bx-ax);
            if(normal.X+normal.Y<=0)return;
            frigateBridgeBatch.Add(normal.X>normal.Y?trim:new Color("6d6455"),
                P(ax,ay,3),P(bx,by,3),P(bx,by,10),P(ax,ay,10));
        }
        BridgeWall(-10,-4,-2,-4);BridgeWall(-2,-4,-2,4);
        BridgeWall(-2,4,-10,4);BridgeWall(-10,4,-10,-4);
        frigateBridgeBatch.Add(armor,P(-10,-4,10),P(-2,-4,10),P(-2,4,10),P(-10,4,10));
        frigateBridgeBatch.Flush(this);
        if(heading.X+heading.Y>0)
            DrawLine(P(-1.8f,-3,8),P(-1.8f,3,8),new Color("77dfe5"),2,true);
        DrawLine(P(-8,0,10),P(-8,0,18),dark,2,true);
        DrawLine(P(-8,-4,17),P(-8,4,17),trim,2,true);
        DrawCircle(P(-8,0,18),1.3f,color);
        // Recessed launch cells and aft propulsion strips.
        int launchPoint=0;
        for(int column=0;column<2;column++)for(int row=0;row<2;row++)
        {
            float x=-17+column*3,y=-2+row*4;
            frigateLaunchLines[launchPoint++]=P(x,y-1,4);
            frigateLaunchLines[launchPoint++]=P(x,y+1,4);
        }
        DrawMultiline(frigateLaunchLines,trim,2,true);
        DrawLine(P(-23,-3,3),P(-23,3,3),new Color("80eaff"),2,true);
        var turret=P(7,0,6);DrawCircle(turret+new Vector2(0,1),4.7f,dark);DrawCircle(turret,3.7f,armor);
        var aim=Screen(VisualFacing(ship).Normalized()).Normalized();
        DrawLine(turret,turret+aim*13,dark,3.5f,true);DrawLine(turret,turret+aim*12,trim,1.5f,true);
        if(ship.Path.Count>0&&(ship.Action is "move" or "retreat"))
        {
            DrawLine(P(-24,-5),P(-34,-9),new Color(.5f,.9f,1,.4f),2,true);
            DrawLine(P(-24,5),P(-34,9),new Color(.5f,.9f,1,.4f),2,true);
        }
    }
}
