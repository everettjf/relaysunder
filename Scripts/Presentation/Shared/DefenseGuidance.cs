// DefenseGuidance.cs — 只依据本方和可见敌情生成建议，不自动下令。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Observe、Heading、Counter、Debrief。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Linq;
namespace SignalFront;

/// <summary>用于生成基地防御建议的可见威胁摘要。</summary>
public enum HomeThreat { None, Aircraft, Siege, Armor, Infantry }

// Player advice uses only their own forces and currently visible contacts. It never gives orders.
public static class DefenseGuidance
{
    // Give the player time to move reserves before a visible raider reaches the core. Fog still
    // controls every contact; this radius changes advice only, never targeting or simulation AI.
    private const float ApproachWarningRadius=18f;
    public static HomeThreat Observe(Simulation sim,int team)
    {
        var home=sim.Base(team);
        var contacts=sim.Units.Where(u=>sim.AreHostile(u.Team,team)&&u.Ready&&Combat.CanTarget(u,home)&&
            u.Position.DistanceSquaredTo(home.Position)<=ApproachWarningRadius*ApproachWarningRadius&&sim.CanSee(team,u)).ToArray();
        if(contacts.Any(u=>u.Airborne))return HomeThreat.Aircraft;
        if(contacts.Any(u=>u.Kind is Kind.Artillery or Kind.Atlas or Kind.Tidebreaker))return HomeThreat.Siege;
        if(contacts.Any(u=>u.Kind==Kind.Tank))return HomeThreat.Armor;
        return contacts.Any(u=>!u.Building)?HomeThreat.Infantry:HomeThreat.None;
    }
    public static string Heading(HomeThreat threat)=>Loc.T(threat switch
    {
        HomeThreat.Aircraft=>"AIR THREAT NEAR BASE / Locate",
        HomeThreat.Siege=>"SIEGE NEAR BASE / Locate",
        HomeThreat.Armor=>"ARMOR NEAR BASE / Locate",
        _=>"ENEMY NEAR BASE / Locate"
    });
    public static string Counter(HomeThreat threat)=>Loc.T(threat switch
    {
        HomeThreat.Aircraft=>"Visible ground-attack aircraft are near your core. Build a powered Sentinel or recruit Kestrel interceptors; tanks and rockets cannot shoot aircraft.",
        HomeThreat.Siege=>"Visible siege units are near your core. Scout their firing position, move out of impact markers, and flank with mobile troops or aircraft.",
        HomeThreat.Armor=>"Visible armor is near your core. Screen rocket teams with rifles or tanks; keep them behind the frontline.",
        _=>"Visible ground troops are near your core. Keep a reserve at home and use rifles or tanks against infantry."
    });
    public static string Debrief(Simulation sim,int team)
    {
        if(sim.Winner==team)return Loc.T("Compare both economies and surviving forces before your next deployment.");
        var own=sim.Units.Where(u=>u.Team==team&&u.Ready).ToArray();
        var threat=Observe(sim,team);
        if(threat!=HomeThreat.None)return Counter(threat);
        if(!own.Any(u=>u.Kind==Kind.Refinery)||!own.Any(u=>u.Kind==Kind.Harvester))
            return Loc.T("At battle end, no complete mining chain remained. Protect a refinery and its harvesters; replace losses before spending on more combat units.");
        if(sim.Supply(team)<sim.Demand(team))
            return Loc.T("Power was insufficient at battle end. Add generation and protect power plants; low power slows production and disables full-power defenses.");
        int away=own.Count(u=>!u.Building&&u.Armed&&u.Position.DistanceSquaredTo(sim.Base(team).Position)>144);
        if(away>=3)return Loc.F("At battle end, {0} combat units were far from your core. Keep a home reserve while expanding; Home returns the camera to your base.",away);
        if(sim.Teams[team].Credits>=600)
            return Loc.T("You finished with unspent credits. Queue reinforcements before the next fight and set a rally point near the force they should support.");
        return Loc.T("Next battle: scout before committing your army, combine units that cover each other's weaknesses, and keep reinforcements near your core.");
    }
}
