// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Superweapons.cs — 推进风暴装置的充能、施放预告和区域打击。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickStormCharge、CastStorm、TickStorms、StrikeStorm。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// The first superweapon: a Storm Conduit charges for five minutes, then its owner marks an area. The strike
// telegraphs itself for three seconds - a ring on the ground and a beam climbing from the conduit - and then
// hammers the marked area for six seconds: ground units and buildings take damage, power in the area is
// knocked out, and aircraft fly through it untouched. It is interrupted by destroying the conduit or by
// cutting its power, and the charge only advances while the conduit is powered, so a blackout is a real
// counter rather than a pause. Everything here is deterministic: no random numbers, so replays agree.
public sealed record StormStrike(int Team,int Caster,Vector2 Target,float Activates,float Ends,float NextPulse,int Pulses);
// 本分文件负责：推进风暴装置的充能、施放预告和区域打击；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public const float StormChargeSeconds=300f,StormBuildUp=3f,StormDuration=6f,StormPulseInterval=1.5f;
    public const float StormRadius=6f,StormUnitDamage=120f,StormBuildingDamage=60f,StormBlackout=8f;
    public readonly System.Collections.Generic.List<StormStrike> Storms=new();
    public Unit? StormConduit(int team)=>Units.FirstOrDefault(u=>u.Team==team&&u.Alive&&u.Kind==Kind.StormConduit);
    public Unit? PoweredStormConduit(int team)=>Units.FirstOrDefault(u=>u.Team==team&&u.Alive&&u.Kind==Kind.StormConduit
        &&u.Ready&&u.DisabledUntil<=Time);
    public float StormCharge(int team)=>Teams[team].StormCharge;
    public bool StormReady(int team)=>Teams[team].StormCharge>=StormChargeSeconds&&PoweredStormConduit(team)!=null&&Efficiency(team)>=1;
    // The charge belongs to the building: losing it, or building a replacement, starts the timer again.
    private void TickStormCharge(float dt)
    {
        for(int team=0;team<Teams.Length;team++)
        {
            var conduit=PoweredStormConduit(team);
            if(conduit==null){Teams[team].StormCharge=0;Teams[team].StormConduit=-1;Teams[team].StormChargedAt=-1;continue;}
            if(Teams[team].StormConduit!=conduit.Id)
            {
                Teams[team].StormConduit=conduit.Id;Teams[team].StormCharge=0;Teams[team].StormChargedAt=-1;
            }
            // Lost power pauses the charge instead of losing it: the counter is a timed strike, not a rebuild.
            if(Efficiency(team)<1)continue;
            if(Teams[team].StormCharge>=StormChargeSeconds)continue;
            Teams[team].StormCharge=MathF.Min(StormChargeSeconds,Teams[team].StormCharge+dt);
            if(Teams[team].StormCharge>=StormChargeSeconds)Teams[team].StormChargedAt=Time;
        }
    }
    public bool CastStorm(int team,Vector2 target,out string message)
    {
        var conduit=PoweredStormConduit(team);
        if(Finished||conduit==null){message=GameText.T("Requires an operational storm conduit.");return false;}
        if(Efficiency(team)<1){message=GameText.T("Restore full power before calling the storm.");return false;}
        if(Teams[team].StormCharge<StormChargeSeconds)
        {
            message=GameText.F("Storm charge {0}% / ready in {1}s.",Math.Floor(Teams[team].StormCharge/StormChargeSeconds*100),
                Math.Ceiling(StormChargeSeconds-Teams[team].StormCharge));
            return false;
        }
        if(!VisiblePowerGround(team,target)){message=GameText.T("Storm target must be visible terrain.");return false;}
        Teams[team].StormCharge=0;Teams[team].StormChargedAt=-1;
        Storms.Add(new(team,conduit.Id,target,Time+StormBuildUp,Time+StormBuildUp+StormDuration,Time+StormBuildUp,0));
        // The exact target is recorded so a replay reproduces the same strike, not a neighbouring tile.
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,"storm:0",conduit.Id,target.X,target.Y,"Storm",false));
        message=GameText.T("Storm called. The marked area is struck for six seconds.");
        // The defender is told even when the target is outside their vision: a superweapon must never be a
        // surprise, only a problem to answer.
        Notice=team==LocalHumanOwner?message:GameText.T("Enemy lightning storm called.");
        return true;
    }
    private void TickStorms()
    {
        foreach(var storm in Storms.ToArray())
        {
            var caster=Get(storm.Caster);
            if(caster==null||!caster.Alive)
            {
                Storms.Remove(storm);
                if(storm.Team==LocalHumanOwner)Notice=GameText.T("Storm interrupted: the conduit was destroyed.");
                continue;
            }
            if(Time>storm.Ends){Storms.Remove(storm);continue;}
            if(Time<storm.Activates||Time<storm.NextPulse)continue;
            int at=Storms.IndexOf(storm);
            Storms[at]=storm with{Pulses=storm.Pulses+1,NextPulse=Time+StormPulseInterval};
            StrikeStorm(Storms[at]);
        }
    }
    // One pulse: ground units and buildings inside the radius, aircraft untouched, power knocked out. The
    // impact point walks around the marker by pulse index so the strikes read as a storm rather than a blob.
    private void StrikeStorm(StormStrike storm)
    {
        var impact=storm.Target+Vector2.FromAngle(storm.Pulses*2.399f)*StormRadius*.45f;
        // Only the caster's enemies are struck: a superweapon that killed its own army would be a trap.
        foreach(var unit in Units.Where(u=>u.Alive&&AreHostile(u.Team,storm.Team)&&!u.Airborne&&u.Position.DistanceTo(storm.Target)<=StormRadius).ToArray())
        {
            if(unit.Building)
            {
                if(unit.Kind==Kind.PowerPlant)unit.DisabledUntil=Math.Max(unit.DisabledUntil,Time+StormBlackout);
                ApplyDamage(unit,StormBuildingDamage,storm.Team);
            }
            else ApplyDamage(unit,StormUnitDamage,storm.Team);
        }
        DamageOfficesByPower(storm.Target,StormRadius,storm.Team,warhead:false);
        Shots.Add(new(impact+new Vector2(0,-140),impact,false,Time,true,false,false,false,Kind.StormConduit));
        if(Shots.Count>64)Shots.RemoveAt(0);
    }
    // The computer fires when the storm is charged and a visible cluster is worth it, with a short delay after
    // the charge completes so the defender sees a readiness window before the telegraph starts.
    internal Vector2? ComputerStormTarget(int team)
    {
        if(Finished||!StormReady(team)||Teams[team].StormChargedAt<0||Time<Teams[team].StormChargedAt+5)return null;
        var visible=Units.Where(u=>u.Alive&&AreHostile(u.Team,team)&&!u.Airborne&&CanSee(team,u)).ToArray();
        if(visible.Length==0)return null;
        Vector2? best=null;float bestScore=0;
        foreach(var candidate in visible)
        {
            float score=visible.Count(u=>u.Position.DistanceTo(candidate.Position)<=StormRadius)
                +(candidate.Building&&candidate.Kind!=Kind.Wall?2:0)+(candidate.Kind==Kind.Base?3:0);
            if(score>bestScore){bestScore=score;best=candidate.Position;}
        }
        // Three units, or a building plus one defender, is worth a five-minute charge.
        return bestScore>=3?best:null;
    }
    // Exposed for the rule suite and the audit: the director calls this on its own cadence during a match.
    internal void TickComputerStormForTest()=>TickComputerStorm();
    internal void TickStormChargeForTest(float dt)=>TickStormCharge(dt);
    private void TickComputerStorm(int team=1)
    {
        // The storm is Bastion technology; a Veil computer never has the conduit to charge.
        if(Teams[team].Faction!=Faction.Bastion)return;
        if(ComputerStormTarget(team) is not { } target)return;
        CastStorm(team,target,out _);
    }
}
