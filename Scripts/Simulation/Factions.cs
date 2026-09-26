// Factions.cs — 定义阵营身份、说明和技能选择映射。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：Description、CastSupport、TickSupport。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>阵营的稳定标识；既有数值会出现在存档中。</summary>
public enum Faction { Legacy=0, Bastion=1, Veil=2, Resonance=3 }
/// <summary>定义阵营身份、说明和技能选择映射。</summary>
public static class Factions
{
    public static readonly System.Collections.Generic.IReadOnlyList<Faction> Playable=Array.AsReadOnly(new[]{Faction.Bastion,Faction.Veil,Faction.Resonance});
    public static Faction FromChoice(int index)=>Playable[Math.Clamp(index,0,Playable.Count-1)];
    public static int ChoiceOf(Faction faction)=>faction switch{Faction.Veil=>1,Faction.Resonance=>2,_=>0};
    public static Faction DefaultOpponent(Faction faction)=>faction==Faction.Bastion?Faction.Veil:Faction.Bastion;
    public static string SourceName(Faction faction)=>faction switch{Faction.Bastion=>"Bastion Union",Faction.Veil=>"Veil Directorate",Faction.Resonance=>"Resonance Collective",_=>"Independent"};
    public static string Name(Faction faction)=>GameText.T(SourceName(faction));
    public static string Description(Faction faction)=>GameText.T(faction==Faction.Resonance?
        "Resonance Collective links settlements across contested worlds. Weaker direct fire; signal suppression halves hostile surface weapon recovery in a marked area for eight seconds. Leave the area or destroy its factory to end the effect.":faction==Faction.Bastion?
        "Bastion Union is an alliance of industrial worlds. +15% health for tanks, repair rovers, siege crawlers, missile carriers and frigates. Stronger rover repairs. Siege Pulse support.":
        "Veil Directorate commands mobile frontier fleets. +15% movement speed for combat troops, aircraft and frigates; harvesters keep normal speed. Blackout Field disables enemy buildings.");
    public static string Ability(Faction faction)=>GameText.T(faction switch{Faction.Resonance=>"Signal Suppression",Faction.Veil=>"Blackout Field",_=>"Siege Pulse"});
    public static string UnitName(Kind kind,Faction faction)=>GameText.T(kind switch
    {Kind.Tank when faction==Faction.Resonance=>"Resonator tank",Kind.Medic when faction==Faction.Resonance=>"Harmonic rover",Kind.Tank when faction==Faction.Bastion=>"Bulwark tank",Kind.Tank when faction==Faction.Veil=>"Strider tank",Kind.Medic when faction==Faction.Bastion=>"Field repair rover",Kind.Medic when faction==Faction.Veil=>"Relay rover",_=>Content.Get(kind).Name});
}
/// <summary>已施放阵营支援的状态记录。</summary>
public sealed record SupportStrike(int Team,int Caster,Vector2 Target,Faction Faction,float Activates,bool Superweapon=false);
// 本分文件负责：定义阵营身份、说明和技能选择映射；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public readonly System.Collections.Generic.List<SupportStrike> Supports=new();
    public float BuildingEfficiency(Unit building)=>building.DisabledUntil>Time?0:Efficiency(building.Team);
    public bool CastSupport(int team,Vector2 target,out string message)
    {
        var caster=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.Factory&&u.Ready&&u.DisabledUntil<=Time);
        if(Finished||caster==null){message=GameText.T("Requires an operational vehicle factory.");return false;}
        if(Efficiency(team)<1){message=GameText.T("Restore full power before calling support.");return false;}
        if(Time<Teams[team].SupportReadyAt){message=GameText.F("Support ready in {0}s.",Math.Ceiling(Teams[team].SupportReadyAt-Time));return false;}
        if(Teams[team].Credits<400){message=GameText.T("Support requires $400.");return false;}
        if(!((OfficeSignalEnabled&&Teams[team].Faction==Faction.Resonance||OfficeEmpEnabled&&Teams[team].Faction==Faction.Veil)?VisiblePowerGround(team,target):Terrain(Cell(target))&&IsVisible(team,target))){message=GameText.T("Support target must be visible terrain.");return false;}
        Teams[team].Credits-=400;Teams[team].Spent+=400;Teams[team].SupportReadyAt=Time+90;
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,"support:0",caster.Id,target.X,target.Y,"Support",false));
        Supports.Add(new(team,caster.Id,target,Teams[team].Faction,Time+2.5f));message=GameText.F("{0} called. Keep the factory operational until activation.",Factions.Ability(Teams[team].Faction));return true;
    }
    private void TickSupport()
    {
        foreach(var strike in Supports.ToArray())
        {
            var caster=Get(strike.Caster);
            if(caster==null||caster.DisabledUntil>Time||Efficiency(strike.Team)<1){Supports.Remove(strike);if(strike.Team==LocalHumanOwner)Notice=GameText.T("Support interrupted: factory or power lost.");continue;}
            if(Time<strike.Activates)continue;
            if(strike.Faction==Faction.Resonance)
            {
                if(Time>=strike.Activates+(strike.Superweapon?SignalStormDuration:SignalSuppressionSeconds))Supports.Remove(strike);
                continue;
            }
            if(strike.Faction==Faction.Veil)
            {
                foreach(var b in Units.Where(u=>u.Alive&&AreHostile(u.Team,strike.Team)&&u.Building&&u.Position.DistanceTo(strike.Target)<=2.8f))b.DisabledUntil=Math.Max(b.DisabledUntil,Time+10);
                if(OfficeEmpEnabled)
                    foreach(var office in offices.Where(o=>o.Alive&&o.Owner>=0&&AreHostile(o.Owner,strike.Team)&&OfficeDistance(o,strike.Target)<=2.8f))
                        office.DisableWeaponsUntil(Time+10);
            }
            else
            {for(int i=0;i<3;i++)Shells.Add(new(strike.Team,caster.Position,strike.Target+new Vector2((i-1)*.7f,(i-1)*.4f),Time,Time+.4f+i*.4f));}
            Supports.Remove(strike);
        }
    }
}
