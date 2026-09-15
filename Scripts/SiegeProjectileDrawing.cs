using Godot;
namespace SignalFront;
public partial class Main
{
    private void DrawSiegeProjectiles()
    {
        foreach(var shell in sim.Shells)
        {
            if(shell.CruiseMissile||sim.Time<shell.Fired||sim.Time>=shell.Impact)continue;
            float duration=Mathf.Max(.001f,shell.Impact-shell.Fired);
            float progress=Mathf.Clamp((sim.Time-shell.Fired)/duration,0,1);
            var world=shell.From.Lerp(shell.To,progress);
            // Clip projectile and trail to current player knowledge independently.
            if(!ViewerVisible(world))continue;
            var muzzle=FactionSiegeMuzzle(shell.To-shell.From,shell.SourceFaction??sim.Teams[shell.Team].Faction);
            Vector2 At(float t)=>Project(shell.From.Lerp(shell.To,t))+muzzle*(1-t)-new Vector2(0,Mathf.Sin(t*Mathf.Pi)*48);
            var tip=At(progress);
            float previous=Mathf.Max(0,progress-.035f);
            if(ViewerVisible(shell.From.Lerp(shell.To,previous)))
                DrawLine(At(previous),tip,new Color(1,.72f,.3f,.65f),2,true);
            DrawCircle(tip,2.2f,new Color("fff1cf"));
            float age=sim.Time-shell.Fired;
            if(age<.12f&&ViewerVisible(shell.From))
            {
                var origin=Project(shell.From)+muzzle;float fade=1-age/.12f;
                DrawCircle(origin,7*fade,new Color(1,.65f,.22f,.22f*fade));
                DrawCircle(origin,3*fade,new Color(1,.94f,.8f,fade));
            }
        }
    }
}
