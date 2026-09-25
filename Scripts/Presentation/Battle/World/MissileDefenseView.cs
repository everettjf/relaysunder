using Godot;
using System.Linq;
namespace SignalFront;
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
