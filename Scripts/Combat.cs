namespace SignalFront;
public static class Combat
{
    public static bool Supports(CombatLayer weapons,CombatLayer target)=>target!=CombatLayer.None&&(weapons&target)==target;
    public static bool CanTarget(Unit attacker,Unit target)=>Supports(Content.Get(attacker.Kind).Targets,target.Layer);
    public static float Reload(Kind kind)=>kind switch { Kind.Tidebreaker=>1.8f,Kind.Atlas=>9,Kind.Kestrel=>.9f,Kind.Skyhammer=>14,Kind.Marauder=>.55f,Kind.Lifter=>1,Kind.PhotonArray=>2.8f,Kind.Hornet=>1,Kind.Rocket=>1.8f,Kind.Artillery=>3.2f,Kind.Tank=>1.1f,_=>.7f };
    public static float Damage(Unit attacker,Unit target)
    {
        if(!CanTarget(attacker,target))return 0;
        bool infantry=target.Kind is Kind.Infantry or Kind.Rocket;
        return attacker.Kind switch
        {
            Kind.Tidebreaker=>target.Building?36:infantry?14:32,
            Kind.Atlas=>target.Building?180:infantry?35:80,
            Kind.Kestrel=>24,Kind.Lifter=>0,
            Kind.Skyhammer=>target.Building?90:infantry?45:70,
            Kind.Marauder=>infantry?22:target.Building?10:26,
            Kind.PhotonArray=>infantry?30:80,
            Kind.Infantry=>infantry?9:target.Building?3:4,
            Kind.Hornet=>infantry?8:target.Building?4:6,
            Kind.Rocket=>infantry?8:target.Building?24:42,
            Kind.Artillery=>target.Building?78:infantry?12:30,
            Kind.Tank=>infantry?26:22,
            Kind.Sentinel=>18,Kind.Base=>10,Kind.Turret=>13,_=>0
        };
    }
    public static string Role(Kind kind)=>Loc.T(kind switch
    {
        Kind.Tidebreaker=>"Water-only frigate / attacks ships and coastal ground targets / vulnerable to aircraft\nLocal guard engages visible surface threats. Tactical units return to shipyards for paid repair.",
        Kind.Aegis=>"Intercepts visible cruise missiles / needs full power / vulnerable to salvos and ground attacks",
        Kind.Atlas=>"Conventional cruise missile / range 4-10 / deploy 2s / impact 3s / needs allied vision\nTactical: advances along scouted routes toward visible buildings. Basic: fires from its current position. H holds; Q restores AI.",
        Kind.Kestrel=>"Fast air interceptor / air targets only / vulnerable to Sentinel arrays\nLocal interception protects nearby airspace. Tactical units return to drone bays for paid repair.",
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
        Kind.StormConduit=>"Bastion superweapon / charges for five minutes / calls a lightning storm on marked ground\nNeeds a vehicle factory and is Bastion technology only. Costs no credits to fire. Destroy it or cut its power to stop the charge.",
        Kind.MissileSilo=>"Veil superweapon / charges for seven minutes / launches an interceptable tactical warhead\nNeeds a vehicle factory and is Veil technology only. The missile is visible for eight seconds and Aegis or Sentinel fire can shoot it down. Destroy the silo or cut its power to stop the charge.",
        Kind.ChronoChamber=>"Veil superweapon / charges for four minutes / shifts the six nearest ground units to marked terrain\nVeil technology only. The arrival point and every traveller are marked for two seconds first. Destroy the chamber or cut its power to stop the charge.",
        Kind.FieldEmitter=>"Bastion superweapon / charges for three minutes / raises a damage-proof dome over four tiles\nBastion technology only. Friendly units and buildings inside take no damage for twelve seconds. Destroy the emitter or attack elsewhere.",
        _=>""
    });
}
