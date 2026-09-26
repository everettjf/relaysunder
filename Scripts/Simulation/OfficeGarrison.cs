// OfficeGarrison.cs — 模拟线程拥有的办公楼驻军集合与进出边界。
// 学习顺序：Core/OfficePlot.cs → 当前聚合 → UnitModels.cs 与 Core/Snapshots/UnitSnapshot.cs。
// 使用方式：仅由模拟转移地面单位后调用；界面不得直接调用或修改乘员。命令与持久化经 OfficeSimulation 和 SnapshotMapping 接入；武器结算另处理。
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

/// <summary>独立于普通单位的中立建筑；第一名乘员决定归属，空楼自动中立。所有写入均在游戏线程。</summary>
public sealed class OfficeGarrison
{
    public OfficePlot Plot {get;}
    public float Health {get;private set;}
#if DIAGNOSTICS
    private float diagnosticHealthFloor;
    // Protected-load fixtures keep their authored damage stage throughout sampling.
    // This floor is neither saved nor present in production gameplay.
    internal void SetDiagnosticHealthFloor(float fraction)
    {
        if(!Alive||!float.IsFinite(fraction)||fraction<=0||fraction>1)throw new ArgumentOutOfRangeException(nameof(fraction));
        Health=diagnosticHealthFloor=Plot.MaximumHealth*fraction;
    }
#endif
    public float DisabledUntil {get;private set;}
    internal void DisableWeaponsUntil(float until)=>DisabledUntil=MathF.Max(DisabledUntil,until);
    public bool Alive=>Health>0;
    public int Owner=>occupants.Count==0?-1:occupants[0].Team;
    public IReadOnlyList<Unit> Occupants {get;}
    private readonly List<Unit> occupants=new();
    private readonly Dictionary<int,OfficeObservation> observations=new();
    internal OfficeGarrison(OfficePlot plot)
    {
        if(plot.Capacity is not (2 or 4 or 6)||!float.IsFinite(plot.MaximumHealth)||plot.MaximumHealth<=0)
            throw new ArgumentException("Invalid office definition",nameof(plot));
        Plot=plot;Health=plot.MaximumHealth;Occupants=occupants.AsReadOnly();
    }
    internal OfficeSnapshot Capture(bool includeMemory=false,bool includeEmp=false)=>new()
    {
        Id=Plot.Id,Health=Health,DisabledUntil=includeEmp?DisabledUntil:null,Occupants=occupants.Select(UnitSnapshot.Capture).ToList(),
        Observations=includeMemory?observations.Values.OrderBy(o=>o.Viewer).ToList():null
    };
    internal OfficeObservation? LastSeen(int viewer)=>observations.GetValueOrDefault(viewer);
    internal void Remember(int viewer,bool includeEmp=false)=>observations[viewer]=new(viewer,Owner,Health,Owner<0?0:Owner==viewer?occupants.Count:-1,includeEmp?DisabledUntil:null);
    // The persistence boundary must validate shape, IDs, capacity and unit state before calling this.
    internal static OfficeGarrison Restore(OfficePlot plot,OfficeSnapshot saved)
    {
        var office=new OfficeGarrison(plot){Health=saved.Health,DisabledUntil=saved.DisabledUntil??0};
        office.occupants.AddRange(saved.Occupants.Select(u=>u.Restore()));
        foreach(var observation in saved.Observations??new())office.observations.Add(observation.Viewer,observation);
        return office;
    }
    /// <summary>只判断已到达入口的可用乘员；不会传送远处步兵，不接受混合归属或嵌套乘员。</summary>
    internal bool CanEnter(Unit soldier)=>Alive&&soldier.Ready&&soldier.Team>=0&&
        soldier.Kind is Kind.Infantry or Kind.Rocket&&soldier.Passengers.Count==0&&
        occupants.Count<Plot.Capacity&&(Owner<0||Owner==soldier.Team)&&
        !occupants.Any(u=>u.Id==soldier.Id)&&soldier.Position.DistanceSquaredTo(Plot.Entrance)<=.36f;

    /// <summary>原子转移地面集合中的乘员；失败不改变集合或单位，成功使旧异步命令版本失效。</summary>
    internal bool TryEnter(Unit soldier,ICollection<Unit> ground)
    {
        if(!CanEnter(soldier)||!ground.Remove(soldier))return false;
        soldier.Path.Clear();soldier.Orders.Clear();soldier.Target=-1;
        soldier.CurrentAction=UnitAction.Hold;soldier.Goal=soldier.Position;
        soldier.Revision++;occupants.Add(soldier);return true;
    }
    /// <summary>逐人寻找经模拟寻路验证的出口；堵塞时保留原乘员，成功后再尝试下一位，避免出口重叠。</summary>
    internal int Evacuate(int owner,ICollection<Unit> ground,Func<Unit,Vector2?> legalExit)
    {
        if(!Alive||Owner!=owner)return 0;
        int count=0;
        foreach(var soldier in occupants.OrderBy(u=>u.Id).ToArray())
        {
            var exit=legalExit(soldier);
            if(exit==null||!exit.Value.IsFinite())continue;
            soldier.Position=exit.Value;soldier.Goal=exit.Value;soldier.Path.Clear();soldier.Orders.Clear();
            soldier.Target=-1;soldier.CurrentAction=UnitAction.Hold;soldier.Revision++;
            ground.Add(soldier);occupants.Remove(soldier);count++;
        }
        return count;
    }
    internal void EliminateOwner(int owner)
    {
        if(Owner!=owner)return;
        foreach(var soldier in occupants){soldier.Hp=0;soldier.Revision++;}
        occupants.Clear();
    }
    /// <summary>仅在模拟的延迟伤害结算阶段调用；返回坍塌乘员供调用方统一统计损失和失效任务。</summary>
    internal Unit[] ResolveDamage(float damage)
    {
        if(!float.IsFinite(damage)||damage<0)throw new ArgumentOutOfRangeException(nameof(damage));
        if(!Alive)return Array.Empty<Unit>();
        Health=MathF.Max(0,Health-damage);
#if DIAGNOSTICS
        Health=MathF.Max(Health,diagnosticHealthFloor);
#endif
        if(Alive)return Array.Empty<Unit>();
        var losses=occupants.OrderBy(u=>u.Id).ToArray();
        foreach(var soldier in losses){soldier.Hp=0;soldier.Revision++;}
        occupants.Clear();return losses;
    }
}
