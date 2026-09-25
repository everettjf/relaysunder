using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
public partial class Main
{
    private float destructionAfterEnd;
    private bool pauseOnDestruction;
    private readonly Dictionary<Vector2I,int> smokeDensity=new();
    private readonly Vector2[] scarOutline=new Vector2[12];
    private void DrawBattleScars()
    {
        foreach(var scar in sim.BattleScars)
        {
            float age=sim.Time-scar.At;
            if(age<.25f||age>=90||(scar.SeenBy&1)==0||!ViewerVisible(scar.Position))continue;
            var point=Project(scar.Position);
            float radius=scar.Building?27:scar.Kind is Kind.Infantry or Kind.Rocket?7:15;
            float fade=Mathf.Min(1,(90-age)/20)*Mathf.Min(1,age);
            for(int i=0;i<scarOutline.Length;i++)
            {
                float angle=i*Mathf.Tau/scarOutline.Length;
                float rough=1+((scar.Id+i*7)%5-2)*.07f;
                scarOutline[i]=point+new Vector2(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius*.48f)*rough;
            }
            DrawColoredPolygon(scarOutline,new Color(.18f,.13f,.10f,.42f*fade));
            for(int i=0;i<4;i++)
            {
                float angle=(scar.Id%11)*.4f+i*1.7f;
                var offset=new Vector2(Mathf.Cos(angle)*radius*.55f,Mathf.Sin(angle)*radius*.24f);
                DrawLine(point+offset,point+offset+new Vector2(3,-1),new Color(.54f,.40f,.27f,.55f*fade),1.2f,true);
            }
        }
    }
    private void DrawDestructions()
    {
        smokeDensity.Clear();
        Vector2I Sector(Destruction effect)=>new(Mathf.FloorToInt(effect.Position.X/2),Mathf.FloorToInt(effect.Position.Y/2));
        bool Visible(Destruction effect)=>sim.Time+destructionAfterEnd-effect.At<DestructionDrawing.Duration&&(effect.SeenBy&1)!=0&&ViewerVisible(effect.Position);
        foreach(var effect in sim.Destructions)
            if(Visible(effect)&&sim.Time+destructionAfterEnd-effect.At<DestructionDrawing.SmokeDuration(effect.Kind))
            {var cell=Sector(effect);smokeDensity[cell]=smokeDensity.GetValueOrDefault(cell)+1;}
        foreach(var effect in sim.Destructions)
            if(Visible(effect))
            {
                // Reduce only smoke opacity in a dense loss cluster; every impact remains visible.
                float strength=1/(1+.45f*Math.Max(0,smokeDensity.GetValueOrDefault(Sector(effect))-1));
                DestructionDrawing.Draw(this,effect,Project(effect.Position),sim.Time+destructionAfterEnd-effect.At,smokeStrength:strength);
            }
    }
}
