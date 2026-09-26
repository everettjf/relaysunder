// CityDistrictLayout.cs — 缓存城市支路、用途铺装与绿化边带与街边庭院，连接既有楼群和主路。
// 学习顺序：WorldAtlas.cs → TerrainGeometryCache.cs → LandscapeRenderer.cs。
// 使用方式：游戏线程在地形失效后 Build；只读世界，不修改通行、单位或随机状态。
// 阅读入口：Build、Roads、RoadClearance、SidewalkJoints、LotPatches、Markings、Crossings；所有几何使用世界坐标。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

/// <summary>
/// Presentation-owned district geometry. A bounded distance field joins buildings
/// to existing authored roads only over flat, clear ground with a full 3×3 clearance.
/// Unreachable plots remain unconnected instead of painting a road across an obstacle.
/// Rebuild replaces every cache; no Unit references survive between worlds.
/// </summary>
internal sealed class CityDistrictLayout
{
    internal readonly record struct Road(Vector2 A,Vector2 B,Vector2[] Shoulder,Vector2[] Surface);
    internal readonly record struct Marking(Vector2 A,Vector2 B,bool Industrial);
    internal readonly record struct Crossing(Vector2 Junction,Vector2[][] Stripes);
    private static readonly Vector2I[] Steps={Vector2I.Right,Vector2I.Down,Vector2I.Left,Vector2I.Up};
    // Outer districts can sit more than 32 cells from the main road. Search far
    // enough to join those neighbourhoods through the same verified corridor;
    // later plots still reuse existing branches rather than add parallel drives.
    private const int MaxDistance=96;
    public readonly List<Road> Roads=new();
    public readonly HashSet<Vector2I> RoadClearance=new();
    public readonly List<Marking> Markings=new();
    public readonly List<Crossing> Crossings=new();
    public readonly List<(Vector2 A,Vector2 B)> SidewalkJoints=new();
    public readonly List<(Vector2 A,Vector2 B)> CenterDashes=new();
    public readonly List<(Vector2 A,Vector2 B)> DrainBars=new();
    // Cached world-space ground finishes: deliberately flat and walkable. They
    // never introduce scenery collision or inspect live office occupancy/health.
    internal enum LotFinish { Plaza, Loading, Lawn }
    internal readonly record struct LotPatch(Vector2I Cell,LotFinish Finish,Vector2[] Corners);
    public readonly List<LotPatch> LotPatches=new();
    internal readonly record struct Courtyard(Vector2 Center,Vector2[] Paving,Vector2[][] Lawns);
    public readonly List<Courtyard> Courtyards=new();
    public int ConnectedPlots {get;private set;}

    // All road ribbons and court paving are convex. Half-plane containment avoids
    // ray/vertex degeneracy in the engine's general polygon query at large map
    // coordinates; boundary points count as inside. No simulation state is read.
    internal static bool ContainsConvexPoint(Vector2 point,ReadOnlySpan<Vector2> polygon)
    {
        if(polygon.Length<3)return false;
        bool positive=false,negative=false;
        for(int i=0;i<polygon.Length;i++)
        {
            var a=polygon[i];var b=polygon[(i+1)%polygon.Length];
            double cross=((double)b.X-a.X)*((double)point.Y-a.Y)-((double)b.Y-a.Y)*((double)point.X-a.X);
            if(cross>1e-5)positive=true;
            if(cross< -1e-5)negative=true;
            if(positive&&negative)return false;
        }
        return positive||negative;
    }

    public void Build(Simulation world,IReadOnlyList<LandscapeObject> objects,Vector2[][] highways,Func<Vector2I,bool>? terrain=null)
    {
        // Streets and parking paint are authored scenery, not routes that get
        // freshly constructed when an unseen office loses its collision.
        terrain??=world.Terrain;
        Roads.Clear();RoadClearance.Clear();Markings.Clear();Crossings.Clear();SidewalkJoints.Clear();CenterDashes.Clear();DrainBars.Clear();LotPatches.Clear();Courtyards.Clear();ConnectedPlots=0;
        if(world.Map.LayoutRevision==0||highways.Length==0)return;
        var clear=new bool[world.Width,world.Height];
        for(int y=1;y<world.Height-1;y++)for(int x=1;x<world.Width-1;x++)
        {
            bool open=true;
            for(int dy=-1;dy<=1&&open;dy++)for(int dx=-1;dx<=1;dx++)
            {
                var cell=new Vector2I(x+dx,y+dy);
                if(!terrain(cell)||world.ElevationAt(cell)!=0){open=false;break;}
            }
            clear[x,y]=open;
        }
        bool Clear(Vector2I cell)=>cell.X>=0&&cell.Y>=0&&cell.X<world.Width&&cell.Y<world.Height&&clear[cell.X,cell.Y];
        var distance=new Dictionary<Vector2I,int>();
        var frontier=new Queue<Vector2I>();
        foreach(var road in highways)for(int i=1;i<road.Length;i++)
        {
            int samples=Math.Max(1,(int)MathF.Ceiling(road[i-1].DistanceTo(road[i])*2));
            for(int sample=0;sample<=samples;sample++)
            {
                var cell=Simulation.Cell(road[i-1].Lerp(road[i],sample/(float)samples));
                if(!Clear(cell)||!distance.TryAdd(cell,0))continue;
                frontier.Enqueue(cell);
            }
        }
        void ExpandRoadField()
        {
            while(frontier.TryDequeue(out var cell))
            {
                int depth=distance[cell];if(depth>=MaxDistance)continue;
                foreach(var step in Steps)
                {
                    var next=cell+step;
                    if(!Clear(next)||distance.TryGetValue(next,out int previous)&&previous<=depth+1)continue;
                    distance[next]=depth+1;frontier.Enqueue(next);
                }
            }
        }
        ExpandRoadField();
        var edges=new HashSet<(Vector2I A,Vector2I B)>();
        foreach(var item in objects)
        {
            if(item.Kind<LandscapeObjectKind.Apartment)continue;
            var origin=Simulation.Cell(item.Position);
            Vector2I? approach=null;float score=float.MaxValue;
            var center=item.Position+((Vector2)item.Footprint-Vector2.One)*.5f;
            for(int y=-2;y<=item.Footprint.Y+1;y++)for(int x=-2;x<=item.Footprint.X+1;x++)
            {
                var point=origin+new Vector2I(x,y);
                if(!distance.TryGetValue(point,out int steps))continue;
                float candidate=steps+((Vector2)point).DistanceTo(center)*1.5f;
                if(candidate>=score)continue;
                score=candidate;approach=point;
            }
            if(approach is not {} at)continue;
            ConnectedPlots++;
            var branch=new List<Vector2I>();
            var heading=Vector2I.Zero;
            while(distance[at]>0)
            {
                branch.Add(at);
                // Equal-distance routes are equally short, but inherited BFS
                // parents can alternate directions at every cell. Continue a
                // straight run when possible; otherwise choose the longest
                // descending run. Every step still uses verified 3×3 clearance
                // and decreases distance, so reachability and length are retained.
                bool Descends(Vector2I cell,Vector2I step)=>distance.TryGetValue(cell+step,out int nextDepth)&&nextDepth==distance[cell]-1;
                if(heading==Vector2I.Zero||!Descends(at,heading))
                {
                    int longest=0;
                    foreach(var step in Steps)
                    {
                        int length=0;var probe=at;
                        while(distance[probe]>0&&Descends(probe,step)){length++;probe+=step;}
                        if(length<=longest)continue;
                        longest=length;heading=step;
                    }
                }
                var next=at+heading;
                var a=at.X<next.X||at.X==next.X&&at.Y<next.Y?at:next;
                var b=a==at?next:at;
                edges.Add((a,b));at=next;
            }
            // Later plots join the street already built for their neighbours. This
            // avoids one long parallel driveway per building in the same district.
            foreach(var point in branch)
            {distance[point]=0;frontier.Enqueue(point);}
            ExpandRoadField();
        }
        // Merge adjacent collinear edges before drawing. Junctions stay connected by
        // overlapping beveled caps; all shoulders are painted before any asphalt.
        foreach(bool horizontal in new[]{true,false})
        foreach(var group in edges.Where(e=>(e.A.Y==e.B.Y)==horizontal)
                                  .GroupBy(e=>horizontal?e.A.Y:e.A.X).OrderBy(g=>g.Key))
        {
            var starts=group.Select(e=>horizontal?e.A.X:e.A.Y).OrderBy(n=>n).ToArray();
            for(int i=0;i<starts.Length;i++)
            {
                int first=starts[i],last=first+1;
                while(i+1<starts.Length&&starts[i+1]==last){i++;last++;}
                Vector2 a=horizontal?new(first,group.Key):new(group.Key,first);
                Vector2 b=horizontal?new(last,group.Key):new(group.Key,last);
                var along=(b-a).Normalized();var normal=new Vector2(-along.Y,along.X);
                // Clip square end corners inside the already verified corridor.
                // The shared endpoint remains covered, so L/T junctions retain
                // their full centerline connection without projecting hard spikes.
                Vector2[] Ribbon(float half)
                {
                    float bevel=Math.Min(.35f,half*.4f);
                    var start=a-along*half;var end=b+along*half;
                    return new[]{start+along*bevel-normal*half,end-along*bevel-normal*half,
                        end-normal*(half-bevel),end+normal*(half-bevel),
                        end-along*bevel+normal*half,start+along*bevel+normal*half,
                        start+normal*(half-bevel),start-normal*(half-bevel)};
                }
                // The verified 3×3 corridor extends 1.5 cells from its centerline.
                // Fill that existing clear margin with a usable-looking sidewalk,
                // meeting adjacent plot paving instead of leaving a grass slit.
                Roads.Add(new(a,b,Ribbon(1.46f),Ribbon(.76f)));
                for(float at=-1;at<=a.DistanceTo(b)+1;at+=1)
                {
                    var middle=a+along*at;
                    SidewalkJoints.Add((middle-normal*1.43f,middle+normal*1.43f));
                }
            }
        }
        foreach(var edge in edges)
        foreach(var center in new[]{edge.A,edge.B})
            for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)RoadClearance.Add(center+new Vector2I(x,y));
        BuildCrossings(edges);
        BuildStreetDetails(edges);
        BuildLotFinishes(world,objects,terrain);
        BuildCourtyards(world,objects,highways,terrain);
        // Flat parking/loading paint uses existing paved plot margins. It does not
        // imply a parked solid object on a passable cell or introduce a new obstacle.
        var marked=new HashSet<Vector2I>();
        foreach(var item in objects)
        {
            if(item.Kind<LandscapeObjectKind.Apartment)continue;
            bool industrial=item.Kind is LandscapeObjectKind.Warehouse or LandscapeObjectKind.TankFarm;
            for(int x=0;x<item.Footprint.X;x++)
            {
                var cell=Simulation.Cell(item.Position)+new Vector2I(x,item.Footprint.Y);
                if(RoadClearance.Contains(cell)||!terrain(cell)||world.ElevationAt(cell)!=0||!marked.Add(cell))continue;
                var p=(Vector2)cell;
                Markings.Add(new(p+new Vector2(-.4f,-.36f),p+new Vector2(-.4f,.36f),industrial));
                Markings.Add(new(p+new Vector2(-.4f,.36f),p+new Vector2(.4f,.36f),industrial));
                if(x==item.Footprint.X-1)Markings.Add(new(p+new Vector2(.4f,-.36f),p+new Vector2(.4f,.36f),industrial));
                if(industrial)Markings.Add(new(p+new Vector2(-.3f,-.28f),p+new Vector2(.3f,.25f),true));
            }
        }
    }

    // Building use determines its apron, while designated entrances retain a
    // continuous paved route. Resolve overlapping margins once at map rebuild;
    // original footprints are reserved even after a building is destroyed.
    private void BuildLotFinishes(Simulation world,IReadOnlyList<LandscapeObject> objects,Func<Vector2I,bool> terrain)
    {
        var occupied=new HashSet<Vector2I>();
        foreach(var item in objects)
            for(int y=0;y<item.Footprint.Y;y++)for(int x=0;x<item.Footprint.X;x++)
                occupied.Add(Simulation.Cell(item.Position)+new Vector2I(x,y));
        var entrances=OfficePlot.FromMap(world.Map).Select(o=>o.Entrance).ToArray();
        var used=new HashSet<Vector2I>();
        foreach(var item in objects)
        {
            if(item.Kind<LandscapeObjectKind.Apartment)continue;
            bool industrial=item.Kind is LandscapeObjectKind.Warehouse or LandscapeObjectKind.TankFarm;
            var origin=Simulation.Cell(item.Position);
            for(int y=-1;y<=item.Footprint.Y;y++)for(int x=-1;x<=item.Footprint.X;x++)
            {
                if(x>=0&&x<item.Footprint.X&&y>=0&&y<item.Footprint.Y)continue;
                var cell=origin+new Vector2I(x,y);
                if(cell.X<0||cell.Y<0||cell.X>=world.Width||cell.Y>=world.Height||
                    occupied.Contains(cell)||RoadClearance.Contains(cell)||!terrain(cell)||world.ElevationAt(cell)!=0||!used.Add(cell))continue;
                bool entrance=entrances.Any(p=>p.DistanceSquaredTo(cell)<2.1f);
                bool flank=(x==-1||x==item.Footprint.X)&&y>=0&&y<item.Footprint.Y;
                var finish=industrial?LotFinish.Loading:flank&&!entrance?LotFinish.Lawn:LotFinish.Plaza;
                // Grass strips leave a paved walking edge; front aprons meet the
                // common paving and retain the existing parking/loading paint.
                float inset=finish==LotFinish.Lawn?.28f:.04f;
                var a=(Vector2)cell-new Vector2(.5f-inset,.5f-inset);
                var b=(Vector2)cell+new Vector2(.5f-inset,.5f-inset);
                LotPatches.Add(new(cell,finish,new[]{a,new Vector2(b.X,a.Y),b,new Vector2(a.X,b.Y)}));
            }
        }
    }

    // Ground-only pocket gardens occupy verified vacant blocks beside a sidewalk.
    // Reserve original scenery aprons and strategic sites, independent of live
    // destruction or fog. A cross path and perimeter remain visibly walkable.
    private void BuildCourtyards(Simulation world,IReadOnlyList<LandscapeObject> objects,Vector2[][] highways,Func<Vector2I,bool> terrain)
    {
        var reserved=new HashSet<Vector2I>();
        foreach(var item in objects)
            for(int y=-1;y<=item.Footprint.Y;y++)for(int x=-1;x<=item.Footprint.X;x++)
                reserved.Add(Simulation.Cell(item.Position)+new Vector2I(x,y));
        var homes=objects.Where(o=>o.Kind>=LandscapeObjectKind.Apartment&&
            o.Kind is not LandscapeObjectKind.Warehouse and not LandscapeObjectKind.TankFarm).ToArray();
        var strategic=world.Map.Ore.Concat(world.Map.Spawns??Array.Empty<Vector2>())
            .Concat(new[]{world.Map.PlayerStart??Vector2.Zero,world.Map.EnemyStart??Vector2.Zero,world.Map.Relay??Vector2.Zero}).ToArray();
        static Vector2[] Box(Vector2 a,Vector2 b)=>new[]{a,new Vector2(b.X,a.Y),b,new Vector2(a.X,b.Y)};
        foreach(var road in Roads)
        {
            var direction=(road.B-road.A).Normalized();var normal=new Vector2(-direction.Y,direction.X);
            for(float along=1;along<road.A.DistanceTo(road.B);along+=4)
            foreach(int side in new[]{-1,1})
            {
                if(Courtyards.Count>=24)return;
                var center=(Vector2)Simulation.Cell(road.A+direction*along+normal*(side*5));
                if(homes.Count(o=>o.Position.DistanceSquaredTo(center)<324)<2||
                    Courtyards.Any(c=>c.Center.DistanceSquaredTo(center)<144)||
                    strategic.Any(p=>p.DistanceSquaredTo(center)<144))continue;
                bool open=true;
                for(int y=-3;y<=3&&open;y++)for(int x=-3;x<=3;x++)
                {
                    var cell=Simulation.Cell(center)+new Vector2I(x,y);
                    if(cell.X<1||cell.Y<1||cell.X>=world.Width-1||cell.Y>=world.Height-1||
                        reserved.Contains(cell)||RoadClearance.Contains(cell)||!terrain(cell)||world.ElevationAt(cell)!=0)
                    {open=false;break;}
                    foreach(var highway in highways)for(int i=1;i<highway.Length;i++)
                        if(Geometry2D.GetClosestPointToSegment(cell,highway[i-1],highway[i]).DistanceSquaredTo(cell)<4)
                            open=false;
                    if(!open)break;
                }
                if(!open)continue;
                var lawns=new List<Vector2[]>();
                foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})
                {
                    var middle=center+new Vector2(x*1.5f,y*1.5f);
                    lawns.Add(Box(middle-Vector2.One,middle+Vector2.One));
                }
                Courtyards.Add(new(center,Box(center-Vector2.One*3.5f,center+Vector2.One*3.5f),lawns.ToArray()));
            }
        }
    }

    // Flat paint and grate strokes never add collision. Keep junctions clear, cap
    // detail per district, and derive every point from the already verified road ribbons.
    private void BuildStreetDetails(HashSet<(Vector2I A,Vector2I B)> edges)
    {
        var neighbours=new Dictionary<Vector2I,List<Vector2I>>();
        foreach(var edge in edges)
        {
            if(!neighbours.TryGetValue(edge.A,out var first))neighbours[edge.A]=first=new();
            if(!neighbours.TryGetValue(edge.B,out var second))neighbours[edge.B]=second=new();
            first.Add(edge.B-edge.A);second.Add(edge.A-edge.B);
        }
        var junctions=neighbours.Where(p=>p.Value.Count!=2||p.Value[0]+p.Value[1]!=Vector2I.Zero).Select(p=>(Vector2)p.Key).ToArray();
        foreach(var road in Roads)
        {
            var direction=(road.B-road.A).Normalized();var side=new Vector2(-direction.Y,direction.X);
            float length=road.A.DistanceTo(road.B);
            for(float at=1.5f;at<length-1.5f&&CenterDashes.Count<256;at+=2.4f)
            {
                var center=road.A+direction*at;
                if(junctions.Any(p=>p.DistanceSquaredTo(center)<7.84f))continue;
                CenterDashes.Add((center-direction*.32f,center+direction*.32f));
            }
            for(float at=2;at<length-2&&DrainBars.Count<192;at+=7)
            foreach(int sign in new[]{-1,1})
            {
                if(DrainBars.Count>=192)break;
                var center=road.A+direction*at+side*(sign*1.06f);
                if(junctions.Any(p=>p.DistanceSquaredTo(center)<9))continue;
                var bars=new List<(Vector2 A,Vector2 B)>();
                for(int bar=0;bar<4;bar++)
                {
                    var foot=center+direction*(-.21f+bar*.14f);
                    bars.Add((foot-side*.12f,foot+side*.12f));
                }
                // Two opposite bounding corners miss a perpendicular road or
                // beveled junction crossing the other half of a grate. Test the
                // actual strokes against asphalt before committing this fixture.
                if(Roads.Any(r=>bars.Any(bar=>ContainsConvexPoint(bar.A,r.Surface)||ContainsConvexPoint(bar.B,r.Surface)||
                        Geometry2D.IntersectPolylineWithPolygon(new[]{bar.A,bar.B},r.Surface).Count>0)))continue;
                DrainBars.AddRange(bars);
            }
        }
    }

    // Ground paint follows the cached street graph, not current fog or collision.
    // A junction needs three branches; each painted arm must continue far enough
    // to contain the full crossing. Spacing and a district cap limit visual noise.
    private void BuildCrossings(HashSet<(Vector2I A,Vector2I B)> edges)
    {
        bool Linked(Vector2I a,Vector2I b)=>edges.Contains((a,b))||edges.Contains((b,a));
        var junctions=edges.SelectMany(e=>new[]{e.A,e.B}).Distinct()
            .Where(p=>Steps.Count(step=>Linked(p,p+step))>=3).OrderBy(p=>p.Y).ThenBy(p=>p.X);
        foreach(var junction in junctions)
        {
            if(Crossings.Count>=32)break;
            if(Crossings.Any(c=>c.Junction.DistanceSquaredTo(junction)<64))continue;
            var stripes=new List<Vector2[]>();
            foreach(var step in Steps)
            {
                if(!Enumerable.Range(0,3).All(i=>Linked(junction+step*i,junction+step*(i+1))))continue;
                var along=(Vector2)step;
                var normal=new Vector2(-along.Y,along.X);
                for(int i=0;i<5;i++)
                {
                    var center=(Vector2)junction+along*(1.2f+i*.24f);
                    stripes.Add(new[]{center-along*.075f-normal*.64f,center+along*.075f-normal*.64f,
                        center+along*.075f+normal*.64f,center-along*.075f+normal*.64f});
                }
            }
            if(stripes.Count>0)Crossings.Add(new(junction,stripes.ToArray()));
        }
    }
}
