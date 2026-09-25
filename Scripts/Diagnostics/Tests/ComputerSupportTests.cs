// ComputerSupportTests.cs — 回归验证：为电脑支援技能选择可见目标并计算施放预算。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：为电脑支援技能选择可见目标并计算施放预算。</summary>
public static class ComputerSupportTests
{
    /// <summary>回归验证：为电脑支援技能选择可见目标并计算施放预算；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        Simulation Ready()
        {
            var s=new Simulation(0,Faction.Bastion,Faction.Veil,expandedMap:false){Time=200};
            s.Rocks.Clear();s.MutableUnits.RemoveAll(u=>!u.Building);s.Teams[1].Credits=500;
            s.Spawn(1,Kind.Factory,new(19,13));s.Spawn(1,Kind.Refinery,new(21,13));
            s.Spawn(1,Kind.Barracks,new(19,16));s.Spawn(1,Kind.PowerPlant,new(23,13));
            s.Spawn(1,Kind.DroneBay,new(23,10));s.Spawn(1,Kind.PowerPlant,new(23,16));
            s.Spawn(1,Kind.Harvester,new(20,12));s.Spawn(1,Kind.Harvester,new(21,12));
            for(int i=0;i<4;i++)s.Spawn(1,Kind.Infantry,new(19+i,14));
            s.Spawn(1,Kind.Wisp,new(15,8));s.Spawn(0,Kind.PowerPlant,new(13,8));
            s.RefreshVision();return s;
        }
        var resonance=Ready();resonance.Teams[1].Faction=Faction.Resonance;
        foreach(var unit in resonance.Units.Where(u=>u.Team==1))unit.Faction=Faction.Resonance;
        check(resonance.ComputerSupportTarget(1)==null,"Resonance does not spend suppression on buildings");
        resonance.Spawn(1,Kind.Tank,new(15,9));resonance.Spawn(0,Kind.Tank,new(13,8));resonance.Spawn(0,Kind.Rocket,new(14,8));resonance.RefreshVision();
        check(resonance.ComputerSupportTarget(1) is {Building:false,Armed:true},"Resonance targets a visible hostile surface cluster with nearby allied firepower");
        var resumed=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(resonance.Snapshot())));
        check(resumed.ParticipantRulesRevision==3&&resumed.ComputerSupportTarget(1)?.Kind==resonance.ComputerSupportTarget(1)?.Kind,"classic Resonance save preserves its targeting revision");
        resonance.ParticipantRulesRevision=2;
        check(resonance.ComputerSupportTarget(1)?.Building==true,"archived Resonance rules preserve their old support target for replay");
        var defense=Ready();defense.Teams[1].Faction=Faction.Resonance;
        var raider=defense.Spawn(0,Kind.Tank,defense.Base(1).Position+new Vector2(-2,0));defense.RefreshVision();
        check(defense.ComputerSupportReserve(1,raider)==400&&defense.SupportCastBudget(1,raider)==400,"defensive suppression prioritizes actual cast cost with nearby counterattack army");
        defense.DefensiveSuppressionBudget=false;
        check(defense.ComputerSupportReserve(1,raider)==0&&defense.SupportCastBudget(1,raider)>=650,"archived support budget keeps emergency reserve release");
        defense.DefensiveSuppressionBudget=true;
        raider.Position=defense.Base(1).Position+new Vector2(-9,0);
        foreach(var unit in defense.Units.Where(u=>u.Team==1&&!u.Building&&u.Armed))unit.Position=raider.Position+Vector2.Right;
        defense.RefreshVision();
        check(defense.DefensiveSuppression(1,raider),"suppression field overlapping base defense perimeter qualifies for defensive budget");
        raider.Position=defense.Base(1).Position+new Vector2(-11,0);
        defense.RefreshVision();
        check(!defense.DefensiveSuppression(1,raider),"distant suppression target retains normal operating reserve");
        var composition=Ready();
        check(composition.ComputerVehicleChoice(1)==Kind.Tank,"factory first establishes a tank screen");
        composition.Spawn(1,Kind.Tank,new(18,14));composition.Spawn(1,Kind.Tank,new(18,15));
        check(composition.ComputerVehicleChoice(1)==Kind.Medic,"factory fills missing repair role after tank screen");
        var repair=composition.Spawn(1,Kind.Medic,new(18,16));composition.RefreshVision();
        check(composition.ComputerVehicleChoice(1)==Kind.Artillery,"scouted structures motivate siege behind tank screen");
        var factory=composition.Units.First(u=>u.Team==1&&u.Kind==Kind.Factory);factory.Queue.Add(new(Kind.Artillery));
        check(composition.ComputerVehicleChoice(1)==Kind.Tank,"queued siege counts toward composition instead of duplicate orders");
        repair.Hp=0;
        check(composition.ComputerVehicleChoice(1)==Kind.Medic,"lost repair role is replenished independently of production counter");
        composition.MutableUnits.RemoveAll(u=>u.Team==0);factory.Queue.Clear();repair.Hp=repair.MaxHp;
        composition.Spawn(1,Kind.Tank,new(18,12));composition.Spawn(1,Kind.Tank,new(18,13));
        composition.ParticipantRulesRevision=6;composition.RefreshVision();
        check(composition.ComputerVehicleChoice(1)==Kind.Tank,"revision six keeps scouting requirement for first artillery");
        composition.ParticipantRulesRevision=7;
        check(composition.ComputerVehicleChoice(1)==Kind.Artillery,"four tank screen prepares first artillery without hidden enemy knowledge");
        factory.Queue.Add(new(Kind.Artillery));
        check(composition.ComputerVehicleChoice(1)==Kind.Tank,"baseline siege preparation stops after one queued artillery");
        var coverage=Ready();coverage.Teams[1].Faction=Faction.Resonance;
        coverage.Spawn(1,Kind.Wisp,new(10,10));coverage.Spawn(1,Kind.Wisp,new(18,10));
        coverage.Spawn(1,Kind.Infantry,new(10,12));
        var coveringTank=coverage.Spawn(1,Kind.Tank,new(18,12));coveringTank.Faction=Faction.Resonance;
        var farCluster=coverage.Spawn(0,Kind.Tank,new(10,10));coverage.Spawn(0,Kind.Rocket,new(11,10));
        var nearCluster=coverage.Spawn(0,Kind.Tank,new(18,10));coverage.Spawn(0,Kind.Rocket,new(19,10));coverage.RefreshVision();
        coverage.ParticipantRulesRevision=8;
        check(coverage.ComputerSupportTarget(1)?.Id==farCluster.Id,"archived support tie uses stable target id");
        coverage.ParticipantRulesRevision=9;
        check(coverage.ComputerSupportTarget(1)?.Id==nearCluster.Id,"equal suppression clusters prefer existing Resonance tank firing coverage");
        var s=Ready();var target=s.ComputerSupportTarget(1);
        check(target?.Kind==Kind.PowerPlant&&s.ComputerSupportReserve(1,target)==650,"support budget: visible generator and established army justify cast savings");
        s.Tick(.1f);
        check(s.Units.Where(u=>u.Team==1&&u.Kind is Kind.Factory or Kind.Barracks).All(u=>u.Queue.Count==0)&&s.Supports.Count==0,
            "support budget: ground production preserves incomplete support fund");
        // One director turn, however long the profile's cadence is: the requirement is that a charged
        // strike is paid for, not that it happens inside the three-second cadence Standard used to have.
        // The credits cover the director's own rule-set expansion first ($650 triggers it, $300 for the
        // forward refinery) and leave exactly the $650 cast budget: with the doubled structure radius that
        // expansion now finds a legal site where it previously failed, so the money has to include it.
        s.Teams[1].Credits=650+Content.Get(Kind.Refinery).Cost;s.Tick(Difficulties.Get(OpponentDifficulty.Standard).DirectorInterval+.1f);
        check(s.Supports.Count==1&&s.Supports[0].Target==target!.Position&&s.Teams[1].SupportReadyAt>s.Time&&s.Teams[1].Credits>=0,
            $"support budget: director pays for visible generator strike at threshold (credits {s.Teams[1].Credits:0}, target {target!.Position}, supports {s.Supports.Count}, readyAt {s.Teams[1].SupportReadyAt:0.0} vs {s.Time:0.0}, castBudget {s.SupportCastBudget(1,s.ComputerSupportTarget(1))}, supportTargetNow {(s.ComputerSupportTarget(1)==null?"none":s.ComputerSupportTarget(1)!.Kind.ToString())}, building {string.Join("|",s.Units.Where(u=>u.Team==1&&u.Building&&u.Construction>0).Select(u=>u.Kind+"@"+u.Position))})");
        check(s.ComputerSupportTarget(1)==null&&s.ComputerSupportReserve(1,s.ComputerSupportTarget(1))==0,
            "support budget: cooldown releases savings");
        s=Ready();s.Spawn(0,Kind.Tank,new(19,10));s.RefreshVision();
        check(s.ComputerSupportReserve(1,s.ComputerSupportTarget(1))==0,"support budget: visible base raid releases savings");
        s=Ready();foreach(var u in s.Units.Where(u=>u.Team==1&&!u.Building))u.Position=new(23,16);s.RefreshVision();
        check(s.ComputerSupportTarget(1)==null,"support budget: lost vision releases target instead of using explored memory");
        s=Ready();s.Units.First(u=>u.Team==1&&u.Kind==Kind.Harvester).Hp=0;
        check(s.ComputerSupportTarget(1)==null,"support budget: damaged mining economy retains priority");
        s=Ready();s.Units.First(u=>u.Team==1&&u.Kind==Kind.Factory).DisabledUntil=s.Time+10;
        check(s.ComputerSupportTarget(1)==null,"support budget: disabled caster cannot reserve money");
        s=Ready();s.Time=240;
        check(s.ComputerTechnologyReserve(1)==900&&s.ComputerSupportReserve(1,s.ComputerSupportTarget(1))==0,
            "support budget: required missile technology keeps its funding priority");
        s=Ready();s.Difficulty=OpponentDifficulty.Relaxed;
        check(s.ComputerSupportTarget(1)==null,"support budget: relaxed difficulty respects later support timing");
        // Enough for the director's rule-set expansion ($650 threshold, $300 refinery) plus the drone bay
        // the check is about: the expansion is paid first and the air building still goes up, which is the
        // behaviour under test. The support cast stays unaffordable, so nothing is spent on it.
        s=Ready();s.MutableUnits.RemoveAll(u=>u.Team==1&&u.Kind==Kind.DroneBay);
        s.Teams[1].Credits=650+Content.Get(Kind.Refinery).Cost;s.Tick(.1f);
        check(s.Units.Any(u=>u.Team==1&&u.Kind==Kind.DroneBay&&!u.Ready)&&s.Supports.Count==0,
            $"support budget: initial air infrastructure may spend before optional support (credits {s.Teams[1].Credits:0}, supports {s.Supports.Count}, building {string.Join("|",s.Units.Where(u=>u.Team==1&&u.Building&&u.Construction>0).Select(u=>u.Kind+"@"+u.Position))})");
    }
}
