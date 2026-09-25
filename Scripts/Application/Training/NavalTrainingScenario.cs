using Godot;
using System.Linq;
namespace SignalFront;

internal sealed class NavalTrainingScenario
{
    public Simulation World { get; }
    public int Stage { get; private set; }
    public int ShipId { get; private set; }=-1;
    private int opponentId=-1;
    private Vector2 launch;
    public NavalTrainingScenario(Faction player,Faction enemy)
    {
        World=new Simulation(2,player,enemy,expandedMap:false){ComputerEnabled=false};
        World.MutableUnits.RemoveAll(u=>!u.Building);World.Teams[0].Credits=2600;
        World.Spawn(0,Kind.PowerPlant,new(4,10));World.Spawn(0,Kind.Factory,new(4,8));
        World.Spawn(0,Kind.PowerPlant,new(4,13));
        World.Spawn(0,Kind.Barracks,new(5,11));World.Spawn(0,Kind.Refinery,new(3,8));
        World.RefreshVision();
    }
    public void Advance()
    {
        if(World.Finished)return;
        var ship=World.Get(ShipId);
        if(ShipId>=0&&ship==null)
        {World.Finished=true;World.Winner=1;World.EndReason="Training frigate lost. Play again to retry naval operations.";return;}
        switch(Stage)
        {
            case 0:
                if(World.Has(0,Kind.Shipyard))Stage++;
                break;
            case 1:
                ship=World.Units.FirstOrDefault(u=>u.Team==0&&u.Kind==Kind.Tidebreaker&&u.Ready);
                if(ship!=null){ShipId=ship.Id;launch=ship.Position;Stage++;}
                break;
            case 2:
                if(ship!=null&&ship.Source=="Player"&&ship.Action=="move"&&ship.Position.DistanceTo(launch)>=2)
                {
                    var opponent=World.Spawn(1,Kind.Tidebreaker,new(14,3));opponent.Hp=96;
                    opponentId=opponent.Id;
                    World.Order(opponent,"attack",ship.Id,ship.Position,"Naval training opponent",true);
                    World.RefreshVision();Stage++;
                }
                break;
            case 3:
                if(opponentId>=0&&World.Get(opponentId)==null)Stage++;
                break;
            case 4:
                if(ship!=null&&ship.Hp>=ship.MaxHp&&World.Units.Any(u=>u.Team==0&&u.Kind==Kind.Shipyard&&u.Ready&&u.Position.DistanceTo(ship.Position)<=1.5f))
                {World.Finished=true;World.Winner=0;World.EndReason="Naval training complete: shipyard, launch, movement, combat and service.";}
                break;
        }
    }
}
