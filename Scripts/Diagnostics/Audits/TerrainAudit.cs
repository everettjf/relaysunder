// TerrainAudit.cs — 检查地形几何、坡道、装饰与绘制可读性。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditTerrainGeometry、SegmentStaysOnLand、AuditTerrainRendering、AuditEnvironmentReadability。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// Terrain presentation is checked in two independent ways: the cached geometry is verified against
// the map it was derived from, and the draw order is verified with real pixels, because the only
// thing that matters for occlusion is which quad ended up on top.
public partial class Main
{
    private void AuditTerrainGeometry()
    {
        var previousSim=sim;
        try
        {
            int mesas=0,roadSegments=0,rampsTotal=0,levelOne=0,levelTwo=0;
            for(int index=0;index<Maps.All.Length;index++)
            {
                sim=new Simulation(index){ComputerEnabled=false};
                terrainGeometry.Invalidate();
                RefreshTerrainStyle();
                if(sim.Rocks.Count>0&&terrainGeometry.mesaRuns.Length==0)throw new Exception($"Rock set produced no plateau geometry on map {index}");
                var covered=new Dictionary<Vector2I,int>();
                foreach(var run in terrainGeometry.mesaRuns)
                {
                    if(run[1].X<=run[0].X||run[2].Y<=run[0].Y)throw new Exception("Plateau run is not a rectangle");
                    for(int x=Mathf.RoundToInt(run[0].X+.5f);x<=Mathf.RoundToInt(run[1].X-.5f);x++)
                    for(int y=Mathf.RoundToInt(run[0].Y+.5f);y<=Mathf.RoundToInt(run[2].Y-.5f);y++)
                    {
                        var cell=new Vector2I(x,y);
                        covered.TryGetValue(cell,out int prior);covered[cell]=prior+1;
                    }
                }
                mesas+=terrainGeometry.mesaRuns.Length;
                // The raised runs cover the rock set exactly, and — on a map that authors its own elevation —
                // also the authored high ground, because the renderer takes the higher of the two levels.
                var raised=sim.Rocks.Concat(Enumerable.Range(0,sim.Width).SelectMany(x=>Enumerable.Range(0,sim.Height)
                    .Select(y=>new Vector2I(x,y))).Where(cell=>sim.ElevationAt(cell)>=1)).ToHashSet();
                bool authoredLandscape=sim.Map.LayoutRevision>0;
                if(authoredLandscape)
                {
                    // Authored maps draw continuous hill quads, including their one-cell slope apron.
                    // Decorative rock footprints have their own landscape objects, not mesa bodies.
                    var highGround=raised.Where(cell=>sim.ElevationAt(cell)>0).ToArray();
                    raised=highGround.SelectMany(cell=>Enumerable.Range(-1,3).SelectMany(dx=>
                        Enumerable.Range(-1,3).Select(dy=>cell+new Vector2I(dx,dy))))
                        .Where(cell=>sim.Terrain(cell)).ToHashSet();
                }
                if(covered.Count!=raised.Count||covered.Any(pair=>pair.Value!=1||!raised.Contains(pair.Key)))
                    throw new Exception($"Plateau runs do not cover the rock set and authored elevation exactly on map {index}");
                // Decorative rock height derives from rock cells, while authored walkable elevation also
                // affects movement and sight. Rock runs carry their derived level, and scree ramps remain
                // walkable land below the cliff.
                int level1=0,level2=0,high=0;
                foreach(var rock in sim.Rocks)
                {
                    byte level=HeightAt(rock.X,rock.Y);
                    if(level==1)level1++;else if(level==2)level2++;
                    else throw new Exception($"Rock cell has no terrain height on map {index}: {rock}");
                }
                for(int run=0;run<terrainGeometry.mesaRuns.Length;run++)
                {
                    var cell=Simulation.Cell(terrainGeometry.mesaRuns[run][0]+Vector2.One*.5f);
                    float expected=authoredLandscape
                        ? Enumerable.Range(-1,3).SelectMany(dx=>Enumerable.Range(-1,3)
                            .Select(dy=>sim.ElevationAt(cell+new Vector2I(dx,dy)))).Max()*MesaStep
                        : HeightAt(cell.X,cell.Y)*MesaStep;
                    if(Math.Abs(terrainGeometry.mesaRunHeight[run]-expected)>.01f)throw new Exception("Plateau run height does not match its cells");
                    if(terrainGeometry.mesaRunHeight[run]>MesaStep)high++;
                }
                if(!authoredLandscape&&level2>0&&high==0)throw new Exception($"Interior rock did not raise any run on map {index}");
                var seenRamps=new HashSet<Vector2I>();
                foreach(var ramp in terrainGeometry.terrainRamps)
                {
                    if(!seenRamps.Add(ramp))throw new Exception($"Duplicate scree ramp on map {index}");
                    if(!sim.Terrain(ramp))throw new Exception($"Scree ramp is not walkable land at {ramp}");
                    bool cliff=false;
                    foreach(var direction in new[]{Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right})
                    {
                        var next=ramp+direction;
                        // Either a long rock cliff (the derived scree) or an authored height difference the
                        // ramp is there to join.
                        if(sim.ElevationAt(next)>sim.ElevationAt(ramp)){cliff=true;break;}
                        if(HeightAt(next.X,next.Y)>=1&&terrainGeometry.RockRunLength(next,direction)>=3){cliff=true;break;}
                    }
                    if(!cliff)throw new Exception($"Scree ramp at {ramp} is not at the foot of a cliff or a level step");
                }
                if(terrainGeometry.terrainRamps.Count>MaxRamps)throw new Exception("Ramp layer exceeded its cap");
                // Rebuilding the cache must produce the same height field and ramps.
                var levels=terrainGeometry.terrainLevel.ToArray();var ramps=terrainGeometry.terrainRamps.ToArray();
                terrainGeometry.Invalidate();RefreshTerrainStyle();
                if(!levels.SequenceEqual(terrainGeometry.terrainLevel)||!ramps.SequenceEqual(terrainGeometry.terrainRamps))
                    throw new Exception($"Terrain height is not deterministic on map {index}");
                rampsTotal+=terrainGeometry.terrainRamps.Count;levelOne+=level1;levelTwo+=level2;
                foreach(var road in terrainGeometry.roads)
                {
                    if(road.Length<2)throw new Exception("Road has fewer than two points");
                    for(int i=0;i<road.Length;i++)if(!sim.Terrain(Simulation.Cell(road[i])))throw new Exception("Road leaves usable land");
                    for(int i=0;i<road.Length-1;i++)
                    {
                        roadSegments++;
                        if(!SegmentStaysOnLand(road[i],road[i+1]))throw new Exception("Road segment crosses rock or water");
                    }
                }
                if(terrainGeometry.decals.Length>MaxDecals+MaxSpeckle)throw new Exception("Decal layer exceeded its cap");
                foreach(var decal in terrainGeometry.decals)if(!sim.Terrain(Simulation.Cell(decal.Position)))throw new Exception("Decal is not on usable land");
                // A cap applied in scan order would fill up on the northern rows of a large map.
                int north=terrainGeometry.decals.Count(decal=>decal.Position.Y<sim.Height*.5f);
                var usable=Enumerable.Range(0,sim.Width).SelectMany(x=>Enumerable.Range(0,sim.Height)
                    .Select(y=>new Vector2I(x,y))).Where(sim.Terrain).ToArray();
                float northLand=(float)usable.Count(cell=>cell.Y<sim.Height*.5f)/Math.Max(1,usable.Length);
                if(terrainGeometry.decals.Length>=40&&Math.Abs((float)north/terrainGeometry.decals.Length-northLand)>.25f)
                    throw new Exception($"Decals are not spread across usable land on map {index} (north={north}/{terrainGeometry.decals.Length}, land={northLand:P0})");
            }
            GD.Print($"TERRAIN_GEOMETRY_OK {Maps.All.Length} maps, {mesas} merged plateau runs ({levelOne} rim cells, {levelTwo} interior cells), {rampsTotal} scree ramps and {roadSegments} road segments on land");
        }
        finally{sim=previousSim;terrainGeometry.Invalidate();}
    }
    private bool SegmentStaysOnLand(Vector2 from,Vector2 to)
    {
        float length=from.DistanceTo(to);
        int steps=Math.Max(1,Mathf.CeilToInt(length*4));
        for(int step=0;step<=steps;step++)if(!sim.Terrain(Simulation.Cell(from.Lerp(to,(float)step/steps))))return false;
        return true;
    }
    // One infantry behind a plateau and one in front of it, captured twice: once with no rock and
    // once with the rock. Only the unit behind may lose pixels, and it must keep others.
    private async Task AuditTerrainRendering()
    {
        try
        {
            await AuditTerrainOcclusion();
            await WaitForWindowMode(Window.ModeEnum.Windowed);
            GetWindow().Size=new Vector2I(1600,1000);
            for(int settle=0;settle<10;settle++)
                await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            if(GetWindow().Size!=new Vector2I(1600,1000))
                throw new Exception($"Terrain audit did not reach 1600x1000: {GetWindow().Size}");
            ApplyResponsiveLayout();
            await AuditTerrainOcclusion();
            await AuditTerrainHeightCapture();
            await AuditTerrainComparison();
            await AuditEnvironmentReadability();
            GD.Print("TERRAIN_RENDER_OK plateau occlusion, front-unit ordering and the height levels verified with real pixels");
        }
        catch(Exception e){GD.PrintErr("TERRAIN_RENDER_FAILED "+e);QuitWithAudio(1);return;}
        QuitWithAudio();
    }
    // The same frozen roster on every authored environment. This is a visual review fixture,
    // not an assertion that a pixel sample can establish aesthetic quality.
    private async Task AuditEnvironmentReadability()
    {
        var previousSim=sim;var previousOffset=camera.Offset;float previousZoom=camera.Zoom;
        bool previousPaused=paused;int previousViewer=spectatorOwner;
        try
        {
            var maps=Enumerable.Range(0,Maps.All.Length).GroupBy(i=>Maps.All[i].Style).Select(g=>g.Last()).ToArray();
            if(maps.Length!=Enum.GetValues<TerrainStyle>().Length)throw new Exception("Missing environment in readability fixture");
            foreach(int index in maps)
            {
                sim=new Simulation(index,Faction.Bastion,Faction.Veil){ComputerEnabled=false};
                spectatorOwner=-1;paused=true;terrainComparisonCapture=true;
                var origin=sim.Base(0).Position+new Vector2(4,4);
                // Clear only the presentation staging patch, leaving the surrounding authored map visible.
                for(int y=-2;y<=10;y++)for(int x=-2;x<=10;x++)
                {
                    var cell=Simulation.Cell(origin+new Vector2(x,y));
                    sim.Rocks.Remove(cell);sim.Water.Remove(cell);
                }
                var kinds=new[]{Kind.Infantry,Kind.Tank,Kind.Artillery,Kind.Hornet};
                for(int row=0;row<3;row++)
                {
                    sim.Teams[0].Faction=Factions.Playable[row];
                    for(int column=0;column<kinds.Length;column++)
                        sim.Spawn(0,kinds[column],origin+new Vector2(column*2.4f,row*2.6f));
                }
                sim.RefreshVision();terrainGeometry.Invalidate();
                foreach(float zoom in new[]{.85f,1.4f})
                {
                    camera.Zoom=1;camera.Offset=Vector2.Zero;
                    var target=Project(origin+new Vector2(3.6f,2.6f));
                    camera.Zoom=zoom;camera.Offset=battleCenter-target*zoom;
                    var hash=sim.WorldHash();
                    using var frame=await TerrainShot();
                    SaveTerrainShot(frame,$"environment-{sim.Map.Style}-{(zoom<1?"normal":"near")}");
                    if(sim.WorldHash()!=hash)throw new Exception("Environment capture changed simulation");
                }
            }
            GD.Print($"ENVIRONMENT_READABILITY_CAPTURE_OK {maps.Length} styles, three faction rosters, two zooms, unchanged render hashes; visual review required");
        }
        finally
        {
            sim=previousSim;camera.Offset=previousOffset;camera.Zoom=previousZoom;
            paused=previousPaused;spectatorOwner=previousViewer;terrainComparisonCapture=false;
            terrainGeometry.Invalidate();
        }
    }
    // Freeze one coastal fixture for both render paths: only presentation changes between shots.
    private async Task AuditTerrainComparison()
    {
        var previousSim=sim;var previousOffset=camera.Offset;float previousZoom=camera.Zoom;
        bool previousPaused=paused,previousBands=legacyTerrainBands;int previousViewer=spectatorOwner;
        try
        {
            sim=new Simulation(participants:new MatchParticipants(MatchParticipants.FreeForAll(3,false).Players,
                battlefield:ParticipantMap.TidalRing)){ComputerEnabled=false};
            spectatorOwner=-1;paused=true;terrainComparisonCapture=true;
            var core=sim.Base(0).Position;
            sim.Spawn(0,Kind.Factory,core+new Vector2(-3,2));
            sim.Spawn(0,Kind.Tank,core+new Vector2(-1,3));
            sim.Spawn(0,Kind.Infantry,core+new Vector2(0,3));
            sim.Spawn(0,Kind.Hornet,core+new Vector2(-2,4));
            sim.RefreshVision();terrainGeometry.Invalidate();
            foreach(float zoom in new[]{.85f,1.4f})
            {
                camera.Zoom=1;camera.Offset=Vector2.Zero;
                var target=Project(core+new Vector2(-1,1));
                camera.Zoom=zoom;camera.Offset=battleCenter-target*zoom;
                var hash=sim.WorldHash();
                foreach(bool legacy in new[]{true,false})
                {
                    legacyTerrainBands=legacy;
                    using var frame=await TerrainShot();
                    SaveTerrainShot(frame,$"terrain-coastal-{(zoom<1?"normal":"near")}-{(legacy?"legacy":"gradient")}");
                    if(sim.WorldHash()!=hash)throw new Exception("Terrain comparison advanced simulation");
                }
            }
            GD.Print("TERRAIN_COMPARISON_OK frozen coastal fixture at normal and near zoom, identical simulation hashes");
        }
        finally
        {
            sim=previousSim;camera.Offset=previousOffset;camera.Zoom=previousZoom;
            paused=previousPaused;legacyTerrainBands=previousBands;spectatorOwner=previousViewer;terrainComparisonCapture=false;
            terrainGeometry.Invalidate();
        }
    }
    // Review fixture for the height model: a wide mass with a raised spine beside a one-cell wall, so a
    // capture shows a two-level plateau, its cliff depth and the scree slopes at its foot.
    private async Task AuditTerrainHeightCapture()
    {
        var previousSim=sim;
        var previousOffset=camera.Offset;float previousZoom=camera.Zoom;
        bool previousRunning=running,previousPaused=paused;
        try
        {
            sim=new Simulation(expandedMap:false){ComputerEnabled=false};
            sim.MutableUnits.Clear();sim.Rocks.Clear();sim.Water.Clear();
            sim.Spawn(0,Kind.Base,new(3,3));
            for(int x=6;x<=10;x++)for(int y=6;y<=10;y++)sim.Rocks.Add(new Vector2I(x,y));
            for(int y=6;y<=12;y++)sim.Rocks.Add(new Vector2I(13,y));
            sim.RefreshVision();
            running=true;paused=false;selected.Clear();placing=null;
            menu.Visible=false;sidebar.Visible=true;pauseWhenUnfocused=false;
            camera.Offset=Vector2.Zero;camera.Zoom=1;
            var target=Project(new Vector2(9,9));
            camera.Zoom=1.2f;camera.Offset=battleCenter-target*camera.Zoom;
            terrainGeometry.Invalidate();
            GetWindow().GrabFocus();
            using var frame=await TerrainShot();
            SaveTerrainShot(frame,"terrain-height-levels");
            int raised=0;foreach(float height in terrainGeometry.mesaRunHeight)if(height>MesaStep)raised++;
            if(raised==0||terrainGeometry.terrainRamps.Count==0)
                throw new Exception("Height fixture produced no raised spine or scree ramps");
            GD.Print($"TERRAIN_HEIGHT_OK raisedRuns={raised} runs={terrainGeometry.mesaRuns.Length} ramps={terrainGeometry.terrainRamps.Count}");
        }
        finally
        {
            sim=previousSim;camera.Offset=previousOffset;camera.Zoom=previousZoom;
            running=previousRunning;paused=previousPaused;
            terrainGeometry.Invalidate();
        }
    }
    private async Task AuditTerrainOcclusion()
    {
        var previousSim=sim;
        var previousOffset=camera.Offset;float previousZoom=camera.Zoom;
        bool previousRunning=running,previousPaused=paused;
        try
        {
            sim=new Simulation(expandedMap:false){ComputerEnabled=false};
            sim.MutableUnits.Clear();sim.Rocks.Clear();sim.Water.Clear();
            sim.Spawn(0,Kind.Base,new(3,3));
            // A structure behind the plateau and a soldier in front of it. A one-tile plateau's raised
            // top face is 12 px high, which is taller than a soldier's body reaches but well inside a
            // structure's silhouette, so this is the case where depth order is actually visible.
            var behind=sim.Spawn(0,Kind.Barracks,new(7,8));
            var front=sim.Spawn(0,Kind.Infantry,new(7,10));
            sim.RefreshVision();
            running=true;paused=false;selected.Clear();placing=null;
            menu.Visible=false;sidebar.Visible=true;pauseWhenUnfocused=false;
            // Centre the fixture on the rock at a zoom where a tile is a readable number of pixels.
            // Project() applies the battle camera outside a draw pass, so the target is measured with
            // the screen transform cleared first.
            camera.Offset=Vector2.Zero;camera.Zoom=1;
            var target=Project(new Vector2(7,9));
            camera.Zoom=1.4f;camera.Offset=battleCenter-target*camera.Zoom;
            terrainGeometry.Invalidate();
            using var clean=await TerrainShot();
            sim.Rocks.Add(new Vector2I(7,9));
            using var rocky=await TerrainShot();
            SaveTerrainShot(clean,"terrain-occlusion-no-rock");
            SaveTerrainShot(rocky,"terrain-occlusion-rock");
            // The captured image can be a multiple of the logical viewport on a scaled display.
            float pixelScale=rocky.GetSize().X/ScreenSize.X;
            // Sprite-local boxes (unzoomed pixels) that the artwork fills solidly, so a difference can
            // only come from something drawn over the sprite.
            var behindBox=SpriteBox(behind,new Rect2(-22,-18,26,22),pixelScale,rocky);
            // The old full silhouette rectangle included background and anti-aliased shoulder edges.
            // Sample the opaque inner chest plate; verify the sample with the soldier removed as well.
            var frontBox=SpriteBox(front,new Rect2(-2,-13,4,4),pixelScale,rocky);
            sim.MutableUnits.Remove(front);
            using var withoutFront=await TerrainShot();
            sim.MutableUnits.Add(front);
            int coverage=0;
            for(int y=frontBox.Position.Y;y<frontBox.End.Y;y++)
            for(int x=frontBox.Position.X;x<frontBox.End.X;x++)
                if(rocky.GetPixel(x,y)!=withoutFront.GetPixel(x,y))coverage++;
            if(coverage!=frontBox.Size.X*frontBox.Size.Y||coverage==0)
                throw new Exception($"Front soldier sample does not cover opaque armor: {coverage}/{frontBox.Size.X*frontBox.Size.Y}");
            int behindChanged=0,behindPixels=0;
            for(int y=behindBox.Position.Y;y<behindBox.End.Y;y++)
            for(int x=behindBox.Position.X;x<behindBox.End.X;x++)
            {
                behindPixels++;
                if(clean.GetPixel(x,y)!=rocky.GetPixel(x,y))behindChanged++;
            }
            int frontChanged=0;
            for(int y=frontBox.Position.Y;y<frontBox.End.Y;y++)
            for(int x=frontBox.Position.X;x<frontBox.End.X;x++)
                if(clean.GetPixel(x,y)!=rocky.GetPixel(x,y))frontChanged++;
            if(behindChanged==0)throw new Exception($"A plateau did not occlude the structure behind it behind={behindBox} scale={pixelScale}");
            if(behindChanged>=behindPixels)throw new Exception($"A plateau swallowed the whole structure instead of its top edge behind={behindBox}");
            if(frontChanged!=0)throw new Exception($"A plateau painted over the soldier in front of it front={frontBox} changed={frontChanged}");
            GD.Print($"TERRAIN_OCCLUSION_OK behind={behindChanged}/{behindPixels} front=0/{coverage} opaque armor pixels (absence control verified) scale={pixelScale:F2}");
        }
        finally
        {
            sim=previousSim;camera.Offset=previousOffset;camera.Zoom=previousZoom;
            running=previousRunning;paused=previousPaused;
            terrainGeometry.Invalidate();
        }
    }
    private Rect2I SpriteBox(Unit unit,Rect2 local,float pixelScale,Image frame)
    {
        // Outside a draw pass Project() already applies the battle camera, so this is a viewport pixel.
        var p=Project(unit.Position);
        var min=new Vector2I(Mathf.RoundToInt((p.X+local.Position.X*camera.Zoom)*pixelScale),Mathf.RoundToInt((p.Y+local.Position.Y*camera.Zoom)*pixelScale));
        var max=new Vector2I(Mathf.RoundToInt((p.X+local.End.X*camera.Zoom)*pixelScale),Mathf.RoundToInt((p.Y+local.End.Y*camera.Zoom)*pixelScale));
        var bounds=new Rect2I(Vector2I.Zero,frame.GetSize());
        min=new Vector2I(Math.Clamp(min.X,bounds.Position.X,bounds.End.X),Math.Clamp(min.Y,bounds.Position.Y,bounds.End.Y));
        max=new Vector2I(Math.Clamp(max.X,bounds.Position.X,bounds.End.X),Math.Clamp(max.Y,bounds.Position.Y,bounds.End.Y));
        return new Rect2I(min,max-min);
    }
    private void SaveTerrainShot(Image image,string name)
    {
        var outputArg=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--capture-dir=",StringComparison.Ordinal));
        var directory=outputArg==null?ProjectSettings.GlobalizePath("res://.build-cache"):System.IO.Path.GetFullPath(outputArg["--capture-dir=".Length..]);
        System.IO.Directory.CreateDirectory(directory);
        var path=System.IO.Path.Combine(directory,name+".png");
        if(image.SavePng(path)!=Error.Ok)throw new Exception("Could not save terrain capture");
        GD.Print($"TERRAIN_FRAME {name} {image.GetSize()}");
    }
    private async Task<Image> TerrainShot()
    {
        // A capture resumed from FramePostDraw can precede the next queued canvas update.
        for(int settle=0;settle<3;settle++)
        {
            UpdateEconomyUI();
            QueueRedraw();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        }
        var image=GetViewport().GetTexture().GetImage();
        if(image==null||image.IsEmpty())throw new Exception("Renderer returned no terrain image");
        return image;
    }
}
