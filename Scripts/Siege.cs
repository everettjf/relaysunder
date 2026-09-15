using Godot;
using System.Linq;
namespace SignalFront;
public sealed record Shell(int Team,Vector2 From,Vector2 To,float Fired,float Impact,bool CruiseMissile=false,bool Warhead=false,Faction? SourceFaction=null,int SourceUnitId=-1);
public sealed partial class Simulation
{
    public readonly System.Collections.Generic.List<Shell> Shells=new();
    private void ResolveShells()
    {
        foreach(var shell in Shells.Where(s=>s.Impact<=Time).ToArray())
        {
            // A superweapon warhead is an area blast with radiation; an ordinary shell hits one target.
            if(shell.Warhead){DetonateWarhead(shell);Shells.Remove(shell);continue;}
            foreach(var unit in Units.Where(u=>u.Alive&&u.Layer==CombatLayer.Ground&&AreHostile(u.Team,shell.Team)&&u.Position.DistanceTo(shell.To)<=.85f))
            {
                ApplyDamage(unit,Combat.Damage(new Unit{Kind=shell.CruiseMissile?Kind.Atlas:Kind.Artillery,Faction=shell.SourceFaction??Faction.Legacy},unit),shell.Team);
                if(ParticipantRulesRevision>=13&&!shell.CruiseMissile&&shell.SourceFaction==Faction.Resonance&&unit.Alive&&unit.Armed&&!unit.Building&&
                    Get(shell.SourceUnitId) is {Ready:true,Kind:Kind.Artillery,Faction:Faction.Resonance} source&&source.Team==shell.Team&&source.DisabledUntil<=Time)
                {unit.PulseUntil=Time+2;unit.PulseSource=source.Id;unit.PulseCenter=shell.To;}
            }
            Shots.Add(new(shell.To,shell.To,false,Time));Shells.Remove(shell);
        }
    }
}
public partial class Main
{
    private bool drillMode;
    private int drillTank,drillBattery;
    private void UpdateSiegeDrill()
    {
        if(!drillMode||sim.Finished)return;
        if(sim.Get(drillTank)==null||sim.Get(drillBattery)==null)
        {sim.Finished=true;sim.Winner=sim.Get(drillTank)!=null?0:1;sim.EndReason=sim.Winner==0?"Drill complete: battery destroyed":"Drill failed: tank lost. Try closing the distance.";}
    }
    private void StartSiegeDrill()
    {
        if(models.ItemCount==0){connection.Text=Loc.T("Connect a local model before starting a drill.");return;}
        // The drill lays out its own small legacy map, so it forces one the way the naval drill does: using the
        // selected map's index would index past the legacy set and throw on any of the large battlefields.
        int previousMap=mapChoice.Selected;mapChoice.Select(0);StartMatch();mapChoice.Select(previousMap);
        sim=new Simulation(0,sim.Teams[0].Faction,sim.Teams[1].Faction,expandedMap:false);
        RefreshTerrainStyle();ResetBattleCamera();drillMode=true;sim.ComputerEnabled=false;nextDecision=float.PositiveInfinity;
        foreach(var u in sim.Units.Where(u=>!u.Building))u.Hp=0;
        var tank=sim.Spawn(0,Kind.Tank,new(7,9));var siege=sim.Spawn(1,Kind.Artillery,new(11,9));
        sim.Order(tank,"hold",-1,tank.Position,"Drill: dodge the marked impact",true);
        sim.Order(siege,"hold",-1,siege.Position,"Training battery",true);
        drillTank=tank.Id;drillBattery=siege.Id;sim.RefreshVision();selected.Clear();selected.Add(tank.Id);
        status="TRAINING / scripted firing exercise";
        lastEvent=Loc.T("DRILL: Right-click to leave an INCOMING ring. Approach within 2.5 tiles to stop siege fire.");
    }
    private void DrawSiegeWarnings()
    {
        DrawCruiseMissiles();
        DrawSiegeProjectiles();
        foreach(var shell in sim.Shells.Where(s=>ViewerVisible(s.To)))
        {
            var p=Project(shell.To);float remaining=System.Math.Clamp((shell.Impact-sim.Time)/System.Math.Max(.001f,shell.Impact-shell.Fired),0,1);
            var color=shell.Team==0?new Color("f5d68a"):new Color("ff756d");
            var ring=Enumerable.Range(0,33).Select(i=>Project(shell.To+Vector2.FromAngle(i*Mathf.Tau/32)*.85f)).ToArray();
            DrawPolyline(ring,new Color(color,.7f),1.2f,true);
            // A small clock keeps timing readable without a second large circle
            // obscuring the troops inside the projected impact perimeter.
            var clock=p+new Vector2(0,-7);
            DrawArc(clock,3.5f,-Mathf.Pi/2,-Mathf.Pi/2+Mathf.Tau*remaining,24,color,1.5f,true);
            if(shell.CruiseMissile||shell.Team!=0)
                WorldLabel(p+new Vector2(0,-20),shell.CruiseMissile?"MISSILE INBOUND":"INCOMING",10,color);
        }
    }
}
