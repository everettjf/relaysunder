using Godot;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// Per-map terrain presentation. Each battlefield carries its own base and variation colours, so an
// ice field, a desert pass, an oil plain and a volcanic atoll no longer render with the same ground.
// The same simulation rules apply everywhere: this file only changes what the surface looks like.
public partial class Main
{
    private static readonly Vector2[] TerrainQuad=new Vector2[4];
    private Simulation? terrainStyleWorld;
    private Vector2[][] shorelineRuns=System.Array.Empty<Vector2[]>();
    private Color terrainBase,terrainBand,terrainShore;

    private static Color ShoreColor(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>new Color("cfe0ec"),
        TerrainStyle.Desert=>new Color("d9bd85"),
        TerrainStyle.Oil=>new Color("5c4c3c"),
        TerrainStyle.Volcanic=>new Color("241b1d"),
        TerrainStyle.Coast=>new Color("b6c4a2"),
        TerrainStyle.Basin=>new Color("9aa27f"),
        _=>new Color("8c9a92")
    };
    private static Color BandColor(TerrainStyle style)=>style switch
    {
        TerrainStyle.Snow=>new Color("9fb4c6"),
        TerrainStyle.Desert=>new Color("9c7a4c"),
        TerrainStyle.Oil=>new Color("514434"),
        TerrainStyle.Volcanic=>new Color("4a332c"),
        TerrainStyle.Coast=>new Color("2b5560"),
        TerrainStyle.Basin=>new Color("585444"),
        _=>new Color("3c4b4f")
    };

    private void RefreshTerrainStyle()
    {
        if(terrainStyleWorld==sim)return;
        terrainStyleWorld=sim;
        var map=sim.Map;
        terrainBase=new Color(map.GroundA);terrainBand=BandColor(map.Style);terrainShore=ShoreColor(map.Style);
        // Shore bands are cached: water never changes during a match, and rows of touching land are
        // merged vertically so a straight coast costs one polygon instead of one per row.
        var merged=new List<Vector2[]>();
        var active=new Dictionary<(int Start,int End),int>();
        for(int y=0;y<sim.Height;y++)
        {
            var rowRuns=new List<(int Start,int End)>();
            int x=0;
            while(x<sim.Width)
            {
                if(!ShoreCell(x,y)){x++;continue;}
                int start=x;while(x<sim.Width&&ShoreCell(x,y))x++;
                rowRuns.Add((start,x));
            }
            var seen=new HashSet<(int Start,int End)>(rowRuns);
            foreach(var key in active.Keys.ToArray())
                if(!seen.Contains(key)){merged.Add(TerrainRect(key.Start,key.End,active[key],y));active.Remove(key);}
            foreach(var key in rowRuns)if(!active.ContainsKey(key))active[key]=y;
        }
        foreach(var pair in active)merged.Add(TerrainRect(pair.Key.Start,pair.Key.End,pair.Value,sim.Height));
        shorelineRuns=merged.ToArray();
        GD.Print($"TERRAIN_STYLE map={map.Name} style={map.Style} shoreRuns={shorelineRuns.Length} base={map.GroundA}");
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
    private void DrawBattleTerrain()
    {
        RefreshTerrainStyle();
        if(sim.ExpandedMap)
        {
            // Continue the same terrain texture beyond the operational boundary.
            // This is scenery only: movement, construction and the minimap use Map bounds.
            var corners=new[]{Vector2.Zero,new Vector2(ScreenSize.X,0),ScreenSize,new Vector2(0,ScreenSize.Y)};
            var world=corners.Select(Unproject).ToArray();
            DrawPolygon(world.Select(Project).ToArray(),new[]{terrainBase.Darkened(.42f)},
                world.Select(p=>(p+Vector2.One*.5f)/8).ToArray(),groundTexture);
        }
        var ground=new[]{new Vector2(-.5f,-.5f),new Vector2(sim.Width-.5f,-.5f),
            new Vector2(sim.Width-.5f,sim.Height-.5f),new Vector2(-.5f,sim.Height-.5f)};
        DrawPolygon(ground.Select(Project).ToArray(),new[]{terrainBase},
            ground.Select(p=>(p+Vector2.One*.5f)/8).ToArray(),groundTexture);
        // Wide bands in the variation colour stop the surface reading as one flat sheet. Six
        // polygons per frame, drawn through the shared scratch quad.
        var band=new Color(terrainBand,.13f);
        const int bands=6;
        for(int i=0;i<bands;i++)
        {
            float y0=sim.Height*(i*2)/(bands*2f),y1=y0+sim.Height/(bands*2f);
            TerrainQuad[0]=Project(new Vector2(-.5f,y0));TerrainQuad[1]=Project(new Vector2(sim.Width-.5f,y0));
            TerrainQuad[2]=Project(new Vector2(sim.Width-.5f,y1));TerrainQuad[3]=Project(new Vector2(-.5f,y1));
            DrawColoredPolygon(TerrainQuad,band);
        }
        if(shorelineRuns.Length>0)
        {
            var shore=new Color(terrainShore,.55f);
            foreach(var run in shorelineRuns)
            {
                TerrainQuad[0]=Project(run[0]);TerrainQuad[1]=Project(run[1]);
                TerrainQuad[2]=Project(run[2]);TerrainQuad[3]=Project(run[3]);
                DrawColoredPolygon(TerrainQuad,shore);
            }
        }
    }
}
