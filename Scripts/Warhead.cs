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
public sealed record Blast(Vector2 Center,float At,float Radius,bool Nuclear);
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
        if(Finished||silo==null){message=Loc.T("Requires an operational missile silo.");return false;}
        if(Efficiency(team)<1){message=Loc.T("Restore full power before launching the warhead.");return false;}
        if(Teams[team].NukeCharge<NukeChargeSeconds)
        {
            message=Loc.F("Warhead charge {0}% / ready in {1}s.",Math.Floor(Teams[team].NukeCharge/NukeChargeSeconds*100),
                Math.Ceiling(NukeChargeSeconds-Teams[team].NukeCharge));
            return false;
        }
        if(!Terrain(Cell(target))||!IsVisible(team,target)){message=Loc.T("Warhead target must be visible terrain.");return false;}
        Teams[team].NukeCharge=0;Teams[team].NukeChargedAt=-1;
        // A warhead is a cruise missile with a much larger payload, so the existing interception layer
        // (Aegis and Sentinel, CombatLayer.Missile) can shoot it down on the way in.
        Shells.Add(new(team,silo.Position,target,Time,Time+NukeFlightSeconds,true,true));
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,"nuke:0",silo.Id,target.X,target.Y,"Warhead",false));
        message=Loc.T("Warhead launched. It is visible and interceptable for eight seconds.");
        Notice=team==0?message:Loc.T("Enemy warhead launched. Intercept it or clear the target area.");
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
                +(candidate.Building?3:0)+(candidate.Kind==Kind.Base?4:0);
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
public partial class Main
{
    private Button warheadButton=null!;
    private bool targetingWarhead;
    private void SetupWarheadButton()
    {
        warheadButton=ButtonAt(ui,"Missile silo [N]",new(205,173),new(300,32),BeginWarhead);
        warheadButton.Visible=false;
        warheadButton.TooltipText=Loc.T("A charged missile silo launches a tactical warhead at visible terrain. The missile flies for eight seconds, is visible to both sides and can be shot down by Aegis or Sentinel fire. The blast damages everything in seven tiles, aircraft included at half, and leaves radiation for fifteen seconds. Needs no credits to fire.");
    }
    private void BeginWarhead()
    {
        if(!running||paused||sim.Finished||tutorial!=null||navalTraining||drillMode)return;
        targetingWarhead=true;targetingStorm=false;targetingSupport=false;placing=null;
        lastEvent=Loc.T("Click visible terrain to target the warhead. Esc cancels.");
    }
    private bool WarheadInput(InputEvent e)
    {
        if(!running||paused||sim.Finished)return false;
        if(e is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.N){BeginWarhead();return true;}
        if(!targetingWarhead)return false;
        if(e is InputEventMouseMotion motion){mouse=motion.Position;return true;}
        if(e is InputEventKey cancel&&cancel.Pressed&&cancel.Keycode==Key.Escape){targetingWarhead=false;return true;}
        if(e is InputEventMouseButton b&&b.Pressed)
        {
            if(b.ButtonIndex==MouseButton.Right){targetingWarhead=false;return true;}
            if(b.ButtonIndex==MouseButton.Left&&b.Position.X<BattleRight&&b.Position.Y>95&&b.Position.Y<BattleBottom)
            {if(sim.CastWarhead(0,Unproject(b.Position),out lastEvent))targetingWarhead=false;return true;}
        }
        return false;
    }
    private void UpdateWarheadButton()
    {
        if(warheadButton==null)return;
        bool present=running&&sim.MissileSilo(0)!=null;
        warheadButton.Visible=present;
        if(!present){if(targetingWarhead)targetingWarhead=false;return;}
        bool ready=sim.NukeReady(0);
        warheadButton.Text=ready?Loc.T("Warhead READY [N]"):Loc.F("Warhead charging {0}% [N]",Math.Floor(sim.NukeCharge(0)/Simulation.NukeChargeSeconds*100));
        warheadButton.Disabled=!ready||BattleSuspended||sim.Finished;
    }
    // The silo in the world: a concrete pad with two blast doors and a launch rail. The bay doors open and the
    // missile nose rises as the charge fills, so the building itself reads as a countdown.
    private void DrawMissileSilo(Unit unit,Vector2 p,Color color,Color tint)
    {
        if(FactionBuildingTexture(unit.Kind,unit.Faction)!=null)
        {
            DrawBuildingSprite(unit.Kind,p,Colors.White,unit.Faction);
            float amount=Mathf.Clamp(sim.NukeCharge(unit.Team)/Simulation.NukeChargeSeconds,0,1);
            var well=p+new Vector2(0,-21);float height=6+26*amount;
            var body=new Color("b8c1cb");var energy=new Color("ffd27a");
            DrawRect(new Rect2(well+new Vector2(-4,-height),new(8,height)),body);
            DrawLine(well+new Vector2(2,-height),well+new Vector2(2,0),body.Darkened(.25f),2,true);
            DrawColoredPolygon(new[]{well+new Vector2(-4,-height),well+new Vector2(4,-height),well+new Vector2(0,-height-8)},body);
            if(sim.NukeReady(unit.Team))DrawCircle(well+new Vector2(0,-height-10),2,new Color(energy,.5f+.3f*MathF.Sin(sim.Time*4)));
            DrawSuperweaponCharge(p,amount,color,energy);
        }
        else
        {
        var dark=color.Darkened(.6f);var steel=color.Darkened(.25f);
        DrawRect(new Rect2(p+new Vector2(-26,-14),new(52,22)),dark);
        DrawRect(new Rect2(p+new Vector2(-22,-12),new(20,16)),steel);
        DrawRect(new Rect2(p+new Vector2(2,-12),new(20,16)),steel);
        for(int rung=-24;rung<8;rung+=8)DrawLine(p+new Vector2(-30,rung+16),p+new Vector2(-24,rung+16),steel,1.5f,true);
        float charge=Mathf.Clamp(sim.NukeCharge(unit.Team)/Simulation.NukeChargeSeconds,0,1);
        bool ready=sim.NukeReady(unit.Team);
        var body=ready?new Color("ffd27a"):new Color("8c9099").Lerp(new Color("ffd27a"),charge);
        float rise=6+charge*26;
        DrawRect(new Rect2(p+new Vector2(-6,-rise-14),new(12,26)),body);
        DrawColoredPolygon(new[]{p+new Vector2(-6,-rise-14),p+new Vector2(6,-rise-14),p+new Vector2(0,-rise-26)},body);
        if(ready)
        {
            float pulse=.5f+.5f*MathF.Sin(sim.Time*4f);
            DrawCircle(p+new Vector2(0,-rise-30),3+pulse*2,new Color(1,.85f,.5f,.7f*pulse));
        }
        }
        foreach(var shell in sim.Shells.Where(v=>v.Warhead&&v.Team==unit.Team&&v.Fired<=sim.Time&&v.Impact>sim.Time))
        {
            // The missile itself: a bright dot climbing from the silo towards the marked target.
            float progress=Mathf.Clamp((sim.Time-shell.Fired)/(shell.Impact-shell.Fired),0,1);
            var from=Project(shell.From);var to=Project(shell.To);
            var at=from.Lerp(to,progress)+new Vector2(0,-60*(1-progress));
            DrawLine(from,at,new Color(1,.8f,.45f,.5f),2,true);
            DrawCircle(at,4,new Color(1,.95f,.8f));
        }
    }
    private void DrawWarheads()
    {
        if(!running)return;
        // The impact marker is drawn for both sides, so an incoming warhead the player cannot see is still
        // legible: a countdown ring over the target while the missile is in the air.
        foreach(var shell in sim.Shells.Where(s=>s.Warhead&&s.Fired<=sim.Time&&s.Impact>sim.Time))
        {
            var color=shell.Team==0?new Color("ffd27a"):new Color("ff8a6a");
            var ring=Enumerable.Range(0,65).Select(i=>Project(shell.To+Vector2.FromAngle(i*Mathf.Tau/64)*Simulation.NukeRadius)).ToArray();
            DrawPolyline(ring,color,2,true);
            float progress=Mathf.Clamp((sim.Time-shell.Fired)/(shell.Impact-shell.Fired),0,1);
            var inner=Enumerable.Range(0,65).Select(i=>Project(shell.To+Vector2.FromAngle(i*Mathf.Tau/64)*Simulation.NukeRadius*(1-progress))).ToArray();
            DrawPolyline(inner,color,3,true);
            WorldLabel(Project(shell.To)+new Vector2(0,-40),Loc.T("WARHEAD INBOUND"),14,color);
        }
        foreach(var radiation in sim.Radiation)
        {
            float fade=Mathf.Clamp((radiation.Until-sim.Time)/Simulation.RadiationSeconds,0,1);
            EffectBasis(radiation.Center,out var center,out var ex,out var ey);
            // A contaminated edge with a slow shimmer; the field and its motes are under the units.
            var ring=EffectArt.Loop(center,ex,ey,Simulation.RadiationRadius,44);
            DrawPolyline(ring,new Color(.62f,.94f,.42f,.55f*fade),2f,true);
            for(int lick=0;lick<6;lick++)
            {
                float angle=lick*Mathf.Tau/6+sim.Time*.5f;
                var foot=EffectArt.At(center,ex,ey,Simulation.RadiationRadius,angle);
                DrawLine(foot,foot+new Vector2(0,-6-4*MathF.Sin(sim.Time*3+lick)),new Color(.72f,1,.6f,.3f*fade),1.4f,true);
            }
            if(ViewerVisible(radiation.Center))
                WorldLabel(center+new Vector2(0,-26),Loc.T("RADIATION"),12,new Color(.62f,.94f,.42f,Mathf.Max(.25f,fade)));
        }
        foreach(var blast in sim.Blasts)
        {
            float age=sim.Time-blast.At;float fade=Mathf.Clamp(1-age/1.2f,0,1);
            if(age<0||fade<=0)continue;
            EffectBasis(blast.Center,out var center,out var ex,out var ey);
            float tile=(ex.Length()+ey.Length())*.5f;
            // The ground plate belongs below the units; what rises above them is the fireball, dust and a second
            // shock ring.
            if(age<.4f)
            {
                float flash=1-age/.4f;
                DrawCircle(center-new Vector2(0,tile*.3f),blast.Radius*tile*(.35f+age*1.2f),new Color(1,.72f,.3f,.45f*flash));
                DrawCircle(center-new Vector2(0,tile*.45f),blast.Radius*tile*.22f,new Color(1,.95f,.76f,.8f*flash));
                DrawLine(center+new Vector2(0,-tile*.2f),center+new Vector2(0,-tile*(2.2f+1.6f*age)),new Color(1,.8f,.42f,.4f*flash),blast.Radius*tile*.5f,true);
            }
            DrawPolyline(EffectArt.Loop(center,ex,ey,blast.Radius*(1.2f+2.2f*age),44),new Color(1,.92f,.7f,fade*.85f),2.2f,true);
            for(int puff=0;puff<5;puff++)
            {
                float spread=(puff-2)*blast.Radius*.55f;
                var at=center+new Vector2(spread*tile,-age*46f-puff*4);
                DrawCircle(at,blast.Radius*tile*(.35f+.5f*age)*(.5f+.1f*puff),new Color(.17f,.16f,.15f,fade*(.26f-.03f*puff)));
            }
        }
        if(targetingWarhead&&mouse.X<BattleRight)
        {
            var at=Unproject(mouse);
            var ring=Enumerable.Range(0,65).Select(i=>Project(at+Vector2.FromAngle(i*Mathf.Tau/64)*Simulation.NukeRadius)).ToArray();
            DrawPolyline(ring,new Color("ecd186"),2,true);
            WorldLabel(Project(at)+new Vector2(0,-28),Loc.T("CLICK TO TARGET / WARHEAD"),13,new Color("ecd186"));
        }
    }
}
