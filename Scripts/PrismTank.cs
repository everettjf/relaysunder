using Godot;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    public bool PrismTechnology=true;
    private void FirePrismTank(Unit source,Unit primary)
    {
        source.PhotonCharge=0;
        QueueDirectDamage(primary,Combat.Damage(source,primary),source.Team,directFire:false);
        Shots.Add(new(source.Position,primary.Position,false,Time,SourceKind:Kind.PrismTank,SourceFaction:source.Faction));
        foreach(var target in Units.Where(u=>u!=primary&&u.Ready&&AreHostile(source.Team,u.Team)&&
            Combat.CanTarget(source,u)&&CanSee(source.Team,u)&&u.Position.DistanceSquaredTo(primary.Position)<=6.25f&&
            ClearShot(primary.Position,u.Position)).OrderBy(u=>u.Position.DistanceSquaredTo(primary.Position)).ThenBy(u=>u.Id).Take(2))
        {
            QueueDirectDamage(target,Combat.Damage(source,target)*.5f,source.Team,directFire:false);
            Shots.Add(new(primary.Position,target.Position,false,Time,SourceKind:Kind.PrismTank,SourceFaction:source.Faction,PhotonLink:true));
        }
    }
}
