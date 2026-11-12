// Patrol.cs — 巡逻：单位在下令时的位置与一个或多个巡逻点之间循环攻击移动。
// 学习顺序：Scripts/Simulation.cs（Order、StartQueuedOrder）→ Scripts/Simulation/RuleCapabilities.cs（QueuedAdvance）→ 当前文件。
// 使用方式：Simulation 的分文件共享同一世界状态；外部意图经 IBattleCommands 的 PatrolCommand 进入，回放以 wire 动作 "patrol" 记录并重放。
// 阅读入口：CanPatrol、PatrolOrder、StartPatrolLeg。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;

// A patrol is not a new unit state. It is one queued order whose wire action is "patrol": when it starts, the unit
// runs an ordinary attack-move ("advance") to the point and a new "patrol" entry for the place it set out from goes
// to the back of the queue. The queue therefore cycles for ever through the origin and every Shift-added point, the
// existing snapshot (QueuedOrderSnapshot keeps the action string) saves it unchanged, and any other player order
// clears it exactly as it clears a Shift queue. No earlier replay or save contains the action, so no revision gate
// is needed for old data; worlds whose rules predate queued attack-moves (revision 30) refuse it because their
// advance never hands over to the next entry.
public sealed partial class Simulation
{
    public const string PatrolAction="patrol";
    private const float MinimumPatrolLeg=1.5f;

    /// <summary>Whether this unit may be given a patrol under the world's rules. Read-only; game thread.</summary>
    public bool CanPatrol(Unit unit)=>Rules.QueuedAdvance&&unit.Alive&&unit.Ready&&!unit.Building&&unit.Kind!=Kind.Harvester;

    // Called from Order for the "patrol" wire action. queue=false replaces the unit's plan; queue=true adds a point.
    private bool PatrolOrder(Unit u,Vector2 goal,string reason,bool manual,bool queue,bool record)
    {
        if(!CanPatrol(u)||!goal.IsFinite()||goal.X<0||goal.Y<0||goal.X>=Width||goal.Y>=Height)return false;
        // One slot stays free for the return leg that StartPatrolLeg appends.
        if(queue&&u.Orders.Count>=MaxQueuedOrders-1)return false;
        if(!queue)
        {
            if(u.Position.DistanceSquaredTo(goal)<MinimumPatrolLeg*MinimumPatrolLeg)return false;
            // The same clearing a plain Stop performs (alerts, guard, office and bridge missions, the old queue).
            if(!Order(u,"hold",-1,u.Position,reason,manual,false,record:false))return false;
        }
        if(manual&&record)RecordReplay(u,PatrolAction,-1,goal,reason,queue);
        u.Orders.Add(new QueuedOrder(PatrolAction,-1,goal));
        u.LockUntil=float.PositiveInfinity;
        u.ServiceBay=-1;
        if(u.Path.Count==0&&u.CurrentAction==UnitAction.Hold)StartQueuedOrder(u);
        return true;
    }

    // Called by StartQueuedOrder after the entry was removed: returns the action the unit actually runs.
    private string StartPatrolLeg(Unit u)
    {
        if(u.Orders.Count<MaxQueuedOrders)u.Orders.Add(new QueuedOrder(PatrolAction,-1,u.Position));
        return "advance";
    }

    /// <summary>True while the unit's plan contains a patrol leg; used by the interface to label the mission.</summary>
    public static bool Patrolling(Unit unit)
    {
        foreach(var order in unit.Orders)if(order.Action==PatrolAction)return true;
        return false;
    }
}
