// LandscapeRenderer.cs — 加载离线景观图集，按地图脚印和遮挡顺序绘制树木、城市建筑与用途场地。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：LoadLandscapeArt、BuildLandscape、DrawLandscapeGround、DrawLandscapeBehind。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;

// Neutral scenery uses the same footprints as pathfinding and the same depth pass as units.
public partial class Main
{
    private LandscapeObject[] landscape=Array.Empty<LandscapeObject>();
    private readonly HashSet<Vector2I> landscapeFootprints=new();
    private Simulation? officeIndexWorld;
    private readonly Dictionary<Vector2,int> officePlotIds=new();
    private readonly Dictionary<Vector2I,int> officePlotCells=new();
    // Cache static identities only. Dynamic health/ownership always comes from the
    // viewer-filtered query; changing spectator seats cannot reuse another seat's intel.
    private void EnsureOfficeIndex()
    {
        if(officeIndexWorld==sim)return;
        officeIndexWorld=sim;officePlotIds.Clear();officePlotCells.Clear();
        if(!sim.OfficeGarrisonsEnabled)return;
        foreach(var office in sim.Offices)
        {
            var plot=office.Plot;officePlotIds.Add(plot.Position,plot.Id);
            for(int x=0;x<plot.Footprint.X;x++)for(int y=0;y<plot.Footprint.Y;y++)
                officePlotCells.Add(Simulation.Cell(plot.Position)+new Vector2I(x,y),plot.Id);
        }
    }
    private OfficeView? LandscapeOffice(LandscapeObject item)
    {
        EnsureOfficeIndex();
        return officePlotIds.TryGetValue(item.Position,out int id)?battle.Queries.Office(ViewOwner,id):null;
    }
    private bool RememberedRock(Vector2I cell,int viewer)
    {
        EnsureOfficeIndex();
        // Unknown offices retain authored terrain, rather than exposing live collapse.
        return officePlotCells.TryGetValue(cell,out int id)?battle.Queries.Office(viewer,id)?.Health!=0:sim.Rocks.Contains(cell);
    }
    private int landscapeFlush;
    private Texture2D? landscapeTreeAtlas;
    private Vector2 landscapeTreeAnchor;
    private int landscapeTreeFrame,landscapeTreeColumns;
    private Texture2D? landscapeBuildingAtlas;
    private Vector2 landscapeBuildingAnchor;
    private float landscapeBuildingSize;
    private float[] landscapeBodyHeights=Array.Empty<float>();
    private float landscapeVariantHeightScale;
    private int landscapeBuildingFrame,landscapeBuildingColumns;
    private Bitmap? landscapeBuildingMask;
    private Texture2D waterfrontAtlas=null!;
    private Bitmap waterfrontMask=null!;
    // Plot identity comes from the authored map and its footprint. The three
    // landmarks occupy existing civilian lots, including in a restored game.
    private int WaterfrontFrame(LandscapeObject item)
    {
        if(OfficePlot.CapacityFor(item)!=0)return -1;
        if(sim.Map.Name=="Verdant Coast")
            return (item.Position.X,item.Position.Y,item.Footprint.X,item.Footprint.Y,item.Kind) switch
            {
                (21,69,3,3,LandscapeObjectKind.Apartment)=>0,
                (9,75,3,2,LandscapeObjectKind.Apartment)=>1,
                (15,69,3,2,LandscapeObjectKind.Tower)=>2,
                _=>-1
            };
        if(sim.Map.Name!="Sunken Megalopolis")return -1;
        return (item.Position.X,item.Position.Y,item.Footprint.X,item.Footprint.Y,item.Kind) switch
        {
            (189,159,3,3,LandscapeObjectKind.Apartment)=>0,
            (195,156,2,2,LandscapeObjectKind.Tower)=>1,
            (195,162,2,2,LandscapeObjectKind.Tower)=>2,
            _=>-1
        };
    }
    private int LandscapeDisplayFrame(LandscapeObject item)
    {
        int landmark=WaterfrontFrame(item);
        // The Sunken market opens onto its paved quay-side forecourt. Both
        // entrances keep role 0 for paving and use their own alpha for picking.
        if(landmark==0&&sim.Map.Name=="Sunken Megalopolis")return 131;
        return landmark>=0?128+landmark:LandscapeBuildingFrame(item);
    }
    private readonly List<(Unit Unit,Vector2 Point,float Depth)> landscapeFocusUnits=new();
    private readonly HashSet<int> landscapeOccludedUnits=new();
    private readonly List<Vector2[]> landscapePaving=new();
    private readonly List<(Vector2 A,Vector2 B)> landscapeCurbEdges=new();
    private readonly CityDistrictLayout cityDistrict=new();
    private readonly List<(Vector2I Cell,int Role)> waterfrontAprons=new();
    // Only flat, walkable margins of the existing lots get paved. Stop at the
    // road shoulder; its own curb and crossing paint are drawn by the street pass.
    private void BuildWaterfrontAprons()
    {
        waterfrontAprons.Clear();
        int margin=sim.Map.Name=="Verdant Coast"?1:2;
        foreach(var lot in landscape)
        {
            int role=WaterfrontFrame(lot);
            if(role<0)continue;
            var origin=Simulation.Cell(lot.Position);
            for(int dy=-margin;dy<lot.Footprint.Y+margin;dy++)
            for(int dx=-margin;dx<lot.Footprint.X+margin;dx++)
            {
                var cell=origin+new Vector2I(dx,dy);
                if(!terrainGeometry.VisualTerrain(cell)||sim.ElevationAt(cell)!=0||
                   cityDistrict.RoadClearance.Contains(cell)||landscapeFootprints.Contains(cell))continue;
                waterfrontAprons.Add((cell,role));
            }
        }
    }

    private void DrawWaterfrontAprons()
    {
        foreach(var (cell,role) in waterfrontAprons)
        {
            if(!EnvironmentOnScreen(Project(cell),40))continue;
            // Pale pavers at the market, warm brick around dwellings and dark
            // loading slabs at the port remain distinct at default camera size.
            var tint=role switch{0=>new Color("cfbd9d"),1=>new Color("ba9781"),_=>new Color("a0aaa5")};
            int seed=TileHash(cell.X,cell.Y,517)&7;
            tint=tint.Darkened(seed*.013f);
            var origin=(Vector2)cell-new Vector2(.5f,.5f);
            var a=Project(origin);var b=Project(origin+Vector2.Right);
            var c=Project(origin+Vector2.One);var d=Project(origin+Vector2.Down);
            TerrainQuad[0]=a;TerrainQuad[1]=b;TerrainQuad[2]=c;TerrainQuad[3]=d;
            terrainSolidBatch.Add(this,TerrainQuad,tint);
        }
        terrainSolidBatch.Flush(this);
        foreach(var (cell,role) in waterfrontAprons)
        {
            if(!EnvironmentOnScreen(Project(cell),40))continue;
            var origin=(Vector2)cell-new Vector2(.5f,.5f);
            var a=Project(origin);var b=Project(origin+Vector2.Right);
            var c=Project(origin+Vector2.One);var d=Project(origin+Vector2.Down);
            var mortar=new Color("665e535c");
            cityLines.Add(this,a,b,mortar,.9f);
            cityLines.Add(this,a,d,mortar,.9f);
            var start=a.Lerp(d,.5f);var end=b.Lerp(c,.5f);
            cityLines.Add(this,start,end,mortar,.9f);
            cityLines.Add(this,a.Lerp(b,.35f),start.Lerp(end,.35f),mortar,.9f);
            cityLines.Add(this,start.Lerp(end,.72f),d.Lerp(c,.72f),mortar,.9f);
            if(role==2&&(cell.Y&1)==0)
                cityLines.Add(this,start.Lerp(end,.2f),start.Lerp(end,.7f),new Color("d2b675"),1.6f);
        }
        cityLines.Flush(this);
    }
    private readonly OrderedLineBatch cityLines=new();
    private static readonly Color[] CourtyardGrassTint=Enumerable.Repeat(new Color(.82f,.94f,.76f),4).ToArray();
    private static readonly Color[] CourtyardSnowTint=Enumerable.Repeat(Colors.White,4).ToArray();
    private static readonly Color[] PavingTint={new(1.08f,1.07f,.99f),new(1.08f,1.07f,.99f),new(1.08f,1.07f,.99f),new(1.08f,1.07f,.99f)};

    // Loaded once on the game thread. Metadata owns the baked ground pivot; map objects
    // continue to own their unchanged collision footprint and visibility position.
    private void LoadLandscapeArt()
    {
        const string root="res://Assets/Terrain/Landscape/";
        using var metadata=JsonDocument.Parse(Godot.FileAccess.GetFileAsString(root+"trees.json"));
        var data=metadata.RootElement;
        landscapeTreeFrame=data.GetProperty("frame").GetInt32();
        landscapeTreeColumns=data.GetProperty("columns").GetInt32();
        var anchor=data.GetProperty("anchor");
        landscapeTreeAnchor=new(anchor[0].GetSingle(),anchor[1].GetSingle());
        landscapeTreeAtlas=GD.Load<Texture2D>(root+"trees.png");
        using var buildings=JsonDocument.Parse(Godot.FileAccess.GetFileAsString(root+"buildings.json"));
        var buildingData=buildings.RootElement;
        landscapeBuildingFrame=buildingData.GetProperty("frame").GetInt32();
        landscapeBuildingColumns=buildingData.GetProperty("columns").GetInt32();
        landscapeBuildingSize=buildingData.GetProperty("logicalSize").GetSingle();
        landscapeBodyHeights=buildingData.GetProperty("bodyHeights").EnumerateArray().Select(v=>v.GetSingle()).ToArray();
        landscapeVariantHeightScale=buildingData.GetProperty("variantHeightScale").GetSingle();
        var buildingAnchor=buildingData.GetProperty("anchor");
        landscapeBuildingAnchor=new(buildingAnchor[0].GetSingle(),buildingAnchor[1].GetSingle());
        landscapeBuildingAtlas=GD.Load<Texture2D>(root+"buildings.png");
        waterfrontAtlas=GD.Load<Texture2D>(root+"waterfront.png");
        waterfrontMask=GD.Load<Bitmap>(root+"waterfront-mask.res");
        if(waterfrontMask.GetSize()!=waterfrontAtlas.GetSize())
            throw new InvalidOperationException("Waterfront picking mask does not match its atlas");
        landscapeBuildingMask?.Dispose();
        // Original-alpha CPU resource keeps occlusion independent of GPU compression
        // and avoids reading the full colour atlas back merely to build a one-bit mask.
        landscapeBuildingMask=GD.Load<Bitmap>(root+"buildings-mask.res");
        if(landscapeBuildingMask==null||landscapeBuildingMask.GetSize()!=new Vector2I(
            landscapeBuildingAtlas.GetWidth(),landscapeBuildingAtlas.GetHeight()))
            throw new InvalidOperationException("Landscape building mask is missing or has stale dimensions; rebake assets.");
    }
    // Prepare only visible friendly mobile units. Hover/selection never exposes an enemy
    // through fog and never changes a neutral object's simulation collision footprint.
    private void PrepareLandscapeFocus()
    {
        landscapeFocusUnits.Clear();landscapeOccludedUnits.Clear();
        previewBoxIds.Clear();
        if(PreparingBox)
        {
            CollectBoxCandidates(new Rect2(dragStart,mouse-dragStart).Abs());
            foreach(var candidate in boxCandidates)previewBoxIds.Add(candidate.Id);
        }
        hoveredOfficeId=PickOffice(GetViewport().GetMousePosition())?.Plot.Id??-1;
        var pointer=GetViewport().GetMousePosition();
        bool pointerInBattle=!terrainComparisonCapture&&new Rect2(Vector2.Zero,new Vector2(BattleRight,BattleBottom)).HasPoint(pointer);
        Unit? nearest=null;float nearestDistance=22*22*camera.Zoom*camera.Zoom;
        foreach(var unit in sim.Units)
        {
            if(!unit.Alive||unit.Team!=LocalOwner||unit.Building||unit.Airborne||!CanView(unit))continue;
            var point=UnitScreen(unit);
            if(!EnvironmentOnScreen(point,60))continue;
            var cell=Simulation.Cell(unit.Position);
            if(selected.Contains(unit.Id)||previewBoxIds.Contains(unit.Id))landscapeFocusUnits.Add((unit,point,cell.X+cell.Y));
            float distance=CameraPoint(point).DistanceSquaredTo(pointer);
            if(pointerInBattle&&distance<nearestDistance){nearestDistance=distance;nearest=unit;}
        }
        if(nearest!=null&&!selected.Contains(nearest.Id)&&!previewBoxIds.Contains(nearest.Id))
        {
            var cell=Simulation.Cell(nearest.Position);
            landscapeFocusUnits.Add((nearest,UnitScreen(nearest),cell.X+cell.Y));
        }
    }
    // Eligibility variants are gameplay categories, not facade choices. Mix only
    // static lot coordinates so equal-capacity offices use both authored roofs;
    // ownership, fog, damage and simulation random state cannot change the result.
    private static int LandscapeBuildingVariant(LandscapeObject item)
    {
        if(OfficePlot.CapacityFor(item)==0)return item.Variant/2%2;
        uint hash=unchecked((uint)(int)item.Position.X*73856093u^(uint)(int)item.Position.Y*19349663u);
        hash^=hash>>16;hash=unchecked(hash*0x7feb352du);
        hash^=hash>>15;hash=unchecked(hash*0x846ca68bu);hash^=hash>>16;
        return (int)(hash&1);
    }
    private int LandscapeBuildingFrame(LandscapeObject item)
    {
        int archetype=item.Kind switch
        {
            LandscapeObjectKind.Apartment=>item.Variant%3,
            LandscapeObjectKind.Warehouse=>3+item.Variant%2,
            LandscapeObjectKind.Tower=>5,LandscapeObjectKind.TankFarm=>6,_=>7
        };
        // Eligible offices communicate their static capacity through silhouette:
        // small civic block, mid-rise office, then high-rise. This uses no live
        // ownership or visibility, so scouting cannot change a building's model.
        if(sim.Map.LayoutRevision>=2)
            archetype=OfficePlot.CapacityFor(item) switch{2=>0,4=>1,6=>5,_=>archetype};
        int variant=LandscapeBuildingVariant(item);
        return archetype*16+variant*8+((item.Footprint.X-2)*2+item.Footprint.Y-2)*2+(sim.Map.Style==TerrainStyle.Snow?1:0);
    }
    private Rect2 LandscapeBuildingBounds(LandscapeObject item)
    {
        var center=Project(item.Position+((Vector2)item.Footprint-Vector2.One)*.5f);
        float size=landscapeBuildingSize*(drawingBattle?1:camera.Zoom);
        return new(center-landscapeBuildingAnchor*size,Vector2.One*size);
    }
    // Body-local coordinates match the baked Blender mesh after swapping its X/Y
    // to game Y/X. Both window weapons and facade details share this projection.
    private Vector2 LandscapeBodyPoint(LandscapeObject item,Vector2 offset,float height)
    {
        offset.X-=item.Footprint.X*.12f;
        return LandscapeLotPoint(item,offset,height);
    }
    // Lot fixtures are not shifted back with the main building volume. This shares
    // the atlas projection while preserving authored courtyard lamp positions.
    private Vector2 LandscapeLotPoint(LandscapeObject item,Vector2 offset,float height)
    {
        var center=item.Position+((Vector2)item.Footprint-Vector2.One)*.5f;
        float vertical=21*MathF.Sqrt(2)*MathF.Sqrt(1-12f/21*(12f/21));
        return Project(center+offset)-new Vector2(0,height*vertical*(drawingBattle?1:camera.Zoom));
    }
    private float LandscapeBodyHeight(LandscapeObject item)=>landscapeBodyHeights[LandscapeBuildingFrame(item)/16]*
        (LandscapeBuildingVariant(item)==1?landscapeVariantHeightScale:1);

    // Emissive details match the existing atlas windows and courtyard lamp. At most
    // eight window quads per building; static hashes avoid flicker and simulation RNG.
    private void DrawNightFacade(LandscapeObject item,OfficeView? office,float alpha)
    {
        if(!NightEnvironmentActive||!ViewerExplored(item.Position))return;
        var lamp=LandscapeLotPoint(item,new Vector2(item.Footprint.X*.34f,-item.Footprint.Y*.41f+.19f),1.07f);
        if(environmentMask!=null)
            DrawTextureRect(environmentMask,new Rect2(lamp-Vector2.One*7,Vector2.One*14),false,new Color(1,.73f,.35f,.28f*alpha));
        DrawCircle(lamp,1.4f,new Color(1,.89f,.62f,alpha));nightLightsDrawn++;
        int archetype=LandscapeBuildingFrame(item)/16;
        if(archetype is 3 or 4 or 6)return;
        float height=LandscapeBodyHeight(item),x=item.Footprint.X*.67f*.42f,y=item.Footprint.Y*.9f*.42f;
        int floors=Math.Max(2,(int)MathF.Round(height/.48f));
        int seed=TileHash((int)item.Position.X,(int)item.Position.Y,821)&int.MaxValue;
        int count=office?.Health is {} hp&&hp<office.Plot.MaximumHealth*.65f?2:8;
        for(int index=0;index<count;index++)
        {
            bool face=index%2==0;float span=face?y:x;
            int level=(seed%floors+index*3)%floors,column=(seed>>(index+1))&3;
            // The civic retail variant replaces its ground-floor window grid with
            // shop glazing and an awning; keep point-lit windows on the upper floors.
            if(archetype==2&&LandscapeBuildingVariant(item)==1&&level==0)level=1;
            float across=(column-1.5f)/4*span*2,z=.49f+level*(height-.4f)/floors;
            Vector2 Point(float u,float h)=>LandscapeBodyPoint(item,face?new Vector2(x+.038f,u):new Vector2(u,y+.038f),h);
            TerrainQuad[0]=Point(across-span*.095f,z-.065f);TerrainQuad[1]=Point(across+span*.095f,z-.065f);
            TerrainQuad[2]=Point(across+span*.095f,z+.065f);TerrainQuad[3]=Point(across-span*.095f,z+.065f);
            terrainSolidBatch.Add(this,TerrainQuad,new Color(1,.75f,.39f,.72f*alpha));nightLightsDrawn++;
        }
        terrainSolidBatch.Flush(this);
    }

    // Only viewer-filtered observations enter this drawing path. No live crew,
    // health or ownership lookup is allowed here; hidden changes keep the same pixels.
    private void DrawOfficeFacade(LandscapeObject item,OfficeView office,Color tint)
    {
        float x=item.Footprint.X*.67f*.42f,y=item.Footprint.Y*.9f*.42f;
        float condition=office.Health.HasValue?Math.Clamp(office.Health.Value/office.Plot.MaximumHealth,0,1):1;
        Color Paint(string color)=>new Color(color)*tint;
        Vector2 Point(bool face,float across,float z)=>LandscapeBodyPoint(item,
            face?new Vector2(x+.044f,across):new Vector2(across,y+.044f),z);
        void Panel(bool face,float across,float z,float width,float height,Color color)=>DrawColoredPolygon(new[]{
            Point(face,across-width/2,z),Point(face,across+width/2,z),
            Point(face,across+width/2,z+height),Point(face,across-width/2,z+height)},color);
        // A continuous civic-blue lintel and pale metal edging identify eligible
        // offices independently of the small capacity marker or their current owner.
        foreach(bool face in new[]{true,false})
        {
            float span=face?y:x;
            Panel(face,0,.69f,span*1.93f,.14f,Paint("315c68"));
            Panel(face,0,.81f,span*1.95f,.025f,Paint("c2c8b7"));
        }
        // Project a shallow entrance canopy, not a screen-space badge floating over the wall.
        var canopy=new[]{new Vector2(x+.055f,-.37f),new Vector2(x+.055f,.37f),
            new Vector2(x+.38f,.37f),new Vector2(x+.38f,-.37f)};
        DrawColoredPolygon(canopy.Select(p=>LandscapeBodyPoint(item,p,.69f)).ToArray(),Paint("497a85"));
        DrawLine(LandscapeBodyPoint(item,canopy[2],.69f),LandscapeBodyPoint(item,canopy[3],.69f),Paint("b7c2ae"),1.3f);

        float bodyHeight=LandscapeBodyHeight(item);int floors=Math.Max(2,(int)MathF.Round(bodyHeight/.48f));
        bool occupied=office.Owner is >=0;
        if(!occupied&&condition>=.8f)return;
        foreach(bool face in new[]{true,false})
        {
            float span=face?y:x;
            for(int level=0;level<Math.Min(floors,3);level++)for(int column=0;column<4;column++)
            {
                float across=(column-1.5f)/4*span*2,z=.49f+level*(bodyHeight-.4f)/floors;
                int seed=office.Plot.Id+level*7+column*3+(face?0:5);
                bool broken=condition<.8f&&seed%5<(condition<.4f?4:2);
                if(broken)
                {
                    Panel(face,across,z-.10f,span*.24f,.21f,Paint("151b1d"));
                    DrawLine(Point(face,across-span*.1f,z+.09f),Point(face,across-span*.04f,z+.01f),Paint("98a7a3"),.8f);
                }
                if(occupied&&level==1)
                {
                    Panel(face,across,z-.105f,span*.31f,.08f,Paint("8c8466"));
                    DrawLine(Point(face,across,z-.1f),Point(face,across,z-.03f),Paint("504e40"),.8f);
                }
            }
            if(condition<.65f)
            {
                float z=Math.Min(bodyHeight*.55f,2.1f),u=span*.46f;
                var crack=new[]{Point(face,u,z),Point(face,u-.11f,z-.18f),Point(face,u+.03f,z-.31f),Point(face,u-.13f,z-.52f)};
                DrawPolyline(crack,Paint("24272a"),condition<.35f?1.8f:1.2f,true);
                DrawLine(crack[1],Point(face,u-.3f,z-.21f),Paint("24272a"),1,true);
            }
        }
        // Three bounded puffs only for currently visible critical damage. Remembered
        // buildings keep their static damage details without a live smoke beacon.
        if(office.Visible&&condition<.35f&&environmentMask!=null)
        {
            float zoom=drawingBattle?1:camera.Zoom;
            var origin=Point(true,y*.25f,Math.Min(bodyHeight*.45f,1.5f));
            for(int puff=0;puff<3;puff++)
            {
                float phase=(sim.Time*.43f+office.Plot.Id*.17f+puff/3f)%1;
                var at=origin+new Vector2(phase*8,-phase*28)*zoom;
                float radius=(3+phase*9)*zoom;
                float alpha=MathF.Sin(phase*MathF.PI)*.3f*tint.A;
                DrawTextureRect(environmentMask,new Rect2(at-Vector2.One*radius,Vector2.One*radius*2),false,new Color(.24f,.26f,.25f,alpha));
            }
        }
    }
    private bool LandscapeCoversPoint(int frame,Rect2 bounds,Vector2 point)
    {
        if(landscapeBuildingMask==null||!bounds.HasPoint(point))return false;
        bool landmark=frame>=128;
        int size=landmark?waterfrontMask.GetSize().X/2:landscapeBuildingFrame;
        int columns=landmark?2:landscapeBuildingColumns;
        int index=landmark?frame-128:frame;
        var pixel=(point-bounds.Position)/bounds.Size*size;
        return (landmark?waterfrontMask:landscapeBuildingMask).GetBitv(new Vector2I(
            index%columns*size+(int)pixel.X,index/columns*size+(int)pixel.Y));
    }
    private Color LandscapeFocusTint(LandscapeObject item,int frame,Rect2 bounds)
    {
        bool fade=false;
        float depth=item.Position.X+item.Position.Y+item.Footprint.X+item.Footprint.Y;
        foreach(var focus in landscapeFocusUnits)
        {
            if(focus.Depth>=depth)continue;
            if(!LandscapeCoversPoint(frame,bounds,focus.Point)&&
               !LandscapeCoversPoint(frame,bounds,focus.Point-new Vector2(0,12)))continue;
            fade=true;landscapeOccludedUnits.Add(focus.Unit.Id);
        }
        // An office's doorway and capacity flag can sit behind a taller neighbour.
        // Selection fades that foreground scenery just like a selected ground unit,
        // without hiding the selected office itself or consulting unseen live state.
        if(SelectedOffice() is {} office&&office.Plot.Position!=item.Position&&
            office.Plot.Position.X+office.Plot.Position.Y+office.Plot.Footprint.X+office.Plot.Footprint.Y<depth&&
            LandscapeCoversPoint(frame,bounds,SurfacePoint(office.Plot.Entrance)))fade=true;
        return new Color(1,1,1,fade?.24f:1);
    }
    private void DrawLandscapeFocusMarkers()
    {
        // Still below fog and weapon effects. The small bracket remains visible through
        // several faded buildings without rendering a second, misleading unit body.
        foreach(var focus in landscapeFocusUnits)
        {
            if(!landscapeOccludedUnits.Contains(focus.Unit.Id))continue;
            var p=focus.Point;
            DrawArc(p,21,0,Mathf.Tau,32,new Color("142b30"),3,true);
            DrawArc(p,21,0,Mathf.Tau,32,cyan,1.5f,true);
        }
    }
    private void BuildLandscape()
    {
        landscape=(sim.Map.Landscape??Array.Empty<LandscapeObject>()).OrderBy(o=>o.Position.X+o.Position.Y+o.Footprint.X+o.Footprint.Y).ToArray();
        landscapeFootprints.Clear();
        foreach(var item in landscape)
            for(int y=0;y<item.Footprint.Y;y++)for(int x=0;x<item.Footprint.X;x++)
                landscapeFootprints.Add(Simulation.Cell(item.Position)+new Vector2I(x,y));
        cityDistrict.Build(sim,landscape,terrainGeometry.roads,terrainGeometry.VisualTerrain);
        BuildLandscapePaving();
        BuildWaterfrontAprons();
    }
    // Unite adjacent foundations and their existing clear margins into one plaza.
    // No water, high ground or unrelated rock is painted as an accessible sidewalk.
    private void BuildLandscapePaving()
    {
        landscapePaving.Clear();landscapeCurbEdges.Clear();
        var cells=new HashSet<Vector2I>();
        foreach(var item in landscape)
        {
            if(item.Kind<LandscapeObjectKind.Apartment)continue;
            var origin=Simulation.Cell(item.Position);
            for(int y=-1;y<=item.Footprint.Y;y++)for(int x=-1;x<=item.Footprint.X;x++)
            {
                var cell=origin+new Vector2I(x,y);
                if(cell.X<0||cell.Y<0||cell.X>=sim.Width||cell.Y>=sim.Height||sim.Water.Contains(cell)||sim.ElevationAt(cell)>0)continue;
                bool foundation=x>=0&&y>=0&&x<item.Footprint.X&&y<item.Footprint.Y;
                if(!foundation&&cityDistrict.RoadClearance.Contains(cell))continue;
                if(foundation||terrainGeometry.VisualTerrain(cell))cells.Add(cell);
            }
        }
        foreach(var row in cells.GroupBy(c=>c.Y).OrderBy(g=>g.Key))
        {
            var xs=row.Select(c=>c.X).OrderBy(x=>x).ToArray();
            for(int index=0;index<xs.Length;index++)
            {
                int first=xs[index],last=first;
                while(index+1<xs.Length&&xs[index+1]==last+1)last=xs[++index];
                landscapePaving.Add(new[]{new Vector2(first-.5f,row.Key-.5f),new Vector2(last+.5f,row.Key-.5f),
                    new Vector2(last+.5f,row.Key+.5f),new Vector2(first-.5f,row.Key+.5f)});
            }
        }
        foreach(var cell in cells)
        foreach(var direction in ShoreDirections)
        {
            if(cells.Contains(cell+direction))continue;
            var midpoint=(Vector2)cell+(Vector2)direction*.5f;
            var tangent=direction.X==0?new Vector2(.5f,0):new Vector2(0,.5f);
            landscapeCurbEdges.Add((midpoint-tangent,midpoint+tangent));
        }
    }
    // Scratch world quad shares the fixed-size renderer batch; no per-frame arrays.
    private readonly Vector2[] cityRoadWorldQuad=new Vector2[4];
    // Both dry and wet surfaces use identical convex fan faces. Scratch arrays
    // belong to the game-thread renderer and must be submitted before reuse.
    private void ProjectCityRoadQuad(Vector2[] world,int edge)
    {
        cityRoadWorldQuad[0]=world[0];cityRoadWorldQuad[1]=world[edge];
        cityRoadWorldQuad[2]=world[edge+1];cityRoadWorldQuad[3]=world[Math.Min(edge+2,world.Length-1)];
        for(int i=0;i<4;i++)TerrainQuad[i]=Project(cityRoadWorldQuad[i]);
    }
    private void DrawCityRoads()
    {
        cityLines.BeginFrame();
        if(legacyEnvironment)return;
        var shoulder=sim.Map.Style==TerrainStyle.Snow?new Color("adbfc5"):new Color("a8a697");
        for(int pass=0;pass<2;pass++)
        {
            foreach(var road in cityDistrict.Roads)
            {
                if(!SegmentVisible(Project(road.A),Project(road.B)))continue;
                var world=pass==0?road.Shoulder:road.Surface;
                // Convex beveled ribbons become three adjacent fan quads, keeping
                // the existing ordered texture batch and continuous world UVs.
                for(int edge=1;edge<world.Length-1;edge+=2)
                {
                    ProjectCityRoadQuad(world,edge);
                    if(environmentSurfaces.TryGetValue("gravel",out var asphalt))
                        terrainSolidBatch.AddTextured(this,TerrainQuad,cityRoadWorldQuad,pass==0?PavingTint:AsphaltTint,asphalt,pass==0?3:4);
                    else terrainSolidBatch.Add(this,TerrainQuad,pass==0?shoulder:new Color("3c4144"));
                }
            }
            terrainSolidBatch.Flush(this);
            // All paving is submitted before joints, then all asphalt covers the
            // central portions and intersections. Seams never stripe the roadway.
            if(pass==0&&camera.Zoom>=.65f)
                foreach(var joint in cityDistrict.SidewalkJoints)
                {
                    var a=Project(joint.A);var b=Project(joint.B);
                    if(SegmentVisible(a,b))cityLines.Add(this,a,b,new Color("434b49",.24f),.7f);
                }
            cityLines.Flush(this); // Asphalt must cover sidewalk seam centers.
        }
    }
    private void DrawLandscapeGround()
    {
        if(!legacyEnvironment&&environmentSurfaces.TryGetValue("gravel",out var paving))
        {
            // Continuous courtyard paving connects to the sidewalk. Flat lawn
            // beds keep all existing movement and construction rules unchanged.
            foreach(var court in cityDistrict.Courtyards)
            {
                if(!EnvironmentOnScreen(Project(court.Center),220))continue;
                for(int i=0;i<4;i++)TerrainQuad[i]=Project(court.Paving[i]);
                terrainSolidBatch.AddTextured(this,TerrainQuad,court.Paving,PavingTint,paving,3);
                foreach(var lawn in court.Lawns)
                {
                    for(int i=0;i<4;i++)TerrainQuad[i]=Project(lawn[i]);
                    bool snowLawn=sim.Map.Style==TerrainStyle.Snow;
                    if(environmentSurfaces.TryGetValue(snowLawn?"snow":"grass",out var turf))
                        terrainSolidBatch.AddTextured(this,TerrainQuad,lawn,snowLawn?CourtyardSnowTint:CourtyardGrassTint,turf,3);
                    else terrainSolidBatch.Add(this,TerrainQuad,snowLawn?new Color("b4c6c6"):new Color("617b50"));
                }
            }
            terrainSolidBatch.Flush(this);
            foreach(var court in cityDistrict.Courtyards)
            {
                if(!EnvironmentOnScreen(Project(court.Center),220))continue;
                foreach(var lawn in court.Lawns)
                    for(int i=0;i<4;i++)cityLines.Add(this,Project(lawn[i]),Project(lawn[(i+1)%4]),new Color("b4b39a",.75f),1);
            }
            cityLines.Flush(this);
            foreach(var strip in landscapePaving)
            {
                if(!SegmentVisible(Project(strip[0]),Project(strip[2])))continue;
                for(int i=0;i<4;i++)TerrainQuad[i]=Project(strip[i]);
                terrainSolidBatch.AddTextured(this,TerrainQuad,strip,PavingTint,paving,3);
            }
            terrainSolidBatch.Flush(this);
            foreach(var edge in landscapeCurbEdges)
            {
                var a=Project(edge.A);var b=Project(edge.B);
                if(!SegmentVisible(a,b))continue;
                DrawLine(a+Vector2.Down,b+Vector2.Down,new Color("353e36",.35f),2,true);
                DrawLine(a,b,new Color("c2bca6",.7f),1.2f,true);
            }
            // Distinct aprons give otherwise similar blocks a visible purpose.
            // Finishes are static ground overlays; no raised planter suggests an
            // obstacle on the walkable office perimeter. Draw before parking paint.
            bool snow=sim.Map.Style==TerrainStyle.Snow;
            foreach(var patch in cityDistrict.LotPatches)
            {
                if(!EnvironmentOnScreen(Project(patch.Cell),55))continue;
                for(int i=0;i<4;i++)TerrainQuad[i]=Project(patch.Corners[i]);
                var tint=patch.Finish switch
                {
                    CityDistrictLayout.LotFinish.Lawn=>snow?new Color("a8bcb6",.64f):new Color("507044",.65f),
                    CityDistrictLayout.LotFinish.Loading=>new Color("515958",.38f),
                    _=>new Color("c0ac98",.27f)
                };
                terrainSolidBatch.Add(this,TerrainQuad,tint);
            }
            terrainSolidBatch.Flush(this);
            if(camera.Zoom>=.65f)
                foreach(var patch in cityDistrict.LotPatches)
                {
                    if(!EnvironmentOnScreen(Project(patch.Cell),55))continue;
                    var edgeColor=patch.Finish==CityDistrictLayout.LotFinish.Lawn?new Color("b4b39a",.65f):new Color("4b5049",.18f);
                    for(int i=0;i<4;i++)cityLines.Add(this,Project(patch.Corners[i]),Project(patch.Corners[(i+1)%4]),edgeColor,.8f);
                }
            if(waterfrontAprons.Count>0)DrawWaterfrontAprons();
            // Paint stays subordinate to troops; grates disappear at distant zoom.
            foreach(var dash in cityDistrict.CenterDashes)
            {
                var a=Project(dash.A);var b=Project(dash.B);
                if(SegmentVisible(a,b))cityLines.Add(this,a,b,new Color("d2cdb5",.58f),1.15f);
            }
            if(camera.Zoom>=.85f)
                foreach(var bar in cityDistrict.DrainBars)
                {
                    var a=Project(bar.A);var b=Project(bar.B);
                    if(SegmentVisible(a,b))cityLines.Add(this,a,b,new Color("343e3e",.7f),1.2f);
                }
            foreach(var marking in cityDistrict.Markings)
            {
                var a=Project(marking.A);var b=Project(marking.B);
                if(!SegmentVisible(a,b))continue;
                cityLines.Add(this,a,b,marking.Industrial?new Color("c6a15c",.7f):new Color("d8d7c5",.65f),1.1f);
            }
            cityLines.Flush(this); // Preserve the crosswalk overlay order.
            foreach(var crossing in cityDistrict.Crossings)
            {
                if(!EnvironmentOnScreen(Project(crossing.Junction),160))continue;
                foreach(var stripe in crossing.Stripes)
                {
                    for(int i=0;i<4;i++)TerrainQuad[i]=Project(stripe[i]);
                    terrainSolidBatch.Add(this,TerrainQuad,new Color("d8d7c5",.68f));
                }
            }
            terrainSolidBatch.Flush(this);
            return;
        }
        foreach(var item in landscape)
        {
            if(item.Kind<LandscapeObjectKind.Apartment)continue;
            var p=Project(item.Position);if(!EnvironmentOnScreen(p,180))continue;
            var a=item.Position-Vector2.One;
            var b=a+new Vector2(item.Footprint.X+1,0);
            var c=a+(Vector2)item.Footprint+Vector2.One;
            var d=a+new Vector2(0,item.Footprint.Y+1);
            DrawColoredPolygon(new[]{Project(a),Project(b),Project(c),Project(d)},new Color("667476",.72f));
            DrawLine(Project(a),Project(b),new Color("aab2a5",.6f),2);
            DrawLine(Project(a),Project(d),new Color("aab2a5",.6f),2);
        }
    }
    private void DrawLandscapeBehind(float depth)
    {
        while(landscapeFlush<landscape.Length)
        {
            var item=landscape[landscapeFlush];
            if(item.Position.X+item.Position.Y+item.Footprint.X+item.Footprint.Y>=depth)break;
            landscapeFlush++;
            var p=Project(item.Position);
            if(!EnvironmentOnScreen(p,300))continue;
            if(!ViewerExplored(item.Position)&&LandscapeOffice(item)==null)continue;
            if(item.Kind is LandscapeObjectKind.Pine or LandscapeObjectKind.Broadleaf)DrawLandscapeTree(item,p);
            else DrawLandscapeBuilding(item);
        }
    }
    private void DrawLandscapeTree(LandscapeObject item,Vector2 p)
    {
        if(landscapeTreeAtlas!=null&&!legacyEnvironment)
        {
            bool snowy=sim.Map.Style==TerrainStyle.Snow;
            int family=item.Kind==LandscapeObjectKind.Pine?0:
                sim.Map.Style==TerrainStyle.Coast&&item.Variant%3==0?2:1;
            int frame=family*6+item.Variant%3*2+(snowy?1:0);
            float spriteSize=90+item.Height*8;
            if(environmentMask!=null)
                DrawTextureRect(environmentMask,new Rect2(p-new Vector2(19,6),new Vector2(44,21)),false,new Color(0,0,0,.28f));
            DrawTextureRectRegion(landscapeTreeAtlas,
                new Rect2(p-landscapeTreeAnchor*spriteSize,new Vector2(spriteSize,spriteSize)),
                new Rect2(frame%landscapeTreeColumns*landscapeTreeFrame,
                    frame/landscapeTreeColumns*landscapeTreeFrame,landscapeTreeFrame,landscapeTreeFrame),NightSceneryLight);
            return;
        }
        float size=11+item.Height*2;bool snow=sim.Map.Style==TerrainStyle.Snow;
        var shadow=Enumerable.Range(0,12).Select(i=>p+new Vector2(size*.3f,5)+new Vector2(MathF.Cos(i*Mathf.Tau/12)*size*.8f,MathF.Sin(i*Mathf.Tau/12)*size*.32f)).ToArray();
        DrawColoredPolygon(shadow,new Color(0,0,0,.2f));
        DrawLine(p,p-new Vector2(0,size*1.8f),new Color("605a42"),3);
        if(item.Kind==LandscapeObjectKind.Pine)
        {
            for(int layer=0;layer<3;layer++)
            {
                float width=size*(1-layer*.2f),y=-size*.5f-layer*size*.5f;
                var shape=new[]{p+new Vector2(-width,y),p+new Vector2(0,y-size*1.4f),p+new Vector2(width,y)};
                DrawColoredPolygon(shape,new Color(layer==0?"26483d":layer==1?"38634e":"4f7960"));
                if(snow)DrawColoredPolygon(new[]{shape[1],shape[1].Lerp(shape[0],.72f),shape[1].Lerp(shape[2],.72f)},new Color("d4e2df"));
            }
        }
        else
        {
            var shade=new Color(item.Variant%3==0?"56734a":"3e6849");
            DrawCircle(p-new Vector2(0,size*1.5f),size,shade.Darkened(.2f));
            DrawCircle(p+new Vector2(-size*.4f,-size*1.85f),size*.72f,shade);
            DrawCircle(p+new Vector2(size*.35f,-size*1.8f),size*.65f,shade.Lightened(.12f));
            DrawCircle(p+new Vector2(-size*.3f,-size*2.15f),size*.4f,shade.Lightened(.22f));
        }
    }
    private void DrawLandscapeBuilding(LandscapeObject item)
    {
        var office=LandscapeOffice(item);
        if(office is {Health:0})
        {
            for(int y=0;y<item.Footprint.Y;y++)for(int x=0;x<item.Footprint.X;x++)
            {
                var p=SurfacePoint(item.Position+new Vector2(x,y));
                DrawColoredPolygon(new[]{p+new Vector2(-17,0),p+new Vector2(0,-8),p+new Vector2(17,0),p+new Vector2(0,8)},new Color(.21f,.20f,.18f,.5f));
                for(int piece=0;piece<3;piece++)
                {
                    int seed=office.Plot.Id*31+x*17+y*13+piece*7;
                    var at=p+new Vector2(seed%19-9,seed%9-4);float size=3+seed%4;
                    DrawColoredPolygon(new[]{at+new Vector2(-size,0),at+new Vector2(-1,-size),at+new Vector2(size,1),at+new Vector2(0,3)},new Color("74736b"));
                    DrawLine(at+new Vector2(-size,0),at+new Vector2(-1,-size),new Color("b2afa1"),1);
                }
            }
            return;
        }
        if(landscapeBuildingAtlas!=null&&!legacyEnvironment&&
            item.Footprint.X is 2 or 3&&item.Footprint.Y is 2 or 3)
        {
            int frame=LandscapeDisplayFrame(item);
            // The baked center is the center of the existing occupied cells, not the
            // north corner. Uniform scaling preserves the 21:12 footprint projection.
            var center=Project(item.Position+((Vector2)item.Footprint-Vector2.One)*.5f);
            var bounds=LandscapeBuildingBounds(item);
            var tint=LandscapeFocusTint(item,frame,bounds)*NightSceneryLight;
            if(office?.Health is {} health)
            {
                float condition=Math.Clamp(health/office.Plot.MaximumHealth,0,1);
                float shade=.55f+.45f*condition;
                tint=new Color(tint.R*shade,tint.G*shade,tint.B*shade,tint.A);
            }
            if(environmentMask!=null)
                DrawTextureRect(environmentMask,new Rect2(center-new Vector2(28,8),
                    new Vector2(84,38)),false,new Color(0,0,0,.3f*tint.A));
            bool landmark=frame>=128;
            int columns=landmark?2:landscapeBuildingColumns;
            int size=landmark?waterfrontAtlas.GetWidth()/2:landscapeBuildingFrame;
            int index=landmark?frame-128:frame;
            DrawTextureRectRegion(landmark?waterfrontAtlas:landscapeBuildingAtlas,bounds,
                new Rect2(index%columns*size,index/columns*size,size,size),tint);
            if(!landmark)DrawNightFacade(item,office,tint.A);
            if(office!=null){DrawOfficeFacade(item,office,tint);DrawOfficeMarker(office);}
            return;
        }
        var world=item.Position-Vector2.One*.5f;
        var a=Project(world);var b=Project(world+new Vector2(item.Footprint.X,0));
        var c=Project(world+(Vector2)item.Footprint);var d=Project(world+new Vector2(0,item.Footprint.Y));
        if(item.Kind==LandscapeObjectKind.TankFarm)
        {
            var point=(a+c)*.5f;float radius=item.Footprint.X*10;float tankHeight=item.Height*4;
            var bottom=Enumerable.Range(0,20).Select(i=>point+new Vector2(MathF.Cos(i*Mathf.Tau/20)*radius,MathF.Sin(i*Mathf.Tau/20)*radius*.48f)).ToArray();
            var top=bottom.Select(v=>v-new Vector2(0,tankHeight)).ToArray();
            DrawColoredPolygon(bottom,new Color(0,0,0,.25f));
            DrawColoredPolygon(new[]{point+new Vector2(-radius,0),point+new Vector2(radius,0),point+new Vector2(radius,-tankHeight),point+new Vector2(-radius,-tankHeight)},new Color("73868b"));
            DrawColoredPolygon(top,new Color(sim.Map.Style==TerrainStyle.Snow?"d6e1df":"c0c8bd"));
            DrawPolyline(top.Concat(new[]{top[0]}).ToArray(),new Color("d5d2b7"),2,true);
            DrawLine(point+new Vector2(radius*.65f,-tankHeight),point+new Vector2(radius*.65f,0),new Color("d3b876"),2);
            return;
        }
        float height=item.Height*6;
        var lift=new Vector2(0,height);var roof=new[]{a-lift,b-lift,c-lift,d-lift};
        var colors=new[]{"829493","9d9685","718798","b0a28a","788577","887f85","9aabaf","847668"};
        var wall=new Color(colors[item.Variant%colors.Length]);
        if(sim.Map.Style==TerrainStyle.Snow)wall=wall.Lerp(new Color("b5c8cf"),.3f);
        DrawColoredPolygon(new[]{a+new Vector2(12,6),b+new Vector2(28,10),c+new Vector2(28,10),d+new Vector2(12,6)},new Color(0,0,0,.22f));
        DrawColoredPolygon(new[]{b,c,c-lift,b-lift},wall.Darkened(.3f));
        DrawColoredPolygon(new[]{d,c,c-lift,d-lift},wall.Darkened(.13f));
        DrawColoredPolygon(roof,wall.Lightened(.12f));
        DrawPolyline(new[]{roof[0],roof[1],roof[2],roof[3],roof[0]},wall.Lightened(.28f),1.4f,true);
        if(item.Kind==LandscapeObjectKind.Warehouse)
        {
            for(int i=1;i<6;i++)DrawLine(roof[0].Lerp(roof[3],i/6f),roof[1].Lerp(roof[2],i/6f),wall.Darkened(.16f),1);
            var door=c.Lerp(d,.5f);DrawLine(door-new Vector2(0,4),door-new Vector2(0,MathF.Min(24,height*.65f)),new Color("36434a"),13);
        }
        else
        {
            int floors=Math.Max(1,item.Height/2);
            foreach(var edge in new[]{(b,c),(d,c)})
                for(int level=0;level<floors;level++)for(int window=1;window<5;window++)
                {
                    var at=edge.Item1.Lerp(edge.Item2,window/5f)-new Vector2(0,10+level*10);
                    if(10+level*10>height-5)continue;
                    DrawLine(at-new Vector2(2,0),at+new Vector2(2,0),new Color((window+level+item.Variant)%5==0?"c9bb78":"354e5b"),4);
                }
            var middle=(roof[0]+roof[2])*.5f;
            DrawColoredPolygon(new[]{middle+new Vector2(-10,-4),middle+new Vector2(2,-10),middle+new Vector2(12,-5),middle+new Vector2(0,1)},wall.Darkened(.2f));
            if(item.Kind==LandscapeObjectKind.Tower)
            {DrawLine(middle,middle-new Vector2(0,23),new Color("b8c1bd"),2);DrawCircle(middle-new Vector2(0,23),2,new Color("dfa977"));}
        }
        if(item.Kind==LandscapeObjectKind.Observatory)
        {
            var dish=(roof[0]+roof[2])*.5f-new Vector2(0,8);
            DrawLine(dish+new Vector2(0,8),dish-new Vector2(0,14),new Color("b6c2be"),3);
            DrawArc(dish-new Vector2(0,14),14,.1f,Mathf.Pi-.1f,16,new Color("d5d9cb"),5,true);
            DrawLine(dish-new Vector2(0,14),dish+new Vector2(-6,-28),new Color("8c9da1"),2);
        }
        // Snow accumulates on roofs while the cliff/building silhouette stays readable.
        if(sim.Map.Style==TerrainStyle.Snow)
            DrawColoredPolygon(new[]{roof[0].Lerp(roof[2],.07f),roof[1].Lerp(roof[3],.07f),roof[2].Lerp(roof[0],.2f),roof[3].Lerp(roof[1],.2f)},new Color("d9e6e7"));
        if(office!=null)DrawOfficeMarker(office);
    }
}
