// Missions.cs — 战役任务的运行时：开局部署、目标结算、触发器动作与胜负判定，全部在固定模拟步内确定性执行。
// 学习顺序：Scripts/Core/Campaign/MissionDefinition.cs → 当前文件 → Scripts/Presentation/Battle/Campaign/MissionView.cs。
// 使用方式：创建世界后调用 StartMission（实时与回放的 create 路径相同）；TickMission 在世界阶段每半秒评估一次。任务状态随存档与世界散列保存，回放从初始快照重新推导。任务进行中关闭中继站加时轰炸。
// 阅读入口：StartMission、TickMission、ObjectiveDone、Fire、MissionPointAt。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、docs/CAMPAIGN.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

/// <summary>任务目标状态；数值随存档保存，只能追加。</summary>
public enum ObjectiveState { Active, Complete, Failed }

/// <summary>一局任务的可变状态。Definition 只读；其余集合归模拟所有，存档时深复制。</summary>
public sealed class MissionRuntime(MissionDefinition definition)
{
    public readonly MissionDefinition Definition=definition;
    public readonly Dictionary<string,ObjectiveState> States=definition.Objectives.ToDictionary(o=>o.Id,_=>ObjectiveState.Active);
    public readonly HashSet<string> Revealed=definition.Objectives.Where(o=>!o.Hidden).Select(o=>o.Id).ToHashSet();
    public readonly HashSet<string> Fired=new();
    public readonly Dictionary<string,List<int>> Tags=new();
    public float StartedAt;
    /// <summary>Messages raised by triggers, newest last, for the briefing overlay; not saved.</summary>
    public readonly List<(string Text,float At)> Messages=new();
    public MissionObjective Objective(string id)=>Definition.Objectives.First(o=>o.Id==id);
}

// A mission is a classic two-side match (the player is team 0, the opposition team 1) with a script on top:
// what stands where at the start, what has to happen to win, and what happens when. Nothing here reads the clock
// or the screen - conditions are checked every fifteenth tick from world state only - so a mission replays and
// reloads exactly like a skirmish.
public sealed partial class Simulation
{
    public MissionRuntime? Mission;
    private const int MissionCheckTicks=15;

    public Vector2 MissionPointAt(MissionPoint point)
    {
        var origin=point.Anchor switch{"player"=>Base(0).Position,"enemy"=>Base(1).Position,"relay"=>RelayPosition,_=>Vector2.Zero};
        return origin+new Vector2(point.X,point.Y);
    }

    // The nearest open cell to a requested place, so a spawn never lands in rock, water or another structure.
    private Vector2 MissionCell(Vector2 wanted,bool structure)
    {
        var center=Cell(wanted);
        for(int r=0;r<=8;r++)
            for(int dy=-r;dy<=r;dy++)for(int dx=-r;dx<=r;dx++)
            {
                if(Math.Max(Math.Abs(dx),Math.Abs(dy))!=r)continue;
                var cell=center+new Vector2I(dx,dy);
                if(!Walkable(cell))continue;
                var p=(Vector2)cell;
                if(structure?Units.Any(u=>u.Alive&&u.Building&&u.Position.DistanceTo(p)<1.5f):Units.Any(u=>u.Alive&&!u.Airborne&&u.Position.DistanceTo(p)<.8f))continue;
                return p;
            }
        return wanted;
    }

    private Unit SpawnForMission(int team,Kind kind,Vector2 wanted,string? tag,bool hold)
    {
        var unit=Spawn(team,kind,MissionCell(wanted,Content.Buildings.Contains(kind)||kind==Kind.Base));
        if(tag!=null)
        {
            if(!Mission!.Tags.TryGetValue(tag,out var list))Mission.Tags[tag]=list=new();
            list.Add(unit.Id);
        }
        if(hold&&!unit.Building){Order(unit,"hold",-1,unit.Position,"Mission post",true,record:false);unit.LockUntil=float.PositiveInfinity;}
        return unit;
    }

    /// <summary>The world a mission is played in: its map and factions with every modern rule on, mission applied.
    /// The menu, tests and replay creation all build missions through here, so they start identically.</summary>
    public static Simulation ForMission(MissionDefinition definition,CustomMap? customMap=null)
    {
        var player=Enum.Parse<Faction>(definition.PlayerFaction);var enemy=Enum.Parse<Faction>(definition.EnemyFaction);
        Simulation world;
        if(definition.CustomMapId!=null)
        {
            // Custom maps run as a two-seat participant match (the only kind they support): the player, then the
            // computer, each in an alliance of its own. The mission still decides victory and defeat.
            if(customMap==null||customMap.Id!=definition.CustomMapId)throw new ArgumentException("The mission's custom map is missing.");
            var seats=new MatchParticipants(new[]{new ParticipantConfig(0,0,ParticipantController.LocalHuman,player,0,0),new ParticipantConfig(1,1,ParticipantController.Computer,enemy,1,1)});
            world=new Simulation(participants:seats,adaptiveParticipantLayout:true,startingCredits:definition.StartingCredits,customMap:customMap,officeGarrisons:true);
        }
        else
        {
            int index=Array.FindIndex(Maps.All,m=>m.Name==definition.MapName);
            if(index<0)throw new ArgumentException("Unknown mission map: "+definition.MapName);
            world=new Simulation(index,player,enemy,startingCredits:definition.StartingCredits,wideOreFields:true,officeGarrisons:true){ModernControls=true,SurfaceMovementRecovery=true,SoftBodySpacing=true,ShapedFootprints=true,WideVehicleSpacing=true,CombinedArms=true};
        }
        world.StartMission(definition);
        return world;
    }

    /// <summary>Apply a mission to a freshly built world: credits, the opposition's mode, the opening deployment.</summary>
    public void StartMission(MissionDefinition definition)
    {
        Mission=new MissionRuntime(definition){StartedAt=Time};
        Teams[0].Credits=definition.StartingCredits;
        ComputerEnabled=definition.EnemyComputer;
        Difficulty=(OpponentDifficulty)definition.Difficulty;
        foreach(var spawn in definition.Spawns)
            SpawnForMission(spawn.Team,Enum.Parse<Kind>(spawn.Kind),MissionPointAt(spawn.At),spawn.Tag,spawn.Hold);
        RefreshVision();
    }

    private bool TagGone(string? tag)=>tag!=null&&Mission!.Tags.TryGetValue(tag,out var ids)&&ids.Count>0&&ids.All(id=>Get(id) is not {Alive:true});

    private bool UnitsNear(int team,Vector2 point,float radius,Kind? kind=null,string? tag=null)
    {
        if(tag!=null&&!Mission!.Tags.ContainsKey(tag))return false;
        var tagged=tag==null?null:Mission!.Tags[tag];
        return Units.Any(u=>u.Alive&&u.Team==team&&!u.Building&&!u.Airborne&&(kind==null||u.Kind==kind)&&
            (tagged==null||tagged.Contains(u.Id))&&u.Position.DistanceTo(point)<=radius);
    }

    private ObjectiveState ObjectiveDone(MissionObjective o)
    {
        Kind? kind=o.Kind!=null&&Enum.TryParse<Kind>(o.Kind,out var parsed)?parsed:null;
        return o.Type switch
        {
            "destroy-tag"=>TagGone(o.Tag)?ObjectiveState.Complete:ObjectiveState.Active,
            "protect-tag"=>TagGone(o.Tag)?ObjectiveState.Failed:ObjectiveState.Active,
            "destroy-core"=>Base(o.Team).Alive?ObjectiveState.Active:ObjectiveState.Complete,
            "survive"=>Time-Mission!.StartedAt>=o.Seconds?ObjectiveState.Complete:ObjectiveState.Active,
            "reach"=>TagGone(o.Tag)?ObjectiveState.Failed:
                UnitsNear(0,MissionPointAt(o.At!),o.Radius,kind,o.Tag)?ObjectiveState.Complete:ObjectiveState.Active,
            "capture-tech"=>TechSites.Count(t=>t.Owner==0)>=o.Count?ObjectiveState.Complete:ObjectiveState.Active,
            "build"=>Units.Count(u=>u.Alive&&u.Team==0&&u.Ready&&u.Kind==kind)>=o.Count?ObjectiveState.Complete:ObjectiveState.Active,
            _=>ObjectiveState.Active
        };
    }

    private bool ConditionMet(MissionCondition when)=>when.Type switch
    {
        "time"=>Time-Mission!.StartedAt>=when.Seconds,
        "objective"=>Mission!.States.GetValueOrDefault(when.Objective!)==ObjectiveState.Complete,
        "tag-destroyed"=>TagGone(when.Tag),
        "area"=>UnitsNear(when.Team,MissionPointAt(when.At!),when.Radius),
        _=>false
    };

    private void Fire(MissionAction action)
    {
        var mission=Mission!;
        switch(action.Type)
        {
            case "message":
                mission.Messages.Add((action.Text!,Time));Notice=GameText.T(action.Text!);break;
            case "reinforce":
            {
                var kind=Enum.Parse<Kind>(action.Kind!);var at=MissionPointAt(action.At!);
                for(int i=0;i<action.Count;i++)SpawnForMission(action.Team,kind,at,action.Tag,false);
                RefreshVision();break;
            }
            case "attack":
            {
                var goal=MissionPointAt(action.At!);
                foreach(var unit in Units.Where(u=>u.Alive&&u.Team==action.Team&&!u.Building&&u.Armed).OrderBy(u=>u.Id).ToArray())
                {Order(unit,"advance",-1,goal,"Mission attack",false,record:false);unit.Source="Rules";unit.LockUntil=Time+60;}
                break;
            }
            case "reveal":
            {
                var center=MissionPointAt(action.At!);int r=(int)MathF.Ceiling(action.Radius);
                for(int x=-r;x<=r;x++)for(int y=-r;y<=r;y++)
                {
                    var cell=Cell(center+new Vector2(x,y));
                    if(cell.X>=0&&cell.Y>=0&&cell.X<Width&&cell.Y<Height&&new Vector2(x,y).Length()<=action.Radius)Explored[0,cell.X,cell.Y]=true;
                }
                break;
            }
            case "credits":
                Teams[action.Team].Credits=Math.Max(0,Teams[action.Team].Credits+action.Amount);break;
            case "show-objective":
                mission.Revealed.Add(action.Objective!);break;
            case "victory":
                EndMission(true);break;
            case "defeat":
                EndMission(false);break;
        }
    }

    private void EndMission(bool won)
    {
        if(Finished)return;
        Finished=true;Winner=won?0:1;
        EndReason=GameText.T(won?"Mission accomplished":"Mission failed");
    }

    private void TickMission()
    {
        var mission=Mission;
        if(mission==null||Finished||TickIndex%MissionCheckTicks!=0)return;
        foreach(var objective in mission.Definition.Objectives)
        {
            if(!mission.Revealed.Contains(objective.Id)||mission.States[objective.Id]!=ObjectiveState.Active)continue;
            var state=ObjectiveDone(objective);
            if(state==ObjectiveState.Active)continue;
            mission.States[objective.Id]=state;
            Notice=GameText.F(state==ObjectiveState.Complete?"Objective complete: {0}":"Objective failed: {0}",GameText.T(objective.Text));
        }
        foreach(var trigger in mission.Definition.Triggers)
        {
            if(mission.Fired.Contains(trigger.Id)||!ConditionMet(trigger.When))continue;
            mission.Fired.Add(trigger.Id);
            foreach(var action in trigger.Actions){Fire(action);if(Finished)return;}
        }
        var primary=mission.Definition.Objectives.Where(o=>o.Primary).ToArray();
        if(primary.Any(o=>mission.States[o.Id]==ObjectiveState.Failed))EndMission(false);
        else if(primary.All(o=>mission.States[o.Id]==ObjectiveState.Complete))EndMission(true);
    }
}
