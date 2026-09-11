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
            int mesas=0,roadSegments=0;
            for(int index=0;index<Maps.All.Length;index++)
            {
                sim=new Simulation(index){ComputerEnabled=false};
                terrainStyleWorld=null;terrainRockCount=-1;
                RefreshTerrainStyle();
                if(sim.Rocks.Count>0&&mesaRuns.Length==0)throw new Exception($"Rock set produced no plateau geometry on map {index}");
                var covered=new Dictionary<Vector2I,int>();
                foreach(var run in mesaRuns)
                {
                    if(run[1].X<=run[0].X||run[2].Y<=run[0].Y)throw new Exception("Plateau run is not a rectangle");
                    for(int x=Mathf.RoundToInt(run[0].X+.5f);x<=Mathf.RoundToInt(run[1].X-.5f);x++)
                    for(int y=Mathf.RoundToInt(run[0].Y+.5f);y<=Mathf.RoundToInt(run[2].Y-.5f);y++)
                    {
                        var cell=new Vector2I(x,y);
                        covered.TryGetValue(cell,out int prior);covered[cell]=prior+1;
                    }
                }
                mesas+=mesaRuns.Length;
                if(covered.Count!=sim.Rocks.Count||covered.Any(pair=>pair.Value!=1||!sim.Rocks.Contains(pair.Key)))
                    throw new Exception($"Plateau runs do not cover the rock set exactly on map {index}");
                foreach(var road in roads)
                {
                    if(road.Length<2)throw new Exception("Road has fewer than two points");
                    for(int i=0;i<road.Length;i++)if(!sim.Terrain(Simulation.Cell(road[i])))throw new Exception("Road leaves usable land");
                    for(int i=0;i<road.Length-1;i++)
                    {
                        roadSegments++;
                        if(!SegmentStaysOnLand(road[i],road[i+1]))throw new Exception("Road segment crosses rock or water");
                    }
                }
                if(decals.Length>MaxDecals+MaxSpeckle)throw new Exception("Decal layer exceeded its cap");
                foreach(var decal in decals)if(!sim.Terrain(Simulation.Cell(decal.Position)))throw new Exception("Decal is not on usable land");
                // A cap applied in scan order would fill up on the northern rows of a large map.
                int north=decals.Count(decal=>decal.Position.Y<sim.Height*.5f);
                if(decals.Length>=40&&(north<decals.Length*.25f||north>decals.Length*.75f))
                    throw new Exception($"Decals are not spread across map {index} (north={north}/{decals.Length})");
            }
            GD.Print($"TERRAIN_GEOMETRY_OK {Maps.All.Length} maps, {mesas} merged plateau runs and {roadSegments} road segments on land");
        }
        finally{sim=previousSim;terrainStyleWorld=null;terrainRockCount=-1;}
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
            GD.Print("TERRAIN_RENDER_OK plateau occlusion and front-unit ordering verified with real pixels");
        }
        catch(Exception e){GD.PrintErr("TERRAIN_RENDER_FAILED "+e);QuitWithAudio();return;}
        QuitWithAudio();
    }
    private async Task AuditTerrainOcclusion()
    {
        var previousSim=sim;
        var previousOffset=battleOffset;float previousZoom=battleZoom;
        bool previousRunning=running,previousPaused=paused;
        try
        {
            sim=new Simulation(expandedMap:false){ComputerEnabled=false};
            sim.Units.Clear();sim.Rocks.Clear();sim.Water.Clear();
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
            battleOffset=Vector2.Zero;battleZoom=1;
            var target=Project(new Vector2(7,9));
            battleZoom=1.4f;battleOffset=battleCenter-target*battleZoom;
            terrainStyleWorld=null;terrainRockCount=-1;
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
            var frontBox=SpriteBox(front,new Rect2(-4.5f,-16,9,17),pixelScale,rocky);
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
            GD.Print($"TERRAIN_OCCLUSION_OK behind={behindChanged}/{behindPixels} front=0 pixels scale={pixelScale:F2}");
        }
        finally
        {
            sim=previousSim;battleOffset=previousOffset;battleZoom=previousZoom;
            running=previousRunning;paused=previousPaused;
            terrainStyleWorld=null;terrainRockCount=-1;
        }
    }
    private Rect2I SpriteBox(Unit unit,Rect2 local,float pixelScale,Image frame)
    {
        // Outside a draw pass Project() already applies the battle camera, so this is a viewport pixel.
        var p=Project(unit.Position);
        var min=new Vector2I(Mathf.RoundToInt((p.X+local.Position.X*battleZoom)*pixelScale),Mathf.RoundToInt((p.Y+local.Position.Y*battleZoom)*pixelScale));
        var max=new Vector2I(Mathf.RoundToInt((p.X+local.End.X*battleZoom)*pixelScale),Mathf.RoundToInt((p.Y+local.End.Y*battleZoom)*pixelScale));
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
            QueueRedraw();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        }
        var image=GetViewport().GetTexture().GetImage();
        if(image==null||image.IsEmpty())throw new Exception("Renderer returned no terrain image");
        return image;
    }
}
