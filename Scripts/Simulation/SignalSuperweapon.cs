// SignalSuperweapon.cs — 推进信号尖塔充能、电脑选点与风暴施放。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickSignalCharge、ComputerSignalStormTarget、TickComputerSignalStorm、CastSignalStorm。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：推进信号尖塔充能、电脑选点与风暴施放；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public const float SignalChargeSeconds=270,SignalStormRadius=6,SignalStormDuration=14;
    private void TickSignalCharge(float dt)
    {
        foreach(var spire in Units.Where(u=>u.Kind==Kind.SignalSpire&&u.Alive))
            if(spire.Ready&&spire.DisabledUntil<=Time&&Efficiency(spire.Team)>=1)
                spire.SignalCharge=MathF.Min(SignalChargeSeconds,spire.SignalCharge+dt);
    }
    public Unit? ReadySignalSpire(int team)=>Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.SignalSpire&&u.Ready&&
        u.DisabledUntil<=Time&&u.SignalCharge>=SignalChargeSeconds&&Efficiency(team)>=1);
    internal Vector2? ComputerSignalStormTarget(int team)
    {
        if(Finished||Teams[team].Faction!=Faction.Resonance||ReadySignalSpire(team)==null||
            Supports.Any(s=>s.Team==team&&s.Superweapon))return null;
        var threats=Units.Where(u=>u.Ready&&AreHostile(team,u.Team)&&!u.Building&&!u.Airborne&&u.Armed&&CanSee(team,u)).OrderBy(u=>u.Id).ToArray();
        Vector2? best=null;int bestCount=2;
        foreach(var candidate in threats)
        {
            if(!Terrain(Cell(candidate.Position)))continue;
            int count=threats.Count(u=>u.Position.DistanceSquaredTo(candidate.Position)<=SignalStormRadius*SignalStormRadius);
            if(count>bestCount){bestCount=count;best=candidate.Position;}
        }
        return best;
    }
    internal void TickComputerSignalStorm(int team)
    {
        if(ComputerSignalStormTarget(team) is {} target)CastSignalStorm(team,target,out _);
    }
    public bool CastSignalStorm(int team,Vector2 target,out string message)
    {
        var spire=ReadySignalSpire(team);
        if(Finished||spire==null){message=GameText.T("Requires a charged, powered signal spire.");return false;}
        if(!(OfficeSignalEnabled?VisiblePowerGround(team,target):Terrain(Cell(target))&&IsVisible(team,target))){message=GameText.T("Signal storm target must be visible terrain.");return false;}
        spire.SignalCharge=0;
        Supports.Add(new(team,spire.Id,target,Faction.Resonance,Time+3,true));
        if(Recording)Replay.Add(new(TickIndex,team,"signal-storm:0",spire.Id,target.X,target.Y,"Signal storm",false));
        message=GameText.T("Signal storm called: leave the marked area or destroy its spire.");Notice=message;return true;
    }
}
