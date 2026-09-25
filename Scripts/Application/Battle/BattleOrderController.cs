using Godot;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

public enum SelectionCommand { Stop, Guard, Deploy, Scatter }
public readonly record struct BattleOrderResult(int Selected,int Accepted,bool Mining,bool QueueFull,string MiningMessage);

// Owns tactical command orchestration. Views resolve screen hits; this component operates in world coordinates.
internal sealed class BattleOrderController(Simulation world,IBattleCommands commands,IBattleQueries queries)
{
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

    public BattleOrderResult Issue(int owner,IReadOnlySet<int> selected,Vector2 point,int targetId,int oreId,bool relay,bool queued,bool attackMove)
    {
        var target=world.Get(targetId);
        var ore=world.Ores.FirstOrDefault(o=>o.Id==oreId);
        var ordered=world.Units.Where(u=>u.Alive&&u.Team==owner&&!u.Building&&selected.Contains(u.Id)).ToArray();
        if(ordered.Length==0)return new(0,0,false,false,"");
        var movers=ordered.Where(u=>!(!queued&&relay&&u.Kind is Kind.Infantry or Kind.Rocket)&&!(!queued&&u.Kind==Kind.Harvester&&ore!=null)).ToArray();
        var formation=target==null?world.FormationSlots(movers,point):new Dictionary<int,Vector2>();
        int accepted=0;bool mining=false,queueFull=false;string message="";
        foreach(var unit in ordered)
        {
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
            if(target==null&&!formation.ContainsKey(unit.Id))continue;
            var goal=target!=null?point:formation[unit.Id];
            if(commands.Execute(new PlayerUnitOrder(owner,unit.Id,target!=null&&unit.Armed?UnitAction.Attack:attackMove?UnitAction.Advance:UnitAction.Move,
                target?.Id??-1,target?.Position??goal,queued?"Queued player order":"Player objective / Q returns AI control",queued),out _))accepted++;
            else queueFull=true;
        }
        return new(ordered.Length,accepted,mining,queueFull,message);
    }
}
