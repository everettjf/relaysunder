// ControlGroups.cs — 保存和恢复玩家控制编组。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：UseControlGroup。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：保存和恢复玩家控制编组；与同名 partial 类型共享状态。
public partial class Main
{
    private int lastRecalledGroup=-1;
    private ulong lastGroupRecallAt;
    private Simulation? groupRecallWorld;
    private void UseControlGroup(int group,bool store,ulong now,bool append=false)
    {
        if(groupRecallWorld!=sim){lastRecalledGroup=-1;groupRecallWorld=sim;}
        int key=(group+1)%10;
        if(append)
        {
            // Shift + number adds the current selection to the group without replacing it.
            var existing=groups.TryGetValue(group,out var stored)?stored:System.Array.Empty<int>();
            groups[group]=existing.Concat(sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner&&selected.Contains(u.Id)).Select(u=>u.Id))
                .Where(id=>sim.Get(id) is {Alive:true}).Distinct().ToArray();
            lastRecalledGroup=-1;lastEvent=Loc.F("Group {0} stored / {1} units.",key,groups[group].Length);
            ShowSelectionFeedback(Loc.F("Group {0} saved: {1}",key,groups[group].Length));return;
        }
        if(store)
        {
            groups[group]=sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner&&selected.Contains(u.Id)).Select(u=>u.Id).ToArray();
            lastRecalledGroup=-1;lastEvent=Loc.F("Group {0} stored / {1} units.",key,groups[group].Length);
            ShowSelectionFeedback(Loc.F("Group {0} saved: {1}",key,groups[group].Length));return;
        }
        if(!groups.TryGetValue(group,out var ids)){lastRecalledGroup=-1;lastEvent=Loc.F("Group {0} is empty. Ctrl/Cmd + {0} stores selection.",key);return;}
        var members=ids.Select(sim.Get).Where(u=>u!=null&&u.Alive&&u.Team==LocalOwner).Select(u=>u!).ToArray();
        selection.ClearTargets();foreach(var unit in members)selected.Add(unit.Id);
        bool focus=lastRecalledGroup==group&&now>=lastGroupRecallAt&&now-lastGroupRecallAt<=400;
        if(focus&&members.Length>0)
        {
            var center=Vector2.Zero;foreach(var unit in members)center+=unit.Position;center/=members.Length;
            camera.Offset+=battleCenter-Project(center);dragging=false;panningBattle=false;
        }
        lastRecalledGroup=group;lastGroupRecallAt=now;
        lastEvent=members.Length==0?Loc.F("Group {0} has no surviving units.",key):Loc.F("Group {0} / {1} selected. Double-tap {0} to locate.",key,members.Length);
        PlayUnitAcknowledgement("select");
        ShowSelectionFeedback(Loc.F("Group {0} selected: {1}",key,members.Length));
    }

    // Camera bookmarks: Ctrl/Cmd + F2-F4 stores the view centre, F2-F4 returns to it. They belong to the
    // current world only, so a loaded game or a new match starts without stale positions.
    private readonly System.Collections.Generic.Dictionary<int,Vector2> cameraBookmarks=new();
    private Simulation? bookmarkWorld;
    private void UseCameraBookmark(int slot,bool store)
    {
        if(bookmarkWorld!=sim){cameraBookmarks.Clear();bookmarkWorld=sim;}
        if(store)
        {
            cameraBookmarks[slot]=Unproject(battleCenter);
            lastEvent=Loc.F("View {0} saved. Press F{0} to return.",slot);
            ShowSelectionFeedback(Loc.F("View {0} saved",slot));return;
        }
        if(!cameraBookmarks.TryGetValue(slot,out var point)){lastEvent=Loc.F("No view saved on F{0}. Ctrl/Cmd + F{0} saves one.",slot);return;}
        camera.Offset+=battleCenter-Project(point);ClampBattleCamera();dragging=false;panningBattle=false;
    }
}
