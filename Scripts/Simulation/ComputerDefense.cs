// ComputerDefense.cs — 根据观察到的威胁规划电脑地面、防空与反导建设。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：GroundDefenseTarget、HomeGuardTarget、PlannedGroundDefense、PlannedPhotonDefense。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Linq;
namespace SignalFront;
// 本分文件负责：根据观察到的威胁规划电脑地面、防空与反导建设；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    // Ground defense is what stands between an attacking army and the core. The computer opponent
    // never built any: across 21 automated matches every game ended within about seventy seconds of
    // first contact, because the attacking group walked from the midfield to a naked core. The count
    // scales with pressure so a relaxed opponent still plays the shorter, lighter match.
    internal static int GroundDefenseTarget(OpponentDifficulty difficulty)=>difficulty switch
    {
        OpponentDifficulty.Relaxed=>2,
        OpponentDifficulty.Veteran=>5,
        OpponentDifficulty.Brutal=>6,
        _=>4
    };
    // A match is not a race. Measured over 21 automated matches, the loser had zero mobile units
    // within twelve tiles of its own core at the end of every single game: both sides put the whole
    // army on the strike mission, met in the middle, and the survivor walked into an empty core.
    // Holding roughly a quarter of the mobile force back, never fewer than four units, is what turns
    // that sprint back into an assault on a defended base.
    internal const float HomeGuardRadius=10f;
    internal int HomeGuardTarget(int team)
    {
        // Harvesters are mobile but they are not an army: a guard sized from them would keep tanks
        // home to protect miners that are already behind the core.
        int armed=Units.Count(u=>u.Team==team&&u.Alive&&!u.Building&&u.Armed);
        return System.Math.Max(6,armed/3);
    }
    internal Kind? PlannedGroundDefense(int team)
    {
        // Built early enough to be finished before the standing ground strike begins at 150 seconds.
        if(Time<90||!Has(team,Kind.Barracks)||!Has(team,Kind.Refinery)||CountWithQueues(team,Kind.Harvester)<2)return null;
        int target=GroundDefenseTarget(DifficultyFor(team))+RulesFor(team).Turrets;
        if(Units.Count(u=>u.Alive&&u.Team==team&&u.Kind==Kind.Turret)>=target)return null;
        // A castable support strike is a time-critical opportunity and the turret is not: yielding the
        // director turn keeps the two from competing for the same credits in the same tick.
        var supportTarget=ComputerSupportTarget(team);
        if(supportTarget!=null&&Time>=Teams[team].SupportReadyAt&&Teams[team].Credits>=SupportCastBudget(team,supportTarget))return null;
        if(Teams[team].Credits<Content.Get(Kind.Turret).Cost+250)return null;
        int committedDemand=Units.Where(u=>u.Alive&&u.Team==team)
            .Sum(u=>System.Math.Max(0,-Content.Get(u.Kind).Power));
        if(Supply(team)<committedDemand+20)
            return Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.PowerPlant&&!u.Ready)
                ? null : Kind.PowerPlant;
        return Kind.Turret;
    }
    internal Kind? PlannedPhotonDefense(int team)
    {
        // Keep mining and mobile production ahead of an expensive static defense.
        if(Time<180 || !Has(team,Kind.Factory) || !Has(team,Kind.Refinery) ||
           CountWithQueues(team,Kind.Harvester)<2 ||
           Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.PhotonArray) ||
           Teams[team].Credits<Content.Get(Kind.PhotonArray).Cost+350) return null;
        int committedDemand=Units.Where(u=>u.Alive&&u.Team==team)
            .Sum(u=>System.Math.Max(0,-Content.Get(u.Kind).Power));
        if(Supply(team)<committedDemand+50)
            return Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.PowerPlant&&!u.Ready)
                ? null : Kind.PowerPlant;
        return Kind.PhotonArray;
    }
    internal Kind? PlannedMissileDefense(int team)
    {
        if(!Has(team,Kind.Factory)||!Has(team,Kind.Refinery)||CountWithQueues(team,Kind.Harvester)<1||
           Teams[team].Credits<Content.Get(Kind.Aegis).Cost+350||Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.Aegis))return null;
        RememberMissileThreat(team);
        if(Teams[team].MissileThreatUntil<=Time)return null;
        int committedDemand=Units.Where(u=>u.Alive&&u.Team==team).Sum(u=>System.Math.Max(0,-Content.Get(u.Kind).Power));
        if(Supply(team)<committedDemand+30)
            return Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.PowerPlant&&!u.Ready)?null:Kind.PowerPlant;
        return Kind.Aegis;
    }

    private void RememberMissileThreat(int team)
    {
        bool observed=Units.Any(u=>u.Ready&&AreHostile(u.Team,team)&&u.Kind==Kind.Atlas&&CanSee(team,u))||
            Shells.Any(s=>s.CruiseMissile&&AreHostile(s.Team,team)&&s.Fired<=Time&&s.Impact>Time&&IsVisible(team,
                s.From.Lerp(s.To,Godot.Mathf.Clamp((Time-s.Fired)/System.Math.Max(.001f,s.Impact-s.Fired),0,1))));
        if(observed)Teams[team].MissileThreatUntil=Time+60;
    }

}
