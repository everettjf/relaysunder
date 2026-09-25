using Godot;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    internal bool KnownGroundThreatAt(int team,Vector2 point)=>Units.Any(u=>AreHostile(u.Team,team)&&u.Ready&&u.Armed&&
        CanSee(team,u)&&(Content.Get(u.Kind).Targets&CombatLayer.Ground)!=0&&
        u.Position.DistanceTo(point)<=u.Range&&u.Position.DistanceTo(point)>=u.MinRange&&
        (u.Kind==Kind.Atlas||ClearShot(u.Position,point)));
}
