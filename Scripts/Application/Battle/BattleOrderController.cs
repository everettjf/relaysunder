// BattleOrderController.cs — 把世界坐标中的选择与战术意图转成统一战斗命令。
// 学习顺序：Scripts/Application/Battle/BattleSession.cs → Commands/BattleCommand.cs → 当前文件。
// 使用方式：通过会话连接命令、查询或训练流程；保持编排与 Godot 控件、具体传输实现分离。
// 阅读入口：ControlSelection、Issue。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

/// <summary>选择集快捷操作的封闭集合，由命令控制器转换为领域命令。</summary>
public enum SelectionCommand { Stop, Guard, Deploy, Scatter }
/// <summary>一次选择集操作的汇总结果；选中数量与成功数量可能不同。GroundFireRefused 是强制攻击地面时没有攻城武器而被拒绝的单位数（revision 30）。</summary>
public readonly record struct BattleOrderResult(int Selected,int Accepted,bool Mining,bool QueueFull,string MiningMessage,int Unreachable=0,int GroundFireRefused=0);

// Owns tactical command orchestration. Views resolve screen hits; this component operates in world coordinates.
internal sealed class BattleOrderController(Simulation world,IBattleCommands commands,IBattleQueries queries)
{
    /// <summary>只对本方可用移动单位执行快捷操作，并统计实际成功的命令数。</summary>
    public int ControlSelection(int owner,IReadOnlySet<int> selected,SelectionCommand action)
    {
        int accepted=0;
        foreach(var unit in queries.SelectedUnits(owner,selected,mobileOnly:true))
        {
            BattleCommand? command=action switch
            {
                SelectionCommand.Stop=>new PlayerUnitOrder(owner,unit.Id,UnitAction.Hold,-1,unit.Position,"Stopped"),
                SelectionCommand.Guard=>new PlayerControlCommand(owner,unit.Id,PlayerControl.Guard),
                SelectionCommand.Deploy when unit.Kind is Kind.Artillery or Kind.Atlas=>new PlayerUnitOrder(owner,unit.Id,UnitAction.Hold,-1,unit.Position,"Deploying"),
                SelectionCommand.Scatter=>new PlayerControlCommand(owner,unit.Id,PlayerControl.Scatter),
                _=>null
            };
            if(command!=null&&commands.Execute(command,out _))accepted++;
        }
        return accepted;
    }

    /// <summary>根据选中单位、矿点和目标生成编队或专用命令；输入点已是世界坐标，返回实际接受数量。
    /// forceFire 是 Ctrl/Cmd 强制攻击：有目标时目标可以是己方或盟友单位，没有目标时攻城单位炮击该点，其余单位计入 GroundFireRefused。</summary>
    public BattleOrderResult Issue(int owner,IReadOnlySet<int> selected,Vector2 point,int targetId,int oreId,bool relay,bool queued,bool attackMove,bool forceFire=false)
    {
        var target=world.Get(targetId);
        var ore=world.Ores.FirstOrDefault(o=>o.Id==oreId);
        var ordered=world.Units.Where(u=>u.Alive&&u.Team==owner&&!u.Building&&selected.Contains(u.Id)).ToArray();
        if(ordered.Length==0)return new(0,0,false,false,"");
        var movers=ordered.Where(u=>!(!queued&&relay&&u.Kind is Kind.Infantry or Kind.Rocket)&&!(!queued&&u.Kind==Kind.Harvester&&ore!=null)).ToArray();
        var formation=target==null?world.FormationSlots(movers,point):new Dictionary<int,Vector2>();
        int accepted=0,unreachable=0,groundRefused=0;bool mining=false,queueFull=false;string message="";
        foreach(var unit in ordered)
        {
            // A unit is never sent against itself: with the selection force-fired on one of its own, the rest attack it.
            if(target!=null&&target.Id==unit.Id)continue;
            if(!queued&&unit.Kind is Kind.Infantry or Kind.Rocket&&relay)
            {
                if(commands.Execute(new PlayerUnitOrder(owner,unit.Id,UnitAction.Capture,20000,world.RelayPosition,"Player capture objective"),out _))accepted++;
                continue;
            }
            if(!queued&&unit.Kind==Kind.Harvester&&ore!=null)
            {
                mining=true;
                if(commands.Execute(new MiningCommand(owner,unit.Id,ore.Id),out message))accepted++;
                continue;
            }
            if(forceFire&&target==null)
            {
                // Ground fire needs weapon range, not a route to the point itself, so it bypasses the formation.
                if(!world.CanAttackGround(unit,point)){groundRefused++;continue;}
                if(commands.Execute(new PlayerUnitOrder(owner,unit.Id,UnitAction.AttackGround,-1,point,queued?"Queued player order":"Player ground fire / Q returns AI control",queued),out _))accepted++;
                else if(queued&&unit.Orders.Count>=Simulation.MaxQueuedOrders)queueFull=true;
                continue;
            }
            if(target==null&&!formation.ContainsKey(unit.Id)){unreachable++;continue;}
            var goal=target!=null?point:formation[unit.Id];
            if(commands.Execute(new PlayerUnitOrder(owner,unit.Id,target!=null&&unit.Armed?UnitAction.Attack:attackMove?UnitAction.Advance:UnitAction.Move,
                target?.Id??-1,target?.Position??goal,queued?"Queued player order":"Player objective / Q returns AI control",queued,world.SurfaceMovementRecovery&&movers.Length>1&&target==null&&!queued&&!attackMove?point:null),out _))accepted++;
            else if(queued&&unit.Orders.Count>=Simulation.MaxQueuedOrders)queueFull=true;
            else unreachable++;
        }
        return new(ordered.Length,accepted,mining,queueFull,message,unreachable,groundRefused);
    }

    /// <summary>让选中的本方机动单位在当前位置与 point 之间巡逻（queued 时追加巡逻点）。落点沿用编队槽位，
    /// 不可达或规则不支持的单位计入 Unreachable；矿车不巡逻。</summary>
    public BattleOrderResult Patrol(int owner,IReadOnlySet<int> selected,Vector2 point,bool queued)
    {
        var ordered=world.Units.Where(u=>u.Alive&&u.Team==owner&&!u.Building&&selected.Contains(u.Id)&&world.CanPatrol(u)).ToArray();
        if(ordered.Length==0)return new(0,0,false,false,"");
        var formation=world.FormationSlots(ordered,point);
        int accepted=0,unreachable=0;bool queueFull=false;
        foreach(var unit in ordered)
        {
            if(!formation.TryGetValue(unit.Id,out var goal)){unreachable++;continue;}
            if(commands.Execute(new PatrolCommand(owner,unit.Id,goal,queued),out _))accepted++;
            else if(queued&&unit.Orders.Count>=Simulation.MaxQueuedOrders-1)queueFull=true;
            else unreachable++;
        }
        return new(ordered.Length,accepted,false,queueFull,"",unreachable,0);
    }
}
