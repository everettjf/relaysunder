// TankTactics.cs — 按固定单位身份选择坦克绕射和保持射程的移动。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：UnitRoleDescription、UnitAbilities、TryOrbitFireStep、TrySkirmishStep。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：按固定单位身份选择坦克绕射和保持射程的移动；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public string UnitRoleDescription(Faction faction,Kind kind)
        =>kind==Kind.Artillery&&faction==Faction.Veil&&Rules.PrecisionSiege?
            GameText.T("Precision siege / range 2.5-6.5 / deploy 1.25s / immediate single-target hit\nAuto-fire prefers visible buildings. Right-click an enemy to prioritize it."):Combat.Role(kind);
    public string[] UnitAbilities(Faction faction,Kind kind)
    {
        if(kind==Kind.Medic&&faction==Faction.Bastion&&Rules.EngineeringReset)return new[]{Combat.EngineeringResetDescription};
        if(kind==Kind.Medic&&faction==Faction.Veil&&Rules.MobileRepair)return new[]{Combat.MobileRepairDescription};
        if(kind==Kind.Medic&&faction==Faction.Resonance&&Rules.RepairLinks)return new[]{Combat.RepairLinkDescription};
        if(kind==Kind.Hornet&&faction==Faction.Resonance&&Rules.AirFocus)return new[]{Combat.AirFocusDescription};
        if(kind==Kind.Hornet&&faction==Faction.Bastion&&Rules.Fragmentation)return new[]{Combat.FragmentationDescription};
        if(kind==Kind.Hornet&&faction==Faction.Veil&&Rules.OrbitFire)return new[]{Combat.OrbitFireDescription};
        if(kind==Kind.Artillery&&faction==Faction.Resonance&&Rules.ArtilleryPulse)return new[]{Combat.ArtilleryPulseDescription};
        if(kind==Kind.Artillery&&faction==Faction.Veil&&Rules.PrecisionSiege)return new[]{Combat.PrecisionSiegeDescription};
        if(kind!=Kind.Tank)return System.Array.Empty<string>();
        if(faction==Faction.Bastion&&StationaryArmorEnabled)return new[]{Combat.StationaryArmorDescription};
        if(faction==Faction.Resonance&&Rules.ResonanceFocus)return new[]{Rules.ArtilleryPulse?Combat.ResonancePulseFocusDescription:Combat.ResonanceFocusDescription};
        if(faction==Faction.Veil&&Rules.TankSkirmish)return new[]{Combat.SkirmishDescription};
        return System.Array.Empty<string>();
    }
    internal bool TryOrbitFireStep(Unit aircraft,Unit enemy,float dt)
    {
        if(!Rules.OrbitFire||aircraft.Kind!=Kind.Hornet||aircraft.Faction!=Faction.Veil||
            aircraft.Action is not ("attack" or "advance")||aircraft.Cooldown<=.15f||!enemy.Alive||
            !AreHostile(aircraft.Team,enemy.Team)||!CanSee(aircraft.Team,enemy))return false;
        return TryOrbitAround(aircraft,enemy.Position,dt);
    }
    // Game-thread movement around a visible target point, also used by office windows.
    private bool TryOrbitAround(Unit aircraft,Vector2 center,float dt)
    {
        if(!Rules.OrbitFire||aircraft.Kind!=Kind.Hornet||aircraft.Faction!=Faction.Veil||aircraft.Cooldown<=.15f)return false;
        var offset=aircraft.Position-center;float radius=offset.Length();
        if(radius<.5f||radius>aircraft.Range)return false;
        // Keep range while circling; alternate direction by stable unit ID so a wing
        // can split around its target without randomness or new persistent state.
        float angle=aircraft.Speed*dt/radius*(aircraft.Id%2==0?1:-1);
        var next=center+offset.Rotated(angle);
        if(!InAirBounds(next))return false;
        OrbitDistance[aircraft.Team]=OrbitDistance.GetValueOrDefault(aircraft.Team)+aircraft.Position.DistanceTo(next);
        aircraft.Position=next;trafficMovers.Add(aircraft.Id);return true;
    }
    internal bool TrySkirmishStep(Unit tank,Unit enemy,float dt)
    {
        if(!Rules.TankSkirmish||tank.Kind!=Kind.Tank||tank.Faction!=Faction.Veil||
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
