// MissionTemplate.cs — 把地图编辑器的任务设置（标题、简报、目标、时长、敌方模式）变成完整的任务定义，包括坚守任务的进攻波次。
// 学习顺序：Scripts/Core/Campaign/MissionDefinition.cs → 当前文件 → Scripts/Presentation/MapEditor/MapEditorMission.cs。
// 使用方式：纯函数，不读写文件、不依赖控件；导出由 MissionCatalog.SaveCustom 完成。只接受双人地图。
// 阅读入口：Build、Waves。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、docs/CAMPAIGN.md。

using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

/// <summary>编辑器可选的任务目标。</summary>
public enum MissionGoal { DestroyCore, HoldOut }

public static class MissionTemplate
{
    /// <summary>A playable mission for a two-player custom map, or a reason it cannot be made.</summary>
    public static MissionDefinition? Build(CustomMap map,string title,string briefing,MissionGoal goal,int minutes,bool enemyBuilds,
        Faction player,Faction enemy,out string problem)
    {
        problem="";
        if(map.Definition.Players!=2){problem="Missions use two-player maps.";return null;}
        minutes=Math.Clamp(minutes,1,30);
        string id="custom-"+map.Id[..Math.Min(12,map.Id.Length)];
        var objectives=new List<MissionObjective>();
        var triggers=new List<MissionTrigger>
        {
            new("intro",new MissionCondition("time",Seconds:1),new[]{new MissionAction("message",Text:goal==MissionGoal.HoldOut?"Hold out until relieved.":"Destroy the enemy command core.")})
        };
        if(goal==MissionGoal.HoldOut)
        {
            objectives.Add(new("hold",$"Hold out for {minutes} minutes","survive",Seconds:minutes*60));
            triggers.AddRange(Waves(minutes));
        }
        else objectives.Add(new("core","Destroy the enemy command core","destroy-core",Team:1));
        var mission=new MissionDefinition(MissionDefinition.CurrentFormat,id,
            string.IsNullOrWhiteSpace(title)?map.Definition.Name:title.Trim()[..Math.Min(80,title.Trim().Length)],
            briefing.Length>2000?briefing[..2000]:briefing,null,map.Id,player.ToString(),enemy.ToString(),
            goal==MissionGoal.HoldOut?3500:2500,enemyBuilds,0,Array.Empty<MissionSpawn>(),objectives.ToArray(),triggers.ToArray());
        problem=mission.Validate();
        return problem==""?mission:null;
    }

    // One wave a minute from 0:40, each a little heavier: tanks grow by one a wave, with infantry and, later, siege.
    public static IEnumerable<MissionTrigger> Waves(int minutes)
    {
        for(int wave=0;wave<minutes;wave++)
        {
            var actions=new List<MissionAction>
            {
                new("reinforce",Team:1,Kind:"Tank",Count:Math.Min(20,2+wave),At:new MissionPoint("enemy",-6,0)),
                new("reinforce",Team:1,Kind:"Infantry",Count:3,At:new MissionPoint("enemy",-7,2))
            };
            if(wave>=2)actions.Add(new("reinforce",Team:1,Kind:"Artillery",Count:Math.Min(4,wave-1),At:new MissionPoint("enemy",-8,1)));
            actions.Add(new("attack",Team:1,At:new MissionPoint("player")));
            actions.Add(new("message",Text:"Enemy attack wave incoming."));
            yield return new($"wave{wave+1}",new MissionCondition("time",Seconds:40+wave*60),actions.ToArray());
        }
    }
}
