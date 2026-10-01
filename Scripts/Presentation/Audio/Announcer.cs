// Announcer.cs — 战场播报：单位阵亡、建筑损失、建造完成、侧栏就绪、单位出厂、晋升、资金不足、出售、基地遇袭、建筑被占领、科技设施、断桥、雷达离线与任务目标的提示音与字幕。
// 学习顺序：Scripts/Presentation/Audio/VoiceSynthesis.cs → Scripts/Presentation/Audio/AudioFeedback.cs（PlayCue）→ 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；_Process 每帧调用 UpdateAnnouncer，只读本地玩家可见的世界状态，从不修改模拟。
// 阅读入口：UpdateAnnouncer、Announce、SetupAnnouncer。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

// The classic announcer tells the player what happened without looking: "unit lost", "construction complete",
// "unit ready". Events are detected by comparing the local player's own units and economy between frames, so
// nothing new is added to the rules. Each announcement has a cooldown, a cue (synthesized, or a recorded file
// under Assets/Audio/Voice/eva_<key>) and a caption at the top of the battlefield.
public partial class Main
{
    private Label announcerCaption=null!;
    private float announcerCaptionUntil;
    private Simulation? announcerWorld;
    private int announcerOwner=-1;
    private readonly HashSet<int> announcedOwnMobile=new(),announcedOwnStructures=new(),announcedConstructing=new(),announcedPlaced=new();
    private readonly HashSet<Destruction> announcedDestructions=new();
    private readonly Dictionary<int,int> announcedRanks=new();
    private readonly Dictionary<string,double> announcementNextAt=new();
    private int[] announcedLanes={-1,-1};
    private int announcedProduced;
    // Later systems, compared the same way: building owners seen last frame, tech sites held, bridges seen down,
    // whether the radar was online, and mission objectives done and shown.
    private readonly Dictionary<int,int> announcedBuildingOwners=new();
    private int announcedTechHeld,announcedBridgesDown,announcedObjectivesDone,announcedObjectivesShown;
    private bool announcedRadarOnline;
    private double announcementPlayedAt=-10;

    private void SetupAnnouncer()
    {
        announcerCaption=new Label{HorizontalAlignment=HorizontalAlignment.Center,MouseFilter=Control.MouseFilterEnum.Ignore,Visible=false};
        announcerCaption.AddThemeFontSizeOverride("font_size",18);
        announcerCaption.AddThemeColorOverride("font_color",new Color("f2e6b8"));
        announcerCaption.AddThemeColorOverride("font_outline_color",new Color(0,0,0,.85f));
        announcerCaption.AddThemeConstantOverride("outline_size",5);
        ui.AddChild(announcerCaption);
    }

    private static string AnnouncementText(string key)=>key switch
    {
        "unit_lost"=>"Unit lost",
        "structure_lost"=>"Structure lost",
        "construction_complete"=>"Construction complete",
        "structure_ready"=>"Structure ready",
        "unit_ready"=>"Unit ready",
        "promoted"=>"Unit promoted",
        "base_attack"=>"Our base is under attack",
        "insufficient_funds"=>"Insufficient funds",
        "structure_sold"=>"Structure sold",
        "nuclear_launch"=>"Nuclear missile launched",
        "nuclear_detected"=>"Warning: nuclear launch detected",
        "building_captured"=>"Building captured",
        "building_stolen"=>"Our building has been captured",
        "tech_captured"=>"Tech building captured",
        "bridge_destroyed"=>"Bridge destroyed",
        "radar_offline"=>"Radar offline",
        "objective_complete"=>"Objective complete",
        "new_objective"=>"New objective",
        _=>key,
    };

    /// <summary>Plays the announcer cue and shows its caption, unless the same event spoke moments ago.</summary>
    private bool Announce(string key,bool sound=true)
    {
        if(!running||replayUi.Session!=null||IsParticipantSpectator)return false;
        double now=Time.GetTicksMsec()/1000.0;
        if(announcementNextAt.TryGetValue(key,out var next)&&now<next)return false;
        announcementNextAt[key]=now+(key is "unit_lost" or "base_attack"?4:key=="unit_ready"?1.2:1.6);
        if(sound&&PlayCue("eva_"+key,2))announcementPlayedAt=now;
        announcerCaption.Text=Loc.T(AnnouncementText(key));
        announcerCaption.Visible=true;announcerCaptionUntil=sim.Time+2.6f;
        return true;
    }

    private void ResetAnnouncer()
    {
        announcerWorld=null;announcerOwner=-1;
        announcedOwnMobile.Clear();announcedOwnStructures.Clear();announcedConstructing.Clear();announcedPlaced.Clear();
        announcedDestructions.Clear();announcedRanks.Clear();announcementNextAt.Clear();
        announcedLanes=new[]{-1,-1};announcedProduced=0;
        announcedBuildingOwners.Clear();announcedTechHeld=announcedBridgesDown=announcedObjectivesDone=announcedObjectivesShown=0;announcedRadarOnline=false;
        if(announcerCaption!=null)announcerCaption.Visible=false;
    }

    private void UpdateAnnouncer()
    {
        if(announcerCaption==null)return;
        announcerCaption.Position=new Vector2(0,40);announcerCaption.Size=new Vector2(BattleRight,28);
        if(announcerCaption.Visible&&(!running||sim.Time>=announcerCaptionUntil))announcerCaption.Visible=false;
        if(!running||sim.Finished||replayUi.Session!=null||IsParticipantSpectator||sim.LocalHumanOwner is not { } owner){ResetAnnouncer();return;}
        bool seed=announcerWorld!=sim||announcerOwner!=owner;
        if(seed){ResetAnnouncer();announcerWorld=sim;announcerOwner=owner;}
        var economy=sim.Teams[owner];
        var events=new List<string>();
        // Losses: only deaths the rules recorded as destruction, so loading into a transport or garrisoning an
        // office (which also take a unit out of the world) never sounds like a loss.
        foreach(var destruction in sim.Destructions)
        {
            if(!announcedDestructions.Add(destruction)||seed)continue;
            if(destruction.Building?announcedOwnStructures.Contains(destruction.Id):announcedOwnMobile.Contains(destruction.Id))
                events.Add(destruction.Building?"structure_lost":"unit_lost");
        }
        announcedOwnMobile.Clear();announcedOwnStructures.Clear();
        foreach(var unit in sim.Units)
        {
            if(!unit.Alive||unit.Team!=owner)continue;
            // A wall line is not news: no "structure lost" or "construction complete" for each segment.
            if(unit.Kind==Kind.Wall)continue;
            if(unit.Building)
            {
                announcedOwnStructures.Add(unit.Id);
                if(!unit.Ready)
                {
                    // A structure dropped from a sidebar lane only unfolds; it was announced when it became ready.
                    if(announcedConstructing.Add(unit.Id)&&unit.Construction<=Simulation.PlacementBuildup+.01f)announcedPlaced.Add(unit.Id);
                }
                else if(announcedConstructing.Remove(unit.Id)&&!seed&&!announcedPlaced.Remove(unit.Id))events.Add("construction_complete");
                continue;
            }
            announcedOwnMobile.Add(unit.Id);
            int rank=sim.Rank(unit);
            if(announcedRanks.TryGetValue(unit.Id,out var before)&&rank>before&&!seed)events.Add("promoted");
            announcedRanks[unit.Id]=rank;
        }
        foreach(var gone in announcedRanks.Keys.Where(id=>!announcedOwnMobile.Contains(id)).ToArray())announcedRanks.Remove(gone);
        for(int lane=0;lane<2;lane++)
        {
            int state=economy.LaneKind[lane]>=0&&economy.LaneRemaining[lane]<=0?economy.LaneKind[lane]:-1;
            if(state>=0&&announcedLanes[lane]!=state&&!seed)events.Add("structure_ready");
            announcedLanes[lane]=state;
        }
        if(economy.Produced>announcedProduced&&!seed)events.Add("unit_ready");
        announcedProduced=economy.Produced;
        // A structure changing hands under the viewer's eyes was captured, by us or from us.
        foreach(var building in sim.Units)
        {
            if(!building.Alive||!building.Building||building.Kind==Kind.Wall||!CanView(building))continue;
            if(announcedBuildingOwners.TryGetValue(building.Id,out int before)&&before!=building.Team&&!seed)
                events.Add(building.Team==owner?"building_captured":before==owner?"building_stolen":"");
            announcedBuildingOwners[building.Id]=building.Team;
        }
        int techHeld=sim.TechSites.Count(t=>t.Owner==owner);
        if(techHeld>announcedTechHeld&&!seed)events.Add("tech_captured");
        announcedTechHeld=techHeld;
        int bridgesDown=sim.Bridges.Count(b=>!b.Intact&&ViewerExplored(b.Center));
        if(bridgesDown>announcedBridgesDown&&!seed)events.Add("bridge_destroyed");
        announcedBridgesDown=bridgesDown;
        bool hasRadar=sim.Rules.RadarStation&&sim.Units.Any(u=>u.Alive&&u.Ready&&u.Team==owner&&u.Kind==Kind.Radar);
        bool radarOnline=hasRadar&&sim.RadarOnline(owner);
        if(hasRadar&&announcedRadarOnline&&!radarOnline&&!seed)events.Add("radar_offline");
        announcedRadarOnline=radarOnline;
        if(sim.Mission is {} mission)
        {
            int done=mission.States.Count(s=>s.Value==ObjectiveState.Complete),shown=mission.Revealed.Count;
            if(done>announcedObjectivesDone&&!seed)events.Add("objective_complete");
            if(shown>announcedObjectivesShown&&!seed)events.Add("new_objective");
            announcedObjectivesDone=done;announcedObjectivesShown=shown;
        }
        if(BattleSuspended)return;
        // Losses outrank good news in the same frame; one announcement per frame keeps the voice intelligible.
        foreach(var key in new[]{"building_stolen","structure_lost","unit_lost","radar_offline","objective_complete","new_objective","building_captured",
            "tech_captured","bridge_destroyed","promoted","construction_complete","structure_ready","unit_ready"})
            if(events.Contains(key)&&Announce(key))break;
    }
}
