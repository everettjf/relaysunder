// MissionCatalog.cs — 读取内置战役任务（res://Campaign）与地图编辑器导出的自定义任务（user://missions），保存自定义任务与战役进度。
// 学习顺序：Scripts/Core/Campaign/MissionDefinition.cs → 当前文件 → Scripts/Presentation/Campaign/CampaignMenu.cs。
// 使用方式：只在游戏线程调用；读取失败的文件跳过并记录原因，不抛给界面。自定义任务以临时文件加改名原子写入容器内目录；进度只记录已完成的任务 id。
// 阅读入口：BuiltIn、Custom、SaveCustom、Completed、MarkCompleted、Parse。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、docs/CAMPAIGN.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace SignalFront;

public static class MissionCatalog
{
    public const string BuiltInDirectory="res://Campaign/",CustomDirectory="user://missions/";
    // Diagnostics point this at a scratch file so a capture never marks the player's own missions complete.
    public static string ProgressFile {get;set;}="user://campaign.cfg";
    public static readonly JsonSerializerOptions Options=new(){PropertyNamingPolicy=JsonNamingPolicy.CamelCase,PropertyNameCaseInsensitive=true,WriteIndented=true};
    /// <summary>Why the last listing skipped files, for the campaign menu and diagnostics.</summary>
    public static readonly List<string> Problems=new();

    public static MissionDefinition? Parse(string json,out string problem)
    {
        try
        {
            var mission=JsonSerializer.Deserialize<MissionDefinition>(json,Options);
            problem=mission==null?"Empty mission file.":mission.Validate();
            return problem==""?mission:null;
        }
        catch(Exception error){problem="Unreadable mission: "+error.Message;return null;}
    }

    private static List<MissionDefinition> Read(string directory)
    {
        var missions=new List<MissionDefinition>();
        using var dir=DirAccess.Open(directory);
        if(dir==null)return missions;
        foreach(var name in dir.GetFiles().Where(f=>f.EndsWith(".json",StringComparison.Ordinal)).OrderBy(f=>f,StringComparer.Ordinal))
        {
            var mission=Parse(FileAccess.GetFileAsString(directory+name),out var problem);
            if(mission==null){Problems.Add($"{name}: {problem}");continue;}
            if(missions.Any(m=>m.Id==mission.Id)){Problems.Add($"{name}: duplicate mission id {mission.Id}");continue;}
            missions.Add(mission);
        }
        return missions;
    }

    /// <summary>The shipped campaign, in file-name order; each mission unlocks the next.</summary>
    public static IReadOnlyList<MissionDefinition> BuiltIn(){Problems.Clear();return Read(BuiltInDirectory);}

    /// <summary>Missions exported from the map editor.</summary>
    public static IReadOnlyList<MissionDefinition> Custom()=>Read(CustomDirectory);

    /// <summary>The custom map a mission plays on (stored beside it as &lt;CustomMapId&gt;.orbmap), or null for a shipped map.</summary>
    public static CustomMap? MapFor(MissionDefinition mission)=>mission.CustomMapId==null?null:
        CustomMapStore.Read(ProjectSettings.GlobalizePath(CustomDirectory+mission.CustomMapId+".orbmap"));

    /// <summary>Save a mission, and with it the custom map it names, into the user mission folder.</summary>
    public static bool SaveCustom(MissionDefinition mission,out string message,CustomMap? map=null,string directory=CustomDirectory)
    {
        message=mission.Validate();
        if(message!="")return false;
        if(mission.CustomMapId!=map?.Id){message="A custom-map mission needs its map.";return false;}
        directory=directory.TrimEnd('/')+"/";
        DirAccess.MakeDirRecursiveAbsolute(directory);
        if(map!=null)CustomMapStore.Write(ProjectSettings.GlobalizePath(directory+map.Id+".orbmap"),map);
        string path=directory+mission.Id+".json",temporary=path+".tmp";
        using(var file=FileAccess.Open(temporary,FileAccess.ModeFlags.Write))
        {
            if(file==null){message="Could not write the mission file.";return false;}
            file.StoreString(JsonSerializer.Serialize(mission,Options));
        }
        var error=DirAccess.RenameAbsolute(temporary,path);
        message=error==Error.Ok?"":"Could not save the mission file.";
        return error==Error.Ok;
    }

    public static HashSet<string> Completed()
    {
        var config=new ConfigFile();
        if(config.Load(ProgressFile)!=Error.Ok)return new();
        return ((string[])config.GetValue("campaign","completed",Array.Empty<string>())).ToHashSet();
    }

    public static void MarkCompleted(string id)
    {
        var done=Completed();
        if(!done.Add(id))return;
        var config=new ConfigFile();config.Load(ProgressFile);
        config.SetValue("campaign","completed",done.OrderBy(x=>x,StringComparer.Ordinal).ToArray());
        config.Save(ProgressFile);
    }

    /// <summary>A shipped mission is open when it is the first or the one before it is complete.</summary>
    public static bool Unlocked(IReadOnlyList<MissionDefinition> campaign,int index,ISet<string> completed)=>
        index==0||index<campaign.Count&&completed.Contains(campaign[index-1].Id);
}
