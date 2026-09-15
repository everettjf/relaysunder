using Godot;
using System;
using System.Linq;
namespace SignalFront;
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
        if(Finished||spire==null){message=Loc.T("Requires a charged, powered signal spire.");return false;}
        if(!Terrain(Cell(target))||!IsVisible(team,target)){message=Loc.T("Signal storm target must be visible terrain.");return false;}
        spire.SignalCharge=0;
        Supports.Add(new(team,spire.Id,target,Faction.Resonance,Time+3,true));
        if(Recording)Replay.Add(new(TickIndex,team,"signal-storm:0",spire.Id,target.X,target.Y,"Signal storm",false));
        message=Loc.T("Signal storm called: leave the marked area or destroy its spire.");Notice=message;return true;
    }
}

public partial class Main
{
    private void DrawSignalSpire(Unit unit,Vector2 p,Color owner)
    {
        if(FactionBuildingTexture(unit.Kind,unit.Faction)!=null)
        {
            DrawBuildingSprite(unit.Kind,p,Colors.White,unit.Faction);
            float amount=unit.SignalCharge/Simulation.SignalChargeSeconds;
            bool powered=unit.Ready&&unit.DisabledUntil<=sim.Time&&sim.Efficiency(unit.Team)>=1;
            var energy=new Color("a0d9f4");var emitter=p+new Vector2(0,-68);
            if(powered)
            {
                DrawCircle(emitter,3,new Color(energy,.25f+.65f*amount));
                if(amount>=1)DrawArc(emitter,7+2*Mathf.Sin(sim.Time*3),0,Mathf.Tau,24,new Color(energy,.7f),1.5f,true);
            }
            DrawSuperweaponCharge(p,amount,owner,energy);return;
        }
        var metal=new Color("514c69");var light=new Color("c2afe8");
        DrawCircle(p+new Vector2(0,9),28,new Color(0,0,0,.3f));
        DrawColoredPolygon(new[]{p+new Vector2(-30,0),p+new Vector2(0,-16),p+new Vector2(30,0),p+new Vector2(0,16)},metal);
        DrawLine(p+new Vector2(-18,0),p+new Vector2(-12,-52),metal.Lightened(.3f),6,true);
        DrawLine(p+new Vector2(18,0),p+new Vector2(12,-52),metal.Lightened(.3f),6,true);
        DrawArc(p+new Vector2(0,-51),22,0,Mathf.Tau,48,light,4,true);
        DrawArc(p+new Vector2(0,-51),14,0,Mathf.Tau,40,owner,2,true);
        float charge=unit.SignalCharge/Simulation.SignalChargeSeconds;
        DrawCircle(p+new Vector2(0,-51),6,new Color(light,.4f+.6f*charge));
        DrawLine(p+new Vector2(-15,5),p+new Vector2(15,5),owner,3,true);
    }
}
