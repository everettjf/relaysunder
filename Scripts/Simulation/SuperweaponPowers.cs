// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// SuperweaponPowers.cs — 推进超时空移动和防护场的充能、预告与效果。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickPowerCharge、TickChronoFieldCharges、CastChrono、ChronoMovers。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// Two more superweapons share the charge/targeting/telegraph spine: the Chrono Chamber moves a handful of
// ground units across the map after a marked build-up, and the Field Emitter projects a dome that makes
// friendly units and buildings inside it immune for a short window. Both are deterministic: the units a
// chrono shift moves are chosen by a rule, not by the player's selection, so a replay reproduces exactly.
public sealed record ChronoShift(int Team,int Caster,Vector2 Target,float Activates);
/// <summary>已施放防护场的区域与持续状态。</summary>
public sealed record FieldZone(int Team,int Caster,Vector2 Center,float From,float Until);
// 本分文件负责：推进超时空移动和防护场的充能、预告与效果；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public const float ChronoChargeSeconds=240f,ChronoBuildUp=2f,ChronoRange=24f;
    public const int ChronoUnits=6;
    public const float FieldChargeSeconds=180f,FieldRadius=4f,FieldDuration=12f;
    public readonly List<ChronoShift> ChronoShifts=new();
    public readonly List<FieldZone> Fields=new();
    public Unit? ChronoChamber(int team)=>Units.FirstOrDefault(u=>u.Team==team&&u.Alive&&u.Kind==Kind.ChronoChamber);
    public Unit? FieldEmitter(int team)=>Units.FirstOrDefault(u=>u.Team==team&&u.Alive&&u.Kind==Kind.FieldEmitter);
    private Unit? PoweredChamber(int team)=>Units.FirstOrDefault(u=>u.Team==team&&u.Alive&&u.Kind==Kind.ChronoChamber
        &&u.Ready&&u.DisabledUntil<=Time);
    private Unit? PoweredEmitter(int team)=>Units.FirstOrDefault(u=>u.Team==team&&u.Alive&&u.Kind==Kind.FieldEmitter
        &&u.Ready&&u.DisabledUntil<=Time);
    public float ChronoCharge(int team)=>Teams[team].ChronoCharge;
    public float FieldCharge(int team)=>Teams[team].FieldCharge;
    public bool ChronoReady(int team)=>Teams[team].ChronoCharge>=ChronoChargeSeconds&&PoweredChamber(team)!=null&&Efficiency(team)>=1;
    public bool FieldReady(int team)=>Teams[team].FieldCharge>=FieldChargeSeconds&&PoweredEmitter(team)!=null&&Efficiency(team)>=1;
    // One charge routine serves every superweapon building: find the powered one, restart on a new building,
    // pause under a blackout, and record when the charge completed.
    private void TickPowerCharge(float dt,int team,Unit? building,ref float charge,ref int owner,ref float chargedAt,float fullSeconds)
    {
        if(building==null){charge=0;owner=-1;chargedAt=-1;return;}
        if(owner!=building.Id){owner=building.Id;charge=0;chargedAt=-1;}
        if(Efficiency(team)<1)return;
        if(charge>=fullSeconds)return;
        charge=MathF.Min(fullSeconds,charge+dt);
        if(charge>=fullSeconds)chargedAt=Time;
    }
    private void TickChronoFieldCharges(float dt)
    {
        for(int team=0;team<Teams.Length;team++)
        {
            TickPowerCharge(dt,team,PoweredChamber(team),ref Teams[team].ChronoCharge,ref Teams[team].ChronoChamber,ref Teams[team].ChronoChargedAt,ChronoChargeSeconds);
            TickPowerCharge(dt,team,PoweredEmitter(team),ref Teams[team].FieldCharge,ref Teams[team].FieldEmitter,ref Teams[team].FieldChargedAt,FieldChargeSeconds);
        }
    }
    // Chrono shift: the marked point is telegraphed for two seconds while every unit that will move is marked
    // too, then they arrive spread around the point and are stunned for a moment.
    public bool CastChrono(int team,Vector2 target,out string message)
    {
        var chamber=PoweredChamber(team);
        if(Finished||chamber==null){message=GameText.T("Requires an operational chrono chamber.");return false;}
        if(Efficiency(team)<1){message=GameText.T("Restore full power before a chrono shift.");return false;}
        if(Teams[team].ChronoCharge<ChronoChargeSeconds)
        {
            message=GameText.F("Chrono charge {0}% / ready in {1}s.",Math.Floor(Teams[team].ChronoCharge/ChronoChargeSeconds*100),
                Math.Ceiling(ChronoChargeSeconds-Teams[team].ChronoCharge));
            return false;
        }
        if(!Terrain(Cell(target))||!IsVisible(team,target)){message=GameText.T("Chrono target must be visible terrain.");return false;}
        var movers=ChronoMovers(team,target);
        if(movers.Length==0){message=GameText.T("No ground units close enough to shift.");return false;}
        Teams[team].ChronoCharge=0;Teams[team].ChronoChargedAt=-1;
        ChronoShifts.Add(new(team,chamber.Id,target,Time+ChronoBuildUp));
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,"chrono:0",chamber.Id,target.X,target.Y,"Chrono",false));
        message=GameText.F("Chrono shift called for {0} units. The arrival point is marked.",movers.Length);
        Notice=team==LocalHumanOwner?message:GameText.T("Enemy chrono shift called.");
        return true;
    }
    // The rule that decides who travels: the closest ground units to the marked point, inside the range.
    internal Unit[] ChronoMovers(int team,Vector2 target)=>Units
        .Where(u=>u.Alive&&u.Team==team&&!u.Building&&!u.Airborne&&u.Layer==CombatLayer.Ground
            &&u.Position.DistanceTo(target)<=ChronoRange)
        .OrderBy(u=>u.Position.DistanceSquaredTo(target)).ThenBy(u=>u.Id).Take(ChronoUnits).ToArray();
    private void TickChronoShifts()
    {
        foreach(var shift in ChronoShifts.ToArray())
        {
            var caster=Get(shift.Caster);
            if(caster==null||!caster.Alive)
            {
                ChronoShifts.Remove(shift);
                if(shift.Team==LocalHumanOwner)Notice=GameText.T("Chrono shift interrupted: the chamber was destroyed.");
                continue;
            }
            if(Time<shift.Activates)continue;
            ChronoShifts.Remove(shift);
            var movers=ChronoMovers(shift.Team,shift.Target);
            for(int i=0;i<movers.Length;i++)
            {
                var angle=i*Mathf.Tau/Math.Max(1,movers.Length);
                var landing=shift.Target+Vector2.FromAngle(angle)*Math.Min(2f,1f+i*.2f);
                if(StationaryArmorEnabled)movers[i].BraceTimer=0;
                movers[i].Position=landing;movers[i].Goal=landing;movers[i].Path.Clear();
                movers[i].Rally=landing;movers[i].RepathAt=Time+.5f;
                // Arrivals are briefly stunned by the displacement; a manual order overrides it as usual.
                movers[i].LockUntil=Math.Max(movers[i].LockUntil,Time+1.5f);
                movers[i].Revision++;
            }
            if(shift.Team==LocalHumanOwner)Notice=GameText.F("Chrono shift complete: {0} units arrived.",movers.Length);
        }
    }
    // Aegis field: a dome that makes everything friendly inside it immune while it lasts.
    public bool CastField(int team,Vector2 target,out string message)
    {
        var emitter=PoweredEmitter(team);
        if(Finished||emitter==null){message=GameText.T("Requires an operational field emitter.");return false;}
        if(Efficiency(team)<1){message=GameText.T("Restore full power before raising the field.");return false;}
        if(Teams[team].FieldCharge<FieldChargeSeconds)
        {
            message=GameText.F("Field charge {0}% / ready in {1}s.",Math.Floor(Teams[team].FieldCharge/FieldChargeSeconds*100),
                Math.Ceiling(FieldChargeSeconds-Teams[team].FieldCharge));
            return false;
        }
        if(!VisiblePowerGround(team,target)){message=GameText.T("Field target must be visible terrain.");return false;}
        Teams[team].FieldCharge=0;Teams[team].FieldChargedAt=-1;
        Fields.Add(new(team,emitter.Id,target,Time,Time+FieldDuration));
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,"field:0",emitter.Id,target.X,target.Y,"Field",false));
        message=GameText.F("Aegis field raised for {0} seconds.",FieldDuration);
        Notice=team==LocalHumanOwner?message:GameText.T("Enemy Aegis field raised.");
        return true;
    }
    private void TickFields()
    {
        foreach(var field in Fields.ToArray())
        {
            var emitter=Get(field.Caster);
            if(emitter==null||!emitter.Alive)
            {
                Fields.Remove(field);
                if(field.Team==LocalHumanOwner)Notice=GameText.T("Aegis field collapsed: the emitter was destroyed.");
                continue;
            }
            if(Time>=field.Until)Fields.Remove(field);
        }
    }
    // Damage that lands inside a friendly dome is ignored. This is the single hook every source goes through,
    // so a field protects against shells, the storm and a warhead alike.
    internal bool Fielded(Unit unit)=>Fields.Any(field=>field.Team==unit.Team&&Time>=field.From&&Time<field.Until
        &&unit.Position.DistanceTo(field.Center)<=FieldRadius);
    // Computer policy: the field goes up over a threatened cluster, the chrono shift on the closest group.
    internal Vector2? ComputerFieldTarget(int team)
    {
        if(Finished||!FieldReady(team)||Teams[team].FieldChargedAt<0||Time<Teams[team].FieldChargedAt+5)return null;
        var friendly=Units.Where(u=>u.Alive&&u.Team==team&&!u.Airborne).ToArray();
        var threats=Units.Where(u=>u.Alive&&AreHostile(u.Team,team)&&u.Armed&&CanSee(team,u)).ToArray();
        Vector2? best=null;float bestScore=0;
        foreach(var candidate in friendly)
        {
            int defended=friendly.Count(u=>u.Position.DistanceTo(candidate.Position)<=FieldRadius);
            int attackers=threats.Count(u=>u.Position.DistanceTo(candidate.Position)<=FieldRadius*2);
            if(attackers==0)continue;
            float score=defended*1.5f+attackers;
            if(score>bestScore){bestScore=score;best=candidate.Position;}
        }
        return bestScore>=6?best:null;
    }
    internal Vector2? ComputerChronoTarget(int team)
    {
        if(Finished||!ChronoReady(team)||Teams[team].ChronoChargedAt<0||Time<Teams[team].ChronoChargedAt+5)return null;
        // A retreat worth teleporting: hurt units near enemy fire, shifted back towards the core.
        var hurt=Units.Where(u=>u.Alive&&u.Team==team&&!u.Building&&!u.Airborne&&u.Layer==CombatLayer.Ground
            &&u.Hp<u.MaxHp*.5f).ToArray();
        if(hurt.Length<3)return null;
        var centre=Vector2.Zero;foreach(var unit in hurt)centre+=unit.Position;centre/=hurt.Length;
        var home=Base(team).Position;
        var target=home+(centre-home)*.35f;
        return Terrain(Cell(target))?target:home;
    }
    private void TickComputerChronoField(int team=1)
    {
        // Veil owns the chrono chamber, Bastion the field emitter.
        if(Teams[team].Faction==Faction.Veil&&ComputerChronoTarget(team) is { } chronoTarget)CastChrono(team,chronoTarget,out _);
        if(Teams[team].Faction==Faction.Bastion&&ComputerFieldTarget(team) is { } fieldTarget)CastField(team,fieldTarget,out _);
    }
    // Advances the clock like Tick does, so a fixture can watch a two-second telegraph without running the
    // whole simulation.
    internal void TickChronoFieldForTest(float dt){Time+=dt;TickChronoFieldCharges(dt);TickChronoShifts();TickFields();TickComputerChronoField();}
}
