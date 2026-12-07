// MissionDefinition.cs — 战役任务的数据定义：地图、阵营、开局部署、目标与触发器，以及结构校验。
// 学习顺序：Scripts/Core/Maps.cs → 当前文件 → Scripts/Simulation/Missions.cs → Scripts/Infrastructure/Campaign/MissionCatalog.cs。
// 使用方式：只含基础类型，便于 JSON 读写与存档内嵌；模拟只读取，不修改。新增类型字符串只能追加，旧存档按原文本解释。
// 阅读入口：MissionDefinition、MissionObjective、MissionTrigger、MissionAction、Validate。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、docs/CAMPAIGN.md。

using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

/// <summary>任务坐标的参照点：map 为地图绝对格，player/enemy 为双方指挥核心，relay 为中继站。</summary>
public sealed record MissionPoint(string Anchor="map",float X=0,float Y=0);

/// <summary>开局部署的一个单位或建筑。Tag 让目标与触发器找到它；Hold 让它原地驻守。</summary>
public sealed record MissionSpawn(int Team,string Kind,MissionPoint At,string? Tag=null,bool Hold=false);

/// <summary>
/// 任务目标。Type：destroy-tag（带 Tag 的单位全部被毁）、protect-tag（带 Tag 的单位全部被毁即失败）、destroy-core（Team 的指挥核心被毁）、
/// survive（坚持 Seconds 秒）、reach（玩家地面单位进入 At 周围 Radius 格，可按 Tag 限定护送对象）、
/// capture-tech（玩家持有 Count 座科技设施）、build（玩家拥有 Count 座 Kind）。护送对象全部阵亡时，带 Tag 的 reach 目标失败。
/// Primary 目标全部完成即胜利；Hidden 目标在触发器显示前不出现也不结算。
/// </summary>
public sealed record MissionObjective(string Id,string Text,string Type,bool Primary=true,bool Hidden=false,string? Tag=null,int Team=1,
    MissionPoint? At=null,float Radius=3,float Seconds=0,int Count=1,string? Kind=null);

/// <summary>触发条件。Type：time（任务时间达到 Seconds）、objective（Objective 已完成）、tag-destroyed（带 Tag 的单位全部被毁）、area（Team 的地面单位进入 At 周围 Radius 格）。</summary>
public sealed record MissionCondition(string Type,float Seconds=0,string? Objective=null,string? Tag=null,int Team=0,MissionPoint? At=null,float Radius=3);

/// <summary>
/// 触发动作。Type：message（显示 Text）、reinforce（为 Team 在 At 生成 Count 个 Kind，可带 Tag）、attack（Team 的武装地面单位攻击移动到 At）、
/// reveal（为玩家揭示 At 周围 Radius 格）、credits（给 Team 增加 Amount）、show-objective（显示隐藏目标 Objective）、victory、defeat。
/// </summary>
public sealed record MissionAction(string Type,string? Text=null,int Team=0,string? Kind=null,int Count=1,MissionPoint? At=null,string? Tag=null,
    float Radius=6,int Amount=0,string? Objective=null);

/// <summary>满足条件后按顺序执行一次动作。</summary>
public sealed record MissionTrigger(string Id,MissionCondition When,MissionAction[] Actions);

/// <summary>
/// 一个任务的全部内容。MapName 指向内置地图；CustomMapId 指向地图编辑器保存的自定义地图（二者择一）。
/// EnemyComputer 为 false 时敌方只按触发器行动，不自行发展。
/// </summary>
public sealed record MissionDefinition(int FormatVersion,string Id,string Title,string Briefing,string? MapName,string? CustomMapId,
    string PlayerFaction,string EnemyFaction,int StartingCredits,bool EnemyComputer,int Difficulty,
    MissionSpawn[] Spawns,MissionObjective[] Objectives,MissionTrigger[] Triggers)
{
    public const int CurrentFormat=1;
    public static readonly string[] ObjectiveTypes={"destroy-tag","protect-tag","destroy-core","survive","reach","capture-tech","build"};
    public static readonly string[] ConditionTypes={"time","objective","tag-destroyed","area"};
    public static readonly string[] ActionTypes={"message","reinforce","attack","reveal","credits","show-objective","victory","defeat"};
    public static readonly string[] Anchors={"map","player","enemy","relay"};

    /// <summary>Structural check before a mission is offered or restored; returns "" or the first problem found.</summary>
    public string Validate()
    {
        static bool Text(string? s,int max)=>!string.IsNullOrWhiteSpace(s)&&s.Length<=max;
        static bool Point(MissionPoint? p)=>p==null||Anchors.Contains(p.Anchor)&&float.IsFinite(p.X)&&float.IsFinite(p.Y)&&Math.Abs(p.X)<=1024&&Math.Abs(p.Y)<=1024;
        static bool KindName(string? k)=>k!=null&&Enum.TryParse<Kind>(k,out var kind)&&Enum.IsDefined(kind);
        static bool FactionName(string f)=>Enum.TryParse<Faction>(f,out var faction)&&faction is Faction.Bastion or Faction.Veil or Faction.Resonance;
        if(FormatVersion!=CurrentFormat)return "Unsupported mission format.";
        if(!Text(Id,64)||Id.Any(c=>!(char.IsLetterOrDigit(c)||c is '-' or '_')))return "Invalid mission id.";
        if(!Text(Title,80)||Briefing==null||Briefing.Length>2000)return "Invalid title or briefing.";
        if((MapName==null)==(CustomMapId==null))return "A mission names exactly one map.";
        if(MapName!=null&&Maps.All.All(m=>m.Name!=MapName))return "Unknown map: "+MapName;
        if(!FactionName(PlayerFaction)||!FactionName(EnemyFaction))return "Invalid faction.";
        if(StartingCredits is <0 or >100000||Difficulty is <0 or >3)return "Invalid credits or difficulty.";
        if(Spawns==null||Objectives==null||Triggers==null||Spawns.Length>200||Objectives.Length is <1 or >12||Triggers.Length>64)return "Invalid mission lists.";
        if(Spawns.Any(s=>s==null||s.Team is <0 or >1||!KindName(s.Kind)||s.At==null||!Point(s.At)||s.Tag is {Length:>32}))return "Invalid spawn.";
        var ids=Objectives.Select(o=>o?.Id).ToArray();
        if(ids.Any(id=>!Text(id,32))||ids.Distinct().Count()!=ids.Length)return "Invalid objective ids.";
        if(!Objectives.Any(o=>o.Primary))return "A mission needs a primary objective.";
        foreach(var o in Objectives)
        {
            if(!Text(o.Text,160)||!ObjectiveTypes.Contains(o.Type)||!Point(o.At)||o.Team is <0 or >1||o.Count is <1 or >100||o.Seconds is <0 or >7200||o.Radius is <=0 or >64)
                return "Invalid objective: "+o.Id;
            if(o.Type is "destroy-tag" or "protect-tag"&&!Text(o.Tag,32))return "Objective needs a tag: "+o.Id;
            if(o.Type=="reach"&&o.At==null)return "Objective needs a place: "+o.Id;
            if(o.Type=="reach"&&o.Tag!=null&&(!Text(o.Tag,32)||!Spawns.Any(s=>s.Team==0&&s.Tag==o.Tag)))
                return "Escort objective needs a player spawn with that tag: "+o.Id;
            if(o.Type=="build"&&!KindName(o.Kind))return "Objective needs a structure kind: "+o.Id;
        }
        var triggerIds=Triggers.Select(t=>t?.Id).ToArray();
        if(triggerIds.Any(id=>!Text(id,32))||triggerIds.Distinct().Count()!=triggerIds.Length)return "Invalid trigger ids.";
        foreach(var t in Triggers)
        {
            var w=t.When;
            if(w==null||!ConditionTypes.Contains(w.Type)||!Point(w.At)||w.Seconds is <0 or >7200||w.Team is <0 or >1||w.Radius is <=0 or >64)return "Invalid trigger condition: "+t.Id;
            if(w.Type=="objective"&&!ids.Contains(w.Objective))return "Trigger names an unknown objective: "+t.Id;
            if(w.Type=="tag-destroyed"&&!Text(w.Tag,32)||w.Type=="area"&&w.At==null)return "Incomplete trigger condition: "+t.Id;
            if(t.Actions==null||t.Actions.Length is <1 or >16)return "Invalid trigger actions: "+t.Id;
            foreach(var a in t.Actions)
            {
                if(a==null||!ActionTypes.Contains(a.Type)||!Point(a.At)||a.Team is <0 or >1||a.Count is <1 or >20||a.Radius is <=0 or >64||Math.Abs(a.Amount)>100000||a.Text is {Length:>240}||a.Tag is {Length:>32})
                    return "Invalid trigger action: "+t.Id;
                if(a.Type=="message"&&!Text(a.Text,240)||a.Type=="reinforce"&&(!KindName(a.Kind)||a.At==null)||a.Type is "attack" or "reveal"&&a.At==null||
                   a.Type=="show-objective"&&!ids.Contains(a.Objective))
                    return "Incomplete trigger action: "+t.Id;
            }
        }
        return "";
    }
}
