using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private void DrawAtlas(Unit unit,Vector2 p,Color color)
    {
        Diamond(p,20,11,new Color("26363d"));Diamond(p+new Vector2(0,-7),18,10,new Color("879596"));
        for(int i=-1;i<=1;i+=2)
        {
            var a=p+new Vector2(-14,i*4-12);var b=a+new Vector2(27,-3);
            DrawLine(a,b,new Color("283c46"),7,true);DrawLine(a+new Vector2(2,-2),b+new Vector2(-3,-2),color,2,true);
        }
        DrawCircle(p+new Vector2(14,-14),3,new Color("e7b967"));
    }
    private void DrawCruiseMissiles()
    {
        foreach(var missile in sim.Shells.Where(s=>s.CruiseMissile))
        {
            float progress=Mathf.Clamp((sim.Time-missile.Fired)/Mathf.Max(.001f,missile.Impact-missile.Fired),0,1);
            var world=missile.From.Lerp(missile.To,progress);
            if(missile.Team!=LocalOwner&&!ViewerVisible(world))continue;
            var p=Project(world)+new Vector2(0,-18-Mathf.Sin(progress*Mathf.Pi)*28);
            var direction=(Project(missile.To)-Project(missile.From)).Normalized();
            DrawLine(p-direction*20,p,new Color(1,.65f,.22f,.5f),5,true);
            DrawLine(p-direction*8,p+direction*5,new Color("e7ede8"),3,true);
        }
    }
}
