using Godot;
using System;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    public Vector2 RelayPosition=>Map.Relay??new(12,10);
    public int RelayOwner=-1,RelayCapturing=-1;
    public float RelayProgress;
    public bool RelayContested;
    // Relay overtime: the design's rule for a resource-exhausted stalemate, and the reason the relay
    // matters beyond vision and forward construction. Holding it protects a core; a team that does not
    // hold it is bombarded. The threshold sits at the top of the 12-18 minute design band, so a match
    // that finishes inside the target is untouched, and it is announced 180 seconds early so it is a
    // contestable objective rather than an invisible defeat timer. Measured over 21 automated matches,
    // two reached the safety cap with seven tech buildings each after the armies had fought to a standstill.
    public const float OvertimeAnnounceSeconds=900f,OvertimeSeconds=1080f,OvertimeDps=16f;
    public bool OvertimeAnnounced=>Time>=OvertimeAnnounceSeconds;
    public bool OvertimeActive=>Time>=OvertimeSeconds;
    public bool OvertimeProtected(int team)=>AreAllied(RelayOwner,team);
    private void TickOvertime(float dt)
    {
        if(Time>=OvertimeAnnounceSeconds&&Time-dt<OvertimeAnnounceSeconds)
            Notice=Loc.F("Relay overtime in {0}s. Hold the relay or your core will be bombarded.",(int)(OvertimeSeconds-OvertimeAnnounceSeconds));
        if(Time<OvertimeSeconds)return;
        if(Time-dt<OvertimeSeconds)Notice=Loc.T("Relay overtime: every core that does not hold the relay is taking damage.");
        foreach(var team in Enumerable.Range(0,Teams.Length))
        {
            if(Lifecycle!=null&&!Lifecycle.IsActive(team))continue;
            // With the relay unclaimed nobody is protected, which is what guarantees a decision.
            if(OvertimeProtected(team))continue;
            ApplyDamage(Base(team),OvertimeDps*dt);
        }
    }
    private void TickRelay(float dt)
    {
        var nearby=Units.Where(u=>u.Ready&&!u.Building&&u.Armed&&u.Position.DistanceTo(RelayPosition)<=1.5f).ToArray();
        RelayContested=nearby.Select(u=>Participants?.Players[u.Team].AllianceId??u.Team).Distinct().Count()>1;
        if(RelayContested)return;
        var infantry=nearby.FirstOrDefault(u=>u.Kind is Kind.Infantry or Kind.Rocket);
        if(infantry==null){RelayProgress=Math.Max(0,RelayProgress-dt);if(RelayProgress==0)RelayCapturing=-1;return;}
        int team=infantry.Team;
        if(AreAllied(team,RelayOwner)){RelayCapturing=-1;RelayProgress=0;return;}
        if(!AreAllied(RelayCapturing,team)){RelayCapturing=team;RelayProgress=0;}
        RelayProgress+=dt;
        if(RelayProgress>=8){RelayOwner=team;RelayProgress=0;RelayCapturing=-1;Notice=team==0?"Relay secured: vision and forward construction online.":"Enemy secured the relay.";RefreshVision();}
    }
    private void RevealRelay()
    {
        if(RelayOwner<0)return;
        for(int x=Math.Max(0,(int)RelayPosition.X-6);x<=Math.Min(Width-1,(int)RelayPosition.X+6);x++)
        for(int y=Math.Max(0,(int)RelayPosition.Y-6);y<=Math.Min(Height-1,(int)RelayPosition.Y+6);y++)
        {var p=new Vector2(x,y);if(p.DistanceTo(RelayPosition)<=6&&ClearShot(RelayPosition,p)){foreach(var owner in Enumerable.Range(0,Teams.Length).Where(t=>AreAllied(t,RelayOwner))){Visible[owner,x,y]=true;Explored[owner,x,y]=true;}}}
    }
}
public partial class Main
{
    // The overtime threshold has to be visible before it arrives, otherwise it is exactly the
    // invisible defeat timer the design forbids. The banner carries the countdown, then the live
    // state and who is protected by the relay.
    private void DrawOvertimeBanner()
    {
        if(!running||drillMode||!sim.OvertimeAnnounced)return;
        bool active=sim.OvertimeActive;
        var color=active?new Color("ff8f6a"):new Color("e7b967");
        string headline=active?"RELAY OVERTIME":Loc.F("RELAY OVERTIME IN {0}s",(int)Math.Max(0,Simulation.OvertimeSeconds-sim.Time));
        string detail=active
            ?(sim.RelayOwner<0?Loc.T("Relay unclaimed: every core is taking damage")
                :Loc.F("Relay held by {0}: other cores are taking damage",sim.RelayOwner==0?Loc.T("you"):Loc.T("the enemy")))
            :Loc.T("Hold the relay or your core will be bombarded");
        var size=new Vector2(520,52);
        var origin=new Vector2((ScreenSize.X-size.X)*.5f,86);
        DrawRect(new Rect2(origin,size),new Color(.12f,.09f,.08f,.74f));
        DrawRect(new Rect2(origin,new Vector2(size.X,2)),color);
        void CenterText(string text,float y,int point,Color ink)
        {
            float width=font.GetStringSize(text,HorizontalAlignment.Left,-1,point).X;
            DrawString(font,new Vector2(origin.X+(size.X-width)*.5f,y),text,HorizontalAlignment.Left,-1,point,ink);
        }
        CenterText(headline,origin.Y+22,14,color);
        CenterText(detail,origin.Y+40,11,new Color(UiPalette.PaperMuted));
    }
    private bool RelayHit(Vector2 point)=>new Rect2(Project(sim.RelayPosition)+new Vector2(-23,-44)*battleZoom,new Vector2(46,63)*battleZoom).HasPoint(point);
    private void DrawRelay()
    {
        if(!running||drillMode)return;
        var p=Project(sim.RelayPosition);var color=sim.RelayOwner==0?cyan:sim.RelayOwner==1?red:muted;
        var signal=sim.RelayContested?new Color("e7b967"):sim.RelayCapturing==0?cyan:sim.RelayCapturing==1?red:color;
        Diamond(p+new Vector2(0,2),23,14,new Color("202c39"));
        Diamond(p,21,12,new Color("526779"));
        Diamond(p+new Vector2(0,-2),16,9,new Color("263748"));
        DrawMultiline(new[]{p+new Vector2(-16,0),p+new Vector2(-7,5),p+new Vector2(7,5),p+new Vector2(16,0)},signal,2,true);
        DrawColoredPolygon(new[]{p+new Vector2(-7,-3),p+new Vector2(-5,-23),p+new Vector2(0,-28),p+new Vector2(6,-23),p+new Vector2(8,-3),p+new Vector2(0,2)},new Color("758b9c"));
        DrawColoredPolygon(new[]{p+new Vector2(0,-28),p+new Vector2(6,-23),p+new Vector2(8,-3),p+new Vector2(0,2)},new Color("394f63"));
        DrawLine(p+new Vector2(-2,-7),p+new Vector2(-2,-20),signal,2,true);
        DrawLine(p+new Vector2(0,-22),p+new Vector2(0,-34),new Color("bacbd7"),2,true);
        var emitter=p+new Vector2(0,-33);
        DrawArc(emitter,9,.15f,Mathf.Pi-.15f,16,signal,2,true);
        DrawArc(emitter,9,Mathf.Pi+.15f,Mathf.Tau-.15f,16,signal,2,true);
        DrawCircle(emitter,3,signal.Lightened(.3f));
        if(sim.RelayCapturing>=0)
        {
            DrawRect(new Rect2(p+new Vector2(-18,16),new(36,3)),new Color("263748"));
            DrawRect(new Rect2(p+new Vector2(-18,16),new(36*Mathf.Clamp(sim.RelayProgress/8,0,1),3)),signal);
        }
        string label=sim.RelayContested?"CONTESTED":sim.RelayCapturing>=0?$"CAPTURING {sim.RelayProgress/8*100:F0}%":sim.RelayOwner<0?"RELAY / INFANTRY CAPTURE":sim.RelayOwner==0?"RELAY / ALLIED":"RELAY / ENEMY";
        bool inspect=RelayHit(GetViewport().GetMousePosition())||
            selected.Any(id=>sim.Get(id) is { Action: "capture" });
        if(inspect||sim.RelayContested||sim.RelayCapturing>=0)
            WorldLabel(p+new Vector2(0,25),label,12,signal,p);

    }
}
