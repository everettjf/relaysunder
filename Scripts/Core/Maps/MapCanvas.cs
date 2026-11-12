// MapCanvas.cs — 手工地图的作画画布：以图元（圆、椭圆、矩形、折线带）描述水域、台地、坡道、山脊、林带和街区，并按对称群复制到每个出生点。
// 学习顺序：Scripts/Core/Maps.cs（MapDefinition）→ Scripts/Core/WorldAtlas.cs（程序化图集与步行环约定）→ 当前文件 → Scripts/Core/Maps/HandmadeMaps.cs。
// 使用方式：HandmadeMaps 的每张图新建一个画布，按“道路与矿点 → 水陆 → 高地 → 林带与街区”的顺序作画，最后 Build 输出 MapDefinition；画布只在构建地图定义时使用，不参与模拟、存档或随机数。
// 阅读入口：MapShape、MapCanvas.Paint、Building、Build。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

/// <summary>出生点之间的对称方式；决定一个图元被复制成几份。</summary>
internal enum CanvasSymmetry
{
    /// <summary>两人，绕地图中心旋转 180°。</summary>
    Rotate2,
    /// <summary>两人，左右镜像。</summary>
    MirrorX,
    /// <summary>四人，左右与上下镜像；出生点顺序为左上、右上、右下、左下。</summary>
    Quad,
    /// <summary>六人，方形地图上绕中心每 60° 一份；格点取整后是近似对称。</summary>
    Rotate6
}

/// <summary>A painted region: a signed distance (negative inside) with bounds; Rough adds a smooth shoreline wobble.</summary>
internal readonly record struct MapShape(Rect2 Bounds,Func<Vector2,float> Distance,float Rough=0)
{
    public static MapShape Disc(float x,float y,float radius)
    {var c=new Vector2(x,y);return new(new Rect2(x-radius,y-radius,radius*2,radius*2),p=>p.DistanceTo(c)-radius);}
    public static MapShape Oval(float x,float y,float rx,float ry)
        =>new(new Rect2(x-rx,y-ry,rx*2,ry*2),p=>(MathF.Sqrt(MathF.Pow((p.X-x)/rx,2)+MathF.Pow((p.Y-y)/ry,2))-1)*MathF.Min(rx,ry));
    /// <summary>Axis-aligned box given by two opposite corners (inclusive cell coordinates).</summary>
    public static MapShape Box(float x0,float y0,float x1,float y1)
    {
        var c=new Vector2((x0+x1)*.5f,(y0+y1)*.5f);var half=new Vector2(MathF.Abs(x1-x0)*.5f+.5f,MathF.Abs(y1-y0)*.5f+.5f);
        return new(new Rect2(c-half,half*2),p=>MathF.Max(MathF.Abs(p.X-c.X)-half.X,MathF.Abs(p.Y-c.Y)-half.Y));
    }
    /// <summary>A band of the given half-width around a polyline given as x,y pairs.</summary>
    public static MapShape Path(float halfWidth,params float[] xy)
    {
        var points=Enumerable.Range(0,xy.Length/2).Select(i=>new Vector2(xy[i*2],xy[i*2+1])).ToArray();
        float x0=points.Min(p=>p.X)-halfWidth,y0=points.Min(p=>p.Y)-halfWidth,x1=points.Max(p=>p.X)+halfWidth,y1=points.Max(p=>p.Y)+halfWidth;
        return new(new Rect2(x0,y0,x1-x0,y1-y0),p=>
        {
            float best=float.MaxValue;
            for(int i=1;i<points.Length;i++)best=MathF.Min(best,MapCanvas.SegmentDistance(p,points[i-1],points[i]));
            return (points.Length==1?p.DistanceTo(points[0]):best)-halfWidth;
        });
    }
    public MapShape Roughen(float amplitude)=>this with{Rough=amplitude};
    public bool Contains(Vector2 p)=>Distance(p)<Rough*MapCanvas.Wobble(p);
}

/// <summary>街区用途，决定建筑种类的搭配；驻军楼是其中的公寓与塔楼的固定几种外观。</summary>
internal enum DistrictKind { Homes, Towers, Industry, Science, Tanks }

// One canvas builds one map. Everything painted is replicated through the symmetry's isometries, so each start
// receives the same terrain by construction: an authored map is fair because of how it is drawn, not because a
// later audit happened to measure it. No simulation state, no RNG: decoration choices hash the cell coordinate.
internal sealed class MapCanvas
{
    public readonly int Width,Height,Players;
    public readonly Vector2 Center;
    public readonly TerrainStyle Style;
    private readonly int seed;
    private readonly Func<Vector2,Vector2>[] forward,inverse;
    private readonly HashSet<Vector2I> water=new(),solid=new(),wet=new(),pedestrian=new(),rampZone=new();
    private readonly Dictionary<Vector2I,int> high=new();
    private readonly List<LandscapeObject> objects=new();
    private readonly List<Vector2[]> roads=new();
    private readonly List<Vector2> ores=new();
    private readonly List<(Vector2 Aim,Vector2I Footprint,bool Tower)> strongpoints=new();
    private readonly Vector2[] starts;
    private static readonly Vector2I[] Directions={Vector2I.Left,Vector2I.Right,Vector2I.Up,Vector2I.Down};

    public MapCanvas(int width,int height,CanvasSymmetry symmetry,float startX,float startY,TerrainStyle style,int seed)
    {
        Width=width;Height=height;Style=style;this.seed=seed;
        // Cell centres are integers, so the mirror axis of an even-sized map runs between two columns.
        Center=new((width-1)*.5f,(height-1)*.5f);
        var c=Center;
        Vector2 Turn(Vector2 p)=>new(width-1-p.X,height-1-p.Y);
        Vector2 FlipX(Vector2 p)=>new(width-1-p.X,p.Y);
        Vector2 FlipY(Vector2 p)=>new(p.X,height-1-p.Y);
        switch(symmetry)
        {
            case CanvasSymmetry.Rotate2:forward=inverse=new Func<Vector2,Vector2>[]{p=>p,Turn};break;
            case CanvasSymmetry.MirrorX:forward=inverse=new Func<Vector2,Vector2>[]{p=>p,FlipX};break;
            case CanvasSymmetry.Quad:forward=inverse=new Func<Vector2,Vector2>[]{p=>p,FlipX,Turn,FlipY};break;
            default:
                if(width!=height)throw new ArgumentException("Six-fold maps are square.");
                forward=Enumerable.Range(0,6).Select(k=>(Func<Vector2,Vector2>)(p=>c+(p-c).Rotated(Mathf.Tau*k/6))).ToArray();
                inverse=Enumerable.Range(0,6).Select(k=>(Func<Vector2,Vector2>)(p=>c+(p-c).Rotated(-Mathf.Tau*k/6))).ToArray();
                break;
        }
        Players=forward.Length;
        // Starts, fields and the relay are stored on whole cells: every reader (rules, previews, markers) then agrees
        // on the cell without depending on how a half is rounded.
        starts=forward.Select(f=>(Vector2)Simulation.Cell(f(new Vector2(startX,startY)))).ToArray();
    }

    public Vector2 Start=>starts[0];

    internal static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b)
    {var d=b-a;return p.DistanceTo(a+d*Math.Clamp((p-a).Dot(d)/MathF.Max(.001f,d.LengthSquared()),0,1));}
    /// <summary>Smooth value in [-1, 1] used to wobble shorelines; evaluated in the authored frame, so images match.</summary>
    internal static float Wobble(Vector2 p)=>(MathF.Sin(p.X*.31f+1.3f)+MathF.Sin(p.Y*.27f+2.1f)+MathF.Sin((p.X+p.Y)*.19f+.7f)+MathF.Sin((p.X-p.Y)*.23f))*.25f;
    private int Hash(int x,int y,int salt=0)=>unchecked((int)((uint)(x*73856093^y*19349663^(seed+salt)*83492791)&0x7fffffff));
    private bool Inside(Vector2I c,int margin=0)=>c.X>=margin&&c.Y>=margin&&c.X<Width-margin&&c.Y<Height-margin;

    /// <summary>Applies an action to every cell of every image of the shape.</summary>
    private void Paint(MapShape shape,Action<Vector2I> apply)
    {
        var done=new HashSet<Vector2I>();
        for(int g=0;g<forward.Length;g++)
        {
            var b=shape.Bounds.Grow(shape.Rough+1.5f);
            var corners=new[]{b.Position,new Vector2(b.End.X,b.Position.Y),b.End,new Vector2(b.Position.X,b.End.Y)}.Select(forward[g]).ToArray();
            int x0=Math.Max(0,(int)MathF.Floor(corners.Min(p=>p.X))),x1=Math.Min(Width-1,(int)MathF.Ceiling(corners.Max(p=>p.X)));
            int y0=Math.Max(0,(int)MathF.Floor(corners.Min(p=>p.Y))),y1=Math.Min(Height-1,(int)MathF.Ceiling(corners.Max(p=>p.Y)));
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
            {
                var cell=new Vector2I(x,y);
                if(!done.Contains(cell)&&shape.Contains(inverse[g](cell))&&done.Add(cell))apply(cell);
            }
        }
    }

    public void Water(MapShape shape)=>Paint(shape,c=>{water.Add(c);high.Remove(c);wet.Remove(c);});
    /// <summary>Turns water back into land: fords, causeways, islands and spits.</summary>
    public void Land(MapShape shape)=>Paint(shape,c=>water.Remove(c));
    public void Wet(MapShape shape)=>Paint(shape,c=>{if(!water.Contains(c))wet.Add(c);});
    /// <summary>Walkable high ground. Build walls its edge with rock except where a Ramp region touches it.</summary>
    public void Raise(MapShape shape,int level=1)=>Paint(shape,c=>{if(!water.Contains(c)&&!solid.Contains(c))high[c]=level;});
    public void Flatten(MapShape shape)=>Paint(shape,c=>high.Remove(c));
    /// <summary>Marks where plateau edges inside the region become ramps.</summary>
    public void Ramp(MapShape shape)=>Paint(shape,c=>rampZone.Add(c));
    /// <summary>Impassable rock: drawn as a ridge, blocks ground units and line of sight like any rock cell.</summary>
    public void Ridge(MapShape shape)=>Paint(shape,c=>{if(!water.Contains(c)&&!high.ContainsKey(c)&&!Reserved(c,1)&&Inside(c))solid.Add(c);});

    /// <summary>Cuts a pass through a ridge. Use before planting or building: it removes rock, not scenery.</summary>
    public void Open(MapShape shape)=>Paint(shape,c=>{if(objects.Count==0)solid.Remove(c);});

    /// <summary>A road polyline (x,y pairs) for every start. Roads reserve a clear lane; they must be drawn on land.</summary>
    public void Road(params float[] xy)
    {
        var points=Enumerable.Range(0,xy.Length/2).Select(i=>new Vector2(xy[i*2],xy[i*2+1])).ToArray();
        foreach(var f in forward)roads.Add(points.Select(f).ToArray());
    }
    /// <summary>One ore field per start, appended in start order so field i belongs to start i modulo the player count.</summary>
    public void Ore(float x,float y){foreach(var f in forward)ores.Add(Simulation.Cell(f(new Vector2(x,y))));}
    /// <summary>A garrisonable office beside a road (layout revision 3). The aim is adjusted to the nearest valid plot.</summary>
    public void Strongpoint(float x,float y,int width=2,int depth=2,bool tower=false)=>strongpoints.Add((new(x,y),new(width,depth),tower));

    private float RoadDistance(Vector2 p)
    {
        float result=float.MaxValue;
        foreach(var road in roads)for(int i=1;i<road.Length;i++)result=MathF.Min(result,SegmentDistance(p,road[i-1],road[i]));
        return result;
    }
    private bool Reserved(Vector2 p,float margin=0)=>starts.Any(s=>s.DistanceSquaredTo(p)<MathF.Pow(17+margin,2))||
        ores.Any(o=>o.DistanceSquaredTo(p)<MathF.Pow(6.5f+margin,2))||Center.DistanceSquaredTo(p)<MathF.Pow(10+margin,2)||RoadDistance(p)<3.5f+margin;

    private bool TreeSite(Vector2I c)=>Inside(c,1)&&!water.Contains(c)&&!solid.Contains(c)&&!pedestrian.Contains(c)&&!Reserved(c)&&
        !high.ContainsKey(c)&&Directions.All(d=>!high.ContainsKey(c+d));
    /// <summary>Plants single-cell trees through the region; density is the percentage of lattice sites planted.</summary>
    // Trees stand on a staggered three-cell lattice, as the procedural atlas spaces them, so a wood always leaves
    // lanes two cells wide: it slows and hides an army but never becomes a maze or a wall. Walls are ridges.
    public void Forest(MapShape shape,int density)
    {
        var kind=Style is TerrainStyle.Snow or TerrainStyle.Highland or TerrainStyle.Volcanic?LandscapeObjectKind.Pine:LandscapeObjectKind.Broadleaf;
        var b=shape.Bounds.Grow(shape.Rough+1);
        for(int y=(int)MathF.Floor(b.Position.Y/3)*3;y<=b.End.Y;y+=3)for(int x=(int)MathF.Floor(b.Position.X/3)*3+(y/3&1);x<=b.End.X;x+=3)
        {
            if(Hash(x,y,17)%100>=density||!shape.Contains(new Vector2(x,y)))continue;
            foreach(var f in forward)
            {
                var cell=Simulation.Cell(f(new Vector2(x,y)));
                if(!TreeSite(cell))continue;
                solid.Add(cell);objects.Add(new(kind,cell,Vector2I.One,3+Hash(x,y,3)%3,Hash(x,y,5)%8));
            }
        }
    }

    private bool PlotFree(Vector2I origin,Vector2I footprint,float roadClearance)
    {
        for(int dy=-1;dy<=footprint.Y;dy++)for(int dx=-1;dx<=footprint.X;dx++)
        {
            var c=origin+new Vector2I(dx,dy);bool body=dx>=0&&dy>=0&&dx<footprint.X&&dy<footprint.Y;
            if(!Inside(c,2)||water.Contains(c)||solid.Contains(c)||high.ContainsKey(c))return false;
            if(body&&(pedestrian.Contains(c)||Reserved(c,1)||RoadDistance(c)<roadClearance))return false;
        }
        return true;
    }
    /// <summary>Places one building per start, or none: every image must fit with a free, flat pedestrian ring.</summary>
    public bool Building(LandscapeObjectKind kind,int x,int y,int width,int depth,int storeys,int variant,float roadClearance=0)
    {
        var footprint=new Vector2I(width,depth);var half=((Vector2)footprint-Vector2.One)*.5f;
        var origins=forward.Select(f=>Simulation.Cell(f(new Vector2(x,y)+half)-half)).Distinct().ToArray();
        if(origins.Any(o=>!PlotFree(o,footprint,roadClearance)))return false;
        // Images may share a ring but never overlap one another's walls or rings with their own walls.
        for(int i=0;i<origins.Length;i++)for(int j=0;j<origins.Length;j++)
            if(i!=j&&Math.Abs(origins[i].X-origins[j].X)<=footprint.X&&Math.Abs(origins[i].Y-origins[j].Y)<=footprint.Y)return false;
        foreach(var origin in origins)
        {
            for(int dy=0;dy<footprint.Y;dy++)for(int dx=0;dx<footprint.X;dx++)solid.Add(origin+new Vector2I(dx,dy));
            pedestrian.UnionWith(WorldAtlas.BuildingPerimeter(origin,footprint));
            objects.Add(new(kind,origin,footprint,storeys,variant));
        }
        return true;
    }
    /// <summary>Fills the region with a street grid of buildings of one district purpose.</summary>
    public void District(MapShape shape,DistrictKind kind,int pitch=5,int fill=100)
    {
        var b=shape.Bounds;
        for(int y=(int)MathF.Ceiling(b.Position.Y/pitch)*pitch;y<=b.End.Y;y+=pitch)
        for(int x=(int)MathF.Ceiling(b.Position.X/pitch)*pitch;x<=b.End.X;x+=pitch)
        {
            int hash=Hash(x,y,29);
            if(hash%100>=fill||!shape.Contains(new Vector2(x+1,y+1)))continue;
            int role=hash/7%10;
            var building=kind switch
            {
                DistrictKind.Industry=>role<7?LandscapeObjectKind.Warehouse:LandscapeObjectKind.TankFarm,
                DistrictKind.Tanks=>LandscapeObjectKind.TankFarm,
                DistrictKind.Science=>role<3?LandscapeObjectKind.Observatory:LandscapeObjectKind.Apartment,
                DistrictKind.Towers=>role<6?LandscapeObjectKind.Tower:LandscapeObjectKind.Apartment,
                _=>role<2?LandscapeObjectKind.Tower:LandscapeObjectKind.Apartment
            };
            int limit=pitch-2;
            Building(building,x,y,Math.Min(limit,2+hash%2),Math.Min(limit,2+hash/3%2),building==LandscapeObjectKind.Tower?8+hash%8:4+hash%6,hash/11%8);
        }
    }

    private void PlaceStrongpoints()
    {
        foreach(var (aim,footprint,tower) in strongpoints)
        {
            var half=((Vector2)footprint-Vector2.One)*.5f;
            var candidates=from x in Enumerable.Range((int)aim.X-7,15) from y in Enumerable.Range((int)aim.Y-7,15)
                           let middle=new Vector2(x,y)+half let road=RoadDistance(middle)
                           where road>=4.2f&&road<=6.5f orderby middle.DistanceSquaredTo(aim),y,x select new Vector2I(x,y);
            foreach(var origin in candidates)
                if(Building(tower?LandscapeObjectKind.Tower:LandscapeObjectKind.Apartment,origin.X,origin.Y,footprint.X,footprint.Y,tower?12:6,tower?3:footprint.X>2?1:0,3.2f))break;
        }
    }

    /// <summary>Finishes the map: clears the start, ore and relay sites, resolves ramps, drops scenery nobody can walk to.</summary>
    public MapDefinition Build(string name,string description,int layoutRevision,string? ground=null)
    {
        foreach(var (site,radius) in starts.Select(s=>(s,15f)).Concat(ores.Select(o=>(o,6f))).Append((Center,9f)))
        {
            int reach=(int)radius+1;var cell=Simulation.Cell(site);
            for(int dy=-reach;dy<=reach;dy++)for(int dx=-reach;dx<=reach;dx++)
            {
                var c=cell+new Vector2I(dx,dy);
                if(site.DistanceTo(c)>radius)continue;
                water.Remove(c);high.Remove(c);
            }
        }
        if(layoutRevision>=3&&Style!=TerrainStyle.Oil)PlaceStrongpoints();
        var ramps=high.Keys.Where(c=>rampZone.Contains(c)&&Directions.Any(d=>Inside(c+d)&&!water.Contains(c+d)&&high.GetValueOrDefault(c+d)!=high[c])).ToHashSet();
        // A cliff has to be seen to be a chokepoint, and bare high ground is drawn as a faint terrace. So every edge
        // cell of a plateau that is not a ramp becomes rock: the plateau reads as a walled mesa whose gaps are the
        // ramps, and what blocks a unit is what the player sees. Edges against water stay open ground.
        foreach(var cell in high.Keys.Where(c=>!ramps.Contains(c)&&Directions.Any(d=>Inside(c+d)&&!water.Contains(c+d)&&high.GetValueOrDefault(c+d)!=high[c])).ToArray())
        {high.Remove(cell);solid.Add(cell);}
        HashSet<Vector2I> Flood()
        {
            var seen=new HashSet<Vector2I>();var queue=new Queue<Vector2I>();
            var first=Simulation.Cell(starts[0]);seen.Add(first);queue.Enqueue(first);
            while(queue.TryDequeue(out var cell))foreach(var d in Directions)
            {
                var next=cell+d;
                if(!Inside(next)||water.Contains(next)||solid.Contains(next))continue;
                int step=Math.Abs(high.GetValueOrDefault(cell)-high.GetValueOrDefault(next));
                if(step>1||step==1&&!ramps.Contains(cell)&&!ramps.Contains(next)||!seen.Add(next))continue;
                queue.Enqueue(next);
            }
            return seen;
        }
        var reachable=Flood();
        foreach(var item in objects.Where(o=>o.Kind>=LandscapeObjectKind.Apartment&&
            WorldAtlas.BuildingPerimeter(Simulation.Cell(o.Position),o.Footprint).Any(c=>!reachable.Contains(c))).ToArray())
        {
            objects.Remove(item);var origin=Simulation.Cell(item.Position);
            for(int dx=0;dx<item.Footprint.X;dx++)for(int dy=0;dy<item.Footprint.Y;dy++)solid.Remove(origin+new Vector2I(dx,dy));
        }
        // High ground no start can climb would be dead scenery that still looks like a route; lower it.
        foreach(var cell in high.Keys.Where(c=>!reachable.Contains(c)).ToArray())high.Remove(cell);
        ramps.RemoveWhere(c=>!high.ContainsKey(c));
        var plateaus=new List<Plateau>();
        for(int y=0;y<Height;y++)for(int x=0;x<Width;x++)
        {
            if(!high.TryGetValue(new(x,y),out int level))continue;
            int first=x;while(x+1<Width&&high.GetValueOrDefault(new(x+1,y))==level)x++;
            plateaus.Add(new(first,y,x-first+1,1,level));
        }
        string a=ground??Style switch{TerrainStyle.Snow=>"bacbd2",TerrainStyle.Desert=>"ad8c59",TerrainStyle.Volcanic=>"45424b",TerrainStyle.Oil=>"566367",TerrainStyle.Marsh=>"55785b",_=>"70846a"};
        return new(name,description,solid.ToArray(),ores.ToArray(),a,a,water.ToArray(),Width,Height,starts[0],starts[1],new Vector2(Width/2,Height/2),Style,
            plateaus.ToArray(),ramps.OrderBy(c=>c.Y).ThenBy(c=>c.X).ToArray(),wet.Where(c=>!water.Contains(c)).ToArray(),starts,objects.ToArray(),roads.ToArray(),layoutRevision,Players);
    }
}
