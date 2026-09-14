using Godot;
using System.Linq;
namespace SignalFront;
public sealed record Interception(Vector2 From,Vector2 To,float Height,float At);
public sealed partial class Simulation
{
    public readonly System.Collections.Generic.List<Interception> Interceptions=new();
    private void TickMissileDefense()
    {
        Interceptions.RemoveAll(hit=>Time-hit.At>.3f);
        foreach(var defense in Units.Where(u=>u.Kind==Kind.Aegis&&u.Ready&&u.Cooldown<=0&&u.DisabledUntil<=Time&&Supply(u.Team)>=Demand(u.Team)).OrderBy(u=>u.Id))
        {
            Vector2 Position(Shell shell)=>shell.From.Lerp(shell.To,Mathf.Clamp((Time-shell.Fired)/Mathf.Max(.001f,shell.Impact-shell.Fired),0,1));
            var missile=Shells.Where(s=>s.CruiseMissile&&AreHostile(s.Team,defense.Team)&&s.Fired<=Time&&s.Impact>Time&&
                IsVisible(defense.Team,Position(s))&&defense.Position.DistanceTo(Position(s))<=defense.Range)
                .OrderBy(s=>s.Impact).FirstOrDefault();
            if(missile==null)continue;
            float progress=Mathf.Clamp((Time-missile.Fired)/Mathf.Max(.001f,missile.Impact-missile.Fired),0,1);
            Interceptions.Add(new(defense.Position,Position(missile),18+Mathf.Sin(progress*Mathf.Pi)*28,Time));
            Shells.Remove(missile);defense.Cooldown=2.5f;
        }
    }
}
public partial class Main
{
    private void DrawInterceptions()
    {
        foreach(var hit in sim.Interceptions.Where(h=>ViewerVisible(h.From)&&ViewerVisible(h.To)))
        {
            float fade=1-(sim.Time-hit.At)/.3f;var a=Project(hit.From)+new Vector2(0,-40);var b=Project(hit.To)+new Vector2(0,-hit.Height);
            DrawLine(a,b,new Color(.4f,.9f,1,.35f*fade),7,true);DrawLine(a,b,new Color(.8f,1,1,fade),2,true);
            DrawArc(b,5+(1-fade)*16,0,Mathf.Tau,24,new Color(.7f,1,1,fade),2,true);
        }
    }
}
