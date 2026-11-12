// Content.cs — 维护单位与建筑的只读基础目录和属性定义。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：CombatLayer、Definition、Content。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
namespace SignalFront;
/// <summary>武器与目标的战斗层分类，用于判断是否能够交战。</summary>
[System.Flags]
public enum CombatLayer { None=0, Ground=1, Air=2, Missile=4 }
/// <summary>单位或建筑的基础属性值，供内容目录与规则共同读取。</summary>
public sealed record Definition(string Name, int Cost, float Seconds, float Health, int Power = 0, Kind? Producer = null,
    CombatLayer Layer=CombatLayer.Ground,CombatLayer Targets=CombatLayer.None,Kind? Prereq=null,Faction? Owner=null);
/// <summary>维护单位与建筑的只读基础目录和属性定义。</summary>
public static class Content
{
    // 40-credit batches: close-refinery income is bounded near $1,000/min per miner.
    public const float MiningBatchSeconds=2.4f;
    private static readonly Dictionary<Kind, Definition> definitions = new()
    {
        [Kind.PrismTank]=new("Prism tank",650,28,160,Producer:Kind.Factory,Targets:CombatLayer.Ground,Prereq:Kind.PhotonArray,Owner:Faction.Bastion),
        [Kind.SignalSpire]=new("Signal spire",1300,42,650,-150,Prereq:Kind.Factory,Owner:Faction.Resonance),
        [Kind.Shipyard]=new("Coastal shipyard",400,20,650,-25,Prereq:Kind.Factory),
        [Kind.Tidebreaker]=new("Tidebreaker frigate",380,20,360,Producer:Kind.Shipyard,Targets:CombatLayer.Ground),
        // Revision 35: the second ship class. Cheap, fast and short-ranged, with autocannon that also reach aircraft,
        // so a fleet has an escort for the frigate's long gun.
        [Kind.Corsair]=new("Corsair gunboat",300,15,230,Producer:Kind.Shipyard,Targets:CombatLayer.Ground|CombatLayer.Air),
        [Kind.Aegis]=new("Aegis point defense",320,16,300,-30,Targets:CombatLayer.Missile,Prereq:Kind.Factory),
        [Kind.Atlas]=new("Atlas missile carrier",550,24,180,Producer:Kind.Factory,Targets:CombatLayer.Ground),
        [Kind.Kestrel]=new("Kestrel interceptor",280,16,140,Producer:Kind.DroneBay,Layer:CombatLayer.Air,Targets:CombatLayer.Air),
        [Kind.PhotonArray]=new("Photon array",420,18,420,-50,Targets:CombatLayer.Ground,Prereq:Kind.Factory),
        [Kind.DroneBay]=new("Drone bay",300,14,420,-25,Prereq:Kind.Barracks),
        [Kind.Sentinel]=new("Sentinel array",220,12,300,-20,Targets:CombatLayer.Air,Prereq:Kind.Barracks),
        [Kind.Wisp]=new("Wisp scout",100,8,70,Producer:Kind.DroneBay,Layer:CombatLayer.Air),
        [Kind.Hornet]=new("Hornet drone",150,10,85,Producer:Kind.DroneBay,Layer:CombatLayer.Air,Targets:CombatLayer.Ground),
        // A command core has to survive the first army that reaches it. At 1500 health a developed
        // mid-game force removed it in seconds, so every match ended the moment one strike group
        // survived the midfield and the designed late phase never happened: measured over 21 automated
        // matches, none reached the 420-second superweapon plan and the median match lasted 381 seconds
        // against a 720-1080 second design target.
        [Kind.Base] = new("Command core", 0, 0, 2600, 20, Targets:CombatLayer.Ground),
        [Kind.PowerPlant] = new("Power plant", 150, 8, 350, 80),
        [Kind.Refinery] = new("Refinery", 300, 12, 550, -25),
        // Revision 25: the player's battlefield map needs a powered radar station (Scripts/Simulation/RadarAndOre.cs).
        [Kind.Radar] = new("Radar station", 500, 14, 500, -40, Prereq: Kind.Refinery),
        [Kind.Wall] = new("Wall", 75, 3, 450, Prereq: Kind.PowerPlant),
        [Kind.Barracks] = new("Barracks", 220, 10, 400, -15),
        [Kind.Factory] = new("Vehicle factory", 450, 16, 600, -40, Prereq:Kind.Barracks),
        [Kind.Turret] = new("Defense turret", 200, 10, 350, -20, Targets:CombatLayer.Ground, Prereq:Kind.Barracks),
        [Kind.Infantry] = new("Rifle squad", 70, 6, 75, Producer: Kind.Barracks, Targets:CombatLayer.Ground),
        [Kind.Rocket] = new("Rocket team", 120, 9, 65, Producer: Kind.Barracks, Targets:CombatLayer.Ground),
        // Revision 26: captures hostile structures and tech sites, or fully repairs a damaged friendly structure,
        // and is used up doing so (Scripts/Simulation/TechSites.cs). Unarmed.
        [Kind.Engineer] = new("Engineer", 300, 12, 60, Producer: Kind.Barracks),
        [Kind.Artillery] = new("Siege crawler", 320, 18, 130, Producer: Kind.Factory, Targets:CombatLayer.Ground),
        [Kind.Tank] = new("Battle tank", 220, 13, 220, Producer: Kind.Factory, Targets:CombatLayer.Ground),
        [Kind.Medic] = new("Repair rover", 150, 10, 100, Producer: Kind.Factory),
        [Kind.Harvester] = new("Harvester", 250, 12, 180, Producer: Kind.Refinery),
        // Strike aircraft: the fighter releases on a pass (minimum range, long reload), the gunship loiters.
        // Airlift: unarmed, carries four infantry over water, cliffs and walls (see Scripts/Simulation/Transport.cs).
        [Kind.Lifter] = new("Lifter transport", 300, 20, 140, Producer: Kind.DroneBay, Layer: CombatLayer.Air, Prereq: Kind.Barracks),
        [Kind.Skyhammer] = new("Skyhammer strike fighter", 400, 22, 120, Producer: Kind.DroneBay, Layer: CombatLayer.Air, Targets: CombatLayer.Ground, Prereq: Kind.Factory),
        [Kind.Marauder] = new("Marauder gunship", 340, 18, 160, Producer: Kind.DroneBay, Layer: CombatLayer.Air, Targets: CombatLayer.Ground, Prereq: Kind.Barracks),
        // Superweapon: the charge, targeting and telegraph live in Scripts/Simulation/Superweapons.cs.
        // Superweapons are faction technology: Bastion fields the storm and the dome, Veil the warhead and
        // the chrono chamber, so the two sides differ in what they can do rather than only in numbers.
        [Kind.StormConduit] = new("Storm conduit", 1200, 40, 700, -150, Prereq: Kind.Factory, Owner: Faction.Bastion),
        // Superweapon: the warhead, its flight and its radiation live in Scripts/Simulation/Warhead.cs.
        [Kind.MissileSilo] = new("Missile silo", 1400, 45, 700, -175, Prereq: Kind.Factory, Owner: Faction.Veil),
        // Superweapons: chrono shift and the Aegis field live in Scripts/Simulation/SuperweaponPowers.cs.
        [Kind.ChronoChamber] = new("Chrono chamber", 1000, 35, 650, -125, Prereq: Kind.Factory, Owner: Faction.Veil),
        [Kind.FieldEmitter] = new("Field emitter", 900, 30, 600, -100, Prereq: Kind.Factory, Owner: Faction.Bastion)
    };
    public static readonly ImmutableArray<Kind> Buildings = [ Kind.PowerPlant, Kind.Refinery, Kind.Radar, Kind.Barracks, Kind.Factory, Kind.Turret, Kind.DroneBay, Kind.Sentinel, Kind.PhotonArray, Kind.Aegis, Kind.Wall, Kind.Shipyard, Kind.StormConduit, Kind.MissileSilo, Kind.ChronoChamber, Kind.FieldEmitter, Kind.SignalSpire ];
    public static readonly ImmutableArray<Kind> Troops = [ Kind.Infantry, Kind.Tank, Kind.Medic, Kind.Harvester, Kind.Rocket, Kind.Engineer, Kind.Artillery, Kind.Wisp, Kind.Hornet, Kind.Kestrel, Kind.Atlas, Kind.Tidebreaker, Kind.Corsair, Kind.Skyhammer, Kind.Marauder, Kind.Lifter, Kind.PrismTank ];
    public static IReadOnlyDictionary<Kind,Definition> Definitions { get; } = new ReadOnlyDictionary<Kind,Definition>(definitions);
#if DIAGNOSTICS
    internal static void SetDefinitionForTest(Kind kind,Definition value)=>definitions[kind]=value;
#endif
    public static Definition Get(Kind k) => Definitions[k];
    /// <summary>Foot soldiers: body size, crowding, the damage they take, transport and drawing. Relay capture and
    /// office garrisons stay limited to the armed squads.</summary>
    /// <summary>Ships: water-only units built at a shipyard.</summary>
    public static bool IsShip(Kind k) => k is Kind.Tidebreaker or Kind.Corsair;
    public static bool IsInfantry(Kind k) => k is Kind.Infantry or Kind.Rocket or Kind.Engineer;
    /// <summary>Ground vehicles: everything that drives on land. They turn at a limited rate under revision 31,
    /// unlike infantry, aircraft and ships.</summary>
    public static bool IsGroundVehicle(Kind k) => k is Kind.Tank or Kind.PrismTank or Kind.Harvester or Kind.Medic or Kind.Artillery or Kind.Atlas;
    /// <summary>Hull turrets aim independently of the hull: firing never turns the vehicle under revision 31.</summary>
    public static bool HasTurret(Kind k) => k is Kind.Tank or Kind.PrismTank;
    private static readonly ImmutableArray<Vector2I> SingleCell = [ Vector2I.Zero ];
    private static readonly ImmutableArray<Vector2I> CrossCells = [ Vector2I.Zero, Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down ];
    private static readonly ImmutableArray<Vector2I> BlockCells = [ new(-1,-1), new(0,-1), new(1,-1), new(-1,0), Vector2I.Zero, new(1,0), new(-1,1), new(0,1), new(1,1) ];
    /// <summary>Cells a structure occupies, as offsets from its centre cell (revision 31 StructureFootprints). The
    /// sizes follow the drawn art: hubs, factories and launch sites fill a 3×3 block, mid-sized plants a cross, and
    /// defences, emitters and walls one cell. Archived worlds keep blocking the centre cell only.</summary>
    public static ImmutableArray<Vector2I> Footprint(Kind k) => k switch
    {
        Kind.Base or Kind.Factory or Kind.DroneBay or Kind.Refinery or Kind.StormConduit or Kind.SignalSpire or Kind.MissileSilo => BlockCells,
        Kind.PowerPlant or Kind.Barracks or Kind.PhotonArray or Kind.Radar or Kind.ChronoChamber or Kind.Shipyard => CrossCells,
        _ => SingleCell
    };
    /// <summary>How far the footprint reaches from the centre along an axis: 1 for a block or cross, 0 for one cell.
    /// Exits, deliveries and engineer reach are measured from the centre plus this distance.</summary>
    public static float FootprintReach(Kind k) => Footprint(k).Length > 1 ? 1 : 0;
    private static ImmutableArray<Vector2I> Rectangle(int minX,int minY,int width,int height)
    {
        // Anchor cell first, as StructureCells promises, then row by row.
        var cells=new List<Vector2I>{Vector2I.Zero};
        for(int y=minY;y<minY+height;y++)for(int x=minX;x<minX+width;x++)if(x!=0||y!=0)cells.Add(new(x,y));
        return [..cells];
    }
    // World +X runs down-right on screen and +Y down-left, so a footprint long in X reads as a hall stretching
    // towards the lower right. The anchor cell (the unit's Position) stays inside every footprint.
    private static readonly ImmutableArray<Vector2I> FactoryCells = Rectangle(-1,-1,4,3);
    private static readonly ImmutableArray<Vector2I> BarracksCells = Rectangle(-1,-1,3,2);
    private static readonly ImmutableArray<Vector2I> TwoByTwoCells = Rectangle(-1,-1,2,2);
    // A three-by-two process hall with an ore silo on its lower-left corner.
    private static readonly ImmutableArray<Vector2I> RefineryCells = [..Rectangle(-1,-1,3,2), new(-1,1)];
    /// <summary>Cells a structure occupies under shaped footprints (new matches from 0.11): production halls are
    /// rectangles, the refinery an L, plants and radar two by two. Kinds without a new shape keep
    /// <see cref="Footprint"/>. Every shape contains the anchor cell.</summary>
    public static ImmutableArray<Vector2I> ShapedFootprint(Kind k) => k switch
    {
        Kind.Factory => FactoryCells,
        Kind.Barracks => BarracksCells,
        Kind.Refinery => RefineryCells,
        Kind.PowerPlant or Kind.Radar => TwoByTwoCells,
        _ => Footprint(k)
    };
    /// <summary>The shaped footprint's centre relative to its anchor cell centre, where its art is centred.</summary>
    public static Vector2 ShapedFootprintCentre(Kind k)
    {
        var cells=ShapedFootprint(k);
        float minX=int.MaxValue,minY=int.MaxValue,maxX=int.MinValue,maxY=int.MinValue;
        foreach(var c in cells){minX=System.Math.Min(minX,c.X);minY=System.Math.Min(minY,c.Y);maxX=System.Math.Max(maxX,c.X);maxY=System.Math.Max(maxY,c.Y);}
        return new((minX+maxX)/2,(minY+maxY)/2);
    }
    /// <summary>How far a shaped footprint reaches from its anchor along <paramref name="axis"/> (a unit axis
    /// vector). Production exits sit just beyond this edge.</summary>
    public static float ShapedReach(Kind k,Vector2I axis)
    {
        int reach=0;
        foreach(var c in ShapedFootprint(k))reach=System.Math.Max(reach,c.X*axis.X+c.Y*axis.Y);
        return reach;
    }
    /// <summary>The largest axis reach of a shaped footprint: the symmetric distance deliveries and engineers use.</summary>
    public static float ShapedMaxReach(Kind k)
    {
        int reach=0;
        foreach(var c in ShapedFootprint(k))reach=System.Math.Max(reach,System.Math.Max(System.Math.Abs(c.X),System.Math.Abs(c.Y)));
        return reach;
    }
    // Display name only: the canonical Name stays English so logs, replays and saved files do not change
    // with the interface language.
    public static string DisplayName(Kind k)=>GameText.T(Definitions[k].Name);
}
