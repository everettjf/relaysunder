using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private void DrawBattleTerrain()
    {
        var tint=sim.MapIndex==1?new Color(.78f,.73f,.62f):new Color(.64f,.71f,.69f);
        if(sim.ExpandedMap)
        {
            // Continue the same terrain texture beyond the operational boundary.
            // This is scenery only: movement, construction and the minimap use Map bounds.
            var corners=new[]{Vector2.Zero,new Vector2(ScreenSize.X,0),ScreenSize,new Vector2(0,ScreenSize.Y)};
            var world=corners.Select(Unproject).ToArray();
            DrawPolygon(world.Select(Project).ToArray(),new[]{tint.Darkened(.38f)},
                world.Select(p=>(p+Vector2.One*.5f)/8).ToArray(),groundTexture);
        }
        var ground=new[]{new Vector2(-.5f,-.5f),new Vector2(sim.Width-.5f,-.5f),
            new Vector2(sim.Width-.5f,sim.Height-.5f),new Vector2(-.5f,sim.Height-.5f)};
        DrawPolygon(ground.Select(Project).ToArray(),new[]{tint},
            ground.Select(p=>(p+Vector2.One*.5f)/8).ToArray(),groundTexture);
    }
}
