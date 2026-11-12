// Combat.cs — 定义武器对目标层的适用性、装填与伤害计算。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：Role。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

namespace SignalFront;
/// <summary>定义武器对目标层的适用性、装填与伤害计算。</summary>
public static class Combat
{
    public const string FragmentationDescription="Fragmentation rounds: Bastion raiders deal half damage to other hostile infantry within 0.65 tiles of their surface target. Vehicles, buildings, aircraft and allies take no splash damage. Spread infantry or use anti-air to counter them.";
    public const string MobileRepairDescription="Mobile repair: while ordered to repair a moving friendly surface unit, Veil rovers follow it within repair range while continuing normal paid repairs. Terrain still blocks movement. Other orders, stationary targets and aircraft do not trigger following.";
    public const string EngineeringResetDescription="Engineering reset: Bastion rovers spend one repair cycle and 3 credits to clear artillery disruption from an owned surface unit or temporary shutdown from an owned building, instead of healing that cycle. Requires repair range and a clear terrain line. Continuing area suppression remains active; later hits can disrupt the target again.";
    public const string RepairLinkDescription="Repair links: while repairing a damaged primary target, Resonance rovers also repair up to two nearby damaged surface units belonging to the same owner. Each receives up to half the normal repair amount, costs one credit per three HP, and must be within rover range and 1.4 tiles of the primary target with a clear line. Aircraft, buildings and the rover itself are excluded from extra links.";
    public const string AirFocusDescription="Air-ground focus: Resonance raiders deal 50% more direct damage to armed surface targets affected by allied suppression or disruption shells. No bonus during warning, against aircraft, buildings or unarmed units. Leaving the area or disabling the source ends the bonus.";
    public const string OrbitFireDescription="Orbit fire: while attacking or attack-moving, Veil raiders circle their visible surface target between shots while keeping range. Hold stops circling; movement and retreat orders take priority. Anti-air weapons can still hit them.";
    public const string ResonancePulseFocusDescription="Signal focus: tanks deal 25% more direct-fire damage to armed surface targets affected by allied suppression fields or disruption shells. Warning phases grant no bonus. Leaving the affected area or disabling its source ends the bonus.";
    public const string ArtilleryPulseDescription="Disruption shell: armed surface enemies hit by Resonance artillery recover weapons at 75% speed for two seconds while remaining near the impact. Allied Resonance tanks gain focus against them. Leaving the impact area or disabling the firing artillery ends disruption.";
    public const string PrecisionSiegeDescription="Precision siege: after deploying, Veil artillery fires an immediate single-target rail shot. It has no blast radius and requires a clear firing line; stationary armor reduces this direct hit.";
    public const string SkirmishDescription="Keep distance: while attacking or attack-moving, Veil tanks back away from close enemies between shots if terrain allows. Hold keeps them stationary; manual movement and retreat take priority.";
    public const string ResonanceFocusDescription="Signal focus: tanks deal 25% more direct-fire damage to armed surface targets inside an active allied suppression field. Warning phases grant no bonus. Leaving the field or disabling its source ends the bonus.";
    public const string StationaryArmorDescription="Stationary armor: stop for 1.5 seconds to reduce ordinary direct-fire damage by 20%. Moving removes protection; area damage bypasses it.";
    public static bool Supports(CombatLayer weapons,CombatLayer target)=>target!=CombatLayer.None&&(weapons&target)==target;
    public static bool CanTarget(Unit attacker,Unit target)=>Supports(attacker.Variant.Economy.Targets,target.Layer);
    public static float Reload(Kind kind)=>FactionRoster.Get(Faction.Legacy,kind).Weapon.Reload;
    public static float Reload(Unit unit)=>unit.Variant.Weapon.Reload;
    public static float Damage(Unit attacker,Unit target)=>CanTarget(attacker,target)?attacker.Variant.Weapon.Against(target):0;
    public static string Role(Kind kind)=>GameText.T(kind switch
    {
        Kind.Corsair=>"Water-only gunboat / fast, short-ranged autocannon / attacks ships, coastal ground targets and aircraft\nEscorts frigates: weak against structures and outranged by the frigate's gun.",
        Kind.Tidebreaker=>"Water-only frigate / attacks ships and coastal ground targets / vulnerable to aircraft\nLocal guard engages visible surface threats. Tactical units return to shipyards for paid repair.",
        Kind.Aegis=>"Intercepts visible cruise missiles / needs full power / vulnerable to salvos and ground attacks",
        Kind.Atlas=>"Conventional cruise missile / range 4-10 / deploy 2s / impact 3s / needs allied vision\nTactical: advances along scouted routes toward visible buildings. Basic: fires from its current position. H holds; Q restores AI.",
        Kind.Kestrel=>"Fast air interceptor / air targets only / vulnerable to Sentinel arrays\nLocal interception protects nearby airspace. Tactical units return to drone bays for paid repair.",
        Kind.PrismTank=>"Bastion prism tank / charge 0.85s / beam splits to two nearby visible enemies / light armor / needs Photon array",
        Kind.PhotonArray=>"Charged ground beam / needs full power / vulnerable to aircraft and siege",
        Kind.Wisp=>"Air scout / unarmed / vulnerable to Sentinel arrays\nBasic: explores public sectors, then holds. Tactical: revisits lost vision and routes around observed air defenses. Manual orders take priority.",
        Kind.Hornet=>"Air raider / ground targets only / countered by Sentinel arrays",
        Kind.Infantry=>"Scout / counters rocket teams",
        Kind.Rocket=>"Anti-armor / vulnerable to rifles",
        Kind.Artillery=>"Siege / range 2.5-6.5 / deploy 1.25s / impact 1.2s\nAuto-fire prefers visible buildings. Right-click an enemy to prioritize it.",
        Kind.Tank=>"Frontline / vulnerable to rockets",
        Kind.Medic=>"Repair support / repairs consume credits and require clear terrain line\nLocal AI assists nearby wounded surface allies. Aircraft use drone bays.",
        Kind.Harvester=>"Economy / carries 160 credits",
        Kind.Skyhammer=>"Strike fighter / one heavy bomb per pass / minimum range and a long reload / cannot fight air\nNeeds a vehicle factory as well as a drone bay. Sentinel arrays and Kestrel interceptors counter it, so scout first.",
        Kind.Lifter=>"Transport / carries four infantry over water, cliffs and walls / unarmed\nRight-click it with infantry selected to load them and press U to unload. Any interceptor can shoot it down and the passengers are lost with it.",
        Kind.Marauder=>"Gunship / sustained anti-vehicle and anti-infantry fire / no minimum range / cannot fight air\nNeeds a barracks as well as a drone bay. Kestrels and Sentinel arrays are its counter.",
        Kind.SignalSpire=>"Resonance superweapon / 270-second charge / radius 6 / three-second warning\nFor fourteen seconds, hostile armed surface units recover weapons at one quarter speed. Movement and orders remain available. Leave the area, destroy the spire or disable its power to counter it. Press V to target.",
        Kind.StormConduit=>"Bastion superweapon / charges for five minutes / calls a lightning storm on marked ground\nNeeds a vehicle factory and is Bastion technology only. Costs no credits to fire. Destroy it or cut its power to stop the charge.",
        Kind.MissileSilo=>"Veil superweapon / charges for seven minutes / launches an interceptable tactical warhead\nNeeds a vehicle factory and is Veil technology only. The missile is visible for eight seconds and Aegis or Sentinel fire can shoot it down. Destroy the silo or cut its power to stop the charge.",
        Kind.ChronoChamber=>"Veil superweapon / charges for four minutes / shifts the six nearest ground units to marked terrain\nVeil technology only. The arrival point and every traveller are marked for two seconds first. Destroy the chamber or cut its power to stop the charge.",
        Kind.Engineer=>"Engineer / unarmed / used up on arrival\nRight-click a hostile structure (not a command core) to capture it, a damaged friendly structure to repair it fully, or an oil derrick or field hospital to take it. Protect it on the way in.",
        Kind.Wall=>"Wall / blocks ground units / not shot at in passing\nDrag to lay a straight line; each extra segment costs the same as the first. Units only fire on walls when ordered, and computer forces breach walls that block their way.",
        Kind.Radar=>"Radar station / your battlefield map needs one, powered\nWithout a working radar station, or during a power shortage, the map goes dark and cannot be clicked. The computer plays from its own vision.",
        Kind.FieldEmitter=>"Bastion superweapon / charges for three minutes / raises a damage-proof dome over four tiles\nBastion technology only. Friendly units and buildings inside take no damage for twelve seconds. Destroy the emitter or attack elsewhere.",
        _=>""
    });
}
