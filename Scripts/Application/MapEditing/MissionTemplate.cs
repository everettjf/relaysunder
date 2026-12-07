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
public enum MissionGoal { DestroyCore, HoldOut, Escort }

/// <summary>Positions in map cells for the player-controlled cargo vehicle and delivery area.</summary>
public sealed record MissionEscort(MissionPoint Start,MissionPoint Destination,float Radius=3);

public static class MissionTemplate
{
    /// <summary>A playable mission for a two-player custom map, or a reason it cannot be made.</summary>
    public static MissionDefinition? Build(CustomMap map,string title,string briefing,MissionGoal goal,int minutes,bool enemyBuilds,
        Faction player,Faction enemy,out string problem,MissionEscort? escort=null,IReadOnlyList<MissionTrigger>? authoredTriggers=null)
    {
        problem="";
        if(map.Definition.Players!=2){problem="Missions use two-player maps.";return null;}
        minutes=Math.Clamp(minutes,1,30);
        string id=IdForMap(map.Id);
        var objectives=new List<MissionObjective>();
        var spawns=new List<MissionSpawn>();
        var triggers=new List<MissionTrigger>
        {
            new("intro",new MissionCondition("time",Seconds:1),new[]{new MissionAction("message",Text:goal switch
            {
                MissionGoal.HoldOut=>"Hold out until relieved.",
                MissionGoal.Escort=>"Escort the cargo vehicle to the delivery area.",
                _=>"Destroy the enemy command core."
            })})
        };
        if(goal==MissionGoal.HoldOut)
        {
            objectives.Add(new("hold",$"Hold out for {minutes} minutes","survive",Seconds:minutes*60));
            triggers.AddRange(Waves(minutes));
        }
        else if(goal==MissionGoal.Escort)
        {
            if(escort==null){problem="Pick the escort start and delivery area.";return null;}
            const string tag="escort-cargo";
            spawns.Add(new(0,nameof(Kind.Harvester),escort.Start,tag));
            objectives.Add(new("escort","Escort the cargo vehicle to the delivery area.","reach",Tag:tag,At:escort.Destination,Radius:escort.Radius));
        }
        else objectives.Add(new("core","Destroy the enemy command core","destroy-core",Team:1));
        if(authoredTriggers!=null)triggers.AddRange(authoredTriggers);
        var mission=new MissionDefinition(MissionDefinition.CurrentFormat,id,
            string.IsNullOrWhiteSpace(title)?map.Definition.Name:title.Trim()[..Math.Min(80,title.Trim().Length)],
            briefing.Length>2000?briefing[..2000]:briefing,null,map.Id,player.ToString(),enemy.ToString(),
            goal==MissionGoal.HoldOut?3500:2500,enemyBuilds,0,spawns.ToArray(),objectives.ToArray(),triggers.ToArray());
        problem=mission.Validate();
        if(problem==""&&(escort!=null||authoredTriggers?.Count>0))
            problem=CheckPositions(map,escort,authoredTriggers??Array.Empty<MissionTrigger>());
        return problem==""?mission:null;
    }

    public static string IdForMap(string mapId)=>"custom-"+mapId[..Math.Min(12,mapId.Length)];

    private static string CheckPositions(CustomMap map,MissionEscort? escort,IReadOnlyList<MissionTrigger> triggers)
    {
        bool Inside(MissionPoint point)=>point.Anchor=="map"&&point.X>=0&&point.X<map.Definition.Width&&point.Y>=0&&point.Y<map.Definition.Height;
        if(triggers.Any(trigger=>trigger.When.At is {} area&&!Inside(area)||
            trigger.Actions.Any(action=>action.At is {} point&&!Inside(point))))
            return "A trigger point is outside the map.";
        if(escort==null&&triggers.All(trigger=>trigger.Actions.All(action=>action.Type!="reinforce")))return "";
        var world=MapPlayability.CreateWorld(map);
        world.ComputerEnabled=false;
        world.Tick(1f/30);
        bool Walkable(MissionPoint point)=>Inside(point)&&world.Walkable(Simulation.Cell(world.MissionPointAt(point)));
        if(triggers.Any(trigger=>trigger.Actions.Any(action=>action.Type=="reinforce"&&!Walkable(action.At!))))
            return "Choose a walkable reinforcement point.";
        if(escort!=null&&(!Walkable(escort.Start)||!Walkable(escort.Destination)||
            world.MissionPointAt(escort.Start).DistanceTo(world.MissionPointAt(escort.Destination))<=escort.Radius||
            world.FindPath(world.MissionPointAt(escort.Start),world.MissionPointAt(escort.Destination)).Count==0))
            return "Choose separate walkable escort points connected by a land route.";
        return "";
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
