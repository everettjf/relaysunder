using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private int lastRecalledGroup=-1;
    private ulong lastGroupRecallAt;
    private Simulation? groupRecallWorld;
    private void UseControlGroup(int group,bool store,ulong now)
    {
        if(groupRecallWorld!=sim){lastRecalledGroup=-1;groupRecallWorld=sim;}
        if(store)
        {
            groups[group]=sim.Units.Where(u=>u.Alive&&u.Team==0&&selected.Contains(u.Id)).Select(u=>u.Id).ToArray();
            lastRecalledGroup=-1;lastEvent=$"Group {group+1} stored / {groups[group].Length} units.";return;
        }
        if(!groups.TryGetValue(group,out var ids)){lastRecalledGroup=-1;lastEvent=$"Group {group+1} is empty. Ctrl/Cmd + {group+1} stores selection.";return;}
        var members=ids.Select(sim.Get).Where(u=>u!=null&&u.Alive&&u.Team==0).Select(u=>u!).ToArray();
        selected.Clear();foreach(var unit in members)selected.Add(unit.Id);
        bool focus=lastRecalledGroup==group&&now>=lastGroupRecallAt&&now-lastGroupRecallAt<=400;
        if(focus&&members.Length>0)
        {
            var center=Vector2.Zero;foreach(var unit in members)center+=unit.Position;center/=members.Length;
            battleOffset+=battleCenter-Project(center);dragging=false;panningBattle=false;
        }
        lastRecalledGroup=group;lastGroupRecallAt=now;
        lastEvent=members.Length==0?$"Group {group+1} has no surviving units.":$"Group {group+1} / {members.Length} selected. Double-tap {group+1} to locate.";
    }
}
