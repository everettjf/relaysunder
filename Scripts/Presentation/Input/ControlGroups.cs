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
            groups[group]=sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner&&selected.Contains(u.Id)).Select(u=>u.Id).ToArray();
            lastRecalledGroup=-1;lastEvent=Loc.F("Group {0} stored / {1} units.",group+1,groups[group].Length);
            ShowSelectionFeedback(Loc.F("Group {0} saved: {1}",group+1,groups[group].Length));return;
        }
        if(!groups.TryGetValue(group,out var ids)){lastRecalledGroup=-1;lastEvent=Loc.F("Group {0} is empty. Ctrl/Cmd + {0} stores selection.",group+1);return;}
        var members=ids.Select(sim.Get).Where(u=>u!=null&&u.Alive&&u.Team==LocalOwner).Select(u=>u!).ToArray();
        selected.Clear();foreach(var unit in members)selected.Add(unit.Id);
        bool focus=lastRecalledGroup==group&&now>=lastGroupRecallAt&&now-lastGroupRecallAt<=400;
        if(focus&&members.Length>0)
        {
            var center=Vector2.Zero;foreach(var unit in members)center+=unit.Position;center/=members.Length;
            camera.Offset+=battleCenter-Project(center);dragging=false;panningBattle=false;
        }
        lastRecalledGroup=group;lastGroupRecallAt=now;
        lastEvent=members.Length==0?Loc.F("Group {0} has no surviving units.",group+1):Loc.F("Group {0} / {1} selected. Double-tap {0} to locate.",group+1,members.Length);
        ShowSelectionFeedback(Loc.F("Group {0} selected: {1}",group+1,members.Length));
    }
}
