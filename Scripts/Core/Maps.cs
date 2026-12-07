// Maps.cs — 定义地图目录、地形风格和基础几何，保留历史地图索引。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：WetPool、Without、Ring。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// A visual style per battlefield. GroundA/GroundB are the base and macro-variation colours; the
// style picks the shoreline band and keeps maps from all rendering with the same ground.
public enum TerrainStyle { Ashen, Basin, Coast, Snow, Desert, Oil, Volcanic, Highland, Marsh }
// Authored elevation: a rectangular plateau of walkable high ground, and ramp cells that connect one
// level to the next. Terrain height is walkable terrain, not an obstacle: rocks stay impassable and a
// level step anywhere else is refused unless a ramp cell joins the two heights.
public sealed record Plateau(int X,int Y,int Width,int Height,int Level);
/// <summary>地图作者指定的直线桥，端点是在岸上的地图格，中间各格属于桥面。</summary>
public sealed record MapBridgeSpan(Vector2I EndA, Vector2I EndB)
{
    public const int MaximumDeckLength = 32;
    public const int MaximumCount = 64;

    public bool IsStraightSpan()
    {
        int dx = Math.Abs(EndB.X - EndA.X), dy = Math.Abs(EndB.Y - EndA.Y);
        return (dx == 0 || dy == 0) && dx + dy is >= 2 and <= MaximumDeckLength + 1;
    }

    /// <summary>仅用于已通过地图边界和直线跨度校验的桥。两个岸格均不在桥面内。</summary>
    public IEnumerable<Vector2I> Deck()
    {
        var step = new Vector2I(Math.Sign(EndB.X - EndA.X), Math.Sign(EndB.Y - EndA.Y));
        for (var cell = EndA + step; cell != EndB; cell += step)
            yield return cell;
    }
}
/// <summary>战场尺寸、起点、矿点和地形等设计数据。</summary>
public sealed record MapDefinition(string Name,string Description,Vector2I[] Rocks,Vector2[] Ore,string GroundA,string GroundB,Vector2I[]? Water=null,int Width=24,int Height=20,Vector2? PlayerStart=null,Vector2? EnemyStart=null,Vector2? Relay=null,TerrainStyle Style=TerrainStyle.Ashen,
    Plateau[]? Plateaus=null,Vector2I[]? Ramps=null,Vector2I[]? Wetlands=null,Vector2[]? Spawns=null,LandscapeObject[]? Landscape=null,Vector2[][]? Roads=null,int LayoutRevision=0,int Players=2,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] MapBridgeSpan[]? AuthoredBridges=null);
/// <summary>定义地图目录、地形风格和基础几何，保留历史地图索引。</summary>
public static class Maps
{
    public const int LegacyCount=3;
    public const int DefaultIndex=46;
    // The featured battlefields, in picker order: the ten hand-authored maps of HandmadeMaps, duels first, then
    // four seats, then six. Between them they cover a river valley, city ruins, a snow pass, a caldera, desert,
    // islands, a strait, marsh, an industrial yard and a continent. Every other atlas map stays playable under
    // "Show all battlefields"; indices never move, so saves, replays and missions keep resolving. Presentation and
    // lobby order only: no rule reads this list.
    public static readonly int[] Featured={46,47,52,50,48,49,51,53,54,55};
    private static readonly MapDefinition[] Legacy={
        new("Ashen Crossing","Open center, broken walls and flanking ore fields.",
            Enumerable.Range(2,5).Select(y=>new Vector2I(11,y)).Concat(Enumerable.Range(13,5).Select(y=>new Vector2I(12,y))).ToArray(),
            new[]{new Vector2(2,3),new Vector2(21,17),new Vector2(8,17),new Vector2(15,3)},"263d40","293f41"),
        new("Split Basin","Parallel ridges divide the center from northern and southern expansions.",
            new[]{7,12}.SelectMany(y=>Enumerable.Range(5,14).Where(x=>x<10||x>13).Select(x=>new Vector2I(x,y))).ToArray(),
            new[]{new Vector2(3,4),new Vector2(20,16),new Vector2(7,15),new Vector2(16,4)},"3d3c34","424135"),
        new("Tidal Reach","A northern sea lane overlooks coastal bases. Build shipyards on the shoreline.",
            new[]{new Vector2I(11,10),new Vector2I(11,11),new Vector2I(12,15)},
            new[]{new Vector2(3,6),new Vector2(20,16),new Vector2(7,15),new Vector2(16,6)},"263d40","293f41",
            Enumerable.Range(0,24).SelectMany(x=>Enumerable.Range(0,5).Select(y=>new Vector2I(x,y))).ToArray())
    };
    // Authoring helpers. Every appended map is mirrored left to right, so both sides always get the
    // same ground, cover and deposits by construction rather than by hand-checking coordinates.
    private static Vector2I[] Row(int y,int x0,int x1)=>Enumerable.Range(x0,x1-x0+1).Select(x=>new Vector2I(x,y)).ToArray();
    private static Vector2I[] Col(int x,int y0,int y1)=>Enumerable.Range(y0,y1-y0+1).Select(y=>new Vector2I(x,y)).ToArray();
    private static Vector2I[] Box(int x0,int y0,int x1,int y1)=>Enumerable.Range(y0,y1-y0+1).SelectMany(y=>Enumerable.Range(x0,x1-x0+1).Select(x=>new Vector2I(x,y))).ToArray();
    // Authored wetland pools have an irregular shoreline but deterministic, mirrored cell membership.
    // The small contour variation never creates water or changes movement rules.
    private static Vector2I[] WetPool(int cx,int cy,int rx,int ry)
    {
        var cells=new List<Vector2I>();
        for(int y=cy-ry-1;y<=cy+ry+1;y++)
        for(int x=cx-rx-1;x<=cx+rx+1;x++)
        {
            float dx=(x-cx)/(float)rx,dy=(y-cy)/(float)ry;
            float contour=.10f*MathF.Sin(x*1.7f+y*.6f)+.07f*MathF.Sin(y*2.3f-x*.4f);
            if(dx*dx+dy*dy<1+contour)cells.Add(new Vector2I(x,y));
        }
        return cells.ToArray();
    }
    private static Vector2I[] Merge(params Vector2I[][] sets)=>sets.SelectMany(s=>s).Distinct().ToArray();
    private static Vector2I[] Without(Vector2I[] cells,params Vector2I[][] removed)
    {
        var drop=removed.SelectMany(r=>r).ToHashSet();
        return cells.Where(c=>!drop.Contains(c)).ToArray();
    }
    private static Vector2I[] MirrorX(IEnumerable<Vector2I> cells,int width)=>cells.SelectMany(c=>new[]{c,new Vector2I(width-1-c.X,c.Y)}).Distinct().ToArray();
    private static Vector2[] MirrorXOre(IEnumerable<Vector2> ore,int width)=>ore.SelectMany(o=>new[]{o,new Vector2(width-1-o.X,o.Y)}).ToArray();
    // Authored elevation mirrors like everything else, so both sides get the same high ground by
    // construction: a plateau's mirrored left edge is width - x - width, and a ramp's is width - 1 - x.
    private static Plateau[] MirrorPlateaus(IEnumerable<Plateau> plateaus,int width)
        =>plateaus.SelectMany(p=>new[]{p,new Plateau(width-p.X-p.Width,p.Y,p.Width,p.Height,p.Level)}).ToArray();
    private static Vector2I[] MirrorXRamps(IEnumerable<Vector2I> ramps,int width)
        =>ramps.SelectMany(r=>new[]{r,new Vector2I(width-1-r.X,r.Y)}).Distinct().ToArray();
    // Annulus of cells around the exact map centre. Coordinates are doubled so the band stays exactly
    // left-right symmetric about the half-tile centre of an even-sized map.
    private static Vector2I[] Ring(int width,int height,int inner,int outer)
    {
        var cells=new List<Vector2I>();
        for(int y=0;y<height;y++)
        for(int x=0;x<width;x++)
        {
            int dx=2*x-(width-1),dy=2*y-(height-1),d=dx*dx+dy*dy;
            if(d>inner*inner*4&&d<=outer*outer*4)cells.Add(new Vector2I(x,y));
        }
        return cells.ToArray();
    }
    // Coordinates and IDs of the original maps remain available for version 1/2 saves.
    public static MapDefinition Get(int index,bool expanded,int atlasLayoutRevision=3)
    {
        if(atlasLayoutRevision is not (1 or 2 or 3))throw new ArgumentOutOfRangeException(nameof(atlasLayoutRevision));
        if(!expanded)return Legacy[index];
        if(WorldAtlas.Contains(index)&&atlasLayoutRevision<3)
            return (atlasLayoutRevision==1?ArchivedAtlas:PedestrianAtlas).Value[index-WorldAtlas.FirstIndex];
        return All[index];
    }
    // Construct historical decoration only when restoring an old world. Never migrate its collision grid.
    private static readonly Lazy<MapDefinition[]> ArchivedAtlas=new(()=>WorldAtlas.Build(1));
    private static readonly Lazy<MapDefinition[]> PedestrianAtlas=new(()=>WorldAtlas.Build(2));
    // Display helpers: the recorded Name stays English because replay filenames, benchmark reports and the
    // world hash are derived from it, so translation happens only where a person reads it.
    public static string DisplayName(int index)=>GameText.T(All[index].Name);
    public static string DisplayDescription(int index)=>GameText.T(All[index].Description);
    private static readonly MapDefinition[] Archived={
        new("Ashen Crossing","48 x 36 / Wide flanks, central relay and distant command sectors.",
            Enumerable.Range(5,8).Select(y=>new Vector2I(22,y)).Concat(Enumerable.Range(23,8).Select(y=>new Vector2I(25,y))).ToArray(),
            new[]{new Vector2(7,12),new Vector2(40,24),new Vector2(20,22),new Vector2(27,14)},"2b3a3d","33454a",
            Width:48,Height:36,PlayerStart:new(7,18),EnemyStart:new(40,18),Relay:new(23.5f,18),Style:TerrainStyle.Ashen),
        new("Split Basin","48 x 36 / Broad basin, three approach lanes and sheltered home sectors.",
            new[]{11,25}.SelectMany(y=>Enumerable.Range(15,18).Where(x=>x<21||x>26).Select(x=>new Vector2I(x,y))).ToArray(),
            new[]{new Vector2(7,12),new Vector2(40,24),new Vector2(20,22),new Vector2(27,14)},"3b3a32","46443a",
            Width:48,Height:36,PlayerStart:new(7,18),EnemyStart:new(40,18),Relay:new(23.5f,18),Style:TerrainStyle.Basin),
        new("Tidal Reach","48 x 36 / Distant coastal bases, open sea lane and inland flanking routes.",
            new[]{new Vector2I(23,21),new Vector2I(24,21),new Vector2I(23,27),new Vector2I(24,27)},
            new[]{new Vector2(7,21),new Vector2(40,21),new Vector2(20,19),new Vector2(27,19)},"24404a","1d4a52",
            Enumerable.Range(0,48).SelectMany(x=>Enumerable.Range(0,10).Select(y=>new Vector2I(x,y))).ToArray(),
            48,36,new(7,15),new(40,15),new(23.5f,15),TerrainStyle.Coast),
        new("Frontier Expanse","96 x 72 / Vast land theater; distant bases, broad flanks and a contested central resource zone.",
            Enumerable.Range(14,15).Select(y=>new Vector2I(40,y)).Concat(Enumerable.Range(44,15).Select(y=>new Vector2I(55,y))).ToArray(),
            new[]{new Vector2(10,30),new Vector2(85,42),new Vector2(44,40),new Vector2(51,32)},"33403c","3d4a42",
            Width:96,Height:72,PlayerStart:new(10,36),EnemyStart:new(85,36),Relay:new(47.5f,36),Style:TerrainStyle.Ashen),
        new("Iron Corridor","80 x 60 / Large armored battlefield; parallel ridges, open passes and sheltered flanking lanes.",
            new[]{20,40}.SelectMany(y=>Enumerable.Range(24,32).Where(x=>x<34||x>45).Select(x=>new Vector2I(x,y))).ToArray(),
            new[]{new Vector2(9,24),new Vector2(70,36),new Vector2(36,34),new Vector2(43,26)},"4a4238","554b3d",
            Width:80,Height:60,PlayerStart:new(9,30),EnemyStart:new(70,30),Relay:new(39.5f,30),Style:TerrainStyle.Basin),
        new("Tempest Coast","96 x 72 / Wide ocean front, distant coastal bases and a deep inland route for ground armies.",
            new[]{new Vector2I(47,36),new Vector2I(48,36),new Vector2I(47,46),new Vector2I(48,46)},
            new[]{new Vector2(10,32),new Vector2(85,32),new Vector2(44,30),new Vector2(51,22)},"1f3b45","274b52",
            Enumerable.Range(0,96).SelectMany(x=>Enumerable.Range(0,20).Select(y=>new Vector2I(x,y))).ToArray(),
            96,72,new(10,26),new(85,26),new(47.5f,26),TerrainStyle.Coast),
        new("Glacier Strait","96 x 72 / Frozen strait splits the theater; northern and southern land bridges cross to a contested island.",
            MirrorX(Merge(Col(22,20,28),Row(50,26,30)),96),
            MirrorXOre(new[]{new Vector2(10,24),new Vector2(45,18),new Vector2(10,46)},96),"b6c4cf","dae6ee",
            Without(Box(34,14,61,57),Box(44,14,51,22)),
            96,72,new(10,28),new(85,28),new(47.5f,18),TerrainStyle.Snow),
        new("Canyon Pass","80 x 60 / Desert ridgelines with three crossings; the central deposits sit in the exposed corridor.",
            MirrorX(Merge(
                Without(Row(20,8,71),Box(18,20,22,20),Box(38,20,41,20),Box(57,20,61,20)),
                Without(Row(40,8,71),Box(18,40,22,40),Box(38,40,41,40),Box(57,40,61,40)),
                Box(26,34,27,35)),80),
            MirrorXOre(new[]{new Vector2(12,30),new Vector2(38,30),new Vector2(20,14)},80),"cfa870","dcc08c",
            Width:80,Height:60,PlayerStart:new(7,30),EnemyStart:new(72,30),Relay:new(39.5f,30),Style:TerrainStyle.Desert),
        new("Bitumen Flats","80 x 60 / Open bitumen plain with eight deposits and scattered pump clusters that reward expansion.",
            MirrorX(Merge(Box(20,16,21,17),Box(30,44,31,45),Box(12,38,13,39),Box(36,24,37,25)),80),
            MirrorXOre(new[]{new Vector2(10,30),new Vector2(36,30),new Vector2(22,20),new Vector2(22,40)},80),"3a352c","2a251e",
            Width:80,Height:60,PlayerStart:new(8,30),EnemyStart:new(71,30),Relay:new(39.5f,30),Style:TerrainStyle.Oil),
        new("Ashfall Atoll","96 x 72 / Volcanic crater island inside a landlocked sea; one northern causeway and offshore deposits.",
            MirrorX(Without(Ring(96,72,2,6),Box(44,25,51,46)),96),
            MirrorXOre(new[]{new Vector2(12,36),new Vector2(45,33),new Vector2(30,20)},96),"2b2530","3a2d28",
            Without(Ring(96,72,10,22),Box(46,0,49,26)),
            96,72,new(10,36),new(85,36),new(47.5f,35.5f),TerrainStyle.Volcanic),
        new("Mesa Shelf","80 x 60 / A mesa commands each flank and overlooks the middle; the ramps are the only way up.",
            MirrorX(Merge(Box(14,12,16,13),Box(24,44,26,45),Box(30,22,31,24),Box(12,36,13,38),Box(33,50,34,52)),80),
            // The simulation uses exactly four deposits: the first two are each team's own (beside its start,
            // so the opening harvester sees its own ore) and the second pair sits inside the relay's forward
            // construction radius, which is what capturing the middle unlocks.
            MirrorXOre(new[]{new Vector2(6,30),new Vector2(36,28)},80),
            "4a4436","564e3e",
            Width:80,Height:60,PlayerStart:new(8,30),EnemyStart:new(71,30),Relay:new(39.5f,30),Style:TerrainStyle.Highland,
            // A level-2 mesa at x16..27 y20..27 with two staircases: a ramp cell at level 1 then one at level
            // 2 joins the plain to the top from either side, and the mirror gives the other side the same.
            // A ramp cell is only *flagged* as a ramp, so its level has to come from the elevation data as
            // well - a flagged flat cell joins nothing, which the authoring checks reject.
            Plateaus:MirrorPlateaus(new[]
            {
                new Plateau(16,20,12,8,2),
                new Plateau(14,24,1,1,1),new Plateau(15,24,1,1,2),
                new Plateau(28,24,1,1,2),new Plateau(29,24,1,1,1),
            },80),
            Ramps:MirrorXRamps(new[]{new Vector2I(14,24),new Vector2I(15,24),new Vector2I(28,24),new Vector2I(29,24)},80)),
        new("Mire Delta","Marshland with dry raised routes, shallow peat flats and exposed central ore.",
            MirrorX(Merge(Box(24,14,25,19),Box(27,39,28,44),Box(34,25,35,27)),80),
            MirrorXOre(new[]{new Vector2(9,27),new Vector2(36,29),new Vector2(21,46)},80),
            "40594c","536c55",Width:80,Height:60,PlayerStart:new(8,30),EnemyStart:new(71,30),
            Relay:new(39.5f,30),Style:TerrainStyle.Marsh,
            Plateaus:MirrorPlateaus(new[]{new Plateau(19,27,8,6,1),new Plateau(18,30,1,1,1)},80),
            Ramps:MirrorXRamps(new[]{new Vector2I(18,30)},80),
            Wetlands:Without(
                MirrorX(Merge(WetPool(23,13,10,7),WetPool(32,19,6,7),WetPool(21,46,10,8),WetPool(33,42,6,7)),80),
                MirrorX(Merge(Box(24,14,25,19),Box(27,39,28,44),Box(34,25,35,27)),80))),
        new("Frost Summit","Snowbound highland with a climbable ridge, exposed ore, and two mirrored mountain approaches.",
            MirrorX(Merge(Box(19,10,21,12),Box(27,11,29,14),Box(30,36,32,39),Box(22,46,24,49)),80),
            MirrorXOre(new[]{new Vector2(6,30),new Vector2(36,30),new Vector2(25,17)},80),
            "b6c4cf","dae6ee",Width:80,Height:60,PlayerStart:new(8,30),EnemyStart:new(71,30),
            Relay:new(39.5f,30),Style:TerrainStyle.Snow,
            Plateaus:MirrorPlateaus(new[]{new Plateau(18,22,12,12,2),new Plateau(16,27,1,1,1),new Plateau(17,27,1,1,2),new Plateau(30,27,1,1,2),new Plateau(31,27,1,1,1)},80),
            Ramps:MirrorXRamps(new[]{new Vector2I(16,27),new Vector2I(17,27),new Vector2I(30,27),new Vector2I(31,27)},80))
    };
    public static readonly MapDefinition[] All=Archived.Concat(WorldAtlas.Build(3)).ToArray();
}
