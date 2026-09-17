using Godot;
namespace SignalFront;
public partial class Main
{
    private void DrawWeaponFeedback()
    {
        foreach(var shot in sim.Shots)
        {
            if(!ViewerVisible(shot.From)||!ViewerVisible(shot.To))continue;
            // The storm draws its own bolts from the strike record, so its bookkeeping shot is not a tracer.
            if(shot.SourceKind==Kind.StormConduit)continue;
            float age=sim.Time-shot.At;
            if(age<0||age>=.24f)continue;
            if(shot.SourceKind==Kind.Artillery&&shot.SourceFaction==Faction.Veil)
            {
                var railFrom=Project(shot.From)+FactionSiegeMuzzle(shot.To-shot.From,shot.SourceFaction);
                var railTo=Project(shot.To)+new Vector2(0,-8);float railFade=1-age/.24f;
                DrawLine(railFrom,railTo,new Color(.3f,.8f,1,.3f*railFade),5,true);
                DrawLine(railFrom,railTo,new Color(.8f,.95f,1,railFade),1.5f,true);
                continue;
            }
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
            if(shot.SourceKind==Kind.Hornet&&factionAircraftAtlasEnabled&&factionAircraftAtlases.ContainsKey(shot.SourceFaction))
                a=Project(shot.From)+new Vector2(0,-25)+AircraftMuzzleOffset(shot.To-shot.From,shot.SourceFaction);
            if(shot.SourceKind==Kind.Tank)a=Project(shot.From)+TankMuzzleOffset(shot.To-shot.From);
            if(shot.SourceKind==Kind.Turret)a=Project(shot.From)+TurretMuzzleOffset(shot.To-shot.From);
            if(shot.SourceKind is Kind.Infantry or Kind.Rocket)a=Project(shot.From)+InfantryMuzzleOffset(shot.SourceKind.Value,shot.To-shot.From);
            var b=Project(shot.To)+new Vector2(0,shot.ToAir?-25:-8);
            if(shot.Heal)
            {
                var repairColor=shot.SourceKind==Kind.Medic&&shot.SourceFaction==Faction.Resonance?new Color("c9a7ff"):cyan;
                DrawLine(a,b,repairColor,1.5f,true);DrawCircle(b,4*(1-age/.24f),repairColor);
            }
            else if(shot.From==shot.To)
            {
                if(shot.SourceKind==Kind.Hornet&&shot.SourceFaction==Faction.Bastion)
                {
                    float fade=1-age/.24f;
                    for(int ray=0;ray<6;ray++)
                    {
                        var direction=Vector2.FromAngle(ray*Mathf.Tau/6);
                        DrawLine(b+direction*(3+age*12),b+direction*(7+age*24),new Color(1,.7f,.25f,fade),1.3f,true);
                    }
                }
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
