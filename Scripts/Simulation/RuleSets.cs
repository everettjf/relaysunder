// RuleSets.cs — 定义电脑策略性格及生产、扩张和威胁响应参数。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：Get、TryRuleExpansion。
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
