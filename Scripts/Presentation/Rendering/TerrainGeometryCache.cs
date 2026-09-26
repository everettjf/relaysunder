// TerrainGeometryCache.cs — 拥有地形几何与复用缓冲，按世界和地图状态失效重建。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Ensure、Invalidate、BuildTerrainVariation。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

// Cached world-space geometry and reusable projection buffers; rebuilt only on invalidation.
internal sealed class TerrainGeometryCache
{
    private Simulation sim=null!;
    private readonly HashSet<Vector2I> visualRocks=new();
    public IReadOnlySet<Vector2I> VisualRocks=>visualRocks;
    /// <summary>仅用于装饰生成的地面；保留办公楼原基础，不授权寻路或建造使用。</summary>
    public bool VisualTerrain(Vector2I cell)=>cell.X>=0&&cell.Y>=0&&cell.X<sim.Width&&cell.Y<sim.Height&&
        !visualRocks.Contains(cell)&&!sim.Water.Contains(cell);
    private int rockCount=-1;
    private bool legacyBiomes;
    /// <summary>标记几何缓存失效；世界或地形变化后由下一次 Ensure 重建。</summary>
    public void Invalidate()=>rockCount=-1;
    private const float MesaStep=18f;
    private const int MaxRamps=64,MaxDecals=280,MaxSpeckle=900;
    private static readonly Vector2I[] ShoreDirections={Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right};
    private static readonly Vector2I[] RoadDirections={new(1,0),new(-1,0),new(0,1),new(0,-1)};
    public Vector2[][] shorelineRuns=Array.Empty<Vector2[]>();
    public Vector2[][] coastalBands=Array.Empty<Vector2[]>(),coastalBandScreens=Array.Empty<Vector2[]>();
    public Vector2[][] wetlandRuns=Array.Empty<Vector2[]>();
    public Vector2[] wetlandWorld=Array.Empty<Vector2>(),wetlandScreen=Array.Empty<Vector2>();
    public Color[] wetlandColors=Array.Empty<Color>();
    public int[] wetlandTriangles=Array.Empty<int>();
    public Vector2[][] mesaRuns=Array.Empty<Vector2[]>();
    public float[] mesaRunHeight=Array.Empty<float>();
    public byte[] terrainLevel=Array.Empty<byte>();
    public readonly List<Vector2I> terrainRamps=new();
    public int[] mesaOrder=Array.Empty<int>();
    public float[] mesaKeys=Array.Empty<float>();
    public Vector2[][] roads=Array.Empty<Vector2[]>();
    public Decal[] decals=Array.Empty<Decal>();
    public Color terrainBase,terrainBand,terrainShore,terrainRockTop,terrainRockSide,terrainRockRim;
    public Vector2[] terrainVariationWorld=Array.Empty<Vector2>(),terrainVariationScreen=Array.Empty<Vector2>();
    public Color[] terrainVariationColors=Array.Empty<Color>();
    public int[] terrainVariationIndices=Array.Empty<int>();
    /// <summary>地形装饰的缓存几何条目。</summary>
    public readonly struct Decal
    {
        public readonly Vector2 Position;
        public readonly float Size;
        public readonly float Lift;
        public readonly float Alpha;
        public readonly int Kind;
        public Decal(Vector2 position,float size,float lift,float alpha,int kind)
        {Position=position;Size=size;Lift=lift;Alpha=alpha;Kind=kind;}
    }
    private void BuildTerrainVariation()
    {
        const int divisions=48,stride=divisions+1;
        terrainVariationWorld=new Vector2[stride*stride];terrainVariationScreen=new Vector2[stride*stride];
        terrainVariationColors=new Color[stride*stride];terrainVariationIndices=new int[divisions*divisions*6];
        using var noise=new FastNoiseLite{Seed=731,NoiseType=FastNoiseLite.NoiseTypeEnum.SimplexSmooth,Frequency=.028f};
        for(int y=0;y<=divisions;y++)for(int x=0;x<=divisions;x++)
        {
            int i=y*stride+x;var point=new Vector2(-sim.Width-.5f+x*sim.Width*3f/divisions,-sim.Height-.5f+y*sim.Height*3f/divisions);
            terrainVariationWorld[i]=point;
            float value=noise.GetNoise2D(point.X,point.Y);
            terrainVariationColors[i]=new Color(value>=0?terrainBand:terrainBase.Darkened(.35f),MathF.Abs(value)*.42f);
        }
        int offset=0;
        for(int y=0;y<divisions;y++)for(int x=0;x<divisions;x++)
        {
            int a=y*stride+x,b=a+1,c=a+stride,d=c+1;
            terrainVariationIndices[offset++]=a;terrainVariationIndices[offset++]=b;terrainVariationIndices[offset++]=d;
            terrainVariationIndices[offset++]=a;terrainVariationIndices[offset++]=d;terrainVariationIndices[offset++]=c;
        }
    }
    /// <summary>在缓存身份不匹配时重建地形几何，匹配时复用已有数组。</summary>
    public bool Ensure(Simulation world,bool legacyPlanetaryBiomes)
    {
        // Rocks are editable in diagnostic fixtures, so a changed rock count rebuilds the mesas.
        if(sim==world&&rockCount==world.Rocks.Count&&legacyBiomes==legacyPlanetaryBiomes)return false;
        sim=world;rockCount=sim.Rocks.Count;legacyBiomes=legacyPlanetaryBiomes;
        visualRocks.Clear();visualRocks.UnionWith(sim.Rocks);
        // Keep civilian foundations in decorative geometry after collapse. Physical
        // navigation still uses Simulation.Rocks; ruins/last-seen buildings are drawn
        // separately. Otherwise hidden demolition can regenerate streets or grass.
        foreach(var office in sim.Offices)
            for(int x=0;x<office.Plot.Footprint.X;x++)for(int y=0;y<office.Plot.Footprint.Y;y++)
                visualRocks.Add(Simulation.Cell(office.Plot.Position)+new Vector2I(x,y));
        var map=sim.Map;
        terrainBase=TerrainPalette.Ground(map.Style);terrainBand=TerrainPalette.Band(map.Style);terrainShore=TerrainPalette.Shore(map.Style);
        BuildTerrainVariation();
        terrainRockTop=TerrainPalette.Rock(map.Style);terrainRockSide=terrainRockTop.Darkened(.5f);terrainRockRim=terrainRockTop.Lightened(.22f);
        // Shore bands are cached: water never changes during a match, and rows of touching land are
        // merged vertically so a straight coast costs one polygon instead of one per row.
        shorelineRuns=MergeRuns(ShoreCell);
        coastalBands=map.Style==TerrainStyle.Coast&&!legacyPlanetaryBiomes?BuildCoastalBands():Array.Empty<Vector2[]>();
        coastalBandScreens=coastalBands.Select(band=>new Vector2[band.Length]).ToArray();
        var wetlands=(map.Wetlands??Array.Empty<Vector2I>()).ToHashSet();
        wetlandRuns=MergeRuns((x,y)=>wetlands.Contains(new Vector2I(x,y))&&VisualTerrain(new Vector2I(x,y)));
        wetlandWorld=new Vector2[wetlandRuns.Length*4];wetlandScreen=new Vector2[wetlandWorld.Length];
        wetlandColors=new Color[wetlandWorld.Length];wetlandTriangles=new int[wetlandRuns.Length*6];
        for(int run=0;run<wetlandRuns.Length;run++)
        {
            int vertex=run*4,triangle=run*6;
            for(int corner=0;corner<4;corner++)
            {
                wetlandWorld[vertex+corner]=wetlandRuns[run][corner];
                wetlandColors[vertex+corner]=new Color("264e47",.67f);
            }
            wetlandTriangles[triangle]=vertex;wetlandTriangles[triangle+1]=vertex+1;wetlandTriangles[triangle+2]=vertex+2;
            wetlandTriangles[triangle+3]=vertex;wetlandTriangles[triangle+4]=vertex+2;wetlandTriangles[triangle+5]=vertex+3;
        }
        BuildTerrainHeight();
        // One merged run per height level, so every run has a single top face height.
        var runs=new List<Vector2[]>();var heights=new List<float>();
        for(int level=Simulation.MaxElevation;level>=1;level--)
        {
            int before=runs.Count;
            foreach(var run in MergeRuns((x,y)=>HeightAt(x,y)==level&&!sim.IsRamp(new Vector2I(x,y))))runs.Add(run);
            for(int i=before;i<runs.Count;i++)heights.Add(level*MesaStep);
        }
        for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
            if(sim.IsRamp(new Vector2I(x,y))&&VisualTerrain(new Vector2I(x,y))&&sim.ElevationAt(new Vector2I(x,y))>0)
            {runs.Add(TerrainRect(x,x+1,y,y+1));heights.Add(sim.ElevationAt(new Vector2I(x,y))*MesaStep);}
        if(map.LayoutRevision>0)
        {
            runs.Clear();heights.Clear();
            for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
            {
                if(!VisualTerrain(new Vector2I(x,y)))continue;
                int peak=0;
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)peak=Math.Max(peak,sim.ElevationAt(new Vector2I(x+dx,y+dy)));
                if(peak==0)continue;
                runs.Add(TerrainRect(x,x+1,y,y+1));heights.Add(peak*MesaStep);
            }
        }
        mesaRuns=runs.ToArray();mesaRunHeight=heights.ToArray();
        mesaKeys=new float[mesaRuns.Length];mesaOrder=new int[mesaRuns.Length];
        for(int i=0;i<mesaRuns.Length;i++)
        {
            // Depth key: the shallowest cell of the run, so a unit at the same depth is drawn after
            // the plateau beside it while anything further north is drawn before it.
            mesaKeys[i]=mesaRuns[i][0].X+.5f+mesaRuns[i][0].Y+.5f;
            if(sim.ElevationAt(Simulation.Cell(mesaRuns[i][0]+Vector2.One*.5f))>0)mesaKeys[i]-=.01f;
            mesaOrder[i]=i;
        }
        // Painters order: a run with a larger tile sum sits in front of one behind it.
        Array.Sort(mesaOrder,(a,b)=>mesaKeys[a].CompareTo(mesaKeys[b]));
        roads=BuildRoads();
        decals=BuildDecals();
        int high=0;foreach(float height in mesaRunHeight)if(height>MesaStep)high++;
        GD.Print($"TERRAIN_STYLE map={map.Name} style={map.Style} shoreRuns={shorelineRuns.Length} wetlandRuns={wetlandRuns.Length} mesaRuns={mesaRuns.Length} highRuns={high} ramps={terrainRamps.Count} roads={roads.Length} decals={decals.Length} base={terrainBase.ToHtml(false)}");
        return true;
    }
    private void BuildTerrainHeight()
    {
        int cells=sim.Width*sim.Height;
        if(terrainLevel.Length!=cells)terrainLevel=new byte[cells];else System.Array.Clear(terrainLevel);
        foreach(var rock in visualRocks)
        {
            if(rock.X<0||rock.Y<0||rock.X>=sim.Width||rock.Y>=sim.Height)continue;
            // The shipped maps build obstacles as one- and two-cell walls and ridges, so "surrounded on
            // all four sides" would never trigger: the body of a mass is any cell with at least two rock
            // neighbours. Ends, corners of an L and lone pillars stay at the low level, which is what
            // gives a ridge a raised spine and a lone outcrop a flat cap.
            int neighbours=0;
            foreach(var direction in ShoreDirections)if(visualRocks.Contains(rock+direction))neighbours++;
            terrainLevel[rock.Y*sim.Width+rock.X]=(byte)(neighbours>=2?2:1);
        }
        // Map-authored elevation is walkable high ground, so it takes the higher of the two: rocks stay
        // obstacles on top of their own level and a plateau can raise the ground around them.
        for(int index=0;index<terrainLevel.Length;index++)
            if(sim.Elevation[index]>terrainLevel[index])terrainLevel[index]=sim.Elevation[index];
        terrainRamps.Clear();
        for(int y=0;y<sim.Height&&terrainRamps.Count<MaxRamps;y++)
        for(int x=0;x<sim.Width&&terrainRamps.Count<MaxRamps;x++)
        {
            var cell=new Vector2I(x,y);
            if(!VisualTerrain(cell))continue;
            foreach(var direction in ShoreDirections)
            {
                var next=cell+direction;
                byte level=HeightAt(next.X,next.Y);
                if(level<=HeightAt(cell.X,cell.Y))continue;
                // Map-authored ramps join their levels whatever the surrounding rock looks like; the
                // derived scree only appears at the foot of a run long enough to read as a cliff.
                if(sim.RampCell[next.Y*sim.Width+next.X]||sim.RampCell[cell.Y*sim.Width+cell.X]){terrainRamps.Add(cell);break;}
                if(RockRunLength(next,direction)<3)continue;
                terrainRamps.Add(cell);break;
            }
        }
    }
    public int RockRunLength(Vector2I cell,Vector2I direction)
    {
        int length=0;var cursor=cell;
        while(cursor.X>=0&&cursor.Y>=0&&cursor.X<sim.Width&&cursor.Y<sim.Height&&visualRocks.Contains(cursor))
        {length++;cursor+=direction;}
        return length;
    }
    private Vector2[][] MergeRuns(Func<int,int,bool> cell)
    {
        var merged=new List<Vector2[]>();
        var active=new Dictionary<(int Start,int End),int>();
        for(int y=0;y<sim.Height;y++)
        {
            var rowRuns=new List<(int Start,int End)>();
            int x=0;
            while(x<sim.Width)
            {
                if(!cell(x,y)){x++;continue;}
                int start=x;while(x<sim.Width&&cell(x,y))x++;
                rowRuns.Add((start,x));
            }
            var seen=new HashSet<(int Start,int End)>(rowRuns);
            foreach(var key in active.Keys.ToArray())
                if(!seen.Contains(key)){merged.Add(TerrainRect(key.Start,key.End,active[key],y));active.Remove(key);}
            foreach(var key in rowRuns)if(!active.ContainsKey(key))active[key]=y;
        }
        foreach(var pair in active)merged.Add(TerrainRect(pair.Key.Start,pair.Key.End,pair.Value,sim.Height));
        return merged.ToArray();
    }
    private Vector2[] TerrainRect(int start,int end,int row0,int row1)
    {
        float x0=start-.5f,x1=end-.5f,y0=row0-.5f,y1=row1-.5f;
        return new[]{new Vector2(x0,y0),new Vector2(x1,y0),new Vector2(x1,y1),new Vector2(x0,y1)};
    }
    private bool ShoreCell(int x,int y)
    {
        if(!VisualTerrain(new Vector2I(x,y)))return false;
        foreach(var direction in ShoreDirections)if(sim.Water.Contains(new Vector2I(x,y)+direction))return true;
        return false;
    }
    private Vector2[][] BuildCoastalBands()
    {
        const int coastSampleStride=3;
        int samples=(sim.Width+coastSampleStride-1)/coastSampleStride+1;
        var shore=new float[samples];var columns=new int[samples];
        for(int sample=0;sample<samples;sample++)
        {
            int x=Math.Min(sim.Width-1,sample*coastSampleStride);
            int y=0;while(y<sim.Height&&sim.Water.Contains(new Vector2I(x,y)))y++;
            if(y==0||y==sim.Height)return Array.Empty<Vector2[]>();
            shore[sample]=y-.5f;columns[sample]=Math.Min(sim.Width,sample*coastSampleStride);
        }
        var edges=new float[4][];
        for(int edge=0;edge<edges.Length;edge++)edges[edge]=new float[shore.Length];
        using var noise=new FastNoiseLite{Seed=629,NoiseType=FastNoiseLite.NoiseTypeEnum.SimplexSmooth,Frequency=.075f};
        for(int sample=0;sample<shore.Length;sample++)
        {
            int x=columns[sample];
            edges[0][sample]=shore[sample];
            edges[1][sample]=shore[sample]+2.0f+noise.GetNoise2D(x,11)*.7f;
            edges[2][sample]=shore[sample]+4.4f+noise.GetNoise2D(x,29)*1.1f;
            edges[3][sample]=shore[sample]+7.7f+noise.GetNoise2D(x,47)*1.4f;
        }
        var bands=new Vector2[3][];
        for(int band=0;band<bands.Length;band++)
        {
            var polygon=new Vector2[shore.Length*2];
            for(int sample=0;sample<shore.Length;sample++)
            {
                polygon[sample]=new Vector2(columns[sample]-.5f,edges[band][sample]);
                polygon[polygon.Length-1-sample]=new Vector2(columns[sample]-.5f,edges[band+1][sample]);
            }
            bands[band]=polygon;
        }
        return bands;
    }
    public static int TileHash(int x,int y,int salt)
    {
        int hash=x*73856093^y*19349663^salt*83492791;
        hash^=hash>>13;hash*=1274126177;return hash^(hash>>16);
    }
    private Decal[] BuildDecals()
    {
        var list=new List<Decal>();
        int salt=sim.MapIndex*7+sim.Width*3+sim.Height;
        // The chance per tile falls with the map area, so the layer stays spread over the whole
        // battlefield instead of filling its cap while scanning the northern rows of a large map.
        int land=Math.Max(1,sim.Width*sim.Height-visualRocks.Count-sim.Water.Count);
        float scale=Math.Min(1f,2000f/land);
        int patchCut=Math.Max(4,Mathf.RoundToInt(24*scale));
        int streakCut=patchCut+Math.Max(2,Mathf.RoundToInt(8*scale));
        int speckleCut=streakCut+Math.Max(6,Mathf.RoundToInt(12*scale));
        for(int y=0;y<sim.Height;y++)
        for(int x=0;x<sim.Width;x++)
        {
            if(!VisualTerrain(new Vector2I(x,y)))continue;
            int hash=TileHash(x,y,salt);
            int roll=(hash>>3)&255;
            if(roll<patchCut)
            {
                float jitterX=((hash>>11)&15)/15f-.5f,jitterY=((hash>>15)&15)/15f-.5f;
                float size=.55f+((hash>>19)&7)/7f*.85f;
                float alpha=((hash>>22)&7)/7f;
                list.Add(new Decal(new Vector2(x+jitterX*.6f,y+jitterY*.6f),size,((hash>>25)&31)/31f*3.14f,alpha,0));
            }
            else if(roll<streakCut)
            {
                float jitterX=((hash>>9)&15)/15f-.5f,jitterY=((hash>>13)&15)/15f-.5f;
                list.Add(new Decal(new Vector2(x+jitterX*.6f,y+jitterY*.6f),.7f,((hash>>17)&31)/31f*3.14f,(hash>>21&3)/3f,1));
            }
            else if(roll<speckleCut)
            {
                // Speckle stays inside its own tile: a mark that rounded into a neighbouring cell
                // could land on rock or water.
                float jitterX=(((hash>>7)&15)/15f-.5f)*.9f,jitterY=(((hash>>11)&15)/15f-.5f)*.9f;
                float size=.16f+((hash>>15)&7)/7f*.18f;
                list.Add(new Decal(new Vector2(x+jitterX,y+jitterY),size,((hash>>19)&31)/31f*3.14f,(hash>>23&3)/3f,2));
            }
        }
        // Sample excess speckles across the whole map, preserving draw order and avoiding
        // a scan-order cap that concentrates them in the northern rows.
        int speckles=list.Count(decal=>decal.Kind==2);
        int patches=list.Count-speckles;
        int speckleIndex=0,patchIndex=0;
        list.RemoveAll(decal=>decal.Kind==2
            ? ExceedsSample(ref speckleIndex,speckles,MaxSpeckle)
            : ExceedsSample(ref patchIndex,patches,MaxDecals));
        return list.ToArray();
    }
    private static bool ExceedsSample(ref int index,int count,int limit)
    {
        int previous=index++;
        return count>limit&&index*limit/count==previous*limit/count;
    }
    private Vector2[][] BuildRoads()
    {
        if(sim.Map.Roads is {} authored)return authored;
        var built=new List<Vector2[]>();
        var bases=new List<Vector2>();
        foreach(var unit in sim.Units)if(unit.Alive&&unit.Kind==Kind.Base&&unit.Team is 0 or 1)bases.Add(unit.Position);
        if(bases.Count==0)return built.ToArray();
        var anchors=new List<Vector2>{sim.RelayPosition};
        foreach(var ore in sim.Ores.OrderBy(o=>o.Position.X).ThenBy(o=>o.Position.Y))anchors.Add(ore.Position);
        foreach(var produced in sim.Units.Where(u=>u.Alive&&u.Building&&u.Kind==Kind.Refinery).Select(u=>u.Position))anchors.Add(produced);
        var used=new HashSet<(int,int)>();
        foreach(var home in bases)
        {
            var ordered=anchors.OrderBy(a=>a.DistanceSquaredTo(home)).ThenBy(a=>a.X).ThenBy(a=>a.Y).Take(3).ToArray();
            foreach(var anchor in ordered)
            {
                var key=(Mathf.RoundToInt(home.X*4),Mathf.RoundToInt(anchor.X*4)^Mathf.RoundToInt(anchor.Y*4));
                if(!used.Add(key))continue;
                var road=TraceRoad(home,anchor);
                if(road.Length>1)built.Add(road);
            }
        }
        return built.ToArray();
    }
    private Vector2[] TraceRoad(Vector2 from,Vector2 to)
    {
        var start=Simulation.Cell(from);var end=Simulation.Cell(to);
        if(!VisualTerrain(start)||!VisualTerrain(end))return Array.Empty<Vector2>();
        int cells=sim.Width*sim.Height;
        var previous=new int[cells];var seen=new bool[cells];
        var queue=new Queue<int>();
        int startIndex=start.Y*sim.Width+start.X;
        seen[startIndex]=true;previous[startIndex]=-1;queue.Enqueue(startIndex);
        int endIndex=end.Y*sim.Width+end.X;
        bool found=startIndex==endIndex;
        while(queue.Count>0&&!found)
        {
            int index=queue.Dequeue();
            int x=index%sim.Width,y=index/sim.Width;
            foreach(var direction in RoadDirections)
            {
                int nx=x+direction.X,ny=y+direction.Y;
                if(nx<0||ny<0||nx>=sim.Width||ny>=sim.Height)continue;
                int next=ny*sim.Width+nx;
                if(seen[next]||!VisualTerrain(new Vector2I(nx,ny)))continue;
                seen[next]=true;previous[next]=index;
                if(next==endIndex){found=true;break;}
                queue.Enqueue(next);
            }
        }
        if(!found)return Array.Empty<Vector2>();
        // Walk back to the start, then keep only the cells where the trail changes direction.
        var whole=new List<Vector2>();
        for(int index=endIndex;index>=0;index=previous[index])whole.Add(new Vector2(index%sim.Width,index/sim.Width));
        whole.Reverse();
        var simplified=new List<Vector2>{whole[0]};
        for(int i=1;i<whole.Count-1;i++)
        {
            var step=whole[i]-whole[i-1];var next=whole[i+1]-whole[i];
            if(step!=next)simplified.Add(whole[i]);
        }
        simplified.Add(whole[^1]);
        return simplified.ToArray();
    }
    public byte HeightAt(int x,int y)=>x<0||y<0||x>=sim.Width||y>=sim.Height?(byte)0:terrainLevel[y*sim.Width+x];
}
