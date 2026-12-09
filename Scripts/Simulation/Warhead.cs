// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Warhead.cs — 推进战术弹头飞行、爆炸与辐射区域。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickNukeCharge、CastWarhead、TickRadiation、DetonateWarhead。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// The second superweapon: a Missile Silo charges for seven minutes, then launches a tactical warhead. The
// missile is a real object in flight for eight seconds, visible to both sides and shootable: an Aegis or a
// Sentinel can bring it down, which makes missile defense the counter rather than a stat. If it lands, the
// blast is 600 damage at the centre falling to 120 at the edge of a seven-tile radius (aircraft take half)
// and leaves a radiation zone for fifteen seconds. Like the storm, the charge belongs to the building, is
// paused by a blackout, and is lost with the silo; nothing here uses a random number.
public sealed record RadiationZone(Vector2 Center,float Until,float NextTick);
/// <summary>弹头爆炸的区域事件及持续表现数据。</summary>
public sealed record Blast(Vector2 Center,float At,float Radius,bool Nuclear);
// 本分文件负责：推进战术弹头飞行、爆炸与辐射区域；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public const float NukeChargeSeconds=420f,NukeFlightSeconds=8f,NukeRadius=7f;
    public const float NukeCenterDamage=600f,NukeEdgeDamage=120f,NukeAirFactor=.5f;
    public const float RadiationSeconds=15f,RadiationRadius=5f,RadiationDamagePerSecond=20f;
    public readonly System.Collections.Generic.List<RadiationZone> Radiation=new();
    public readonly System.Collections.Generic.List<Blast> Blasts=new();
    public Unit? MissileSilo(int team)=>Units.FirstOrDefault(u=>u.Team==team&&u.Alive&&u.Kind==Kind.MissileSilo);
    public Unit? PoweredMissileSilo(int team)=>Units.FirstOrDefault(u=>u.Team==team&&u.Alive&&u.Kind==Kind.MissileSilo
        &&u.Ready&&u.DisabledUntil<=Time);
    public float NukeCharge(int team)=>Teams[team].NukeCharge;
    public bool NukeReady(int team)=>Teams[team].NukeCharge>=NukeChargeSeconds&&PoweredMissileSilo(team)!=null&&Efficiency(team)>=1;
    private void TickNukeCharge(float dt)
    {
        for(int team=0;team<Teams.Length;team++)
        {
            var silo=PoweredMissileSilo(team);
            if(silo==null){Teams[team].NukeCharge=0;Teams[team].NukeSilo=-1;Teams[team].NukeChargedAt=-1;continue;}
            if(Teams[team].NukeSilo!=silo.Id){Teams[team].NukeSilo=silo.Id;Teams[team].NukeCharge=0;Teams[team].NukeChargedAt=-1;}
            if(Efficiency(team)<1)continue;
            if(Teams[team].NukeCharge>=NukeChargeSeconds)continue;
            Teams[team].NukeCharge=MathF.Min(NukeChargeSeconds,Teams[team].NukeCharge+dt);
            if(Teams[team].NukeCharge>=NukeChargeSeconds)Teams[team].NukeChargedAt=Time;
        }
    }
    public bool CastWarhead(int team,Vector2 target,out string message)
    {
        var silo=PoweredMissileSilo(team);
        if(Finished||silo==null){message=GameText.T("Requires an operational missile silo.");return false;}
        if(Efficiency(team)<1){message=GameText.T("Restore full power before launching the warhead.");return false;}
        if(Teams[team].NukeCharge<NukeChargeSeconds)
        {
            message=GameText.F("Warhead charge {0}% / ready in {1}s.",Math.Floor(Teams[team].NukeCharge/NukeChargeSeconds*100),
                Math.Ceiling(NukeChargeSeconds-Teams[team].NukeCharge));
            return false;
        }
        if(!VisiblePowerGround(team,target)){message=GameText.T("Warhead target must be visible terrain.");return false;}
        Teams[team].NukeCharge=0;Teams[team].NukeChargedAt=-1;
        // A warhead is a cruise missile with a much larger payload, so the existing interception layer
        // (Aegis and Sentinel, CombatLayer.Missile) can shoot it down on the way in.
        Shells.Add(new(team,silo.Position,target,Time,Time+NukeFlightSeconds,true,true));
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,"nuke:0",silo.Id,target.X,target.Y,"Warhead",false));
        message=GameText.T("Warhead launched. It is visible and interceptable for eight seconds.");
        Notice=team==LocalHumanOwner?message:GameText.T("Enemy warhead launched. Intercept it or clear the target area.");
        return true;
    }
    private void TickRadiation(float dt)
    {
        Radiation.RemoveAll(zone=>zone.Until<=Time);
        for(int i=0;i<Radiation.Count;i++)
        {
            var zone=Radiation[i];
            if(Time<zone.NextTick)continue;
            Radiation[i]=zone with{NextTick=Time+.5f};
            foreach(var unit in Units.Where(u=>u.Alive&&!u.Airborne&&!u.Building&&u.Position.DistanceTo(zone.Center)<=RadiationRadius).ToArray())
                ApplyDamage(unit,RadiationDamagePerSecond*.5f);
        }
        Blasts.RemoveAll(blast=>Time-blast.At>1.2f);
    }
    // The warhead blast: everything inside the radius, air included, fading from the centre outwards.
    internal void DetonateWarhead(Shell shell)
    {
        Blasts.Add(new(shell.To,Time,NukeRadius,true));
        foreach(var unit in Units.Where(u=>u.Alive&&u.Position.DistanceTo(shell.To)<=NukeRadius).ToArray())
        {
            float fade=1-Mathf.Clamp(unit.Position.DistanceTo(shell.To)/NukeRadius,0,1);
            float damage=NukeEdgeDamage+(NukeCenterDamage-NukeEdgeDamage)*fade;
            if(unit.Airborne)damage*=NukeAirFactor;
            ApplyDamage(unit,damage,shell.Team);
        }
        DamageOfficesByPower(shell.To,NukeRadius,shell.Team,warhead:true);
        DamageBridgesAt(shell.To,NukeRadius*.6f,BridgeHealth,shell.Team);
        Radiation.Add(new(shell.To,Time+RadiationSeconds,Time));
        if(Radiation.Count>8)Radiation.RemoveAt(0);
        Shots.Add(new(shell.To,shell.To,false,Time));
    }
    // Same shape as the storm's computer policy: charged, a visible cluster is worth it, and the computer waits
    // a moment after the charge completes so the defender has a window.
    internal Vector2? ComputerWarheadTarget(int team)
    {
        if(Finished||!NukeReady(team)||Teams[team].NukeChargedAt<0||Time<Teams[team].NukeChargedAt+5)return null;
        var visible=Units.Where(u=>u.Alive&&AreHostile(u.Team,team)&&CanSee(team,u)).ToArray();
        if(visible.Length==0)return null;
        Vector2? best=null;float bestScore=0;
        foreach(var candidate in visible)
        {
            float score=visible.Count(u=>u.Position.DistanceTo(candidate.Position)<=NukeRadius*.6f)
                +(candidate.Building&&candidate.Kind!=Kind.Wall?3:0)+(candidate.Kind==Kind.Base?4:0);
            if(score>bestScore){bestScore=score;best=candidate.Position;}
        }
        return bestScore>=4?best:null;
    }
    private void TickComputerWarhead(int team=1)
    {
        // The warhead is Veil technology.
        if(Teams[team].Faction!=Faction.Veil)return;
        if(ComputerWarheadTarget(team) is not { } target)return;
        CastWarhead(team,target,out _);
    }
    internal void TickNukeChargeForTest(float dt)=>TickNukeCharge(dt);
    internal void TickComputerWarheadForTest()=>TickComputerWarhead();
}
