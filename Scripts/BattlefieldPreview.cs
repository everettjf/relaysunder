using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// Top-down briefing view of a real MapDefinition, so a preview cannot drift from play. It is drawn as a
// charted tactical map rather than as blocks: per-style ground with surface texture, water with a shelf,
// a shore line and currents, ridges as proper relief with a lit face, a shadowed face and a crest, ore
// amounts, the relay and both starting cores.
//
// The map data was always this rich - Canyon Pass really does carry two ridgelines with three crossings
// and Glacier Strait really is cut by a strait. An earlier version of this file drew every one of those as
// a flat rectangle on one flat ground colour, which is why the previews read as unfinished sketches. The
// relief below exists to show what the map actually contains before the match starts.
public partial class BattlefieldPreview : Control
{
    public MapDefinition? Map {get;set;}
    private HashSet<Vector2I> rockSet=new();
    // Raised ground for the briefing: rock ridges plus any elevation the map authors, because a mesa is
    // high ground a player has to plan around even though it is walkable.
    private Dictionary<Vector2I,int> raisedSet=new();
    private HashSet<Vector2I> wetSet=new();
    private MapDefinition? builtMap;
    private Texture2D? surfaceMaterial;
    private int ridgeTiles,waterTiles,peakCount;
    private static readonly Vector2I[] Neighbours={Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right};
    // Stable per-tile value in [0,1). Terrain texture must not shimmer between redraws, and a preview is
    // redrawn every time the list selection moves.
    private static float Noise(int x,int y,int salt)
    {
        int hash=x*73856093^y*19349663^salt*83492791;
        hash^=hash>>13;hash*=1274126177;hash^=hash>>16;
        return (hash&1023)/1023f;
    }
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),new Color("0d151d"));
        if(Map is not { } map)return;
        var style=map.Style;
        var ground=TerrainPalette.Ground(map.Style);
        var accent=TerrainPalette.Accent(style);
        var rock=TerrainPalette.Rock(style);
        var (deep,shelf)=TerrainPalette.Water(style);
        if(builtMap!=map)
        {
            string material=style switch{TerrainStyle.Basin or TerrainStyle.Coast or TerrainStyle.Highland=>"grass",TerrainStyle.Snow=>"snow",TerrainStyle.Desert=>"soil",_=>"gravel"};
            surfaceMaterial=GD.Load<Texture2D>($"res://Assets/Terrain/Environment/{material}.png");
            builtMap=map;rockSet=new HashSet<Vector2I>(map.Rocks);
            raisedSet=new Dictionary<Vector2I,int>();
            foreach(var rockTile in map.Rocks)raisedSet[rockTile]=1;
            foreach(var plateau in map.Plateaus??Array.Empty<Plateau>())
                for(int x=plateau.X;x<plateau.X+plateau.Width;x++)
                for(int y=plateau.Y;y<plateau.Y+plateau.Height;y++)
                    raisedSet[new Vector2I(x,y)]=Mathf.Max(raisedSet.GetValueOrDefault(new Vector2I(x,y),1),plateau.Level);
            wetSet=new HashSet<Vector2I>(map.Water??Array.Empty<Vector2I>());
            ridgeTiles=raisedSet.Count;waterTiles=wetSet.Count;
            peakCount=raisedSet.Count(kv=>kv.Value>1);
        }
        // A legend strip is reserved at the bottom, so the chart itself never draws under it.
        const float legend=26f,pad=10f;
        float cell=Mathf.Min((Size.X-pad*2)/map.Width,(Size.Y-legend-pad*2)/map.Height);
        var dimensions=new Vector2(map.Width,map.Height)*cell;
        var origin=new Vector2((Size.X-dimensions.X)*.5f,pad+(Size.Y-legend-pad*2-dimensions.Y)*.5f);
        Vector2 Point(Vector2 tile)=>origin+(tile+Vector2.One*.5f)*cell;
        Rect2 Cell(Vector2I tile)=>new(origin+(Vector2)tile*cell,new Vector2(cell,cell)+Vector2.One*.5f);

        // --- ground: one flat sheet would read as a draft, so every tile is mottled in its own tone ---
        DrawRect(new Rect2(origin-new Vector2(3,3),dimensions+new Vector2(6,6)),new Color(0,0,0,.45f));
        DrawRect(new Rect2(origin,dimensions),ground);
        if(surfaceMaterial!=null)DrawTextureRect(surfaceMaterial,new Rect2(origin,dimensions),true,new Color(1,1,1,.3f));
        // Shading is drawn as overlapping soft patches rather than one rectangle per tile: at eleven pixels
        // a tile a per-tile fill reads as camouflage, which is what made the first version look unfinished.
        int patch=(int)Mathf.Max(2,Mathf.Round(9f/cell));
        for(int y=0;y<map.Height;y+=patch)
        for(int x=0;x<map.Width;x+=patch)
        {
            if(wetSet.Contains(new Vector2I(x,y)))continue;
            float n=Noise(x,y,1);
            var centre=origin+new Vector2(x+Noise(x,y,11)*patch,y+Noise(x,y,13)*patch)*cell;
            float radius=cell*patch*(.45f+n*.35f);
            DrawCircle(centre,radius,new Color(n>.5f?ground.Lightened(.13f):ground.Darkened(.18f),.13f));
            if(n>.62f)DrawCircle(centre+new Vector2(cell*patch*.3f,-cell*patch*.2f),radius*.62f,
                new Color(ground.Lightened(.20f),.07f));
        }
        // Style texture: a coarse scatter of the surface colour, at a stride so it stays a texture rather
        // than per-tile noise. Snow drifts, dune crests, grass clumps, embers on basalt.
        int stride=cell<7?3:2;
        for(int y=0;y<map.Height;y+=stride)
        for(int x=0;x<map.Width;x+=stride)
        {
            if(wetSet.Contains(new Vector2I(x,y)))continue;
            float n=Noise(x,y,7);
            if(n<.72f)continue;
            var p=origin+(new Vector2(x,y)+new Vector2(Noise(x,y,11),Noise(x,y,13))*stride*.9f)*cell;
            float r=Mathf.Max(1.1f,cell*(style==TerrainStyle.Desert?.42f:.30f));
            if(style==TerrainStyle.Desert)
                DrawArc(p,r*1.7f,Mathf.Pi*.15f,Mathf.Pi*.85f,7,new Color(accent,.26f),Mathf.Max(1,cell*.13f),true);
            else
            {
                // Vegetation and surface litter read as clumps rather than as an even scatter of dots, which
                // is what a single circle per sample looked like on the darker coastal and basin grounds.
                var tint=new Color(accent,style==TerrainStyle.Snow?.26f:.17f);
                DrawCircle(p,r*1.15f,tint);
                DrawCircle(p+new Vector2(cell*.42f,-cell*.30f),r*.72f,tint);
                if(Noise(x,y,29)>.55f)DrawCircle(p+new Vector2(-cell*.36f,cell*.34f),r*.62f,tint);
            }
        }

        // --- water: body, shelf, a dark shore line and faint currents ---
        // Depth by distance from land, so the middle of a strait is darker than its margins. Without this
        // a large body of water is one flat rectangle and reads as a misplaced interface panel.
        var depth=new Dictionary<Vector2I,int>();
        var shallows=new Queue<Vector2I>();
        foreach(var tile in wetSet)
        {
            foreach(var direction in Neighbours)
            {
                var next=tile+direction;
                bool outside=next.X<0||next.Y<0||next.X>=map.Width||next.Y>=map.Height;
                if(!outside&&(wetSet.Contains(next)||rockSet.Contains(next)))continue;
                depth[tile]=0;shallows.Enqueue(tile);break;
            }
        }
        while(shallows.Count>0)
        {
            var tile=shallows.Dequeue();
            if(depth[tile]>=3)continue;
            foreach(var direction in Neighbours)
            {
                var next=tile+direction;
                if(next.X<0||next.Y<0||next.X>=map.Width||next.Y>=map.Height)continue;
                if(!wetSet.Contains(next)||depth.ContainsKey(next))continue;
                depth[next]=depth[tile]+1;shallows.Enqueue(next);
            }
        }
        foreach(var tile in wetSet)
        {
            int level=depth.GetValueOrDefault(tile,3);
            var colour=level==0?shelf:level==1?shelf.Lerp(deep,.55f):level==2?deep:deep.Darkened(.20f);
            DrawRect(Cell(tile),colour);
        }
        foreach(var tile in wetSet)
        {
            if(depth.GetValueOrDefault(tile,3)<2)continue;
            float n=Noise(tile.X,tile.Y,23);
            if(n<.68f)continue;
            var p=origin+new Vector2(tile.X*cell,tile.Y*cell);
            DrawLine(p+new Vector2(cell*.10f,cell*.5f),p+new Vector2(cell*.90f,cell*.5f),new Color(1,1,1,.13f),Mathf.Max(1,cell*.09f));
        }
        // Shore line: without it the water reads as a filled rectangle rather than as a body of water.
        foreach(var tile in wetSet)
        {
            var box=Cell(tile);
            foreach(var direction in Neighbours)
            {
                var next=tile+direction;
                bool water=next.X>=0&&next.Y>=0&&next.X<map.Width&&next.Y<map.Height&&wetSet.Contains(next);
                if(water)continue;
                var a=box.Position;var size=box.Size;
                if(direction==Vector2I.Up)DrawLine(a,a+new Vector2(size.X,0),new Color(0,0,0,.45f),Mathf.Max(1,cell*.16f));
                else if(direction==Vector2I.Down)DrawLine(a+new Vector2(0,size.Y),a+size,new Color(0,0,0,.45f),Mathf.Max(1,cell*.16f));
                else if(direction==Vector2I.Left)DrawLine(a,a+new Vector2(0,size.Y),new Color(0,0,0,.45f),Mathf.Max(1,cell*.16f));
                else DrawLine(a+new Vector2(size.X,0),a+size,new Color(0,0,0,.45f),Mathf.Max(1,cell*.16f));
            }
        }

        // --- relief: each raised tile is a peak, so adjacent tiles merge into a ridgeline ---
        // Drawn back to front (north before south) so a range overlaps correctly and reads as a wall
        // standing on the ground rather than as a stripe painted on it.
        var peaks=raisedSet.Keys.OrderBy(tile=>tile.X+tile.Y).ThenBy(tile=>tile.X).ToArray();
        foreach(var tile in peaks)
        {
            int level=raisedSet[tile];
            float cx=origin.X+(tile.X+.5f)*cell,cy=origin.Y+(tile.Y+.5f)*cell;
            float lift=cell*(.30f+.20f*level);
            var foot=new Vector2(cx,cy);
            var top=foot-new Vector2(0,lift);
            float half=cell*.60f,rise=cell*(.55f+.30f*level);
            var apex=top-new Vector2(0,rise);
            var left=top+new Vector2(-half,rise*.42f);
            var right=top+new Vector2(half,rise*.42f);
            var toe=top+new Vector2(0,rise*.42f+cell*.12f);
            // Cast shadow to the south-east, the same direction the battlefield uses. The corners go around
            // the silhouette (apex, left, toe, right); listing them apex, left, right, toe crosses the shape
            // and Godot refuses to triangulate it, which crashed the process rather than drawing nothing.
            DrawColoredPolygon(new[]{apex+new Vector2(lift*.5f,lift*.5f),left+new Vector2(lift,lift),
                toe+new Vector2(lift,lift),right+new Vector2(lift,lift)},new Color(0,0,0,.34f));
            DrawColoredPolygon(new[]{apex,left,right},rock.Darkened(.18f));
            // Lit north-west face, shadowed south-east face, and a crest line along the ridge.
            DrawColoredPolygon(new[]{apex,left,toe},rock.Lightened(.22f));
            DrawColoredPolygon(new[]{apex,right,toe},rock.Darkened(.42f));
            DrawLine(apex,toe,rock.Lightened(.48f),Mathf.Max(1,cell*.14f));
            DrawLine(left,toe,new Color(0,0,0,.30f),Mathf.Max(1,cell*.10f));
            // High ground and the highest ridges carry a crest cap, which is what makes the range legible.
            if(level>1||ridgeTiles<90)DrawCircle(apex+new Vector2(0,rise*.16f),Mathf.Max(1.1f,cell*.20f),accent.Lightened(.35f).Lerp(Colors.White,.5f));
        }

        // Grid every eight tiles, then the map border.
        for(int x=8;x<map.Width;x+=8)DrawLine(origin+new Vector2(x*cell,0),origin+new Vector2(x*cell,dimensions.Y),new Color(1,1,1,.07f),1);
        for(int y=8;y<map.Height;y+=8)DrawLine(origin+new Vector2(0,y*cell),origin+new Vector2(dimensions.X,y*cell),new Color(1,1,1,.07f),1);
        DrawRect(new Rect2(origin,dimensions),new Color("8ea0b5"),false,1);

        // Ore fields: one amber diamond per deposit, ringed so it reads over any ground colour.
        foreach(var ore in map.Ore)
        {
            var p=Point(ore);
            const float radius=6f;
            DrawCircle(p,radius+3.5f,new Color("e1b968",.16f));
            DrawColoredPolygon(new[]{p+new Vector2(0,-radius),p+new Vector2(radius,0),p+new Vector2(0,radius),p+new Vector2(-radius,0)},new Color("efc76f"));
            DrawArc(p,radius,0,Mathf.Tau,20,new Color("6b5426"),1.2f,true);
        }
        if(map.Relay is Vector2 relay)
        {
            var p=Point(relay);
            DrawCircle(p,9,new Color("111a23"));DrawArc(p,7,0,Mathf.Tau,24,new Color("e1e8ed"),2,true);
            DrawArc(p,11,0,Mathf.Tau,24,new Color("e1e8ed",.4f),1,true);
        }
        // Starting cores, labelled so the picture reads without the legend.
        void Core(Vector2 tile,Color color,string label)
        {
            var p=Point(tile);
            DrawCircle(p,11,new Color("111a23"));DrawCircle(p,7,color);DrawArc(p,11,0,Mathf.Tau,24,color,1.5f,true);
            DrawString(Loc.File,p+new Vector2(14,-10),label,HorizontalAlignment.Left,-1,10,color);
        }
        if(map.PlayerStart is Vector2 allied)Core(allied,new Color("91bcf3"),"YOU");
        if(map.EnemyStart is Vector2 enemy)Core(enemy,new Color("f38d88"),"ENEMY");

        // Legend: says what the shapes mean and how much of each the map carries, so the chart can be read
        // without hovering anything.
        float ly=origin.Y+dimensions.Y+legend*.5f+4;
        float lx=origin.X+2;
        void Swatch(Color color,string label,bool peak=false)
        {
            if(peak)
            {
                DrawColoredPolygon(new[]{new Vector2(lx+5,ly-7),new Vector2(lx,ly+3),new Vector2(lx+10,ly+3)},rock.Lightened(.2f));
                DrawLine(new Vector2(lx+5,ly-7),new Vector2(lx+5,ly+3),rock.Lightened(.5f),1);
            }
            else DrawRect(new Rect2(lx,ly-5,10,10),color);
            DrawString(Loc.File,new Vector2(lx+14,ly+4),label,HorizontalAlignment.Left,-1,10,new Color("cdd6e0"));
            lx+=18+Loc.File.GetStringSize(label,HorizontalAlignment.Left,-1,10).X;
        }
        Swatch(deep,$"SEA {Mathf.RoundToInt(100f*waterTiles/(map.Width*map.Height))}%");
        Swatch(ground,"",true);
        DrawString(Loc.File,new Vector2(lx+14,ly+4),$"RIDGE {ridgeTiles}  PEAK {peakCount}",HorizontalAlignment.Left,-1,10,new Color("cdd6e0"));
    }
}
