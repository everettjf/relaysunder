using Godot;
using System.Collections.Generic;
namespace SignalFront;
// Top-down briefing view of a real MapDefinition, so a preview cannot drift from play. It is drawn
// as terrain rather than as blocks: per-style ground, water with a coastal shelf, raised ridge
// plateaus with cast shadows, ore amounts, the relay and both starting cores.
public partial class BattlefieldPreview : Control
{
    public MapDefinition? Map {get;set;}
    private readonly List<(Vector2I Tile,int Run)> ridgeRows=new();
    private HashSet<Vector2I> rockSet=new();
    // Raised ground for the briefing: rock ridges plus any elevation the map authors, because a mesa is
    // high ground a player has to plan around even though it is walkable.
    private HashSet<Vector2I> raisedSet=new();
    private MapDefinition? rockSetMap;
    private static readonly Vector2I[] Neighbours={Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right};
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),new Color("0d151d"));
        if(Map is not { } map)return;
        var style=map.Style;
        var ground=new Color(map.GroundA);
        var band=TerrainPalette.Band(style);
        var rock=TerrainPalette.Rock(style);
        var (deep,shelf)=TerrainPalette.Water(style);
        if(rockSetMap!=map)
        {
            rockSetMap=map;rockSet=new HashSet<Vector2I>(map.Rocks);
            raisedSet=new HashSet<Vector2I>(map.Rocks);
            foreach(var plateau in map.Plateaus??System.Array.Empty<Plateau>())
                for(int x=plateau.X;x<plateau.X+plateau.Width;x++)
                for(int y=plateau.Y;y<plateau.Y+plateau.Height;y++)
                    raisedSet.Add(new Vector2I(x,y));
        }
        float cell=Mathf.Min((Size.X-28)/map.Width,(Size.Y-28)/map.Height);
        var dimensions=new Vector2(map.Width,map.Height)*cell;
        var origin=(Size-dimensions)*.5f;
        Vector2 Point(Vector2 tile)=>origin+(tile+Vector2.One*.5f)*cell;
        Rect2 Cell(Vector2I tile)=>new(origin+(Vector2)tile*cell,new Vector2(cell,cell)+Vector2.One*.5f);
        DrawRect(new Rect2(origin,dimensions),ground);
        var water=map.Water??System.Array.Empty<Vector2I>();
        var wet=new HashSet<Vector2I>(water);
        foreach(var tile in water)DrawRect(Cell(tile),deep);
        // Coastal shelf: water next to land is lighter, which reads as shallows around an island.
        foreach(var tile in water)
        {
            foreach(var direction in Neighbours)
            {
                var next=tile+direction;
                if(next.X<0||next.Y<0||next.X>=map.Width||next.Y>=map.Height)continue;
                if(!wet.Contains(next)&&!rockSet.Contains(next)){DrawRect(Cell(tile),shelf);break;}
            }
        }
        // Macro bands, so the ground does not read as one flat sheet.
        for(int y=0;y<map.Height;y++)
        {
            bool even=(y/6)%2==0;
            DrawRect(new Rect2(origin+new Vector2(0,y*cell),new Vector2(dimensions.X,cell)),new Color(band,even?.06f:.11f));
        }
        // Ridge plateaus: horizontal runs, a cast shadow to the south-east, a lit top edge.
        ridgeRows.Clear();
        for(int y=0;y<map.Height;y++)
        {
            int x=0;
            while(x<map.Width)
            {
                if(!raisedSet.Contains(new Vector2I(x,y))){x++;continue;}
                int start=x;while(x<map.Width&&raisedSet.Contains(new Vector2I(x,y)))x++;
                ridgeRows.Add((new Vector2I(start,y),x-start));
            }
        }
        foreach(var (tile,run) in ridgeRows)
            DrawRect(new Rect2(origin+new Vector2(tile.X*cell,tile.Y*cell)+new Vector2(1.5f,1.5f),new Vector2(run*cell,cell)),new Color(0,0,0,.45f));
        foreach(var (tile,run) in ridgeRows)
        {
            var top=origin+new Vector2(tile.X*cell,tile.Y*cell);
            DrawRect(new Rect2(top,new Vector2(run*cell,cell)),rock.Darkened(.45f));
            DrawRect(new Rect2(top,new Vector2(run*cell,Mathf.Max(1,cell*.6f))),rock.Lightened(.08f));
            DrawRect(new Rect2(top,new Vector2(run*cell,cell)),new Color(0,0,0,.35f),false,1);
            DrawLine(top,top+new Vector2(run*cell,0),rock.Lightened(.35f),Mathf.Max(1,cell*.18f));
        }
        // Grid every eight tiles, then the map border.
        for(int x=8;x<map.Width;x+=8)DrawLine(origin+new Vector2(x*cell,0),origin+new Vector2(x*cell,dimensions.Y),new Color(1,1,1,.06f),1);
        for(int y=8;y<map.Height;y+=8)DrawLine(origin+new Vector2(0,y*cell),origin+new Vector2(dimensions.X,y*cell),new Color(1,1,1,.06f),1);
        DrawRect(new Rect2(origin,dimensions),new Color("7d8ea3"),false,1);
        // Ore fields: one amber diamond per deposit, ringed so it reads over any ground colour.
        foreach(var ore in map.Ore)
        {
            var p=Point(ore);
            const float radius=5.5f;
            DrawColoredPolygon(new[]{p+new Vector2(0,-radius),p+new Vector2(radius,0),p+new Vector2(0,radius),p+new Vector2(-radius,0)},new Color("e1b968"));
            DrawArc(p,radius+2,0,Mathf.Tau,20,new Color("6b5426"),1,true);
        }
        if(map.Relay is Vector2 relay)
        {
            var p=Point(relay);
            DrawCircle(p,8,new Color("111a23"));DrawArc(p,6,0,Mathf.Tau,24,new Color("e1e8ed"),2,true);
            DrawArc(p,10,0,Mathf.Tau,24,new Color("e1e8ed",.4f),1,true);
        }
        // Starting cores, labelled so the picture reads without the legend.
        void Core(Vector2 tile,Color color,string label)
        {
            var p=Point(tile);
            DrawCircle(p,10,new Color("111a23"));DrawCircle(p,6.5f,color);DrawArc(p,10,0,Mathf.Tau,24,color,1.5f,true);
            DrawString(ThemeDB.FallbackFont,p+new Vector2(13,-10),label,HorizontalAlignment.Left,-1,10,color);
        }
        if(map.PlayerStart is Vector2 allied)Core(allied,new Color("91bcf3"),"YOU");
        if(map.EnemyStart is Vector2 enemy)Core(enemy,new Color("f38d88"),"ENEMY");
    }
}
