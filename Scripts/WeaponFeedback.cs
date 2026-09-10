using Godot;
namespace SignalFront;
public partial class Main
{
    private void DrawWeaponFeedback()
    {
        foreach(var shot in sim.Shots)
        {
            if(!sim.IsVisible(0,shot.From)||!sim.IsVisible(0,shot.To))continue;
            float age=sim.Time-shot.At;
            if(age<0||age>=.24f)continue;
            if(shot.Photon)
            {
                var from=Project(shot.From)+new Vector2(0,-66);
                var to=Project(shot.To)+new Vector2(0,shot.PhotonLink?-66:-8);
                float fade=1-age/.24f;
                DrawLine(from,to,new Color(.2f,1,1,.22f*fade),12,true);
                DrawLine(from,to,new Color(.6f,1,1,fade),4,true);
                DrawLine(from,to,new Color(1,1,1,fade),1,true);
                DrawCircle(to,8*fade,new Color(.4f,1,1,.5f*fade));
                continue;
            }
            var a=Project(shot.From)+new Vector2(0,shot.FromAir?-25:-8);
            // Launch facts belong to the shot: turning, moving or losing the
            // shooter must not move a tracer that has already been fired.
            if(shot.SourceKind==Kind.Tank)a=Project(shot.From)+TankMuzzleOffset(shot.To-shot.From);
            if(shot.SourceKind==Kind.Turret)a=Project(shot.From)+TurretMuzzleOffset(shot.To-shot.From);
            if(shot.SourceKind is Kind.Infantry or Kind.Rocket)a=Project(shot.From)+InfantryMuzzleOffset(shot.SourceKind.Value,shot.To-shot.From);
            var b=Project(shot.To)+new Vector2(0,shot.ToAir?-25:-8);
            if(shot.Heal)
            {
                DrawLine(a,b,cyan,1,true);DrawCircle(b,4*(1-age/.24f),cyan);
            }
            else if(shot.From==shot.To)
            {
                // Artillery impact has no tracer; retain its original hit flash.
                DrawCircle(b,4*(1-age/.24f),new Color("fff0b0"));
            }
            else if(age<.14f)
            {
                float fade=1-age/.14f;
                DrawLine(a,b,new Color(new Color("ffe3a0"),fade*fade),1.2f,true);
                if(shot.SourceKind is Kind.Tank or Kind.Turret)
                {
                    DrawCircle(a,5*fade,new Color(1,.72f,.3f,.3f*fade));
                    DrawCircle(a,2.3f*fade,new Color(1,.95f,.8f,fade));
                }
                DrawCircle(b,2.8f*fade,new Color(new Color("fff0b0"),fade));
            }
        }
    }
}
