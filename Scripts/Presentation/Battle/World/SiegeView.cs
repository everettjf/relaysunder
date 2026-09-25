using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private bool drillMode;
    private SiegeTrainingScenario? siegeScenario;
    private void UpdateSiegeDrill()
    {
        if(drillMode)siegeScenario?.Advance();
    }
    private void StartSiegeDrill()
    {
        if(models.ItemCount==0){connection.Text=Loc.T("Connect a local model before starting a drill.");return;}
        // The drill lays out its own small legacy map, so it forces one the way the naval drill does: using the
        // selected map's index would index past the legacy set and throw on any of the large battlefields.
        int previousMap=mapChoice.Selected;mapChoice.Select(0);StartMatch();mapChoice.Select(previousMap);
        siegeScenario=new SiegeTrainingScenario(sim.Teams[0].Faction,sim.Teams[1].Faction);
        sim=siegeScenario.World;
        RefreshTerrainStyle();ResetBattleCamera();drillMode=true;nextDecision=float.PositiveInfinity;
        selected.Clear();selected.Add(siegeScenario.TankId);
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
            var color=shell.Team==LocalOwner?new Color("f5d68a"):new Color("ff756d");
            var ring=Enumerable.Range(0,33).Select(i=>Project(shell.To+Vector2.FromAngle(i*Mathf.Tau/32)*.85f)).ToArray();
            DrawPolyline(ring,new Color(color,.92f),1.8f,true);
            // A small clock keeps timing readable without a second large circle
            // obscuring the troops inside the projected impact perimeter.
            var clock=p+new Vector2(0,-7);
            DrawArc(clock,4f,-Mathf.Pi/2,-Mathf.Pi/2+Mathf.Tau*remaining,24,color,1.8f,true);
            if(shell.CruiseMissile||shell.Team!=LocalOwner)
                WorldLabel(p+new Vector2(0,-42),Loc.T(shell.CruiseMissile?"MISSILE INBOUND":"INCOMING"),14,color,p,true);
        }
    }
}
