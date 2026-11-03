// BattleObservation.cs — 按可见性和数量预算构造世界观察，避免暴露隐藏目标。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：IncomingThreats、WorldPayload、Observe。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;

/// <summary>按可见性和数量预算构造世界观察，避免暴露隐藏目标。</summary>
public static class BattleObservation
{
    // Game-thread queries: existence checks short-circuit, while observation facts
    // still count every match. Both use identical visibility and combat predicates.
    public static int TargetsInRange(Simulation sim,Unit unit)=>sim.Units.Count(enemy=>IsTargetInRange(sim,unit,enemy));
    // Loop form for the same reason as HasIncomingThreat below.
    public static bool HasTargetInRange(Simulation sim,Unit unit)
    {
        foreach(var enemy in sim.Units)if(IsTargetInRange(sim,unit,enemy))return true;
        return false;
    }
    private static bool IsTargetInRange(Simulation sim,Unit unit,Unit enemy)=>enemy.Alive&&enemy.Kind!=Kind.Wall&&sim.AreHostile(enemy.Team,unit.Team)&&sim.CanSee(unit.Team,enemy)&&Combat.CanTarget(unit,enemy)&&unit.Position.DistanceTo(enemy.Position)>=unit.MinRange&&unit.Position.DistanceTo(enemy.Position)<=unit.Range&&sim.ClearWeaponLine(unit,enemy);
    public static int IncomingThreats(Simulation sim,Unit unit)=>sim.Units.Count(enemy=>IsIncomingThreat(sim,unit,enemy));
    // A loop over the struct enumerator rather than Units.Any: per-unit rules ask this every tick, and the
    // lambda's capture and boxed enumerator were allocated on every call. Same order and short-circuit.
    public static bool HasIncomingThreat(Simulation sim,Unit unit)
    {
        foreach(var enemy in sim.Units)if(IsIncomingThreat(sim,unit,enemy))return true;
        return false;
    }
    private static bool IsIncomingThreat(Simulation sim,Unit unit,Unit enemy)=>
        enemy.Ready&&(!enemy.Building||enemy.DisabledUntil<=sim.Time)&&enemy.Armed&&Combat.CanTarget(enemy,unit)&&sim.AreHostile(enemy.Team,unit.Team)&&sim.CanSee(unit.Team,enemy)&&
        (enemy.Kind!=Kind.PhotonArray||sim.Supply(enemy.Team)>=sim.Demand(enemy.Team))&&
        enemy.Position.DistanceTo(unit.Position)>=enemy.MinRange&&enemy.Position.DistanceTo(unit.Position)<=enemy.Range&&
        sim.ClearWeaponLine(enemy,unit);
    /// <summary>单个已观察单位的值记录，包含身份、角色、生命值、位置与战斗层。</summary>
    public sealed record Observation(int id,int team,string role,int hp,float x,float y,string layer="Ground");
    public static object WorldPayload(Observation[] observed,bool compact,int team=0,MatchParticipants? participants=null)
    {
        if(participants!=null)
        {
            object Shape(Observation u)=>compact?new object[]{u.id,u.role,u.hp,u.x,u.y}:u;
            return new {owned=observed.Where(u=>u.team==team).Select(Shape).ToArray(),
                allies=observed.Where(u=>u.team!=team&&participants.AreAllied(team,u.team)).Select(Shape).ToArray(),
                enemies=observed.Where(u=>participants.AreHostile(team,u.team)).Select(Shape).ToArray()};
        }
        if(!compact)return observed;
        object[] Row(Observation u)=>new object[]{u.id,u.role,u.hp,u.x,u.y};
        return new{allies=observed.Where(u=>u.team==team).Select(Row).ToArray(),enemies=observed.Where(u=>u.team!=team).Select(Row).ToArray()};
    }
    public static Observation[] Observe(Simulation sim,Unit[] batch)
    {
        if(batch.Length==0||batch.Any(u=>u.Team!=batch[0].Team))return Array.Empty<Observation>();
        var visible=sim.Units.Where(u=>u.Alive&&sim.CanSee(batch[0].Team,u)).ToArray();
        // Round-robin observations prevent a distant batch member or a large base
        // from consuming the entire context. Existing targets remain visible-only.
        int Relevance(Unit observer,Unit candidate)
        {
            if(candidate.Id==observer.Target)return 0;
            float distance=observer.Position.DistanceTo(candidate.Position);
            if(observer.Kind==Kind.Medic&&candidate.Team==observer.Team&&candidate.Id!=observer.Id&&(candidate.Hp<candidate.MaxHp||sim.NeedsEngineeringReset(observer,candidate))&&distance<=6)return 1;
            if(observer.Armed&&Combat.CanTarget(observer,candidate)&&sim.AreHostile(candidate.Team,observer.Team)&&distance>=observer.MinRange&&distance<=observer.Range&&sim.ClearWeaponLine(observer,candidate))
                return observer.Kind==Kind.Artillery&&candidate.Building?1:2;
            return 3;
        }
        var queues=batch.Select(b=>new Queue<Unit>(visible.OrderBy(u=>Relevance(b,u))
            .ThenBy(u=>b.Position.DistanceSquaredTo(u.Position)).ThenBy(u=>u.Id))).ToArray();
        var chosen=new List<Unit>();var ids=new HashSet<int>();
        while(chosen.Count<30)
        {
            bool added=false;
            foreach(var queue in queues)
            {
                while(queue.Count>0&&ids.Contains(queue.Peek().Id))queue.Dequeue();
                if(queue.Count==0)continue;
                var unit=queue.Dequeue();ids.Add(unit.Id);chosen.Add(unit);added=true;
                if(chosen.Count==30)break;
            }
            if(!added)break;
        }
        return chosen.Select(u=>new Observation(u.Id,u.Team,u.Kind.ToString(),(int)u.Hp,MathF.Round(u.Position.X,1),MathF.Round(u.Position.Y,1),u.Layer.ToString())).ToArray();
    }
}
