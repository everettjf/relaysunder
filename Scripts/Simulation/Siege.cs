// Siege.cs — 推进炮弹飞行和命中结算。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ResolveShells。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
/// <summary>尚在飞行或等待结算的攻城炮弹状态。</summary>
public sealed record Shell(int Team,Vector2 From,Vector2 To,float Fired,float Impact,bool CruiseMissile=false,bool Warhead=false,Faction? SourceFaction=null,int SourceUnitId=-1);
// 本分文件负责：推进炮弹飞行和命中结算；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public readonly System.Collections.Generic.List<Shell> Shells=new();
    private void ResolveShells()
    {
        foreach(var shell in Shells.Where(s=>s.Impact<=Time).ToArray())
        {
            // Warheads retain their dedicated blast/radiation path. Ordinary projectiles
            // affect nearby hostile ground units and, in office revision 4, neutral/hostile offices.
            if(shell.Warhead){DetonateWarhead(shell);Shells.Remove(shell);continue;}
            foreach(var unit in Units.Where(u=>u.Alive&&u.Layer==CombatLayer.Ground&&AreHostile(u.Team,shell.Team)&&u.Position.DistanceTo(shell.To)<=.85f))
            {
                ApplyDamage(unit,Combat.Damage(new Unit{Kind=shell.CruiseMissile?Kind.Atlas:Kind.Artillery,Faction=shell.SourceFaction??Faction.Legacy,BalanceEra=Rules.BalanceEra},unit),shell.Team);
                if(Rules.ArtilleryPulse&&!shell.CruiseMissile&&shell.SourceFaction==Faction.Resonance&&unit.Alive&&unit.Armed&&!unit.Building&&
                    Get(shell.SourceUnitId) is {Ready:true,Kind:Kind.Artillery,Faction:Faction.Resonance} source&&source.Team==shell.Team&&source.DisabledUntil<=Time)
                {unit.PulseUntil=Time+2;unit.PulseSource=source.Id;unit.PulseCenter=shell.To;}
            }
            QueueOfficeShellDamage(shell);
            DamageBridgesAt(shell.To,.85f,FactionRoster.Get(shell.SourceFaction??Faction.Legacy,shell.CruiseMissile?Kind.Atlas:Kind.Artillery,Rules.BalanceEra).Weapon.StructureDamage,shell.Team);
            // The landing flash names its weapon so the presentation can size dust and scorch for a siege shell or a
            // cruise missile. Shots are presentation records: no hash, save, replay or rule reads them.
            Shots.Add(new(shell.To,shell.To,false,Time,SourceKind:shell.CruiseMissile?Kind.Atlas:Kind.Artillery,SourceFaction:shell.SourceFaction??Faction.Legacy));Shells.Remove(shell);
        }
        if(OfficeSiegeEnabled)ResolveOfficeDamage();
    }
}
