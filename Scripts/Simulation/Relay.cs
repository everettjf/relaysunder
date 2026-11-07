// Relay.cs — 推进中继站占领、视野与资源枯竭后的加时规则。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickOvertime、TickRelay、RevealRelay。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：推进中继站占领、视野与资源枯竭后的加时规则；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public Vector2 RelayPosition=>Map.Relay??new(12,10);
    public int RelayOwner=-1,RelayCapturing=-1;
    public float RelayProgress;
    public bool RelayContested;
    // Relay overtime: the design's rule for a resource-exhausted stalemate, and the reason the relay
    // matters beyond vision and forward construction. Holding it protects a core; a team that does not
    // hold it is bombarded. The threshold sits at the top of the 12-18 minute design band, so a match
    // that finishes inside the target is untouched, and it is announced 180 seconds early so it is a
    // contestable objective rather than an invisible defeat timer. Measured over 21 automated matches,
    // two reached the safety cap with seven tech buildings each after the armies had fought to a standstill.
    public const float OvertimeAnnounceSeconds=900f,OvertimeSeconds=1080f,OvertimeDps=16f;
    public bool OvertimeAnnounced=>Time>=OvertimeAnnounceSeconds;
    public bool OvertimeActive=>Time>=OvertimeSeconds;
    public bool OvertimeProtected(int team)=>AreAllied(RelayOwner,team);
    /// <summary>Whether this world's overtime also stops core repairs (rule revision 33); missions have no overtime.</summary>
    public bool OvertimeLocksCoreRepair=>Rules.OvertimeRepairLock&&Mission==null;
    /// <summary>True while overtime forbids repairing <paramref name="unit"/>: every core, protected or not, so
    /// core health only falls from the threshold on and a stalemate is decided even when the relay changes hands.
    /// Game thread; read by self-repair, repair vehicles and their target choice.</summary>
    internal bool OvertimeBlocksRepair(Unit unit)=>unit.Kind==Kind.Base&&OvertimeActive&&OvertimeLocksCoreRepair;
    private void TickOvertime(float dt)
    {
        // A mission ends on its own objectives; relay overtime would bombard cores the script relies on.
        if(Mission!=null)return;
        if(Time>=OvertimeAnnounceSeconds&&Time-dt<OvertimeAnnounceSeconds)
            Notice=GameText.F("Relay overtime in {0}s. Hold the relay or your core will be bombarded.",(int)(OvertimeSeconds-OvertimeAnnounceSeconds));
        if(Time<OvertimeSeconds)return;
        if(Time-dt<OvertimeSeconds)Notice=OvertimeLocksCoreRepair
            ?GameText.T("Relay overtime: cores can no longer be repaired, and every core that does not hold the relay is taking damage.")
            :GameText.T("Relay overtime: every core that does not hold the relay is taking damage.");
        foreach(var team in Enumerable.Range(0,Teams.Length))
        {
            if(Lifecycle!=null&&!Lifecycle.IsActive(team))continue;
            // With the relay unclaimed nobody is protected, which is what guarantees a decision.
            if(OvertimeProtected(team))continue;
            ApplyDamage(Base(team),OvertimeDps*dt);
        }
    }
    private void TickRelay(float dt)
    {
        var nearby=Units.Where(u=>u.Ready&&!u.Building&&u.Armed&&u.Position.DistanceTo(RelayPosition)<=1.5f).ToArray();
        RelayContested=nearby.Select(u=>Participants?.Players[u.Team].AllianceId??u.Team).Distinct().Count()>1;
        if(RelayContested)return;
        var infantry=nearby.FirstOrDefault(u=>u.Kind is Kind.Infantry or Kind.Rocket);
        if(infantry==null){RelayProgress=Math.Max(0,RelayProgress-dt);if(RelayProgress==0)RelayCapturing=-1;return;}
        int team=infantry.Team;
        if(AreAllied(team,RelayOwner)){RelayCapturing=-1;RelayProgress=0;return;}
        if(!AreAllied(RelayCapturing,team)){RelayCapturing=team;RelayProgress=0;}
        RelayProgress+=dt;
        if(RelayProgress>=8){RelayOwner=team;RelayProgress=0;RelayCapturing=-1;Notice=team==LocalHumanOwner?"Relay secured: vision and forward construction online.":"Enemy secured the relay.";RefreshVision();}
    }
    private void RevealRelay()
    {
        if(RelayOwner<0)return;
        for(int x=Math.Max(0,(int)RelayPosition.X-6);x<=Math.Min(Width-1,(int)RelayPosition.X+6);x++)
        for(int y=Math.Max(0,(int)RelayPosition.Y-6);y<=Math.Min(Height-1,(int)RelayPosition.Y+6);y++)
        {var p=new Vector2(x,y);if(p.DistanceTo(RelayPosition)<=6&&ClearShot(RelayPosition,p)){foreach(var owner in Enumerable.Range(0,Teams.Length).Where(t=>AreAllied(t,RelayOwner))){Visible[owner,x,y]=true;Explored[owner,x,y]=true;}}}
    }
}
