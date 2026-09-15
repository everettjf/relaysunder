using Godot;
using System;
using System.Linq;
namespace SignalFront;
public enum Faction { Legacy=0, Bastion=1, Veil=2, Resonance=3 }
public static class Factions
{
    public static readonly System.Collections.Generic.IReadOnlyList<Faction> Playable=Array.AsReadOnly(new[]{Faction.Bastion,Faction.Veil,Faction.Resonance});
    public static Faction FromChoice(int index)=>Playable[Math.Clamp(index,0,Playable.Count-1)];
    public static int ChoiceOf(Faction faction)=>faction switch{Faction.Veil=>1,Faction.Resonance=>2,_=>0};
    public static Faction DefaultOpponent(Faction faction)=>faction==Faction.Bastion?Faction.Veil:Faction.Bastion;
    public static string SourceName(Faction faction)=>faction switch{Faction.Bastion=>"Bastion Union",Faction.Veil=>"Veil Directorate",Faction.Resonance=>"Resonance Collective",_=>"Independent"};
    public static string Name(Faction faction)=>Loc.T(SourceName(faction));
    public static string Description(Faction faction)=>Loc.T(faction==Faction.Resonance?
        "Resonance: weaker direct fire. Signal suppression halves hostile surface weapon recovery in a marked area for eight seconds. Leave the area or destroy its factory to end the effect.":faction==Faction.Bastion?
        "Bastion: +15% health for tanks, repair rovers, siege crawlers, missile carriers and frigates. Stronger rover repairs. Siege Pulse support.":
        "Veil: +15% movement speed for combat troops, aircraft and frigates; harvesters keep normal speed. Blackout Field disables enemy buildings.");
    public static string Ability(Faction faction)=>Loc.T(faction switch{Faction.Resonance=>"Signal Suppression",Faction.Veil=>"Blackout Field",_=>"Siege Pulse"});
    public static string UnitName(Kind kind,Faction faction)=>Loc.T(kind switch
    {Kind.Tank when faction==Faction.Resonance=>"Resonator tank",Kind.Medic when faction==Faction.Resonance=>"Harmonic rover",Kind.Tank when faction==Faction.Bastion=>"Bulwark tank",Kind.Tank when faction==Faction.Veil=>"Strider tank",Kind.Medic when faction==Faction.Bastion=>"Field repair rover",Kind.Medic when faction==Faction.Veil=>"Relay rover",_=>Content.Get(kind).Name});
}
public sealed record SupportStrike(int Team,int Caster,Vector2 Target,Faction Faction,float Activates,bool Superweapon=false);
public sealed partial class Simulation
{
    public readonly System.Collections.Generic.List<SupportStrike> Supports=new();
    public float BuildingEfficiency(Unit building)=>building.DisabledUntil>Time?0:Efficiency(building.Team);
    public bool CastSupport(int team,Vector2 target,out string message)
    {
        var caster=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.Factory&&u.Ready&&u.DisabledUntil<=Time);
        if(Finished||caster==null){message=Loc.T("Requires an operational vehicle factory.");return false;}
        if(Efficiency(team)<1){message=Loc.T("Restore full power before calling support.");return false;}
        if(Time<Teams[team].SupportReadyAt){message=Loc.F("Support ready in {0}s.",Math.Ceiling(Teams[team].SupportReadyAt-Time));return false;}
        if(Teams[team].Credits<400){message=Loc.T("Support requires $400.");return false;}
        if(!Terrain(Cell(target))||!IsVisible(team,target)){message=Loc.T("Support target must be visible terrain.");return false;}
        Teams[team].Credits-=400;Teams[team].Spent+=400;Teams[team].SupportReadyAt=Time+90;
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,"support:0",caster.Id,(int)target.X,(int)target.Y,"Support",false));
        Supports.Add(new(team,caster.Id,target,Teams[team].Faction,Time+2.5f));message=Loc.F("{0} called. Keep the factory operational until activation.",Factions.Ability(Teams[team].Faction));return true;
    }
    private void TickSupport()
    {
        foreach(var strike in Supports.ToArray())
        {
            var caster=Get(strike.Caster);
            if(caster==null||caster.DisabledUntil>Time||Efficiency(strike.Team)<1){Supports.Remove(strike);if(strike.Team==0)Notice=Loc.T("Support interrupted: factory or power lost.");continue;}
            if(Time<strike.Activates)continue;
            if(strike.Faction==Faction.Resonance)
            {
                if(Time>=strike.Activates+(strike.Superweapon?SignalStormDuration:SignalSuppressionSeconds))Supports.Remove(strike);
                continue;
            }
            if(strike.Faction==Faction.Veil)
            {foreach(var b in Units.Where(u=>u.Alive&&AreHostile(u.Team,strike.Team)&&u.Building&&u.Position.DistanceTo(strike.Target)<=2.8f))b.DisabledUntil=Math.Max(b.DisabledUntil,Time+10);}
            else
            {for(int i=0;i<3;i++)Shells.Add(new(strike.Team,caster.Position,strike.Target+new Vector2((i-1)*.7f,(i-1)*.4f),Time,Time+.4f+i*.4f));}
            Supports.Remove(strike);
        }
    }
}
public partial class Main
{
    private OptionButton factionChoice=null!;
    private Button supportButton=null!;
    private bool targetingSupport;
    private void BeginSupport(){if(!running||paused||sim.Finished||tutorial!=null||navalTraining||drillMode)return;targetingSupport=true;placing=null;lastEvent=Loc.T("Click visible terrain for support ($400). Right-click or Esc cancels.");}
    private bool SupportInput(InputEvent e)
    {
        if(!running||paused||sim.Finished)return false;
        if(e is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.R){BeginSupport();return true;}
        if(!targetingSupport)return false;
        if(e is InputEventMouseMotion motion){mouse=motion.Position;return true;}
        if(e is InputEventKey cancel&&cancel.Pressed&&cancel.Keycode==Key.Escape){targetingSupport=false;return true;}
        if(e is InputEventMouseButton b&&b.Pressed)
        {
            if(b.ButtonIndex==MouseButton.Right){targetingSupport=false;return true;}
            if(b.ButtonIndex==MouseButton.Left&&b.Position.X<BattleRight&&b.Position.Y>95&&b.Position.Y<BattleBottom)
            {if(sim.CastSupport(0,Unproject(b.Position),out lastEvent))targetingSupport=false;return true;}
        }
        return false;
    }
    private void DrawSupport()
    {
        if(!running)return;
        foreach(var strike in sim.Supports.Where(s=>s.Superweapon||ViewerVisible(s.Target)))
        {
            string label="SUPPORT INCOMING";
            if(strike.Faction==Faction.Resonance)
            {
                if(!sim.SignalSourceOperational(strike)||sim.Time>=strike.Activates+(strike.Superweapon?Simulation.SignalStormDuration:Simulation.SignalSuppressionSeconds))continue;
                float remaining=sim.Time<strike.Activates?strike.Activates-sim.Time:
                    strike.Activates+(strike.Superweapon?Simulation.SignalStormDuration:Simulation.SignalSuppressionSeconds)-sim.Time;
                label=Loc.F(sim.Time<strike.Activates?"SIGNAL WARNING / {0}s":"SIGNAL SUPPRESSION / {0}s",Math.Ceiling(Math.Max(0,remaining)));
            }
            DrawSupportRing(strike.Target,ParticipantColor(strike.Team),label,
                strike.Superweapon?Simulation.SignalStormRadius:Simulation.SignalSuppressionRadius);
        }
        // Only hit units carry disruption. Do not imply that new arrivals are affected,
        // or reveal a hidden victim/source through a persistent impact marker.
        foreach(var victim in sim.Units.Where(u=>CanView(u)&&sim.ArtilleryPulseActive(u)))
        {
            var p=Project(victim.Position);
            DrawArc(p+new Vector2(0,-7),17,0,Mathf.Tau*Mathf.Clamp((victim.PulseUntil-sim.Time)/2,0,1),24,new Color("c9a7ff"),2,true);
            if(selected.Contains(victim.Id))
                DrawSupportRing(victim.PulseCenter,new Color("c9a7ff"),Loc.F("DISRUPTED / {0}s",Math.Ceiling(victim.PulseUntil-sim.Time)),.85f,50);
        }
        foreach(var b in sim.Units.Where(u=>u.Alive&&u.DisabledUntil>sim.Time&&CanView(u)))
            WorldLabel(Project(b.Position)+new Vector2(0,-48),"BLACKOUT",12,new Color("b7a1ff"));
        if(targetingSupport&&mouse.X<BattleRight)DrawSupportRing(Unproject(mouse),new Color("ecd186"),"CLICK TO CALL / $400");
    }
    private void DrawSupportRing(Vector2 at,Color color,string label,float radius=Simulation.SignalSuppressionRadius,float labelOffset=-25)
    {
        var ring=Enumerable.Range(0,49).Select(i=>Project(at+Vector2.FromAngle(i*Mathf.Tau/48)*radius)).ToArray();DrawPolyline(ring,color,2,true);
        WorldLabel(Project(at)+new Vector2(0,labelOffset),label,12,color,Project(at));
    }
    private void UpdateSupportUI()
    {
        supportButton.Visible=running&&!drillMode&&!navalTraining&&tutorial==null;
        supportButton.Text=$"{Factions.Ability(sim.Teams[0].Faction)} [R] / "+(sim.Time<sim.Teams[0].SupportReadyAt?$"{Math.Ceiling(sim.Teams[0].SupportReadyAt-sim.Time)}s":"$400");
        supportButton.Disabled=paused||sim.Finished;
    }
}
