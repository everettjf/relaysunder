using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
public partial class Main
{
    private async Task AuditRotationRendering(Func<string,Task> capture)
    {
        sim=new Simulation(2){ComputerEnabled=false,Time=100};
        sim.Units.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();model=RulesOnlyModel;
        var roster=Content.Troops.Concat(new[]{Kind.Turret,Kind.Sentinel,Kind.PhotonArray,Kind.Aegis}).ToArray();
        var actors=new System.Collections.Generic.List<Unit>();int index=0;
        foreach(int team in new[]{0,1})foreach(var kind in roster)
        {
            var unit=sim.Spawn(team,kind,new Vector2(6+index%6*4,5+index/6*4));index++;
            if(kind==Kind.Harvester)unit.Cargo=160;
            actors.Add(unit);
        }
        for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
        battleZoom=1.5f;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(17,13));
        lastEvent="ROTATION REVIEW / all mobile roles and procedural defenses / both teams";
        async Task Heading(float angle)
        {
            foreach(var unit in actors)unit.Facing=Vector2.FromAngle(angle);
            QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        }
        await Heading(0);await capture("rotation-zero");
        for(int degree=0;degree<360;degree++)await Heading(Mathf.DegToRad(degree));
        // Exact edge-on turret walls plus small neighborhoods. Integer-degree
        // sweeps alone miss most of these six-sided prism alignments.
        Vector2[] rim={new(-9,-6),new(7,-6),new(12,0),new(7,6),new(-9,6),new(-12,0)};
        int critical=0;
        foreach(float zoom in new[]{.4f,.8f,1.6f,2.5f})
        {
            battleZoom=zoom;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(17,13));
            for(int i=0;i<rim.Length;i++)
            {
                var edge=rim[(i+1)%rim.Length]-rim[i];
                float angle=Mathf.Atan2(edge.X-edge.Y,edge.X+edge.Y);
                foreach(float turn in new[]{0f,Mathf.Pi})foreach(float epsilon in new[]{-.0001f,-.00001f,0f,.00001f,.0001f})
                {await Heading(angle+turn+epsilon);critical++;}
            }
        }
        battleZoom=1.5f;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(17,13));
        await Heading(Mathf.Pi/4);await capture("rotation-diagonal");
        GD.Print($"ROTATION_RENDER_OK roles={roster.Length} teams=2 headings=360 criticalViews={critical}; actual rendered coverage, check engine log for errors");
    }
}
