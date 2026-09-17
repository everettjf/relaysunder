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
public sealed record FieldZone(int Team,int Caster,Vector2 Center,float From,float Until);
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
        if(Finished||chamber==null){message=Loc.T("Requires an operational chrono chamber.");return false;}
        if(Efficiency(team)<1){message=Loc.T("Restore full power before a chrono shift.");return false;}
        if(Teams[team].ChronoCharge<ChronoChargeSeconds)
        {
            message=Loc.F("Chrono charge {0}% / ready in {1}s.",Math.Floor(Teams[team].ChronoCharge/ChronoChargeSeconds*100),
                Math.Ceiling(ChronoChargeSeconds-Teams[team].ChronoCharge));
            return false;
        }
        if(!Terrain(Cell(target))||!IsVisible(team,target)){message=Loc.T("Chrono target must be visible terrain.");return false;}
        var movers=ChronoMovers(team,target);
        if(movers.Length==0){message=Loc.T("No ground units close enough to shift.");return false;}
        Teams[team].ChronoCharge=0;Teams[team].ChronoChargedAt=-1;
        ChronoShifts.Add(new(team,chamber.Id,target,Time+ChronoBuildUp));
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,"chrono:0",chamber.Id,target.X,target.Y,"Chrono",false));
        message=Loc.F("Chrono shift called for {0} units. The arrival point is marked.",movers.Length);
        Notice=team==0?message:Loc.T("Enemy chrono shift called.");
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
                if(shift.Team==0)Notice=Loc.T("Chrono shift interrupted: the chamber was destroyed.");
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
            if(shift.Team==0)Notice=Loc.F("Chrono shift complete: {0} units arrived.",movers.Length);
        }
    }
    // Aegis field: a dome that makes everything friendly inside it immune while it lasts.
    public bool CastField(int team,Vector2 target,out string message)
    {
        var emitter=PoweredEmitter(team);
        if(Finished||emitter==null){message=Loc.T("Requires an operational field emitter.");return false;}
        if(Efficiency(team)<1){message=Loc.T("Restore full power before raising the field.");return false;}
        if(Teams[team].FieldCharge<FieldChargeSeconds)
        {
            message=Loc.F("Field charge {0}% / ready in {1}s.",Math.Floor(Teams[team].FieldCharge/FieldChargeSeconds*100),
                Math.Ceiling(FieldChargeSeconds-Teams[team].FieldCharge));
            return false;
        }
        if(!Terrain(Cell(target))||!IsVisible(team,target)){message=Loc.T("Field target must be visible terrain.");return false;}
        Teams[team].FieldCharge=0;Teams[team].FieldChargedAt=-1;
        Fields.Add(new(team,emitter.Id,target,Time,Time+FieldDuration));
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,"field:0",emitter.Id,target.X,target.Y,"Field",false));
        message=Loc.F("Aegis field raised for {0} seconds.",FieldDuration);
        Notice=team==0?message:Loc.T("Enemy Aegis field raised.");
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
                if(field.Team==0)Notice=Loc.T("Aegis field collapsed: the emitter was destroyed.");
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
public partial class Main
{
    private Button chronoButton=null!,fieldButton=null!;
    private bool targetingChrono,targetingField;
    private void SetupChronoFieldButtons()
    {
        chronoButton=ButtonAt(ui,"Chrono chamber [T]",new(205,207),new(300,32),BeginChrono);
        chronoButton.Visible=false;
        chronoButton.TooltipText=Loc.T("A charged chrono chamber shifts the six nearest ground units to visible terrain after a two-second build-up. The arrival point and every unit that will move are marked first; arrivals are briefly stunned. Costs no credits to fire.");
        fieldButton=ButtonAt(ui,"Field emitter [B]",new(205,241),new(300,32),BeginField);
        fieldButton.Visible=false;
        fieldButton.TooltipText=Loc.T("A charged field emitter raises a dome over four tiles for twelve seconds: friendly units and buildings inside take no damage at all. Costs no credits to fire. The emitter can be destroyed to collapse it early.");
    }
    private void BeginChrono()
    {
        if(!running||paused||sim.Finished||tutorial!=null||navalTraining||drillMode)return;
        targetingChrono=true;targetingField=targetingStorm=targetingWarhead=targetingSupport=false;placing=null;
        lastEvent=Loc.T("Click visible terrain to shift your nearest units there. Esc cancels.");
    }
    private void BeginField()
    {
        if(!running||paused||sim.Finished||tutorial!=null||navalTraining||drillMode)return;
        targetingField=true;targetingChrono=targetingStorm=targetingWarhead=targetingSupport=false;placing=null;
        lastEvent=Loc.T("Click visible terrain to raise the dome there. Esc cancels.");
    }
    private bool ChronoFieldInput(InputEvent e)
    {
        if(!running||paused||sim.Finished)return false;
        if(e is InputEventKey key&&key.Pressed&&!key.Echo)
        {
            if(key.Keycode==Key.T){BeginChrono();return true;}
            if(key.Keycode==Key.B){BeginField();return true;}
        }
        if(!targetingChrono&&!targetingField)return false;
        if(e is InputEventMouseMotion motion){mouse=motion.Position;return true;}
        if(e is InputEventKey cancel&&cancel.Pressed&&cancel.Keycode==Key.Escape){targetingChrono=targetingField=false;return true;}
        if(e is InputEventMouseButton b&&b.Pressed)
        {
            if(b.ButtonIndex==MouseButton.Right){targetingChrono=targetingField=false;return true;}
            if(b.ButtonIndex==MouseButton.Left&&b.Position.X<BattleRight&&b.Position.Y>95&&b.Position.Y<BattleBottom)
            {
                var target=Unproject(b.Position);
                if(targetingChrono){if(sim.CastChrono(0,target,out lastEvent))targetingChrono=false;}
                else if(sim.CastField(0,target,out lastEvent))targetingField=false;
                return true;
            }
        }
        return false;
    }
    private void UpdateChronoFieldButtons()
    {
        if(chronoButton==null||fieldButton==null)return;
        bool chamber=running&&sim.ChronoChamber(0)!=null,emitter=running&&sim.FieldEmitter(0)!=null;
        chronoButton.Visible=chamber;fieldButton.Visible=emitter;
        if(!chamber)targetingChrono=false;
        if(!emitter)targetingField=false;
        if(chamber)
        {
            bool ready=sim.ChronoReady(0);
            chronoButton.Text=ready?Loc.T("Chrono READY [T]"):Loc.F("Chrono charging {0}% [T]",Math.Floor(sim.ChronoCharge(0)/Simulation.ChronoChargeSeconds*100));
            chronoButton.Disabled=!ready||BattleSuspended||sim.Finished;
        }
        if(emitter)
        {
            bool ready=sim.FieldReady(0);
            fieldButton.Text=ready?Loc.T("Field READY [B]"):Loc.F("Field charging {0}% [B]",Math.Floor(sim.FieldCharge(0)/Simulation.FieldChargeSeconds*100));
            fieldButton.Disabled=!ready||BattleSuspended||sim.Finished;
        }
    }
    // The chrono chamber: a ring of pylons over a base plate, with the ring brightening as the charge fills.
    private void DrawChronoChamber(Unit unit,Vector2 p,Color color,Color tint)
    {
        var dark=color.Darkened(.6f);var steel=color.Darkened(.25f);
        DrawRect(new Rect2(p+new Vector2(-24,-12),new(48,20)),dark);
        for(int i=0;i<4;i++)
        {
            float angle=i*Mathf.Tau/4+Mathf.Pi/4;
            var foot=p+new Vector2(MathF.Cos(angle)*18,MathF.Sin(angle)*8+2);
            DrawLine(foot,foot+new Vector2(0,-34),steel,3,true);
        }
        float charge=Mathf.Clamp(sim.ChronoCharge(unit.Team)/Simulation.ChronoChargeSeconds,0,1);
        bool ready=sim.ChronoReady(unit.Team);
        var glow=ready?new Color("c9b6ff"):new Color("6f7fb5").Lerp(new Color("c9b6ff"),charge);
        DrawArc(p+new Vector2(0,-34),16,0,Mathf.Tau,32,glow,2,true);
        DrawArc(p+new Vector2(0,-34),9,0,Mathf.Tau,28,glow with{ A=(byte)(120+charge*120) },2,true);
        if(ready)
        {
            float pulse=.5f+.5f*MathF.Sin(sim.Time*3f);
            DrawCircle(p+new Vector2(0,-34),5+pulse*3,glow with{ A=(byte)(200*pulse) });
        }
    }
    // The field emitter: a tripod mast with a dish that glows while a dome is up.
    private void DrawFieldEmitter(Unit unit,Vector2 p,Color color,Color tint)
    {
        var dark=color.Darkened(.6f);var steel=color.Darkened(.25f);
        DrawRect(new Rect2(p+new Vector2(-16,-10),new(32,16)),dark);
        DrawLine(p+new Vector2(-10,6),p+new Vector2(0,-46),steel,3,true);
        DrawLine(p+new Vector2(10,6),p+new Vector2(0,-46),steel,3,true);
        DrawLine(p+new Vector2(0,6),p+new Vector2(0,-46),steel,2,true);
        float charge=Mathf.Clamp(sim.FieldCharge(unit.Team)/Simulation.FieldChargeSeconds,0,1);
        bool ready=sim.FieldReady(unit.Team);
        var glow=ready?new Color("9fe8ff"):new Color("6f93b5").Lerp(new Color("9fe8ff"),charge);
        DrawArc(p+new Vector2(0,-50),12,Mathf.Pi,Mathf.Tau,24,glow,2,true);
        DrawLine(p+new Vector2(-12,-50),p+new Vector2(12,-50),glow,2,true);
        bool dome=sim.Fields.Any(field=>field.Caster==unit.Id&&sim.Time<field.Until);
        if(dome)
        {
            float pulse=.5f+.5f*MathF.Sin(sim.Time*2.5f);
            DrawArc(p+new Vector2(0,-30),26+pulse*4,Mathf.Pi,Mathf.Tau,28,glow with{ A=(byte)(120*pulse) },2,true);
        }
    }
    private void DrawChronoField()
    {
        if(!running)return;
        foreach(var shift in sim.ChronoShifts)
        {
            var color=shift.Team==0?new Color("bda6ff"):new Color("ff9a7a");
            EffectBasis(shift.Target,out var center,out var ex,out var ey);
            DrawPolyline(EffectArt.Loop(center,ex,ey,3f,40),color,2,true);
            // Light pillars on the roof of every unit that will move: the marker is what makes the shift
            // readable to both sides, and it belongs above the troops rather than painted on the ground.
            foreach(var unit in sim.ChronoMovers(shift.Team,shift.Target))
            {
                var at=Project(unit.Position);
                DrawArc(at,7,0,Mathf.Tau,20,color,2,true);
                DrawLine(at,at-new Vector2(0,26+6*MathF.Sin(sim.Time*4+unit.Id)),new Color(color,.55f),2,true);
                DrawLine(at,Project(shift.Target)+new Vector2(0,-6),color with{ A=(byte)70 },1,true);
            }
            if(ViewerVisible(shift.Target))
            {
                // A column of light at the arrival point: the destination, not just an outline.
                for(int band=0;band<3;band++)
                    DrawLine(center+new Vector2(0,-70+band*16),center+new Vector2(0,4),new Color(color,.10f+.06f*band),16-band*4,true);
                WorldLabel(center+new Vector2(0,-42),Loc.T("CHRONO ARRIVAL"),13,color);
            }
        }
        foreach(var field in sim.Fields)
        {
            var color=field.Team==0?new Color("8fd0ff"):new Color("ff9a7a");
            EffectBasis(field.Center,out var center,out var ex,out var ey);
            // The shell sits above the troops: a dome that is drawn under them cannot enclose anything.
            EffectArt.Dome(this,center,ex,ey,Simulation.FieldRadius,color,1f,sim.Time);
            WorldLabel(center+new Vector2(0,-58),Loc.T("AEGIS FIELD"),13,color);
        }
        if(targetingChrono&&mouse.X<BattleRight)
        {
            var at=Unproject(mouse);
            EffectBasis(at,out var center,out var ex,out var ey);
            DrawPolyline(EffectArt.Loop(center,ex,ey,3f,40),new Color("bda6ff"),2,true);
            WorldLabel(center+new Vector2(0,-30),Loc.T("CLICK TO SHIFT / CHRONO"),13,new Color("bda6ff"));
        }
        if(targetingField&&mouse.X<BattleRight)
        {
            var at=Unproject(mouse);
            EffectBasis(at,out var center,out var ex,out var ey);
            DrawPolyline(EffectArt.Loop(center,ex,ey,Simulation.FieldRadius,48),new Color("8fd0ff"),2,true);
            WorldLabel(center+new Vector2(0,-30),Loc.T("CLICK TO RAISE / FIELD"),13,new Color("8fd0ff"));
        }
    }
}
