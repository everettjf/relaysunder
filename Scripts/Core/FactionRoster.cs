// FactionRoster.cs — 把阵营与单位种类映射到不可变的变体、武器和美术标识。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：Get、Build、Create、Roles。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
namespace SignalFront;

/// <summary>单位在阵营目录中的战斗或支援角色。</summary>
[Flags]
public enum UnitRole
{
    None=0, Economy=1, Production=2, Scout=4, AntiInfantry=8, AntiArmor=16,
    AntiAir=32, Siege=64, Repair=128, Transport=256, MissileDefense=512, Superweapon=1024, Fortification=2048
}
/// <summary>单位的移动介质分类，与所属方和控制器身份无关。</summary>
public enum MovementClass { Static, Ground, Air, Sea }
/// <summary>武器对步兵、车辆和建筑的伤害及装填时间。</summary>
public sealed record WeaponProfile(float InfantryDamage,float VehicleDamage,float StructureDamage,float Reload)
{
    public float Against(Unit target)=>Content.IsInfantry(target.Kind)?InfantryDamage:target.Building?StructureDamage:VehicleDamage;
}
// Immutable, cached definitions contain no player, alliance, controller, or model state.
// Kind and Faction remain stable saved IDs; VariantId and ArtId address their presentation.
public sealed record UnitVariant(Faction Faction,Kind Kind,string VariantId,string ArtId,Definition Economy,
    UnitRole Roles,MovementClass Movement,float Health,float Speed,float Range,float MinRange,
    float RepairAmount,WeaponProfile Weapon,bool Available);
/// <summary>把阵营与单位种类映射到不可变的变体、武器和美术标识。</summary>
public static class FactionRoster
{
    /// <summary>The balance era introduced with rule revision 35 (0.13.0). Units of earlier worlds carry era 0 and
    /// keep every number they were recorded with.</summary>
    public const int Era35=35;
    private static readonly UnitVariant[,] variants=Build(0),variants35=Build(Era35);
    /// <summary>The faction's variant of a kind. era is the unit's balance era (Unit.BalanceEra): 0 for every world
    /// before revision 35, Era35 from then on. Presentation lookups that only need art or availability pass none.</summary>
    public static UnitVariant Get(Faction faction,Kind kind,int era=0)
    {
        var table=era>=Era35?variants35:variants;
        var variant=table[(int)faction,(int)kind];
        // Diagnostic content replacement must affect targeting immediately, just like live content.
        // Normal play uses the immutable cached instance and never allocates here.
        if(!ReferenceEquals(variant.Economy,Content.Get(kind)))
            table[(int)faction,(int)kind]=variant=Create(faction,kind,era>=Era35?Era35:0);
        return variant;
    }
    private static UnitVariant[,] Build(int era)
    {
        var result=new UnitVariant[Enum.GetValues<Faction>().Length,Enum.GetValues<Kind>().Length];
        foreach(var faction in Enum.GetValues<Faction>())foreach(var kind in Enum.GetValues<Kind>())
            result[(int)faction,(int)kind]=Create(faction,kind,era);
        return result;
    }
    private static UnitVariant Create(Faction faction,Kind kind,int era)
    {
            var economy=Content.Get(kind);
            var movement=economy.Producer==null?MovementClass.Static:Content.IsShip(kind)?MovementClass.Sea:
                economy.Layer==CombatLayer.Air?MovementClass.Air:MovementClass.Ground;
            float speed=movement==MovementClass.Static?0:kind switch
            {
                Kind.PrismTank=>.9f,Kind.Tidebreaker=>1.1f,Kind.Corsair=>1.9f,Kind.Atlas=>.65f,Kind.Kestrel=>3.2f,Kind.Lifter=>2.2f,
                Kind.Skyhammer=>2.88f,Kind.Marauder=>1.44f,Kind.Wisp=>2.1f,Kind.Hornet=>1.8f,
                Kind.Artillery=>.7f,Kind.Rocket=>1.1f,Kind.Tank=>1.05f,Kind.Harvester=>1.25f,_=>1.4f
            };
            float health=economy.Health;
            if(faction==Faction.Bastion&&kind is Kind.Tank or Kind.Medic or Kind.Artillery or Kind.Atlas or Kind.Tidebreaker)health*=1.15f;
            if(faction==Faction.Veil&&kind!=Kind.Harvester)speed*=1.15f;
            float range=kind switch
            {
                Kind.PrismTank=>6.2f,Kind.Lifter=>0,Kind.Skyhammer=>3.2f,Kind.Marauder=>4.4f,Kind.Tidebreaker=>7,Kind.Corsair=>4.2f,
                Kind.Aegis=>4.5f,Kind.Atlas=>10,Kind.Kestrel=>4.6f,Kind.PhotonArray=>5,
                Kind.Sentinel=>5.8f,Kind.Rocket=>4.2f,Kind.Artillery=>6.5f,Kind.Base=>3.3f,
                Kind.Tank=>3.7f,Kind.Turret=>4.1f,Kind.Medic=>2.3f,_=>2.8f
            };
            float minRange=kind switch {Kind.Atlas=>4,Kind.Artillery=>2.5f,Kind.Skyhammer=>1.2f,_=>0};
            string id=$"{faction.ToString().ToLowerInvariant()}/{kind.ToString().ToLowerInvariant()}";
            var weapon=Weapon(kind);
            // Resonance trades firepower for focus fire and repair links. At 90% it won 4 of 16 natural matches
            // against the other two factions on four maps (FactionMatrixAudit, revision 35 rules); era 35 sets 95%.
            float resonanceDamage=era>=Era35?.95f:.9f;
            if(faction==Faction.Resonance&&economy.Producer!=null)
                weapon=weapon with{InfantryDamage=weapon.InfantryDamage*resonanceDamage,VehicleDamage=weapon.VehicleDamage*resonanceDamage,StructureDamage=weapon.StructureDamage*resonanceDamage};
            return new(faction,kind,id,id,economy,Roles(kind),movement,health,speed,range,minRange,
                faction==Faction.Bastion?12:9,weapon,faction==Faction.Legacy||economy.Owner==null||economy.Owner==faction);
    }
    private static UnitRole Roles(Kind kind)=>kind switch
    {
        Kind.Base=>UnitRole.Economy|UnitRole.Production,
        Kind.Harvester or Kind.PowerPlant=>UnitRole.Economy,
        Kind.Refinery=>UnitRole.Economy|UnitRole.Production,
        Kind.Barracks or Kind.Factory or Kind.DroneBay or Kind.Shipyard=>UnitRole.Production,
        Kind.Wisp or Kind.Radar=>UnitRole.Scout,
        Kind.Infantry=>UnitRole.Scout|UnitRole.AntiInfantry,
        Kind.Tank or Kind.Marauder=>UnitRole.AntiArmor|UnitRole.AntiInfantry,
        Kind.Rocket=>UnitRole.AntiArmor,
        Kind.PrismTank=>UnitRole.Siege|UnitRole.AntiArmor,
        Kind.Artillery or Kind.Atlas or Kind.Skyhammer=>UnitRole.Siege,
        Kind.Kestrel or Kind.Sentinel=>UnitRole.AntiAir,
        Kind.Medic or Kind.Engineer=>UnitRole.Repair,
        Kind.Lifter=>UnitRole.Transport,
        Kind.Aegis=>UnitRole.MissileDefense,
        Kind.Wall=>UnitRole.Fortification,
        Kind.PhotonArray=>UnitRole.AntiArmor,
        Kind.Turret or Kind.Hornet=>UnitRole.AntiInfantry,
        Kind.Tidebreaker=>UnitRole.Siege|UnitRole.AntiArmor,
        Kind.Corsair=>UnitRole.AntiInfantry|UnitRole.AntiAir,
        Kind.StormConduit or Kind.MissileSilo or Kind.ChronoChamber or Kind.FieldEmitter or Kind.SignalSpire=>UnitRole.Superweapon,
        _=>UnitRole.None
    };
    private static WeaponProfile Weapon(Kind kind)=>kind switch
    {
        Kind.PrismTank=>new(18,55,80,3.2f),Kind.Tidebreaker=>new(14,32,36,1.8f),Kind.Corsair=>new(15,13,8,.7f),Kind.Atlas=>new(35,80,180,9),
        Kind.Kestrel=>new(24,24,24,.9f),Kind.Lifter=>new(0,0,0,1),
        Kind.Skyhammer=>new(45,70,90,14),Kind.Marauder=>new(22,26,10,.55f),
        Kind.PhotonArray=>new(30,80,80,2.8f),Kind.Infantry=>new(9,4,3,.7f),
        Kind.Hornet=>new(8,6,4,1),Kind.Rocket=>new(8,42,24,1.8f),
        Kind.Artillery=>new(12,30,78,3.2f),Kind.Tank=>new(26,22,22,1.1f),
        Kind.Sentinel=>new(18,18,18,.7f),Kind.Base=>new(10,10,10,.7f),
        Kind.Turret=>new(13,13,13,.7f),_=>new(0,0,0,.7f)
    };
}
