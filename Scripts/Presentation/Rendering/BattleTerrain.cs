using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// Per-map terrain presentation. Each battlefield carries its own base and variation colours, so an
// ice field, a desert pass, an oil plain and a volcanic atoll no longer render with the same ground.
// The same simulation rules apply everywhere: this file only changes what the surface looks like.
//
// The layer is presentation only and never touches simulation state. It is built once per map and
// cached: the merged shoreline and plateau runs, the dirt roads and the surface decals are all
// derived from the map and the rock set, so an ordinary frame only projects and submits them.
public partial class Main
{
    private static readonly Vector2[] TerrainQuad=new Vector2[4];
    private static readonly Vector2[] SurfacePatch=new Vector2[8];
    private static readonly Vector2[] SurfacePatchShape={new(-1,-.22f),new(-.6f,-.8f),new(.08f,-1),new(.76f,-.54f),
        new(1,.16f),new(.44f,.86f),new(-.2f,.72f),new(-.88f,.42f)};
    private static readonly Vector2[] MesaTop=new Vector2[4];
    private static readonly Color[] CoastalBandColors={new("d4bea1",.60f),new("b7aa81",.39f),new("829a78",.20f)};
    private static readonly (int A,int B)[] MesaFrontEdges={(1,2),(2,3)};
    // Map-authored high ground shares its height with unit projection and picking.
    // Obstacles have a separate visual height; they remain impassable rock cells.
    private const float MesaStep=18f;
    private const int MaxRamps=64;
    private static readonly Vector2 MesaShadowStep=new(7,6),MesaShadowSoftStep=new(4,3.5f);
    private static readonly float[] RampCorners=new float[4];
    private const int MaxDecals=280,MaxSpeckle=900;
    // Fine speckle only appears once the view is close enough that a sub-tile mark cannot shimmer.
    private const float SpeckleZoom=1.2f;
    private Simulation? terrainStyleWorld;
    private int terrainRockCount=-1;
    private Vector2[][] shorelineRuns=Array.Empty<Vector2[]>();
    private Vector2[][] coastalBands=Array.Empty<Vector2[]>(),coastalBandScreens=Array.Empty<Vector2[]>();
    private Vector2[][] wetlandRuns=Array.Empty<Vector2[]>();
    private Vector2[] wetlandWorld=Array.Empty<Vector2>(),wetlandScreen=Array.Empty<Vector2>();
    private Color[] wetlandColors=Array.Empty<Color>();
    private int[] wetlandTriangles=Array.Empty<int>();
    private Vector2[][] mesaRuns=Array.Empty<Vector2[]>();
    private float[] mesaRunHeight=Array.Empty<float>();
    private byte[] terrainLevel=Array.Empty<byte>();
    private readonly List<Vector2I> terrainRamps=new();
    private int[] mesaOrder=Array.Empty<int>();
    private float[] mesaKeys=Array.Empty<float>();
    private Vector2[][] roads=Array.Empty<Vector2[]>();
    private Decal[] decals=Array.Empty<Decal>();
    private Rect2 terrainView;
    private Color terrainBase,terrainBand,terrainShore,terrainRockTop,terrainRockSide,terrainRockRim;
    private int mesaFlush;
    private readonly OrderedQuadBatch terrainSolidBatch=new();
    private Vector2[] terrainVariationWorld=Array.Empty<Vector2>(),terrainVariationScreen=Array.Empty<Vector2>();
    private Color[] terrainVariationColors=Array.Empty<Color>();
    private int[] terrainVariationIndices=Array.Empty<int>();
    private bool legacyTerrainBands=OS.GetCmdlineUserArgs().Contains("--legacy-terrain-bands");
    private bool hideWetlandLayer=OS.GetCmdlineUserArgs().Contains("--hide-wetland-layer");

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

    private readonly struct Decal
    {
        public readonly Vector2 Position;
        public readonly float Size;
        public readonly float Lift;
        public readonly float Alpha;
        public readonly int Kind;
        public Decal(Vector2 position,float size,float lift,float alpha,int kind)
        {Position=position;Size=size;Lift=lift;Alpha=alpha;Kind=kind;}
    }

    private void RefreshTerrainStyle()
    {
        // Rocks are editable in diagnostic fixtures, so a changed rock count rebuilds the mesas.
        if(terrainStyleWorld==sim&&terrainRockCount==sim.Rocks.Count)return;
        terrainStyleWorld=sim;terrainRockCount=sim.Rocks.Count;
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
        wetlandRuns=MergeRuns((x,y)=>wetlands.Contains(new Vector2I(x,y))&&sim.Terrain(new Vector2I(x,y)));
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
            if(sim.IsRamp(new Vector2I(x,y))&&sim.Terrain(new Vector2I(x,y))&&sim.ElevationAt(new Vector2I(x,y))>0)
            {runs.Add(TerrainRect(x,x+1,y,y+1));heights.Add(sim.ElevationAt(new Vector2I(x,y))*MesaStep);}
        if(map.LayoutRevision>0)
        {
            runs.Clear();heights.Clear();
            for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
            {
                if(!sim.Terrain(new Vector2I(x,y)))continue;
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
        BuildEnvironmentArt();
        int high=0;foreach(float height in mesaRunHeight)if(height>MesaStep)high++;
        GD.Print($"TERRAIN_STYLE map={map.Name} style={map.Style} shoreRuns={shorelineRuns.Length} wetlandRuns={wetlandRuns.Length} mesaRuns={mesaRuns.Length} highRuns={high} ramps={terrainRamps.Count} roads={roads.Length} decals={decals.Length} base={terrainBase.ToHtml(false)}");
    }
    // Per-cell ground height. Rock that is surrounded on all four sides by more rock stands one level
    // higher than the rim of the same mass, so a wide obstacle reads as a stepped plateau instead of a
    // slab; walkable land at the foot of a long cliff gets a sloped scree face drawn over it.
    private void BuildTerrainHeight()
    {
        int cells=sim.Width*sim.Height;
        if(terrainLevel.Length!=cells)terrainLevel=new byte[cells];else System.Array.Clear(terrainLevel);
        foreach(var rock in sim.Rocks)
        {
            if(rock.X<0||rock.Y<0||rock.X>=sim.Width||rock.Y>=sim.Height)continue;
            // The shipped maps build obstacles as one- and two-cell walls and ridges, so "surrounded on
            // all four sides" would never trigger: the body of a mass is any cell with at least two rock
            // neighbours. Ends, corners of an L and lone pillars stay at the low level, which is what
            // gives a ridge a raised spine and a lone outcrop a flat cap.
            int neighbours=0;
            foreach(var direction in ShoreDirections)if(sim.Rocks.Contains(rock+direction))neighbours++;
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
            if(!sim.Terrain(cell))continue;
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
    private byte HeightAt(int x,int y)=>x<0||y<0||x>=sim.Width||y>=sim.Height?(byte)0:terrainLevel[y*sim.Width+x];
    private int RockRunLength(Vector2I cell,Vector2I direction)
    {
        int length=0;var cursor=cell;
        while(cursor.X>=0&&cursor.Y>=0&&cursor.X<sim.Width&&cursor.Y<sim.Height&&sim.Rocks.Contains(cursor))
        {length++;cursor+=direction;}
        return length;
    }
    // A slope at the foot of a cliff: the cell's footprint with the corners that touch the cliff raised
    // to its rim height. Purely ground paint, drawn before the plateau bodies that overlap it.
    private void DrawTerrainRamps()
    {
        if(terrainRamps.Count==0)return;
        var scree=new Color(terrainRockSide.Lightened(.04f),.95f);
        foreach(var cell in terrainRamps)
        {
            if(sim.IsRamp(cell)||!legacyEnvironment)continue;
            var centre=Project((Vector2)cell);
            if(centre.X<terrainView.Position.X-64||centre.X>terrainView.End.X+64
                ||centre.Y<terrainView.Position.Y-64||centre.Y>terrainView.End.Y+64)continue;
            float raise=0;
            for(int corner=0;corner<4;corner++)RampCorners[corner]=0;
            void Raise(int a,int b,float height)
            {
                RampCorners[a]=Math.Max(RampCorners[a],height);RampCorners[b]=Math.Max(RampCorners[b],height);
                raise=Math.Max(raise,height);
            }
            byte own=HeightAt(cell.X,cell.Y);
            foreach(var direction in ShoreDirections)
            {
                byte level=HeightAt(cell.X+direction.X,cell.Y+direction.Y);
                if(level<=own)continue;
                if(direction==Vector2I.Up)Raise(0,1,(level-own)*MesaStep);
                else if(direction==Vector2I.Right)Raise(1,2,(level-own)*MesaStep);
                else if(direction==Vector2I.Down)Raise(2,3,(level-own)*MesaStep);
                else Raise(0,3,(level-own)*MesaStep);
            }
            if(raise<=0)continue;
            TerrainQuad[0]=Project(new Vector2(cell.X-.5f,cell.Y-.5f))-new Vector2(0,RampCorners[0]);
            TerrainQuad[1]=Project(new Vector2(cell.X+.5f,cell.Y-.5f))-new Vector2(0,RampCorners[1]);
            TerrainQuad[2]=Project(new Vector2(cell.X+.5f,cell.Y+.5f))-new Vector2(0,RampCorners[2]);
            TerrainQuad[3]=Project(new Vector2(cell.X-.5f,cell.Y+.5f))-new Vector2(0,RampCorners[3]);
            DrawColoredPolygon(TerrainQuad,scree);
            DrawLine(TerrainQuad[0],TerrainQuad[1],terrainRockRim,1.5f,true);
            DrawLine(TerrainQuad[0],TerrainQuad[3],terrainRockRim,1,true);
        }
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
        if(!sim.Terrain(new Vector2I(x,y)))return false;
        foreach(var direction in ShoreDirections)if(sim.Water.Contains(new Vector2I(x,y)+direction))return true;
        return false;
    }
    // Both authored ocean-front maps have a northern shoreline. The actual first dry cell in
    // each column anchors three soft ribbons; their inland edges bend smoothly, not by tile.
    // Water draws above these ribbons, and collision/navigation still read the real map cells.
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
    // One soft contact shadow per unit keeps it grounded. The shadow always sits under the unit's own
    // cell, not under the sprite, so it cannot slide away from the body it belongs to.
    private void DrawContactShadow(Unit unit)
    {
        var ground=SurfacePoint(unit.Position);
        float width=unit.Kind==Kind.Base?38:unit.Building?24:unit.Airborne?10:unit.Kind is Kind.Infantry or Kind.Rocket?6:14;
        float depth=unit.Kind==Kind.Base?21:unit.Building?13:unit.Airborne?5:unit.Kind is Kind.Infantry or Kind.Rocket?3:7;
        if(unit.Building)Diamond(ground+new Vector2(1,4),width*1.2f,depth*1.5f,new Color(0,0,0,.12f));
        Diamond(ground+(unit.Kind is Kind.Infantry or Kind.Rocket?new Vector2(0,1):new Vector2(2,5)),width,depth,new Color(0,0,0,unit.Airborne?.12f:.3f));
    }
    // Preserve the authored environment color. Multiplying the brown earth photograph by the
    // palette crushed snow, sand and grass into the same dark muddy range. A restrained detail
    // layer retains surface grain without making the photograph determine every biome's hue.
    private void DrawTerrainSurface(Vector2[] world,Color surface)
    {
        var screen=world.Select(Project).ToArray();
        DrawColoredPolygon(screen,surface);
        float detail=sim.Map.Style switch
        {
            TerrainStyle.Snow=>.14f,
            TerrainStyle.Desert=>.23f,
            TerrainStyle.Oil=>.34f,
            TerrainStyle.Volcanic=>.28f,
            _=>.24f
        };
        if(!legacyEnvironment&&environmentSurfaces.TryGetValue(EnvironmentSurface,out var material))
        {
            DrawPolygon(screen,new[]{EnvironmentMaterialTint},world.Select(p=>(p+Vector2.One*.5f)/12).ToArray(),material);
            return;
        }
        DrawPolygon(screen,new[]{new Color(1,1,1,detail)},
            world.Select(p=>(p+Vector2.One*.5f)/8).ToArray(),groundTexture);
    }
    private void DrawBattleTerrain()
    {
        RefreshTerrainStyle();
        // Projected geometry is drawn under the camera transform; cull in that same coordinate space.
        terrainView=new Rect2(camera.Inverse(new Vector2(-72,-112)),(ScreenSize+new Vector2(144,164))/camera.Zoom);
        // Every map fills the viewport. The simulation boundary belongs to map/input logic,
        // not a second outlined diamond inside the game window.
        var corners=new[]{new Vector2(-2,-2),new Vector2(ScreenSize.X+2,-2),ScreenSize+new Vector2(2,2),new Vector2(-2,ScreenSize.Y+2)};
        DrawTerrainSurface(corners.Select(Unproject).ToArray(),terrainBase);
        // Interpolated macro variation crosses logical cells without adding hard strip edges.
        // Retain the old bands only for same-camera visual comparisons.
        var band=new Color(terrainBand,.13f);
        const int bands=6;
        if(!legacyTerrainBands)
        {
            for(int i=0;i<terrainVariationWorld.Length;i++)terrainVariationScreen[i]=Project(terrainVariationWorld[i]);
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),terrainVariationIndices,terrainVariationScreen,terrainVariationColors);
        }
        else for(int i=0;i<bands;i++)
        {
            float y0=sim.Height*(i*2)/(bands*2f),y1=y0+sim.Height/(bands*2f);
            TerrainQuad[0]=Project(new Vector2(-.5f,y0));TerrainQuad[1]=Project(new Vector2(sim.Width-.5f,y0));
            TerrainQuad[2]=Project(new Vector2(sim.Width-.5f,y1));TerrainQuad[3]=Project(new Vector2(-.5f,y1));
            DrawColoredPolygon(TerrainQuad,band);
        }
        for(int bandIndex=coastalBands.Length-1;bandIndex>=0;bandIndex--)
        {
            var world=coastalBands[bandIndex];var screen=coastalBandScreens[bandIndex];
            for(int vertex=0;vertex<world.Length;vertex++)screen[vertex]=Project(world[vertex]);
            DrawColoredPolygon(screen,CoastalBandColors[bandIndex]);
        }
        DrawWetlands();
        DrawEnvironmentGround();
        DrawTerrainDecals();
        DrawTerrainRoads();
        DrawLandscapeGround();
        if(legacyTerrainBands&&shorelineRuns.Length>0)
        {
            var shore=new Color(terrainShore,.55f);
            foreach(var run in shorelineRuns)
            {
                TerrainQuad[0]=Project(run[0]);TerrainQuad[1]=Project(run[1]);
                TerrainQuad[2]=Project(run[2]);TerrainQuad[3]=Project(run[3]);
                DrawColoredPolygon(TerrainQuad,shore);
            }
        }
        DrawTerrainRamps();
        // Shadows belong to the ground layer. Bodies are submitted inside the unit pass, in depth
        // order with the units themselves, so a structure behind a plateau is partly hidden by it and
        // a unit in front of the same plateau keeps drawing on top.
        for(int i=0;i<mesaOrder.Length;i++)DrawMesaShadow(mesaOrder[i]);
        terrainSolidBatch.Flush(this);
        mesaFlush=0;environmentRockFlush=0;landscapeFlush=0;
    }
    private void DrawWetlands()
    {
        if(wetlandWorld.Length==0||hideWetlandLayer)return;
        for(int i=0;i<wetlandWorld.Length;i++)wetlandScreen[i]=Project(wetlandWorld[i]);
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),wetlandTriangles,wetlandScreen,wetlandColors);
    }
    // A run is drawn when its raised silhouette plus its cast shadow can reach the viewport.
    private bool ProjectRun(Vector2[] run,float height)
    {
        for(int i=0;i<4;i++)MesaTop[i]=Project(run[i])-new Vector2(0,height);
        float minX=MathF.Min(MathF.Min(MesaTop[0].X,MesaTop[1].X),MathF.Min(MesaTop[2].X,MesaTop[3].X));
        float maxX=MathF.Max(MathF.Max(MesaTop[0].X,MesaTop[1].X),MathF.Max(MesaTop[2].X,MesaTop[3].X));
        float minY=MathF.Min(MathF.Min(MesaTop[0].Y,MesaTop[1].Y),MathF.Min(MesaTop[2].Y,MesaTop[3].Y));
        float maxY=MathF.Max(MathF.Max(MesaTop[0].Y,MesaTop[1].Y),MathF.Max(MesaTop[2].Y,MesaTop[3].Y));
        return maxX+MesaShadowStep.X>=terrainView.Position.X&&minX-MesaShadowStep.X<=terrainView.End.X
            &&maxY+MesaShadowStep.Y>=terrainView.Position.Y&&minY-MesaShadowStep.Y-height<=terrainView.End.Y;
    }
    private void DrawMesaShadow(int index)
    {
        if(sim.Map.LayoutRevision>0)return;
        if(!legacyEnvironment&&environmentRockRuns[index])return;
        if(!ProjectRun(mesaRuns[index],mesaRunHeight[index]))return;
        // Two offset copies give a penumbra without a blurred texture.
        for(int pass=0;pass<2;pass++)
        {
            var step=pass==0?MesaShadowSoftStep:MesaShadowStep;
            for(int i=0;i<4;i++)TerrainQuad[i]=MesaTop[i]+step;
            if(sim.Map.LayoutRevision>0)terrainSolidBatch.Add(this,TerrainQuad,pass==0?new Color(0,0,0,.10f):new Color(0,0,0,.16f));
            else DrawColoredPolygon(TerrainQuad,pass==0?new Color(0,0,0,.10f):new Color(0,0,0,.16f));
        }
    }
    private void DrawMesaBody(int index)
    {
        if(!legacyEnvironment&&environmentRockRuns[index])return;
        float height=mesaRunHeight[index];
        if(!ProjectRun(mesaRuns[index],height))return;
        var first=Simulation.Cell(mesaRuns[index][0]+Vector2.One*.5f);
        if(sim.Map.LayoutRevision>0)
        {
            // Adjacent cells share corner heights: no internal cliff walls or cracks between ramps.
            for(int i=0;i<4;i++)MesaTop[i]=Project(mesaRuns[index][i])-new Vector2(0,AtlasSurfaceHeight(mesaRuns[index][i]));
            float west=AtlasSurfaceHeight(mesaRuns[index][0]),east=AtlasSurfaceHeight(mesaRuns[index][2]);
            float shade=Math.Clamp((west-east)/MesaStep*.12f,-.12f,.15f);
            var color=terrainBase.Lightened(.04f+sim.ElevationAt(first)*.025f);
            color=shade<0?color.Darkened(-shade):color.Lightened(shade);
            terrainSolidBatch.Add(this,MesaTop,color);return;
        }
        if(sim.IsRamp(first))
            for(int i=0;i<4;i++)MesaTop[i]=Project(mesaRuns[index][i])-new Vector2(0,SurfaceHeightAtCell(first,mesaRuns[index][i]));
        // Continuous front faces connect the raised surface to the ground.
        foreach(var edge in MesaFrontEdges)
        {
            TerrainQuad[0]=MesaTop[edge.A];TerrainQuad[1]=MesaTop[edge.B];
            TerrainQuad[2]=Project(mesaRuns[index][edge.B]);TerrainQuad[3]=Project(mesaRuns[index][edge.A]);
            if(sim.Map.LayoutRevision>0)terrainSolidBatch.Add(this,TerrainQuad,edge.A==1?terrainRockSide:terrainRockSide.Darkened(.22f));
            else DrawColoredPolygon(TerrainQuad,edge.A==1?terrainRockSide:terrainRockSide.Darkened(.22f));
        }
        bool walkableHighland=sim.ElevationAt(first)>0;
        DrawColoredPolygon(MesaTop,walkableHighland?terrainBase.Lightened(.07f):terrainRockTop);
        if(walkableHighland&&environmentSurfaces.TryGetValue(EnvironmentSurface,out var material))
            DrawPolygon(MesaTop,new[]{EnvironmentMaterialTint},mesaRuns[index].Select(p=>(p+Vector2.One*.5f)/12).ToArray(),material);
        if(walkableHighland)return;
        // The two edges facing the light keep a bright rim.
        DrawLine(MesaTop[0],MesaTop[1],terrainRockRim,2,true);
        DrawLine(MesaTop[0],MesaTop[3],terrainRockRim,2,true);
        DrawLine(MesaTop[1],MesaTop[2],terrainRockSide.Darkened(.35f),2,true);
        DrawLine(MesaTop[3],MesaTop[2],terrainRockSide.Darkened(.35f),2,true);
    }
    // A plateau in front of a unit has to paint over it, because the unit pass has already run. Only
    // runs whose raised silhouette overlaps a unit that stands strictly behind them are redrawn, so a
    // unit in front of the same rock keeps drawing on top of it.
    // Plateau bodies are submitted in the same depth order as the units. Everything shallower than
    // the unit being drawn is already on the canvas; a plateau beside or in front of the unit draws
    // after it and may therefore hide the part of the unit that stands behind its raised top edge.
    private void DrawMesaBodiesBehind(int depth)
    {
        DrawEnvironmentRocksBehind(depth);
        if(sim.Map.LayoutRevision>0)
        {
            while(landscapeFlush<landscape.Length)
            {
                var item=landscape[landscapeFlush];
                float itemDepth=item.Position.X+item.Position.Y+item.Footprint.X+item.Footprint.Y;
                if(itemDepth>=depth)break;
                while(mesaFlush<mesaOrder.Length&&mesaKeys[mesaOrder[mesaFlush]]<itemDepth)
                {DrawMesaBody(mesaOrder[mesaFlush]);mesaFlush++;}
                terrainSolidBatch.Flush(this);
                DrawLandscapeBehind(itemDepth+.01f);
            }
        }
        else DrawLandscapeBehind(depth);
        while(mesaFlush<mesaOrder.Length&&mesaKeys[mesaOrder[mesaFlush]]<depth)
        {
            DrawMesaBody(mesaOrder[mesaFlush]);mesaFlush++;
        }
        terrainSolidBatch.Flush(this);
    }
    private void DrawTerrainRoads()
    {
        if(roads.Length==0)return;
        Color bed=new(terrainBase.Darkened(.36f),.34f),rut=new(terrainBase.Lightened(.12f),.26f);
        foreach(var road in roads)
        {
            for(int i=0;i<road.Length-1;i++)
            {
                var a=Project(road[i]);var b=Project(road[i+1]);
                if(!SegmentVisible(a,b))continue;
                if(sim.Map.LayoutRevision>0)
                {
                    DrawLine(a,b,new Color("a6a796",.75f),48,true);
                    DrawLine(a,b,new Color("52616a",.93f),40,true);
                    var highway=(b-a).Normalized();float length=a.DistanceTo(b);
                    for(float at=0;at<length;at+=32)
                    {
                        var stripe=a+highway*at;
                        if(EnvironmentOnScreen(stripe,40))DrawLine(stripe,stripe+highway*MathF.Min(14,length-at),new Color("c5bb8e",.8f),2,true);
                    }
                    continue;
                }
                if(!legacyEnvironment)
                {
                    var dirt=sim.Map.Style==TerrainStyle.Snow?new Color("93a6ad"):new Color("ad9468");
                    DrawLine(a,b,new Color(dirt,.08f),20,true);
                    DrawLine(a,b,new Color(dirt,.12f),16,true);
                    DrawLine(a,b,new Color(dirt,.19f),12,true);
                }
                DrawLine(a,b,bed,8,true);
                var direction=(b-a).Normalized();var lateral=new Vector2(-direction.Y,direction.X)*2.6f;
                DrawLine(a+lateral,b+lateral,rut,2,true);
                DrawLine(a-lateral,b-lateral,rut,2,true);
            }
        }
    }
    private bool SegmentVisible(Vector2 a,Vector2 b)
    {
        var min=new Vector2(MathF.Min(a.X,b.X)-10,MathF.Min(a.Y,b.Y)-10);
        var max=new Vector2(MathF.Max(a.X,b.X)+10,MathF.Max(a.Y,b.Y)+10);
        return terrainView.Intersects(new Rect2(min,max-min));
    }
    private void DrawTerrainDecals()
    {
        if(decals.Length==0)return;
        bool speckle=camera.Zoom>=SpeckleZoom;
        Color dark=new(terrainBase.Darkened(.24f),.17f),light=new(terrainBase.Lightened(.18f),.15f);
        Color snow=new(.86f,.93f,1f,.20f),stain=new(.10f,.14f,.18f,.24f);
        for(int i=0;i<decals.Length;i++)
        {
            var decal=decals[i];
            bool fine=decal.Kind==2;
            if(fine&&!speckle)continue;
            var p=Project(decal.Position);
            if(!terrainView.HasPoint(p))continue;
            float size=decal.Size*(fine?.45f:1f);
            // A lifted quad reads as a surface mark instead of a screen-space sticker.
            var along=new Vector2(MathF.Cos(decal.Lift),MathF.Sin(decal.Lift))*(size*scale.X*.5f);
            var across=new Vector2(-along.Y,along.X)*.42f;
            for(int vertex=0;vertex<SurfacePatch.Length;vertex++)
            {
                var shape=SurfacePatchShape[(vertex+i)%SurfacePatch.Length];
                SurfacePatch[vertex]=p+along*shape.X+across*shape.Y;
            }
            Color color=sim.Map.Style switch
            {
                TerrainStyle.Snow=>new Color(terrainBase.Darkened(.16f),.12f).Lerp(snow,decal.Alpha),
                TerrainStyle.Oil=>stain,
                TerrainStyle.Volcanic=>dark,
                _=>decal.Alpha>.5f?dark:light
            };
            DrawColoredPolygon(SurfacePatch,new Color(color,color.A*(fine?.6f:1f)));
            if(decal.Kind!=1)continue;
            // Surface character stays low and translucent: it never resembles a blocking prop.
            if(sim.Map.Style is TerrainStyle.Snow or TerrainStyle.Desert)
            {
                var ridge=new Color(terrainBase.Lightened(.22f),.22f);
                DrawLine(p-along*.8f-across*.4f,p+along*.65f-across*.4f,ridge,1,true);
                DrawLine(p-along*.5f+across*.4f,p+along*.8f+across*.4f,ridge,1,true);
            }
            else if(sim.Map.Style==TerrainStyle.Volcanic)
            {
                var bend=p+across*.3f;
                var crack=new Color(decal.Alpha>.8f?new Color("dc8249"):terrainBase.Darkened(.4f),.28f);
                DrawLine(p-along,bend,crack,1,true);DrawLine(bend,p+along*.6f-across*.4f,crack,1,true);
            }
        }
    }
    // Assets are identified by a hash of their tile, so the layout is stable across frames, saves and
    // rebuilds without touching the simulation's random sources.
    private static int TileHash(int x,int y,int salt)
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
        int land=Math.Max(1,sim.Width*sim.Height-sim.Rocks.Count-sim.Water.Count);
        float scale=Math.Min(1f,2000f/land);
        int patchCut=Math.Max(4,Mathf.RoundToInt(24*scale));
        int streakCut=patchCut+Math.Max(2,Mathf.RoundToInt(8*scale));
        int speckleCut=streakCut+Math.Max(6,Mathf.RoundToInt(12*scale));
        for(int y=0;y<sim.Height;y++)
        for(int x=0;x<sim.Width;x++)
        {
            if(!sim.Terrain(new Vector2I(x,y)))continue;
            int hash=TileHash(x,y,salt);
            int roll=(hash>>3)&255;
            if(roll<patchCut)
            {
                if(list.Count>=MaxDecals)continue;
                float jitterX=((hash>>11)&15)/15f-.5f,jitterY=((hash>>15)&15)/15f-.5f;
                float size=.55f+((hash>>19)&7)/7f*.85f;
                float alpha=((hash>>22)&7)/7f;
                list.Add(new Decal(new Vector2(x+jitterX*.6f,y+jitterY*.6f),size,((hash>>25)&31)/31f*3.14f,alpha,0));
            }
            else if(roll<streakCut)
            {
                if(list.Count>=MaxDecals)continue;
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
        return list.ToArray();
    }
    private static readonly Vector2I[] RoadDirections={new(1,0),new(-1,0),new(0,1),new(0,-1)};
    // Dirt trails link each core to the relay and to its nearest deposits. The search only knows land
    // and rock, so a road never depends on where a building happens to stand.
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
        if(!sim.Terrain(start)||!sim.Terrain(end))return Array.Empty<Vector2>();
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
                if(seen[next]||!sim.Terrain(new Vector2I(nx,ny)))continue;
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
}
