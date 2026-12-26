// HandmadeMaps.cs — 十张手工布局的战场：每张图由明确的河道、渡口、台地与坡道、山脊、街区和矿点坐标构成，不使用地理公式加随机种子。
// 学习顺序：Scripts/Core/Maps.cs → Scripts/Core/WorldAtlas.cs（Briefs 与 Build 的分派）→ Scripts/Core/Maps/MapCanvas.cs → 当前文件。
// 使用方式：WorldAtlas.Build 对 Geography >= FirstGeography 的简介调用 Build；地图在图集末尾追加，既有编号不变。改一张图只需改它自己的方法，再跑 --world-atlas-audit 与 --handmade-map-audit。
// 阅读入口：Briefs、Build，以及每张图的同名方法。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md、docs/development/WORLD_ATLAS.md。

using Godot;
using System;
using static SignalFront.MapShape;
namespace SignalFront;

// Design rules shared by the ten maps:
// - Every start gets a home field within ten cells (standard grade), a sheltered natural expansion (poor) and a
//   forward field nearer the relay than any base (rich); the richer the field, the more exposed it is.
// - Three ground routes join any two neighbours, and each route has a chokepoint that is terrain, not decoration:
//   a ramp onto high ground, a ford, a gate through a ridge or one of the simulation's destructible bridges.
// - The simulation builds at most three bridges, so only the two-player maps narrow a channel to bridge width,
//   and never in more than three places; four- and six-player maps cross water on land causeways.
// - A water body lies within reach of at least two starts, so shipyards are always worth building.
// Coordinates are cells. Only the first start's sector is authored; MapCanvas copies it to the others.
internal static class HandmadeMaps
{
    public const int FirstGeography=100;
    public static readonly AtlasBrief[] Briefs={
        new("Willowbend Valley","A grassland river valley: the relay stands on the ford in the middle, with a bridge far to the north and south and a bluff over the middle road.",2,TerrainStyle.Basin,100,0,0,0),
        new("Cinder Boulevard","A ruined harbour city split by a canal. Fight across the grand plaza or over the two avenue bridges, block by block.",2,TerrainStyle.Ashen,101,0,0,0),
        new("Frostgate Pass","A mountain wall divides east from west. Two allies on each side share a frozen lake and three passes, the outer two on high ground.",4,TerrainStyle.Snow,102,0,0,0),
        new("Emberfall Caldera","Four camps ring a caldera. Climb the rim, cross the crater floor and take a causeway to the relay island in the lava lake.",4,TerrainStyle.Volcanic,103,0,0,0),
        new("Sunwell Oasis","Two wadis run between distant desert bases. Fight down the middle through the oasis, or take a flank past its escarpment and cross by a bridge.",2,TerrainStyle.Desert,104,0,0,0),
        new("Tidewrack Archipelago","Home islands, contested islets and a fortified central isle joined by narrow causeways. Whoever holds the sea holds the crossings.",4,TerrainStyle.Coast,105,0,0,0),
        new("Ironjaw Strait","A fortress island stands in the strait. Two bridges are the short way across; lose them and the only road is the mole from the gate far to the north.",2,TerrainStyle.Coast,106,0,0,0),
        new("Reedmere Delta","Four channels cut the marsh into quarters around a lagoon. Fords and levees decide who reaches the island first.",4,TerrainStyle.Marsh,107,0,0,0),
        new("Blackgold Yards","Tank farms, pipe racks and tailings ponds surround a moated refinery. Armour country, with four gates into the complex.",4,TerrainStyle.Oil,108,0,0,0),
        new("Hexfall Continent","Six nations share a round continent: avenues to a central capital, lakes and mountain spurs between neighbours, and ocean all around.",6,TerrainStyle.Highland,109,0,0,0)
    };

    public static MapDefinition Build(AtlasBrief brief,int layoutRevision)
    {
        var canvas=brief.Geography switch
        {
            100=>WillowbendValley(),101=>CinderBoulevard(),102=>FrostgatePass(),103=>EmberfallCaldera(),104=>SunwellOasis(),
            105=>TidewrackArchipelago(),106=>IronjawStrait(),107=>ReedmereDelta(),108=>BlackgoldYards(),109=>HexfallContinent(),
            _=>throw new ArgumentOutOfRangeException(nameof(brief))
        };
        return canvas.Build(brief.Name,brief.Description,layoutRevision);
    }

    // 240 x 180, rotated. The river runs north to south and shoals into a gravel ford around the relay: the
    // middle is the one crossing nobody can cut. Far to the north and south, spits narrow the river to bridge
    // width. A tributary from the mill pond separates the north road from the middle road, the bluff between
    // the middle and south roads overlooks both, and a backwater reaches from each half of the river towards
    // the far base, so either navy can sail to either shore.
    private static MapCanvas WillowbendValley()
    {
        var c=new MapCanvas(240,180,CanvasSymmetry.Rotate2,40,100,TerrainStyle.Basin,1101);
        c.Road(40,100,72,94,98,89.5f,119.5f,89.5f);
        c.Road(40,100,44,60,60,34,93,24,100,24);
        // The bridge draws its own deck between the two dry approaches.
        c.Road(106,24,116,24,150,32,185,55,199,79);
        c.Ore(34,107);c.Ore(34,134);c.Ore(96,68);c.Ore(24,26);
        c.Water(Path(5,100,-3,104,30,122,55,119.5f,89.5f).Roughen(1.2f));
        c.Land(Disc(119.5f,89.5f,13));
        c.Wet(Disc(119.5f,89.5f,17));
        c.Water(Disc(70,62,9).Roughen(1.5f));
        c.Water(Path(4,70,62,92,52,113,44).Roughen(1));
        c.Water(Path(4,118,48,149,47).Roughen(1));
        c.Land(Box(91,22,98,27));c.Land(Box(98,24,100,25));
        c.Land(Box(108,22,117,27));c.Land(Box(106,24,108,25));
        c.Wet(Disc(70,62,13));
        c.Raise(Oval(84,113,14,7).Roughen(1.2f));
        c.Ramp(Disc(69,113,6));c.Ramp(Disc(99,113,6));
        c.Raise(Oval(30,58,9,6).Roughen(1));
        c.Ramp(Disc(30,65,5));
        c.Ridge(Oval(74,42,5,3).Roughen(1));c.Ridge(Oval(104,148,4,6).Roughen(1));c.Ridge(Oval(56,80,3,2));
        c.Wet(Path(8,104,30,122,55).Roughen(1.5f));
        c.District(Box(72,74,96,86),DistrictKind.Homes);
        c.District(Box(62,8,90,20),DistrictKind.Homes);
        c.District(Box(50,142,72,156),DistrictKind.Industry);
        c.Strongpoint(62,100);c.Strongpoint(58,42,3,2);
        c.Forest(Oval(20,66,13,18).Roughen(2),90);
        c.Forest(Oval(84,166,26,9).Roughen(2),85);
        c.Forest(Oval(86,68,9,6),80);
        c.Forest(Oval(52,26,10,7).Roughen(1.5f),85);
        c.Forest(Disc(119.5f,89.5f,16),45);
        c.Forest(Oval(8,124,6,28).Roughen(1.5f),80);
        c.Forest(Oval(108,132,7,11).Roughen(1.5f),75);
        c.Forest(Oval(48,170,12,6),70);
        return c;
    }

    // 240 x 180, mirrored. The sea closes the north; a canal runs from it to the plaza and on to the southern
    // basin. The plaza is the only dry crossing; each avenue crosses the canal where quays narrow it to bridge width.
    private static MapCanvas CinderBoulevard()
    {
        var c=new MapCanvas(240,180,CanvasSymmetry.MirrorX,36,74,TerrainStyle.Ashen,1202);
        c.Road(36,74,70,84,100,89.5f,119.5f,89.5f);
        c.Road(36,74,52,46,100,41,112,39,116,39);
        c.Road(36,74,50,118,80,139,111,141,116,141);
        c.Ore(31,81);c.Ore(24,116);c.Ore(100,102);c.Ore(60,30);
        c.Water(Box(-2,-2,241,18).Roughen(2));
        c.Water(Box(115,16,124,62));
        c.Water(Box(115,117,124,165));
        c.Water(Oval(119.5f,170,44,9).Roughen(1.5f));
        c.Land(Box(115,39,116,43));
        c.Land(Box(115,137,116,141));
        c.Raise(Oval(46,150,15,9).Roughen(1.2f));
        c.Ramp(Disc(46,140,6));c.Ramp(Disc(62,150,6));
        c.District(Box(60,52,110,76),DistrictKind.Towers,5,78);
        c.District(Box(62,98,110,130),DistrictKind.Homes,5,74);
        c.District(Box(74,24,110,34),DistrictKind.Industry,5,80);
        c.District(Box(70,146,108,158),DistrictKind.Industry,5,70);
        c.District(Box(102,66,114,112),DistrictKind.Towers,5,85);
        c.Strongpoint(60,88,3,2);c.Strongpoint(78,48);
        c.Forest(Oval(18,40,11,12).Roughen(1.5f),85);
        c.Forest(Box(84,84,96,95),65);
        c.Forest(Oval(26,160,16,8),80);
        return c;
    }

    // 280 x 210, four seats. A rock wall runs north to south; the outer passes cross it on a plateau reached by
    // one ramp a side, the middle pass is open ground around the relay. Each pair of neighbours shares a lake.
    private static MapCanvas FrostgatePass()
    {
        var c=new MapCanvas(280,210,CanvasSymmetry.Quad,44,50,TerrainStyle.Snow,1303);
        c.Road(44,50,92,40,139.5f,40);
        c.Road(44,50,86,74,112,100,139.5f,104.5f);
        c.Road(44,50,30,80,28,104.5f);
        c.Ore(38,57);c.Ore(26,24);c.Ore(100,88);c.Ore(84,24);
        c.Water(Oval(60,104.5f,15,20).Roughen(1.5f));
        c.Ridge(Box(130,-2,149,211).Roughen(2));
        c.Open(Box(128,34,151,46));
        c.Open(Disc(139.5f,104.5f,15));
        c.Raise(Box(113,26,139.5f,54).Roughen(1.5f));
        c.Ramp(Box(109,34,117,46));
        c.Ridge(Oval(104,66,7,4).Roughen(1));
        c.Ridge(Oval(74,92,5,7).Roughen(1));
        c.Ridge(Oval(18,40,4,7).Roughen(1));c.Ridge(Oval(58,30,5,3).Roughen(1));c.Ridge(Oval(118,12,4,5).Roughen(1));
        c.Raise(Oval(96,72,9,6).Roughen(1));
        c.Ramp(Disc(88,76,5));c.Ramp(Disc(104,70,5));
        c.District(Box(106,80,124,94),DistrictKind.Science);
        c.District(Box(66,46,88,58),DistrictKind.Homes);
        c.District(Box(52,14,70,24),DistrictKind.Industry);
        c.Strongpoint(102,96);c.Strongpoint(100,46,3,2);
        c.Forest(Oval(16,84,10,14).Roughen(1.5f),93);
        c.Forest(Oval(108,14,14,8).Roughen(1.5f),93);
        c.Forest(Oval(86,58,6,4),85);
        c.Forest(Oval(64,76,9,5),80);
        c.Forest(Box(118,60,127,78),75);
        c.Forest(Oval(40,12,14,6).Roughen(1.5f),85);
        c.Forest(Oval(10,30,6,14),80);
        c.Forest(Oval(48,98,4,10),70);
        return c;
    }

    // 280 x 210, four seats. The rim is walkable high ground: up a ramp on the diagonal, along the rim, down a
    // ramp on an axis, then a causeway to the island. The outer corridors pass between the rim and two cold lakes.
    private static MapCanvas EmberfallCaldera()
    {
        var c=new MapCanvas(280,210,CanvasSymmetry.Quad,40,40,TerrainStyle.Volcanic,1404);
        c.Road(40,40,70,50,90,63);
        c.Road(40,40,100,40,139.5f,40);
        c.Road(40,40,48,80,50,104.5f);
        c.Road(139.5f,57,139.5f,104.5f);
        c.Road(81,104.5f,139.5f,104.5f);
        c.Ore(47,35);c.Ore(24,62);c.Ore(106,78);
        c.Water(Oval(139.5f,20,52,11).Roughen(1.5f));
        c.Water(Oval(18,104.5f,10,30).Roughen(1.5f));
        c.Water(Oval(139.5f,104.5f,34,27).Roughen(1));
        c.Land(Disc(139.5f,104.5f,13));
        c.Land(Path(3.4f,139.5f,74,139.5f,95));
        c.Land(Path(3.4f,102,104.5f,130,104.5f));
        c.Raise(Oval(139.5f,104.5f,70,58).Roughen(1.5f));
        c.Flatten(Oval(139.5f,104.5f,58,47).Roughen(1));
        c.Ramp(Disc(90,63,7));
        c.Ramp(Disc(139.5f,57.5f,7));c.Ramp(Disc(81.5f,104.5f,7));
        c.Ridge(Disc(70,28,3.2f));c.Ridge(Disc(28,84,3));c.Ridge(Oval(110,50,4,2.5f));c.Ridge(Disc(118,70,2.6f));c.Ridge(Disc(96,92,2.6f));
        c.Ridge(Oval(60,58,3,2));c.Ridge(Oval(96,26,5,2.5f).Roughen(1));c.Ridge(Oval(36,92,3,5).Roughen(1));c.Ridge(Disc(124,84,2.4f));
        c.Wet(Oval(139.5f,104.5f,40,32));
        c.District(Box(58,12,84,24),DistrictKind.Industry);
        c.District(Box(108,62,128,74),DistrictKind.Science);
        c.District(Box(56,66,68,84),DistrictKind.Homes);
        c.Strongpoint(64,46);c.Strongpoint(118,44,3,2);
        c.Forest(Oval(22,18,14,8).Roughen(1.5f),75);
        c.Forest(Oval(60,96,6,8),70);
        c.Forest(Disc(139.5f,104.5f,13),65);
        return c;
    }

    // 280 x 210, rotated, bases in opposite corners. Two wadis run parallel to the line between the bases, one
    // on each side of it, each starting near one base and ending near the other. Between them is the middle
    // lane through the oasis; outside them are the flank lanes, each with an escarpment. A flank joins the
    // middle around the end of a wadi, or half-way along over a bridge.
    private static MapCanvas SunwellOasis()
    {
        var c=new MapCanvas(280,210,CanvasSymmetry.Rotate2,40,150,TerrainStyle.Desert,1505);
        c.Road(40,150,139.5f,104.5f);
        c.Road(40,150,48,104,100,62,128.5f,72,128,77);
        c.Road(128,84,128.5f,92,139.5f,104.5f);
        c.Road(100,62,170,30,222,36,239,59);
        c.Ore(34,156);c.Ore(64,172);c.Ore(112,102);c.Ore(30,30);
        c.Water(Path(4.6f,65.6f,109.8f,192.8f,51.5f).Roughen(1));
        c.Water(Disc(65.6f,109.8f,7).Roughen(1));
        c.Land(Box(128,73,129,77));c.Land(Box(128,84,129,88));
        c.Water(Disc(128,118,3.6f));
        c.Wet(Path(8,65.6f,109.8f,192.8f,51.5f).Roughen(1.5f));
        c.Wet(Disc(139.5f,104.5f,20));
        c.Raise(Oval(100,40,20,8).Roughen(2));
        c.Ramp(Disc(81,42,7));c.Ramp(Disc(119,40,7));
        c.Raise(Oval(40,72,11,7).Roughen(1.5f));
        c.Ramp(Disc(40,80,5));c.Ramp(Disc(50,70,5));
        c.Ridge(Oval(62,62,9,5).Roughen(1.5f));c.Ridge(Oval(24,96,6,9).Roughen(1.5f));c.Ridge(Oval(196,176,8,4).Roughen(1));
        c.Ridge(Oval(150,22,10,4).Roughen(1.5f));c.Ridge(Oval(120,146,5,3).Roughen(1));c.Ridge(Oval(16,150,4,10).Roughen(1));
        c.Ridge(Oval(96,126,4,2.5f));
        c.District(Box(118,88,134,98),DistrictKind.Homes);
        c.District(Box(102,46,122,56),DistrictKind.Homes);
        c.District(Box(168,180,196,192),DistrictKind.Tanks);
        c.District(Box(60,134,74,146),DistrictKind.Homes);
        c.Strongpoint(64,98);c.Strongpoint(90,122,3,2);
        c.Forest(Path(9,70,108,188,54).Roughen(1.5f),60);
        c.Forest(Disc(139.5f,104.5f,19),65);
        c.Forest(Oval(20,186,14,10).Roughen(1.5f),70);
        c.Forest(Oval(108,196,16,6).Roughen(1),60);
        return c;
    }

    // 280 x 210, four seats. Everything is sea until land is drawn: a home island per start, a shared islet
    // between each pair of neighbours, the central isle, and causeways seven cells wide. The outer ocean reaches
    // every home island; the four inner lagoons each belong to two neighbours.
    private static MapCanvas TidewrackArchipelago()
    {
        var c=new MapCanvas(280,210,CanvasSymmetry.Quad,50,50,TerrainStyle.Coast,1606);
        c.Road(50,50,80,66,116,91,139.5f,104.5f);
        c.Road(50,50,88,36,124,28,139.5f,28);
        c.Road(50,50,36,76,32,92,31,104.5f);
        c.Ore(43,56);c.Ore(72,32);c.Ore(128,25);c.Ore(30,94);
        c.Water(Box(-2,-2,282,212));
        c.Land(Oval(52,48,40,32).Roughen(2));
        c.Land(Oval(139.5f,104.5f,31,23).Roughen(1.5f));
        c.Land(Oval(139.5f,27,20,13).Roughen(1.2f));
        c.Land(Oval(31,104.5f,13,19).Roughen(1.2f));
        c.Land(Path(3.2f,78,65,117,92));
        c.Land(Path(3.2f,86,37,124,28));
        c.Land(Path(3.2f,37,74,32,92));
        c.Raise(Oval(139.5f,19,11,4.5f));
        c.Ramp(Box(134,20,145,26));
        c.Raise(Oval(24,36,9,7).Roughen(1));
        c.Ramp(Disc(33,38,5));
        c.District(Box(120,84,138,94),DistrictKind.Towers);
        c.District(Box(112,100,124,110),DistrictKind.Towers);
        c.District(Box(56,56,76,62),DistrictKind.Homes);
        c.District(Box(46,66,66,76),DistrictKind.Homes);
        c.District(Box(50,20,66,30),DistrictKind.Industry);
        c.District(Box(18,48,30,62),DistrictKind.Industry);
        c.Strongpoint(70,68);c.Strongpoint(122,100,3,2);
        c.Forest(Oval(34,62,9,8).Roughen(1),80);
        c.Forest(Oval(80,46,7,6),75);
        c.Forest(Oval(139.5f,34,14,5),70);
        c.Forest(Oval(24,104.5f,5,12),70);
        c.Forest(Oval(139.5f,104.5f,29,21).Roughen(2),57);
        return c;
    }

    // 240 x 180, mirrored. The strait is open to the southern ocean and closed in the north by an isthmus with a
    // gate through its wall; a narrow mole runs from the gate down to the fortress island, the long road that
    // no gun can cut. Each shore also reaches the island by a bridge from its pier, across a bluff that the
    // pier road climbs by its only ramps.
    private static MapCanvas IronjawStrait()
    {
        var c=new MapCanvas(240,180,CanvasSymmetry.MirrorX,44,100,TerrainStyle.Coast,1707);
        c.Road(44,100,70,90,92,89.5f,97,91);
        c.Road(103,91,119.5f,89.5f);
        c.Road(44,100,58,44,98,12,119.5f,12);
        c.Road(44,100,48,140);
        c.Road(119.5f,12,119.5f,68);
        // The forward deposit is a coastal objective: frigates can contest its harvesters
        // from the strait, while the home and northern deposits remain inland alternatives.
        c.Ore(38,107);c.Ore(30,136);c.Ore(88,100);c.Ore(72,32);
        c.Water(Box(-2,164,241,182).Roughen(2));
        c.Water(Box(88,24,151,182).Roughen(1));
        c.Land(Oval(119.5f,92,17,26));
        c.Land(Box(87,88,97,91));
        c.Land(Path(2.6f,119.5f,20,119.5f,70));
        c.Ridge(Box(109,-2,130,24));
        c.Raise(Box(68,56,81,124).Roughen(1));
        c.Ramp(Path(5,64,89.5f,86,89.5f));
        c.Ramp(Path(5,64,107,86,107));
        c.District(Box(108,70,131,82),DistrictKind.Towers);
        c.District(Box(48,64,64,84),DistrictKind.Homes);
        c.District(Box(50,108,64,124),DistrictKind.Homes);
        c.District(Box(108,100,131,112),DistrictKind.Homes);
        c.District(Box(64,4,92,8),DistrictKind.Industry);
        c.District(Box(22,146,44,156),DistrictKind.Industry);
        c.Strongpoint(62,96);c.Strongpoint(84,18,3,2);
        c.Forest(Oval(20,44,14,20).Roughen(2),90);
        c.Forest(Oval(70,146,12,8).Roughen(1.5f),85);
        c.Forest(Oval(119.5f,112,10,5),70);
        return c;
    }

    // 280 x 210, four seats. Channels run from the lagoon to the four edges, so each start owns a quarter of the
    // marsh. One ford crosses each channel between neighbours and one ford reaches the island from each quarter;
    // the levee beside the island road is the only high ground.
    private static MapCanvas ReedmereDelta()
    {
        var c=new MapCanvas(280,210,CanvasSymmetry.Quad,46,46,TerrainStyle.Marsh,1808);
        c.Road(46,46,82,70,115,85,131,98,139.5f,104.5f);
        c.Road(46,46,92,42,128,42,139.5f,42);
        c.Road(46,46,52,72,56,92,56,104.5f);
        c.Ore(40,53);c.Ore(76,26);c.Ore(102,78);c.Ore(74,88);
        c.Water(Path(5.5f,139.5f,-3,139.5f,104.5f).Roughen(1.3f));
        c.Water(Path(5.5f,-3,104.5f,139.5f,104.5f).Roughen(1.3f));
        c.Water(Oval(139.5f,104.5f,30,24).Roughen(1));
        c.Land(Disc(139.5f,104.5f,12));
        c.Land(Path(3.4f,114,84.5f,134,100));
        c.Land(Path(3.4f,126,42,139.5f,42));
        c.Land(Path(3.4f,56,92,56,104.5f));
        c.Wet(Path(5.5f,114,84.5f,131.5f,98));c.Wet(Path(5.5f,126,42,139.5f,42));c.Wet(Path(5.5f,56,92,56,104.5f));
        c.Wet(Oval(100,96,16,5).Roughen(1.5f));c.Wet(Oval(124,66,6,14).Roughen(1.5f));c.Wet(Oval(30,90,18,6).Roughen(1.5f));c.Wet(Oval(110,20,16,8).Roughen(1.5f));
        c.Raise(Oval(94,62,15,7).Roughen(1.2f));
        c.Ramp(Disc(80,60,6));c.Ramp(Disc(108,65,6));
        c.District(Box(66,74,86,86),DistrictKind.Homes);
        c.District(Box(102,30,122,36),DistrictKind.Industry);
        c.District(Box(60,16,70,30),DistrictKind.Homes);
        c.Strongpoint(70,58);c.Strongpoint(104,48,3,2);
        c.Forest(Oval(28,88,16,7).Roughen(1.5f),90);
        c.Forest(Oval(112,18,14,9).Roughen(1.5f),90);
        c.Forest(Oval(122,68,5,12),80);
        c.Forest(Oval(20,22,10,8),80);
        c.Forest(Disc(139.5f,104.5f,12),75);
        return c;
    }

    // 280 x 210, four seats. A square moat rings the refinery; each side has one gate. Pipe racks are ridge
    // lines broken only where a road passes, so the open plain between the yards is narrower than it looks.
    private static MapCanvas BlackgoldYards()
    {
        var c=new MapCanvas(280,210,CanvasSymmetry.Quad,44,44,TerrainStyle.Oil,1909);
        c.Road(44,44,100,52,139.5f,62,139.5f,80,139.5f,104.5f);
        c.Road(44,44,62,90,92,104.5f,139.5f,104.5f);
        c.Road(44,44,100,28,139.5f,28);
        c.Road(44,44,48,84,48,104.5f);
        c.Ore(51,49);c.Ore(24,68);c.Ore(118,93);c.Ore(120,18);
        c.Water(Oval(24,104.5f,13,24).Roughen(1.2f));
        c.Water(Box(100,76,179,133));
        c.Land(Box(108,84,171,125));
        c.Land(Box(136,74,143,85));
        c.Land(Box(98,101,109,108));
        c.Ridge(Path(.8f,84,58,84,98));
        c.Ridge(Path(.8f,96,66,132,66));
        c.Ridge(Path(.8f,70,22,70,40));
        c.Ridge(Path(.8f,112,36,112,56));
        c.Ridge(Path(.8f,58,110,58,128));c.Ridge(Path(.8f,150,40,170,40));
        c.Ridge(Oval(34,30,3,2));c.Ridge(Oval(92,84,2.5f,2));
        c.Raise(Box(118,112,134,122));
        c.Ramp(Box(124,110,128,113));c.Ramp(Box(116,115,119,119));
        c.Raise(Box(74,8,112,20).Roughen(1));
        c.Ramp(Box(72,10,76,18));c.Ramp(Box(110,10,114,18));
        c.District(Box(56,58,78,76),DistrictKind.Tanks);
        c.District(Box(116,40,134,52),DistrictKind.Industry);
        c.District(Box(110,86,124,100),DistrictKind.Industry);
        c.District(Box(126,88,134,96),DistrictKind.Towers);
        c.District(Box(64,112,90,124),DistrictKind.Tanks,5,60);
        c.Forest(Oval(18,20,11,8).Roughen(1),70);
        c.Forest(Oval(36,92,4,8),65);
        c.Forest(Oval(96,10,3,6),60);
        c.Forest(Oval(74,96,5,8),60);
        return c;
    }

    // 300 x 300, six seats, rotated by sixths. Each nation's avenue runs straight to the capital. Between
    // neighbours lie, from the centre outward, a mountain spur, the inner gap, a lake, the outer gap with the
    // ring road, and forest down to the coast.
    private static MapCanvas HexfallContinent()
    {
        var c=new MapCanvas(300,300,CanvasSymmetry.Rotate6,45,150,TerrainStyle.Highland,2010);
        c.Road(44.5f,149.5f,100,149.5f,149.5f,149.5f);
        c.Road(44.5f,149.5f,56,97,97,58.6f);
        c.Ore(53,145);c.Ore(48,180);c.Ore(100,137);
        c.Water(Box(-2,-2,302,302));
        c.Land(Disc(149.5f,149.5f,139).Roughen(2.5f));
        c.Water(Disc(77,108,15).Roughen(2));
        c.Ridge(Path(3,96,118.5f,115,129.5f).Roughen(1));
        c.Ridge(Oval(60,128,4,3).Roughen(1));c.Ridge(Oval(26,150,3,6).Roughen(1));
        c.Wet(Disc(77,108,20));
        c.Raise(Disc(92,167,9).Roughen(1));
        c.Ramp(Disc(92,157,6));c.Ramp(Disc(102,168,6));
        c.District(Box(118,138,136,144),DistrictKind.Towers);
        c.District(Box(118,155,136,161),DistrictKind.Towers);
        c.District(Box(62,154,80,164),DistrictKind.Homes);
        c.District(Box(66,126,80,136),DistrictKind.Industry);
        c.Strongpoint(84,144);
        c.Forest(Oval(34,112,10,14).Roughen(1.5f),85);
        c.Forest(Oval(30,172,8,12).Roughen(1.5f),85);
        c.Forest(Oval(110,166,6,4),75);
        c.Forest(Oval(72,134,3,8),65);
        return c;
    }
}
