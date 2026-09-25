using Godot;
using System.Collections.Generic;
namespace SignalFront;
public sealed partial class Simulation
{
    public string UnitRoleDescription(Faction faction,Kind kind)
        =>kind==Kind.Artillery&&faction==Faction.Veil&&ParticipantRulesRevision>=12?
            GameText.T("Precision siege / range 2.5-6.5 / deploy 1.25s / immediate single-target hit\nAuto-fire prefers visible buildings. Right-click an enemy to prioritize it."):Combat.Role(kind);
    public string[] UnitAbilities(Faction faction,Kind kind)
    {
        if(kind==Kind.Medic&&faction==Faction.Bastion&&ParticipantRulesRevision>=20)return new[]{Combat.EngineeringResetDescription};
        if(kind==Kind.Medic&&faction==Faction.Veil&&ParticipantRulesRevision>=19)return new[]{Combat.MobileRepairDescription};
        if(kind==Kind.Medic&&faction==Faction.Resonance&&ParticipantRulesRevision>=18)return new[]{Combat.RepairLinkDescription};
        if(kind==Kind.Hornet&&faction==Faction.Resonance&&ParticipantRulesRevision>=16)return new[]{Combat.AirFocusDescription};
        if(kind==Kind.Hornet&&faction==Faction.Bastion&&ParticipantRulesRevision>=15)return new[]{Combat.FragmentationDescription};
        if(kind==Kind.Hornet&&faction==Faction.Veil&&ParticipantRulesRevision>=14)return new[]{Combat.OrbitFireDescription};
        if(kind==Kind.Artillery&&faction==Faction.Resonance&&ParticipantRulesRevision>=13)return new[]{Combat.ArtilleryPulseDescription};
        if(kind==Kind.Artillery&&faction==Faction.Veil&&ParticipantRulesRevision>=12)return new[]{Combat.PrecisionSiegeDescription};
        if(kind!=Kind.Tank)return System.Array.Empty<string>();
        if(faction==Faction.Bastion&&StationaryArmorEnabled)return new[]{Combat.StationaryArmorDescription};
        if(faction==Faction.Resonance&&ParticipantRulesRevision>=8)return new[]{ParticipantRulesRevision>=13?Combat.ResonancePulseFocusDescription:Combat.ResonanceFocusDescription};
        if(faction==Faction.Veil&&ParticipantRulesRevision>=10)return new[]{Combat.SkirmishDescription};
        return System.Array.Empty<string>();
    }
    internal bool TryOrbitFireStep(Unit aircraft,Unit enemy,float dt)
    {
        if(ParticipantRulesRevision<14||aircraft.Kind!=Kind.Hornet||aircraft.Faction!=Faction.Veil||
            aircraft.Action is not ("attack" or "advance")||aircraft.Cooldown<=.15f||!enemy.Alive||
            !AreHostile(aircraft.Team,enemy.Team)||!CanSee(aircraft.Team,enemy))return false;
        var offset=aircraft.Position-enemy.Position;float radius=offset.Length();
        if(radius<.5f||radius>aircraft.Range)return false;
        // Keep range while circling; alternate direction by stable unit ID so a wing
        // can split around its target without randomness or new persistent state.
        float angle=aircraft.Speed*dt/radius*(aircraft.Id%2==0?1:-1);
        var next=enemy.Position+offset.Rotated(angle);
        if(!InAirBounds(next))return false;
        OrbitDistance[aircraft.Team]=OrbitDistance.GetValueOrDefault(aircraft.Team)+aircraft.Position.DistanceTo(next);
        aircraft.Position=next;trafficMovers.Add(aircraft.Id);return true;
    }
    internal bool TrySkirmishStep(Unit tank,Unit enemy,float dt)
    {
        if(ParticipantRulesRevision<10||tank.Kind!=Kind.Tank||tank.Faction!=Faction.Veil||
            tank.Action is not ("attack" or "advance")||tank.Cooldown<=.2f||!enemy.Alive||
            !AreHostile(tank.Team,enemy.Team)||!CanSee(tank.Team,enemy))return false;
        var away=tank.Position-enemy.Position;
        if(away.LengthSquared()<.0001f||away.LengthSquared()>=tank.Range*tank.Range*.72f)return false;
        var next=tank.Position+away.Normalized()*tank.Speed*dt;
        if(!CanMoveTo(tank,next))return false;
        tank.Position=next;trafficMovers.Add(tank.Id);
        return true;
    }
}
