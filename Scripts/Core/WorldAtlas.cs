// WorldAtlas.cs — 按固定地理设计生成世界图集、用途街区与确定性装饰。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；保持当前存读档、地图编号与随机状态边界；未发布地图直接迭代。
// 阅读入口：Build。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

/// <summary>地图景观对象种类。</summary>
public enum LandscapeObjectKind { Pine, Broadleaf, Apartment, Warehouse, Tower, TankFarm, Observatory }
/// <summary>固定地图景观的位置与外观数据。</summary>
public sealed record LandscapeObject(LandscapeObjectKind Kind,Vector2 Position,Vector2I Footprint,int Height,int Variant);
/// <summary>世界图集向大厅展示的地图简介。</summary>
public sealed record AtlasBrief(string Name,string Description,int Players,TerrainStyle Style,int Geography,int Seed,int CityDensity,int ForestDensity);

// Version-one authored atlas. Seeds decorate authored geographical fields, never simulation RNG.
// Existing Maps indices remain frozen for archived saves; these worlds append to that catalogue.
public static class WorldAtlas
{
    public const int FirstIndex=13;
    // Procedural entries first; the hand-authored maps of HandmadeMaps follow, so every earlier index stays put.
    private static readonly AtlasBrief[] Procedural={
        new("Orbital Freightlands","Abandoned rail metropolis between forested ridges and two navigable reservoirs.",2,TerrainStyle.Basin,0,101,8,5),
        new("Stormbreak Harbor","Twin coastal cities face a broad ocean; inland ridges connect their supply districts.",2,TerrainStyle.Coast,1,211,9,3),
        new("Frostwatch Lakes","Snowbound observatories overlook a chain of deep lakes and mountain passes.",2,TerrainStyle.Snow,2,307,3,6),
        new("Emerald Estuary","Grassland deltas, wooded islands and industrial riverfronts surround a wide estuary.",3,TerrainStyle.Marsh,3,409,5,9),
        new("Caldera Crown","A broken volcanic ring shelters an inland sea and three geothermal settlements.",3,TerrainStyle.Volcanic,4,503,5,1),
        new("Sapphire Lake Cities","Four lakeside cities share a navigable central basin with broad coastal approaches.",4,TerrainStyle.Basin,5,601,12,5),
        new("Ironwood Frontier","Dense forest belts, rolling hill clearings and flooded quarries divide four industrial frontiers.",4,TerrainStyle.Highland,6,709,5,14),
        new("Glacier Sound","Icebound fjords separate snow-covered ports; mountain roads link the inner theater.",4,TerrainStyle.Snow,7,811,7,6),
        new("Sunken Megalopolis","A flooded city of canals, tower districts and wooded parks spans an inland sea.",4,TerrainStyle.Coast,8,907,18,4),
        new("Amber Dunes","Desert escarpments surround an oasis lake, refinery towns and open armored approaches.",2,TerrainStyle.Desert,9,1009,7,2),
        new("Five Rivers Republic","Five rivers meet beyond grassland capitals, forest corridors and outer lake ports.",5,TerrainStyle.Basin,10,1103,9,8),
        new("Boreal Federation","Six snowy industrial settlements surround alpine reservoirs and conifer highlands.",6,TerrainStyle.Snow,11,1201,10,12),
        new("Coral Bastions","Four coastal strongholds ring a warm lagoon with sea lanes and broad land causeways.",4,TerrainStyle.Coast,12,1301,7,6),
        new("Thunderhead Highlands","Three terraced industrial districts flank deep mountain lakes and a broad central plateau.",3,TerrainStyle.Highland,13,1409,6,8),
        new("Blackwater Refineries","Oil cities and tank farms line dark connected lakes, interrupted by wooded dry ridges.",6,TerrainStyle.Oil,14,1511,16,4),
        new("Verdant Coast","Forested grassland bays, farming clearings and harbor towns face a shared ocean.",2,TerrainStyle.Coast,15,1601,6,15),
        new("Aurora Peninsula","Five polar settlements control jagged fjords and the roads through a snow-covered interior.",5,TerrainStyle.Snow,16,1709,8,7),
        new("Red Mesa Reservoir","Four desert cities occupy mesa foothills around a large engineered reservoir.",4,TerrainStyle.Desert,17,1801,11,2),
        new("Crown of Islands","Six coastal capitals share an island continent, inland lakes and an encircling ocean.",6,TerrainStyle.Coast,18,1907,11,10),
        new("Greenheart Confluence","Three garden cities meet between forested hills, connected lakes and a central transit district.",3,TerrainStyle.Marsh,19,2003,12,13),
        new("Ashen Crossing Reforged","Shattered industrial towns flank an open crossing, wooded rubble hills and two ashwater lakes.",2,TerrainStyle.Ashen,20,2203,10,5),
        new("Split Basin Reforged","Parallel wooded ridges shelter basin cities; long twin lakes define northern and southern expansion routes.",2,TerrainStyle.Basin,21,2309,10,9),
        new("Tidal Reach Reforged","A broad northern ocean faces twin harbor districts, inland forests and a chain of shoreline coves.",2,TerrainStyle.Coast,22,2415,12,6),
        new("Frontier Expanse Reforged","Distant frontier capitals open onto grassland avenues, wooded hills and wide southern reservoirs.",2,TerrainStyle.Ashen,23,2521,9,10),
        new("Iron Corridor Reforged","Factory cities occupy a long armored corridor between ridge belts and flooded industrial basins.",2,TerrainStyle.Highland,24,2627,16,7),
        new("Tempest Coast Reforged","A storm-facing coastline cuts around port cities; rolling inland forests overlook the shared ocean.",2,TerrainStyle.Coast,25,2733,13,9),
        new("Glacier Strait Reforged","Snowbound cities face an icy strait, connected by broad land crossings beneath alpine ridges.",2,TerrainStyle.Snow,26,2839,9,12),
        new("Canyon Pass Reforged","Desert towns guard three approaches between canyon ridges, with a navigable reservoir at the canyon mouth.",2,TerrainStyle.Desert,27,2945,10,3),
        new("Bitumen Flats Reforged","Refinery blocks and tank farms occupy open oil plains divided by winding dark-water channels.",2,TerrainStyle.Oil,28,3051,18,4),
        new("Ashfall Atoll Reforged","Volcanic port settlements ring a crater lagoon and outer ocean, with ash-covered uplands between them.",2,TerrainStyle.Volcanic,29,3157,10,3),
        new("Mesa Shelf Reforged","Twin elevated shelves overlook industrial foothill cities, forested ramps and a southern lake theater.",2,TerrainStyle.Highland,30,3263,12,9),
        new("Mire Delta Reforged","Wetland cities sit among branching waterways, reed basins and wooded dry routes to the central crossing.",2,TerrainStyle.Marsh,31,3369,12,14),
        new("Frost Summit Reforged","Snowy summit towns and conifer belts overlook paired glacier lakes and broad mountain approaches.",2,TerrainStyle.Snow,32,3475,9,13)
    };
    public static readonly AtlasBrief[] Briefs=Procedural.Concat(HandmadeMaps.Briefs).ToArray();
    public static bool Contains(int index)=>index>=FirstIndex&&index<FirstIndex+Briefs.Length;
    // Revision 1 remains the default until saved worlds explicitly carry the layout version.
    // Revision 2 reserves connected, flat pedestrian rings; revision 3 adds bounded roadside
    // strongpoints without moving historical decoration. No branch uses simulation RNG.
    public static MapDefinition[] Build(int layoutRevision=1)
    {
        if(layoutRevision is not (1 or 2 or 3))throw new ArgumentOutOfRangeException(nameof(layoutRevision));
        return Briefs.Select(brief=>Build(brief,layoutRevision)).ToArray();
    }
    private static MapDefinition Build(AtlasBrief brief,int layoutRevision)
    {
        if(brief.Geography>=HandmadeMaps.FirstGeography)return HandmadeMaps.Build(brief,layoutRevision);
        int w=brief.Players==2?240:brief.Players<=4?280:320,h=w*3/4;
        var center=new Vector2(w/2f,h/2f);
        var starts=Enumerable.Range(0,brief.Players).Select(i=>center+new Vector2(
            MathF.Cos(Mathf.Pi+Mathf.Tau*i/brief.Players)*w*.34f,
            MathF.Sin(Mathf.Pi+Mathf.Tau*i/brief.Players)*h*.34f)).ToArray();
        var roads=new List<Vector2[]>();
        for(int i=0;i<starts.Length;i++)
        {
            var inner=center+(starts[i]-center)*.48f;
            roads.Add(new[]{starts[i],inner,center});
            roads.Add(new[]{starts[i],center+(starts[i]-center)*.72f,center+(starts[(i+1)%starts.Length]-center)*.72f,starts[(i+1)%starts.Length]});
        }
        var ores=starts.Select(p=>p+(center-p).Normalized()*9).ToList();
        ores.AddRange(starts.Select(p=>p+(center-p).Normalized()*25));
        ores.AddRange(starts.Select(p=>center+(p-center).Normalized()*9));
        var water=new HashSet<Vector2I>();var rocks=new HashSet<Vector2I>();
        var wet=new List<Vector2I>();var plateaus=new List<Plateau>();var ramps=new List<Vector2I>();
        var objects=new List<LandscapeObject>();var highlands=new Dictionary<Vector2I,int>();
        float RoadDistance(Vector2 p)
        {
            float result=float.MaxValue;
            foreach(var road in roads)for(int i=1;i<road.Length;i++)result=MathF.Min(result,SegmentDistance(p,road[i-1],road[i]));
            return result;
        }
        bool Reserved(Vector2 p,float margin=0)=>starts.Any(s=>s.DistanceSquaredTo(p)<MathF.Pow(19+margin,2))||
            ores.Any(o=>o.DistanceSquaredTo(p)<MathF.Pow(7+margin,2))||center.DistanceSquaredTo(p)<MathF.Pow(12+margin,2)||RoadDistance(p)<6+margin;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            var p=new Vector2(x,y);float nx=(x-center.X)/(w*.5f),ny=(y-center.Y)/(h*.5f);
            // Each entry has its own geography, not merely a different palette or random seed.
            float wave=.035f*MathF.Sin(nx*19+brief.Seed)+.024f*MathF.Cos(ny*23-brief.Seed);
            float radius=MathF.Sqrt(nx*nx+ny*ny);
            bool lake=brief.Geography switch
            {
                0=>Ellipse(nx,ny,-.1f,-.55f,.60f,.25f,wave)||Ellipse(nx,ny,.15f,.54f,.60f,.25f,wave),
                1=>ny<-.3f+.17f*MathF.Sin(nx*5)+wave,
                2=>Ellipse(nx,ny,-.15f,-.46f,.48f,.24f,wave)||Ellipse(nx,ny,.15f,.47f,.48f,.25f,wave),
                3=>ny<-.56f+wave||MathF.Abs(nx-.26f*MathF.Sin(ny*5))<.15f+wave,
                4=>radius>.3f+wave&&radius<.62f+wave,
                5=>Ellipse(nx,ny,0,0,.53f,.53f,wave),
                6=>Ellipse(nx,ny,-.36f,.35f,.24f,.28f,wave)||Ellipse(nx,ny,.36f,-.35f,.24f,.28f,wave),
                7=>MathF.Abs(ny+.15f*MathF.Sin(nx*6))<.19f+wave||MathF.Abs(nx)<.18f+wave,
                8=>MathF.Abs(nx)<.32f+wave||MathF.Abs(ny)<.19f+wave||radius>.92f,
                9=>Ellipse(nx,ny,0,.36f,.37f,.33f,wave),
                10=>radius>.92f||MathF.Abs(MathF.Sin(MathF.Atan2(ny,nx)*2.5f))*radius<.065f&&radius>.25f,
                11=>Ellipse(nx,ny,0,-.46f,.43f,.24f,wave)||Ellipse(nx,ny,0,.46f,.43f,.24f,wave)||MathF.Abs(nx)<.09f&&MathF.Abs(ny)<.45f,
                12=>radius>.85f+wave||radius<.43f+wave,
                13=>Ellipse(nx,ny,-.27f,-.24f,.3f,.4f,wave)||Ellipse(nx,ny,.38f,.35f,.3f,.25f,wave),
                14=>MathF.Abs(ny-.25f*MathF.Sin(nx*7))<.2f+wave||Ellipse(nx,ny,.45f,-.45f,.26f,.23f,wave),
                15=>ny>.35f+.19f*MathF.Cos(nx*6)+wave||nx>.8f+wave,
                16=>ny<-.66f+wave||MathF.Abs(nx-.35f*MathF.Sin(ny*5))<.14f&&ny<.5f,
                17=>Ellipse(nx,ny,0,0,.4f,.64f,wave),
                18=>radius>.86f+wave||Ellipse(nx,ny,0,.1f,.34f,.36f,wave),
                19=>Ellipse(nx,ny,-.32f,-.35f,.28f,.35f,wave)||Ellipse(nx,ny,.37f,.27f,.34f,.27f,wave)||MathF.Abs(ny-nx*.45f)<.08f,
                20=>Ellipse(nx,ny,-.08f,-.48f,.5f,.21f,wave)||Ellipse(nx,ny,.12f,.53f,.54f,.24f,wave),
                21=>Ellipse(nx,ny,0,-.53f,.71f,.19f,wave)||Ellipse(nx,ny,0,.53f,.71f,.19f,wave),
                22=>ny<-.28f+.1f*MathF.Cos(nx*8)+wave,
                23=>Ellipse(nx,ny,-.12f,.5f,.72f,.25f,wave)||Ellipse(nx,ny,.3f,-.55f,.4f,.19f,wave),
                24=>MathF.Abs(ny)>.62f+wave&&MathF.Abs(nx)<.62f+wave,
                25=>ny<-.2f+.23f*MathF.Sin(nx*4)+wave||nx>.86f+wave,
                26=>MathF.Abs(nx+.12f*MathF.Sin(ny*7))<.28f+wave,
                27=>Ellipse(nx,ny,0,-.52f,.63f,.26f,wave)||Ellipse(nx,ny,.12f,.63f,.45f,.18f,wave),
                28=>MathF.Abs(ny-.44f*MathF.Cos(nx*4))<.16f+wave,
                29=>radius>.84f+wave||radius<.43f+wave,
                30=>Ellipse(nx,ny,0,.53f,.72f,.24f,wave),
                31=>ny<-.61f+wave||MathF.Abs(nx-.31f*MathF.Sin(ny*4))<.16f+wave,
                32=>Ellipse(nx,ny,-.04f,-.48f,.64f,.22f,wave)||Ellipse(nx,ny,.04f,.48f,.64f,.22f,wave),
                _=>throw new ArgumentOutOfRangeException(nameof(brief.Geography))
            };
            if(lake&&!Reserved(p))water.Add(new(x,y));
            else if(brief.Style==TerrainStyle.Marsh&&!Reserved(p)&&MathF.Sin(nx*11)*MathF.Cos(ny*13)>.55f)wet.Add(new(x,y));
        }
        // Organic contours are encoded as height runs, shared by the simulation and renderer.
        for(int y=16;y<h-24;y+=24)for(int x=16;x<w-24;x+=26)
        {
            bool ridgeMap=brief.Geography is 21 or 24 or 27 or 30 or 32;
            if(ridgeMap)
            {
                float band=MathF.Abs((y-center.Y)/(h*.5f));
                if(band<.18f||band>.55f)continue;
            }
            else if(Hash(x,y,brief.Seed)%5>2)continue;
            int size=12+Hash(x,y,7)%10;
            var mound=new Dictionary<Vector2I,int>();
            for(int dy=0;dy<size;dy++)for(int dx=0;dx<size;dx++)
            {
                float u=(dx-size*.5f)/(size*.5f),v=(dy-size*.5f)/(size*.5f);
                float radius=u*u+v*v;
                if(radius> .86f+.12f*MathF.Sin(dx*.8f+dy*.4f))continue;
                var cell=new Vector2I(x+dx,y+dy);
                if(water.Contains(cell)||Reserved(cell,2))continue;
                mound[cell]=brief.Style==TerrainStyle.Snow&&radius<.1f?3:brief.Style is TerrainStyle.Snow or TerrainStyle.Highland&&radius<.36f?2:1;
            }
            if(mound.Count<30)continue;
            foreach(var pair in mound)highlands[pair.Key]=pair.Value;
        }
        var pedestrianCells=new HashSet<Vector2I>();
        // District blocks follow an explicit street grid. Buildings and trees share their logical footprint with rendering.
        for(int y=9;y<h-9;y+=3)for(int x=9;x<w-9;x+=3)
        {
            int hash=Hash(x,y,brief.Seed);var p=new Vector2(x,y);
            if(Reserved(p,3)||water.Contains(new(x,y)))continue;
            float district=MathF.Sin(x*.043f+brief.Seed)*MathF.Cos(y*.061f);
            bool city=district>.05f&&hash%24<Math.Max(8,brief.CityDensity)&&x%30<23&&y%30<23;
            bool forest=!city&&district<.25f&&hash%20<Math.Max(3,brief.ForestDensity);
            if(!city&&!forest)continue;
            var kind=forest?(brief.Style==TerrainStyle.Snow||brief.Style==TerrainStyle.Highland?LandscapeObjectKind.Pine:LandscapeObjectKind.Broadleaf):
                DistrictBuildingKind(x,y,brief,hash);
            var footprint=forest?new Vector2I(1,1):new Vector2I(2+hash%2,2+(hash/3)%2);
            var occupied=Enumerable.Range(x,footprint.X).SelectMany(cx=>Enumerable.Range(y,footprint.Y).Select(cy=>new Vector2I(cx,cy))).ToArray();
            if(occupied.Any(c=>rocks.Contains(c)||water.Contains(c)||Reserved(c,2)||new[]{Vector2I.Zero,Vector2I.Left,Vector2I.Right,Vector2I.Up,Vector2I.Down}.Any(d=>highlands.ContainsKey(c+d))))continue;
            if(layoutRevision>=2)
            {
                if(occupied.Any(pedestrianCells.Contains))continue;
                if(!forest)
                {
                    var ring=BuildingPerimeter(new(x,y),footprint).ToArray();
                    // A reserved ring can be shared by neighbours, but never occupied by
                    // later buildings or trees. Water and steps cannot masquerade as alleys.
                    if(ring.Any(c=>rocks.Contains(c)||water.Contains(c)||highlands.ContainsKey(c)))continue;
                    pedestrianCells.UnionWith(ring);
                }
            }
            rocks.UnionWith(occupied);
            objects.Add(new(kind,p,footprint,forest?3+hash%3:4+hash%10,hash%8));
        }
        if(layoutRevision>=3&&brief.Style!=TerrainStyle.Oil)
        {
            // A few discoverable offices sit beside the open road, not across it. The old
            // scenery exclusion is intentionally unchanged for forests and whole city blocks.
            var strongpoints=new List<Vector2>();
            for(int slot=0;slot<3;slot++)foreach(var spawn in starts)
            {
                var forward=(center-spawn).Normalized();var side=new Vector2(-forward.Y,forward.X)*(slot==1?-1:1);
                var aim=spawn.Lerp(center,new[]{.36f,.56f,.76f}[slot])+side*4.5f;
                var footprint=slot==0?new Vector2I(2,2):slot==1?new Vector2I(3,2):new Vector2I(3,3);
                var candidates=from x in Enumerable.Range(Math.Max(2,(int)aim.X-12),25)
                               from y in Enumerable.Range(Math.Max(2,(int)aim.Y-12),25)
                               let origin=new Vector2I(x,y) let middle=(Vector2)origin+((Vector2)footprint-Vector2.One)*.5f
                               where x+footprint.X<w-2&&y+footprint.Y<h-2&&
                                   SegmentDistance(middle,spawn,center)>=3.5f&&SegmentDistance(middle,spawn,center)<=5.5f&&
                                   (middle-spawn).Dot(side)>0&&strongpoints.All(p=>p.DistanceSquaredTo(middle)>=81)
                               orderby middle.DistanceSquaredTo(aim),y,x select origin;
                foreach(var origin in candidates)
                {
                    var occupied=Enumerable.Range(0,footprint.X).SelectMany(dx=>Enumerable.Range(0,footprint.Y).Select(dy=>origin+new Vector2I(dx,dy))).ToArray();
                    var ring=BuildingPerimeter(origin,footprint).ToArray();
                    if(occupied.Any(c=>rocks.Contains(c)||water.Contains(c)||pedestrianCells.Contains(c)||RoadDistance(c)<3||
                        starts.Any(p=>p.DistanceSquaredTo(c)<441)||ores.Any(p=>p.DistanceSquaredTo(c)<81)||center.DistanceSquaredTo(c)<196)||
                        occupied.Concat(ring).Any(c=>highlands.ContainsKey(c))||ring.Any(c=>rocks.Contains(c)||water.Contains(c)))continue;
                    rocks.UnionWith(occupied);pedestrianCells.UnionWith(ring);
                    objects.Add(new(slot==2?LandscapeObjectKind.Tower:LandscapeObjectKind.Apartment,origin,footprint,slot==2?12:6,slot==2?3:slot));
                    strongpoints.Add((Vector2)origin+((Vector2)footprint-Vector2.One)*.5f);break;
                }
            }
        }
        // Only mainland-accessible elevation becomes a playable hill. Offshore islands remain low land.
        var reachable=new HashSet<Vector2I>();var frontier=new Queue<Vector2I>();
        var firstCell=Simulation.Cell(starts[0]);reachable.Add(firstCell);frontier.Enqueue(firstCell);
        var directions=new[]{Vector2I.Left,Vector2I.Right,Vector2I.Up,Vector2I.Down};
        while(frontier.TryDequeue(out var cell))foreach(var direction in directions)
        {
            var next=cell+direction;
            if(next.X<0||next.Y<0||next.X>=w||next.Y>=h||water.Contains(next)||rocks.Contains(next)||
                Math.Abs(highlands.GetValueOrDefault(cell)-highlands.GetValueOrDefault(next))>1||!reachable.Add(next))continue;
            frontier.Enqueue(next);
        }
        if(layoutRevision>=2)
        {
            // A clear ring on an island or inside a sealed block is not an entrance.
            // Remove inaccessible plots after final decoration. Removal only opens terrain,
            // so every retained ring stays connected to the public starting-road network.
            foreach(var item in objects.Where(o=>o.Kind>=LandscapeObjectKind.Apartment&&
                BuildingPerimeter(Simulation.Cell(o.Position),o.Footprint).Any(c=>!reachable.Contains(c))).ToArray())
            {
                objects.Remove(item);
                var origin=Simulation.Cell(item.Position);
                for(int dx=0;dx<item.Footprint.X;dx++)for(int dy=0;dy<item.Footprint.Y;dy++)
                    rocks.Remove(origin+new Vector2I(dx,dy));
            }
        }
        foreach(var cell in highlands.Keys.Where(c=>!reachable.Contains(c)).ToArray())highlands.Remove(cell);
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            if(!highlands.TryGetValue(new(x,y),out int level))continue;
            int first=x;while(x+1<w&&highlands.GetValueOrDefault(new(x+1,y))==level)x++;
            plateaus.Add(new(first,y,x-first+1,1,level));
        }
        foreach(var pair in highlands)
            if(new[]{Vector2I.Left,Vector2I.Right,Vector2I.Up,Vector2I.Down}.Any(d=>highlands.GetValueOrDefault(pair.Key+d)!=pair.Value))ramps.Add(pair.Key);
        string a=brief.Style switch{TerrainStyle.Snow=>"bacbd2",TerrainStyle.Desert=>"ad8c59",TerrainStyle.Volcanic=>"45424b",TerrainStyle.Oil=>"566367",TerrainStyle.Marsh=>"55785b",_=>"70846a"};
        return new(brief.Name,brief.Description,rocks.ToArray(),ores.ToArray(),a,a,water.ToArray(),w,h,starts[0],starts[1],center,brief.Style,
            plateaus.ToArray(),ramps.ToArray(),wet.ToArray(),starts,objects.ToArray(),roads.ToArray(),layoutRevision,brief.Players);
    }
    // Adjacent plots share a district purpose instead of independently mixing
    // storage tanks, homes and towers. This changes scenery identities only: the
    // same footprints and reserved pedestrian rings continue to own collision.
    // Current unreleased maps evolve directly; no additional legacy rule branch.
    private static LandscapeObjectKind DistrictBuildingKind(int x,int y,AtlasBrief brief,int plotHash)
    {
        if(brief.Style==TerrainStyle.Oil)return LandscapeObjectKind.TankFarm;
        int district=Hash(x/24,y/24,brief.Seed+71)%8;
        int role=plotHash%10;
        return district switch
        {
            0 or 1=>role<7?LandscapeObjectKind.Warehouse:LandscapeObjectKind.TankFarm,
            2=>role<3?LandscapeObjectKind.Observatory:LandscapeObjectKind.Apartment,
            3 or 4=>role<5?LandscapeObjectKind.Tower:LandscapeObjectKind.Apartment,
            _=>role<2?LandscapeObjectKind.Tower:LandscapeObjectKind.Apartment
        };
    }

    /// <summary>Integer ground cells surrounding a footprint, including corners; no world mutation.</summary>
    internal static IEnumerable<Vector2I> BuildingPerimeter(Vector2I origin,Vector2I footprint)
    {
        for(int dy=-1;dy<=footprint.Y;dy++)for(int dx=-1;dx<=footprint.X;dx++)
            if(dx==-1||dy==-1||dx==footprint.X||dy==footprint.Y)yield return origin+new Vector2I(dx,dy);
    }
    private static bool Ellipse(float x,float y,float cx,float cy,float rx,float ry,float noise)
        =>MathF.Pow((x-cx)/rx,2)+MathF.Pow((y-cy)/ry,2)<1+noise*3;
    private static int Hash(int x,int y,int seed)=>unchecked((int)((uint)(x*73856093^y*19349663^seed*83492791)&0x7fffffff));
    private static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b)
    {var d=b-a;return p.DistanceTo(a+d*Math.Clamp((p-a).Dot(d)/MathF.Max(.001f,d.LengthSquared()),0,1));}
}
