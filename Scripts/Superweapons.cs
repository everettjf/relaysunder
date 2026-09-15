// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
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
        if(Finished||conduit==null){message=Loc.T("Requires an operational storm conduit.");return false;}
        if(Efficiency(team)<1){message=Loc.T("Restore full power before calling the storm.");return false;}
        if(Teams[team].StormCharge<StormChargeSeconds)
        {
            message=Loc.F("Storm charge {0}% / ready in {1}s.",Math.Floor(Teams[team].StormCharge/StormChargeSeconds*100),
                Math.Ceiling(StormChargeSeconds-Teams[team].StormCharge));
            return false;
        }
        if(!Terrain(Cell(target))||!IsVisible(team,target)){message=Loc.T("Storm target must be visible terrain.");return false;}
        Teams[team].StormCharge=0;Teams[team].StormChargedAt=-1;
        Storms.Add(new(team,conduit.Id,target,Time+StormBuildUp,Time+StormBuildUp+StormDuration,Time+StormBuildUp,0));
        // The exact target is recorded so a replay reproduces the same strike, not a neighbouring tile.
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,"storm:0",conduit.Id,target.X,target.Y,"Storm",false));
        message=Loc.T("Storm called. The marked area is struck for six seconds.");
        // The defender is told even when the target is outside their vision: a superweapon must never be a
        // surprise, only a problem to answer.
        Notice=team==0?message:Loc.T("Enemy lightning storm called.");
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
                if(storm.Team==0)Notice=Loc.T("Storm interrupted: the conduit was destroyed.");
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
                +(candidate.Building?2:0)+(candidate.Kind==Kind.Base?3:0);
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
public partial class Main
{
    private Button stormButton=null!;
    private bool targetingStorm;
    private void SetupStormButton()
    {
        stormButton=ButtonAt(ui,"Storm conduit [V]",new(205,139),new(300,32),BeginStorm);
        stormButton.Visible=false;
        stormButton.TooltipText=Loc.T("A charged storm conduit can call a lightning storm: mark visible terrain, the area is struck for six seconds, ground units and buildings take damage and power there is knocked out. Aircraft are unaffected. Costs nothing but the five-minute charge.");
    }
    private void BeginStorm()
    {
        if(!running||paused||sim.Finished||tutorial!=null||navalTraining||drillMode)return;
        targetingStorm=true;targetingSupport=false;placing=null;
        lastEvent=Loc.T("Click visible terrain to mark the storm. Esc cancels.");
    }
    private bool StormInput(InputEvent e)
    {
        if(!running||paused||sim.Finished)return false;
        if(e is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.V){BeginStorm();return true;}
        if(!targetingStorm)return false;
        if(e is InputEventMouseMotion motion){mouse=motion.Position;return true;}
        if(e is InputEventKey cancel&&cancel.Pressed&&cancel.Keycode==Key.Escape){targetingStorm=false;return true;}
        if(e is InputEventMouseButton b&&b.Pressed)
        {
            if(b.ButtonIndex==MouseButton.Right){targetingStorm=false;return true;}
            if(b.ButtonIndex==MouseButton.Left&&b.Position.X<BattleRight&&b.Position.Y>95&&b.Position.Y<BattleBottom)
            {if(sim.Teams[0].Faction==Faction.Resonance?sim.CastSignalStorm(0,Unproject(b.Position),out lastEvent):sim.CastStorm(0,Unproject(b.Position),out lastEvent)){targetingStorm=false;StormReadyChanged();}return true;}
        }
        return false;
    }
    private void UpdateStormButton()
    {
        if(stormButton==null)return;
        bool signal=sim.Teams[0].Faction==Faction.Resonance;
        var spire=signal?sim.Units.Where(u=>u.Team==0&&u.Kind==Kind.SignalSpire&&u.Alive).OrderByDescending(u=>u.SignalCharge).FirstOrDefault():null;
        bool present=running&&(signal?spire!=null:sim.StormConduit(0)!=null);
        stormButton.Visible=present;
        if(!present){if(targetingStorm)targetingStorm=false;return;}
        bool ready=signal?sim.ReadySignalSpire(0)!=null:sim.StormReady(0);
        if(signal)
        {
            stormButton.Text=ready?Loc.T("Signal storm READY [V]"):Loc.F("Signal storm charging {0}% [V]",Math.Floor(spire!.SignalCharge/Simulation.SignalChargeSeconds*100));
            stormButton.TooltipText=Loc.T("Signal storm: 270-second charge, three-second warning, fourteen seconds of surface weapon suppression. Leave the radius or destroy the spire to counter it.");
        }
        else
        {
            stormButton.Text=ready?Loc.T("Storm READY [V]"):Loc.F("Storm charging {0}% [V]",Math.Floor(sim.StormCharge(0)/Simulation.StormChargeSeconds*100));
            stormButton.TooltipText=Loc.T("A charged storm conduit can call a lightning storm: mark visible terrain, the area is struck for six seconds, ground units and buildings take damage and power there is knocked out. Aircraft are unaffected. Costs nothing but the five-minute charge.");
        }
        stormButton.Disabled=!ready||BattleSuspended||sim.Finished;
    }
    private void StormReadyChanged()=>UpdateStormButton();
    // The conduit drawn in the world: a lattice mast with a coil head that brightens as the charge fills, and
    // a spark that plays while a storm is in the air. Procedural, like the other newer structures.
    private void DrawStormConduit(Unit unit,Vector2 p,Color color,Color tint)
    {
        if(FactionBuildingTexture(unit.Kind,unit.Faction)!=null)
        {
            DrawBuildingSprite(unit.Kind,p,Colors.White,unit.Faction);
            float amount=Mathf.Clamp(sim.StormCharge(unit.Team)/Simulation.StormChargeSeconds,0,1);
            var energy=new Color("9fe8ff");var electrode=p+new Vector2(0,-93);
            bool powered=unit.Ready&&unit.DisabledUntil<=sim.Time&&sim.Efficiency(unit.Team)>=1;
            if(powered)
            {
                DrawCircle(electrode,2,new Color(energy,.3f+.6f*amount));
                if(sim.StormReady(unit.Team))DrawArc(electrode,5+2*MathF.Sin(sim.Time*3),0,Mathf.Tau,24,new Color(energy,.7f),1.5f,true);
            }
            foreach(var storm in sim.Storms.Where(v=>v.Caster==unit.Id))
                DrawLine(electrode,Project(storm.Target),new Color(energy,storm.Pulses>0?.45f:.25f),2,true);
            DrawSuperweaponCharge(p,amount,color,energy);return;
        }
        var dark=color.Darkened(.6f);var steel=color.Darkened(.25f);
        DrawRect(new Rect2(p+new Vector2(-16,8),new(32,12)),dark);
        DrawRect(new Rect2(p+new Vector2(-11,-40),new(6,50)),steel);
        DrawRect(new Rect2(p+new Vector2(5,-40),new(6,50)),steel);
        for(int rung=-36;rung<4;rung+=8)DrawLine(p+new Vector2(-9,rung),p+new Vector2(9,rung),steel,1.5f,true);
        float charge=Mathf.Clamp(sim.StormCharge(unit.Team)/Simulation.StormChargeSeconds,0,1);
        bool ready=sim.StormReady(unit.Team);
        var coil=ready?new Color("9fe8ff"):new Color("6f93b5").Lerp(new Color("9fe8ff"),charge);
        DrawArc(p+new Vector2(0,-52),11,0,Mathf.Tau,28,coil,2,true);
        DrawArc(p+new Vector2(0,-62),8,0,Mathf.Tau,24,coil,2,true);
        DrawCircle(p+new Vector2(0,-72),5,coil with{ A=(byte)(ready?230:120+charge*100) });
        if(ready)
        {
            float pulse=.5f+.5f*MathF.Sin(sim.Time*3f);
            DrawArc(p+new Vector2(0,-72),10+pulse*5,0,Mathf.Tau,24,coil with{ A=(byte)(90*pulse) },2,true);
        }
        foreach(var storm in sim.Storms.Where(v=>v.Caster==unit.Id))
        {
            var target=Project(storm.Target);
            DrawLine(p+new Vector2(0,-72),target,coil with{ A=(byte)(storm.Pulses>0?120:70) },2,true);
        }
    }
    // The telegraph: a ring that closes on the marked area during the build-up, then bolts inside it while the
    // storm lasts. A warning line names the target so a strike the player cannot see is still legible.
    private void DrawStorms()
    {
        if(!running)return;
        foreach(var storm in sim.Storms)
        {
            var center=Project(storm.Target);var color=storm.Team==0?new Color("8fd0ff"):new Color("ff9a7a");
            bool visible=ViewerVisible(storm.Target);
            var ring=Enumerable.Range(0,65).Select(i=>Project(storm.Target+Vector2.FromAngle(i*Mathf.Tau/64)*Simulation.StormRadius)).ToArray();
            if(sim.Time<storm.Activates)
            {
                float progress=Mathf.Clamp((sim.Time-(storm.Activates-Simulation.StormBuildUp))/Simulation.StormBuildUp,0,1);
                DrawPolyline(ring,color,2,true);
                var closing=Enumerable.Range(0,65).Select(i=>Project(storm.Target+Vector2.FromAngle(i*Mathf.Tau/64)*Simulation.StormRadius*(1-progress*.8f))).ToArray();
                DrawPolyline(closing,color with{ A=(byte)(80+progress*140) },3,true);
                if(visible)WorldLabel(center+new Vector2(0,-30),Loc.T("STORM INCOMING"),14,color);
            }
            else
            {
                DrawColoredPolygon(ring,color with{ A=(byte)30 });
                for(int bolt=0;bolt<3;bolt++)
                {
                    float angle=storm.Pulses*1.7f+bolt*2.1f;
                    var from=Project(storm.Target+Vector2.FromAngle(angle)*Simulation.StormRadius*.7f);
                    DrawLine(from,from+new Vector2(0,-70),new Color(1,1,1,.85f),2,true);
                }
                if(visible)WorldLabel(center+new Vector2(0,-40),Loc.T("LIGHTNING STORM"),14,color);
            }
        }
        if(targetingStorm&&mouse.X<BattleRight)
        {
            var at=Unproject(mouse);
            var ring=Enumerable.Range(0,65).Select(i=>Project(at+Vector2.FromAngle(i*Mathf.Tau/64)*Simulation.StormRadius)).ToArray();
            DrawPolyline(ring,new Color("ecd186"),2,true);
            WorldLabel(Project(at)+new Vector2(0,-28),Loc.T("CLICK TO MARK / LIGHTNING STORM"),13,new Color("ecd186"));
        }
    }
}
