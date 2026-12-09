// DestructionFeedback.cs — 执行伤害并记录摧毁反馈，区分领域结果与观测计数。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ApplyDamage。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
/// <summary>单位摧毁事件的时间、位置与表现数据。</summary>
public sealed record Destruction(int Id,Vector2 Position,Kind Kind,bool Building,float At,int SeenBy);
// 本分文件负责：执行伤害并记录摧毁反馈，区分领域结果与观测计数；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public const float DestructionDuration=2.4f;
    public readonly List<Destruction> Destructions=new();
    public readonly List<Destruction> BattleScars=new();
    public readonly Dictionary<(int Attacker,int Defender),float> CombatDamage=new();
    public readonly Dictionary<int,float> ArmorPreventedDamage=new();
    // Observational counters only; never used by simulation decisions or world hashes.
    public readonly Dictionary<int,int> RaiderShots=new();
    public readonly Dictionary<int,int> RaiderFocusShots=new();
    public readonly Dictionary<int,float> RaiderFocusRawBonus=new();
    public readonly Dictionary<int,int> FragmentHits=new();
    public readonly Dictionary<int,float> FragmentDamage=new();
    public readonly Dictionary<int,float> OrbitDistance=new();
    public readonly Dictionary<int,float> MobileRepairDistance=new();
    public readonly Dictionary<int,float> RepairLinkHealing=new();
    public readonly Dictionary<int,float> RepairLinkCredits=new();
    public readonly Dictionary<int,int> SignalFocusShots=new();
    public readonly Dictionary<int,float> SignalFocusRawBonus=new();
    public bool StationaryArmored(Unit unit)=>StationaryArmorEnabled&&unit.Alive&&unit.Kind==Kind.Tank&&unit.Faction==Faction.Bastion&&unit.BraceTimer>=1.5f&&(ActualStationaryArmor?unit.Position.DistanceSquaredTo(unit.BracePosition)<.00000001f:unit.Path.Count==0&&!PathPending(unit));
#if DIAGNOSTICS
    // Report only hits accepted by the simulation, after immunity and armor checks.
    internal Action<Unit,int>? ObserveDamage;
#endif
    internal void ApplyDamage(Unit unit,float amount,int attacker=-1,bool directFire=false)
    {
        if(!unit.Alive||amount<=0)return;
        // A friendly Aegis dome makes everything inside it immune, whatever the source.
        if(Fielded(unit))return;
        if(directFire&&StationaryArmored(unit)){ArmorPreventedDamage[unit.Team]=ArmorPreventedDamage.GetValueOrDefault(unit.Team)+amount*.2f;amount*=.8f;}
        amount*=RankArmor(unit);
        if(attacker>=0)CombatDamage[(attacker,unit.Team)]=CombatDamage.GetValueOrDefault((attacker,unit.Team))+Math.Min(unit.Hp,amount);
#if DIAGNOSTICS
        ObserveDamage?.Invoke(unit,attacker);
#endif
        unit.Hp-=amount;
        if(unit.Alive){NoticeLocalAttack(unit,attacker);return;}
        if(unit.Kind!=Kind.Wall)
        {
            Teams[unit.Team].Lost++;
            if(attacker>=0&&attacker<Teams.Length&&attacker!=unit.Team)Teams[attacker].Destroyed++;
        }
        if(unit.Building)InvalidateStructureCells();
        officeEntries.Remove(unit.Id);officeAttacks.Remove(unit.Id);bridgeAttacks.Remove(unit.Id);
        // A transport goes down with its passengers: they were never in the world, and clearing the list is
        // what makes them unrecoverable rather than a ghost that could be unloaded later.
        if(unit.Passengers.Count>0)unit.Passengers.Clear();
        int seen=0;for(int owner=0;owner<Teams.Length;owner++)if(CanSee(owner,unit))seen|=1<<owner;
        Destructions.Add(new(unit.Id,unit.Position,unit.Kind,unit.Building,Time,seen));
        if(!unit.Airborne&&Terrain(Cell(unit.Position)))
        {
            BattleScars.Add(new(unit.Id,unit.Position,unit.Kind,unit.Building,Time,seen));
            if(BattleScars.Count>96)BattleScars.RemoveAt(0);
        }
        if(Destructions.Count>64)Destructions.RemoveAt(0);
    }
}
