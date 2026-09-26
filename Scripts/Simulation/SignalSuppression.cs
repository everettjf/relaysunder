// SignalSuppression.cs — 从已保存支援效果推导压制、共振与武器恢复修正。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ArtilleryPulseActive、SignalSourceOperational、ResonanceFocusActive、WeaponRecoveryRate。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// 本分文件负责：从已保存支援效果推导压制、共振与武器恢复修正；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public bool ArtilleryPulseActive(Unit target)
        =>Rules.ArtilleryPulse&&target.Alive&&target.Armed&&!target.Building&&!target.Airborne&&Time<target.PulseUntil&&
            target.Position.DistanceSquaredTo(target.PulseCenter)<=.85f*.85f&&
            Get(target.PulseSource) is {Ready:true,Kind:Kind.Artillery,Faction:Faction.Resonance} source&&source.DisabledUntil<=Time&&AreHostile(source.Team,target.Team);
    public bool SignalSourceOperational(SupportStrike field)
    {
        var source=Get(field.Caster);
        return source!=null&&source.Ready&&source.DisabledUntil<=Time&&Efficiency(field.Team)>=1;
    }
    public bool ResonanceFocusActive(Unit attacker,Unit target)
    {
        if(!Rules.ResonanceFocus||(attacker.Kind!=Kind.Tank&&!(Rules.AirFocus&&attacker.Kind==Kind.Hornet))||attacker.Faction!=Faction.Resonance||!AreHostile(attacker.Team,target.Team)||
            target.Building||target.Airborne||!target.Armed)return false;
        if(ArtilleryPulseActive(target)&&Get(target.PulseSource) is {} pulseSource&&AreAllied(attacker.Team,pulseSource.Team))return true;
        foreach(var field in Supports)
        {
            if(field.Faction!=Faction.Resonance||!AreAllied(attacker.Team,field.Team)||Time<field.Activates||
                Time>=field.Activates+(field.Superweapon?SignalStormDuration:SignalSuppressionSeconds)||
                target.Position.DistanceSquaredTo(field.Target)>Mathf.Pow(field.Superweapon?SignalStormRadius:SignalSuppressionRadius,2))continue;
            if(SignalSourceOperational(field))return true;
        }
        return false;
    }
    public float DirectFireDamage(Unit attacker,Unit target)=>Combat.Damage(attacker,target)*(ResonanceFocusActive(attacker,target)?(attacker.Kind==Kind.Hornet?1.5f:1.25f):1);
    public const float SignalSuppressionSeconds=8;
    public const float SignalSuppressionRadius=2.8f;
    // Derived from the saved support records: no hidden timer, ownership change or order replacement.
    // The target may move, retreat and fire; only weapon recovery is slower inside the marked field.
    public float WeaponRecoveryRate(Unit unit)=>WeaponRecoveryRate(unit,unit.Position,true);
    // Garrison callers supply the office centre and exclude a ground-impact pulse carried in.
    // The live support record still supplies ownership, power and expiry; no extra timer is stored.
    private float WeaponRecoveryRate(Unit unit,Vector2 position,bool includeGroundPulse)
    {
        if(unit.Building||unit.Airborne||!unit.Armed)return 1;
        float rate=includeGroundPulse&&ArtilleryPulseActive(unit)?.75f:1;
        foreach(var field in Supports)
        {
            if(field.Faction!=Faction.Resonance||Time<field.Activates||Time>=field.Activates+(field.Superweapon?SignalStormDuration:SignalSuppressionSeconds)||
                !AreHostile(field.Team,unit.Team)||position.DistanceSquaredTo(field.Target)>Mathf.Pow(field.Superweapon?SignalStormRadius:SignalSuppressionRadius,2))continue;
            if(SignalSourceOperational(field))rate=Mathf.Min(rate,field.Superweapon?.25f:.5f);
        }
        return rate;
    }
}
