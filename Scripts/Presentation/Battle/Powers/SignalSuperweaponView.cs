using Godot;
using System;
using System.Linq;
namespace SignalFront;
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
