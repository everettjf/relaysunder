// MissileDefense.cs — 推进来袭导弹探测与拦截规则。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickMissileDefense。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
/// <summary>游戏线程产生的瞬时事件；保留不可变导弹轨迹，移除导弹后仍可重建命中位置。</summary>
public sealed record Interception(Vector2 From,Shell Missile,float At,Faction SourceFaction=Faction.Legacy)
{
    public float Progress=>Mathf.Clamp((At-Missile.Fired)/Mathf.Max(.001f,Missile.Impact-Missile.Fired),0,1);
    public Vector2 To=>Missile.From.Lerp(Missile.To,Progress);
}
// 本分文件负责：推进来袭导弹探测与拦截规则；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public readonly System.Collections.Generic.List<Interception> Interceptions=new();
    private void TickMissileDefense()
    {
        Interceptions.RemoveAll(hit=>Time-hit.At>.3f);
        foreach(var defense in Units.Where(u=>u.Kind==Kind.Aegis&&u.Ready&&u.Cooldown<=0&&u.DisabledUntil<=Time&&Supply(u.Team)>=Demand(u.Team)).OrderBy(u=>u.Id))
        {
            Vector2 Position(Shell shell)=>shell.From.Lerp(shell.To,Mathf.Clamp((Time-shell.Fired)/Mathf.Max(.001f,shell.Impact-shell.Fired),0,1));
            var missile=Shells.Where(s=>s.CruiseMissile&&AreHostile(s.Team,defense.Team)&&s.Fired<=Time&&s.Impact>Time&&
                IsVisible(defense.Team,Position(s))&&defense.Position.DistanceTo(Position(s))<=defense.Range)
                .OrderBy(s=>s.Impact).FirstOrDefault();
            if(missile==null)continue;
            Interceptions.Add(new(defense.Position,missile,Time,defense.Faction));
            Shells.Remove(missile);defense.Cooldown=2.5f;
        }
    }
}
