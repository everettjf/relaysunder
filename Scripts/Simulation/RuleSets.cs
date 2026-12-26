// RuleSets.cs — 定义电脑策略性格及生产、扩张和威胁响应参数。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：Get、OpeningObjective、TryRuleExpansion。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;

namespace SignalFront;
/// <summary>电脑规则性格的稳定标识。</summary>
// Air, Naval and Fortress were added with revision 35 (0.13.0) and are appended: stored values of the first four
// never change, and no earlier save, replay or lobby file contains the new ones.
public enum RuleSet { Balanced, Rush, Counterattack, Expansion, Air, Naval, Fortress }
/// <summary>电脑规则性格对应的生产、扩张和战术参数。</summary>
// AirWing: extra strike aircraft of each kind beyond the single one every personality fields (and two more raiders
// per point). Fleet: extra warships beyond the ordinary two. Turrets: extra gun turrets beyond the difficulty's target.
public sealed record RuleProfile(float StrikeAt,int SquadSize,int SquadMaximum,int RecruitShift,int Reserve,int HomeGuardCount,int AirWing=0,int Fleet=0,int Turrets=0);
/// <summary>定义电脑策略性格及生产、扩张和威胁响应参数。</summary>
public static class RuleSets
{
    public const int Version=1;
    public static RuleProfile Get(RuleSet style)=>style switch
    {
        RuleSet.Rush=>new(90,3,5,-15,0,0),
        RuleSet.Counterattack=>new(210,6,8,10,150,2),
        RuleSet.Expansion=>new(180,4,6,15,100,1),
        // Air: a normal ground opening, then a strike wing three deep in each role and six raiders.
        RuleSet.Air=>new(170,4,6,0,0,1,AirWing:2),
        // Naval: five warships where the map has a sea lane; on a land map it plays as Balanced.
        RuleSet.Naval=>new(165,4,6,5,0,1,Fleet:3),
        // Fortress: late, heavy strikes from behind three extra turrets and a standing home guard.
        RuleSet.Fortress=>new(240,6,8,10,150,3,Turrets:3),
        _=>new(150,4,6,0,0,0)
    };
}
// 本分文件负责：定义电脑策略性格及生产、扩张和威胁响应参数；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    /// <summary>The computer's personality in a two-side quick skirmish, which has no participant seats (0.13.0).
    /// Persisted with the world and mixed into the hash when it is not Balanced; older saves and replays omit it.</summary>
    public RuleSet OpponentStyle { get; set; }
    public RuleSet RuleSetFor(int owner)=>Participants?.Players[owner].RuleSet??(owner==1?OpponentStyle:RuleSet.Balanced);
    private RuleProfile RulesFor(int owner)=>RuleSets.Get(RuleSetFor(owner));
    /// <summary>Income multiplier from the seat's handicap; exactly 1 for every world without one.</summary>
    public float IncomeScale(int owner)=>Participants==null?1:1+Participants.Players[owner].IncomeShift/100f;
    private float GroundStrikeAt(int owner)=>RulesFor(owner).StrikeAt;
    // Quick-match policy belongs to the world so a save or replay resumes the same operation.
    internal bool TerritorialOpening { get; set; }
    private const string OpeningAdvanceReason = "Contest the relay and forward economy";
    internal float AssaultTime => (Difficulty == OpponentDifficulty.Relaxed ? 16 : 14) * 60;
    private bool UsesTerritorialOpening(int team) => TerritorialOpening && ComputerEnabled && team == 1 &&
        Participants == null && Mission == null;
    private bool StagingOpening(int team) => UsesTerritorialOpening(team) && Time < AssaultTime;
    // The vanguard marches first. The heavier ground column and strike aircraft follow in turn.
    private bool StageUnit(Unit unit) => UsesTerritorialOpening(unit.Team) &&
        Time < AssaultTime + (unit.Airborne ? 60 : unit.Kind is Kind.Infantry or Kind.Rocket ? 0 : 30);
    private Vector2 OpeningObjective(Unit unit)
    {
        if (Time < 7 * 60) return RelayPosition;
        var core = EnemyBase(unit.Team).Position;
        // Two rifle squads can probe the approach to the known starting site. Only rule-assigned
        // rifle squads compete for those slots, so defenders and explicit orders stay in place.
        if (unit.Kind == Kind.Infantry && Units.Count(u => u.Team == unit.Team && u.Ready &&
                u.Kind == Kind.Infantry && u.Id < unit.Id && u.Source == "Rules" && u.Reason == OpeningAdvanceReason) < 2)
            return core + (RelayPosition-core).Normalized() * 8;
        var economy = Units.Where(u => u.Ready && AreHostile(unit.Team,u.Team) &&
                u.Kind is Kind.Refinery or Kind.Harvester && CanSee(unit.Team,u) &&
                u.Position.DistanceSquaredTo(core) >= 16 * 16)
            .OrderBy(u => u.Position.DistanceSquaredTo(RelayPosition)).ThenBy(u => u.Id).FirstOrDefault();
        if(economy!=null)return economy.Position;
        // Once the relay is secure, two ground front-liners probe the known approach to the
        // starting sector before the timed main assault. Others hold the midfield. The probe
        // uses no hidden enemy positions and leaves the relay garrison in place.
        var approach=core+(RelayPosition-core).Normalized()*8;
        if(Time>=8*60&&AreAllied(RelayOwner,unit.Team)&&unit.Kind is (Kind.Rocket or Kind.Tank or Kind.PrismTank)&&
            Units.Count(u=>u.Team==unit.Team&&u.Ready&&u.Id<unit.Id&&u.Kind is (Kind.Rocket or Kind.Tank or Kind.PrismTank)&&
                u.Source=="Rules"&&u.Reason==OpeningAdvanceReason&&u.Goal.DistanceSquaredTo(approach)<4)<2)
            return approach;
        return RelayPosition;
    }
    private void OrderBaseAdvance(Unit unit,string reason)
    {
        if (StageUnit(unit))
            RuleOrder(unit,"advance",OpeningObjective(unit),OpeningAdvanceReason);
        else
            RuleOrder(unit,"advance",EnemyBase(unit.Team).Position,reason);
    }
    // Reassess only our own standing mission. Combat still resolves normally around the front.
    private void UpdateOpeningAdvance(Unit unit,bool critical)
    {
        if (unit.Reason != OpeningAdvanceReason || unit.Source != "Rules" || critical ||
            unit.Action != "advance" || TickIndex % 150 != unit.Id % 150 || !ComputerEnabled) return;
        if (!StageUnit(unit))
        {
            OrderBaseAdvance(unit,unit.Airborne ? "Standing mission: strike enemy sector" : GroundStrikeReason);
            return;
        }
        var goal = OpeningObjective(unit);
        if (unit.Goal.DistanceSquaredTo(goal) > 4) RuleOrder(unit,"advance",goal,OpeningAdvanceReason);
    }
    private bool HomeThreatened(int owner)=>Units.Any(u=>u.Ready&&u.Armed&&AreHostile(owner,u.Team)&&CanSee(owner,u)&&
        u.Position.DistanceSquaredTo(Base(owner).Position)<=100);
    private void TryRuleExpansion(int owner)
    {
        // Contesting forward ore is the design's second phase, so every personality but Rush expands
        // once it can afford to. Measured over 21 automated matches, gating this on RuleSet.Expansion
        // alone left the whole phase out of the match: the computer reached a second refinery once.
        if(RuleSetFor(owner)==RuleSet.Rush&&StrategyFor(owner)?.Expand!=true)return;
        if(Time<75||HomeThreatened(owner)||Teams[owner].Credits<650||!Has(owner,Kind.Factory))return;
        // Explore before spending: this never selects an unobserved mineral field.
        var field=Ores.Where(o=>IsExplored(owner,o.Position)&&KnownOreAmount(owner,o)>0&&
            !Units.Any(u=>u.Team==owner&&u.Alive&&u.Kind==Kind.Refinery&&u.Position.DistanceTo(o.Position)<5))
            .OrderBy(o=>o.Position.DistanceSquaredTo(Base(owner).Position)).FirstOrDefault();
        if(field==null)return;
        for(int radius=2;radius<=4;radius++)
        foreach(var direction in new[]{Vector2.Left,Vector2.Right,Vector2.Up,Vector2.Down})
            if(Build(owner,Kind.Refinery,field.Position+direction*radius,out _))return;
    }
}
