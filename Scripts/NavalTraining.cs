using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private bool navalTraining;
    private int navalStage,trainingShip=-1,trainingOpponent=-1;
    private Vector2 trainingLaunch;
    private static readonly string[] NavalSteps={"Build a coastal shipyard","Launch a frigate","Move along the coast","Defeat the hostile frigate","Return for repairs"};
    private static readonly string[] NavalInstructions={
        "Support buildings and $2600 are provided. BUILD > Coastal shipyard. Place it on land beside the northern water, near your core. Scroll the build list if needed.",
        "RECRUIT > Tidebreaker frigate at the bottom of the list. Wait for launch. The shipyard rally point must be on water.",
        "Select your frigate and right-click water at least 2 tiles along the coast. Ships cannot cross land. Wheel or + zooms; middle-drag pans.",
        "A damaged hostile frigate is approaching from the east and may be outside your vision. Hold position for automatic fire when it enters range, or sail east and right-click it once visible. Frigates cannot shoot aircraft.",
        "Move your damaged frigate back to water beside the shipyard. Within 1.5 tiles, the yard repairs 12 HP/sec at full power for $1 per HP. Wait for full health."
    };
    private void StartNavalTraining()
    {
        if(models.ItemCount==0){models.AddItem(RulesOnlyModel);models.Select(0);}
        int previousMap=mapChoice.Selected;mapChoice.Select(2);StartMatch();mapChoice.Select(previousMap);
        sim=new Simulation(2,sim.Teams[0].Faction,sim.Teams[1].Faction,expandedMap:false);
        RefreshTerrainStyle();ResetBattleCamera();
        navalTraining=true;navalStage=0;trainingShip=trainingOpponent=-1;
        model=RulesOnlyModel;nextDecision=float.PositiveInfinity;sim.ComputerEnabled=false;
        sim.Units.RemoveAll(u=>!u.Building);sim.Teams[0].Credits=2600;
        sim.Spawn(0,Kind.PowerPlant,new(4,10));sim.Spawn(0,Kind.Factory,new(4,8));
        sim.Spawn(0,Kind.PowerPlant,new(4,13));
        sim.Spawn(0,Kind.Barracks,new(5,11));sim.Spawn(0,Kind.Refinery,new(3,8));
        sim.RefreshVision();lastEvent=Loc.T("Naval training / no economy attacks / saving disabled.");
    }
    private void UpdateNavalTraining()
    {
        if(!navalTraining||sim.Finished)return;
        var ship=sim.Get(trainingShip);
        if(trainingShip>=0&&ship==null)
        {sim.Finished=true;sim.Winner=1;sim.EndReason="Training frigate lost. Play again to retry naval operations.";return;}
        switch(navalStage)
        {
            case 0:
                if(sim.Has(0,Kind.Shipyard))navalStage++;
                break;
            case 1:
                ship=sim.Units.FirstOrDefault(u=>u.Team==0&&u.Kind==Kind.Tidebreaker&&u.Ready);
                if(ship!=null){trainingShip=ship.Id;trainingLaunch=ship.Position;navalStage++;}
                break;
            case 2:
                if(ship!=null&&ship.Source=="Player"&&ship.Action=="move"&&ship.Position.DistanceTo(trainingLaunch)>=2)
                {
                    var opponent=sim.Spawn(1,Kind.Tidebreaker,new(14,3));opponent.Hp=96;
                    trainingOpponent=opponent.Id;
                    sim.Order(opponent,"attack",ship.Id,ship.Position,"Naval training opponent",true);
                    sim.RefreshVision();navalStage++;
                }
                break;
            case 3:
                if(trainingOpponent>=0&&sim.Get(trainingOpponent)==null)navalStage++;
                break;
            case 4:
                if(ship!=null&&ship.Hp>=ship.MaxHp&&sim.Units.Any(u=>u.Team==0&&u.Kind==Kind.Shipyard&&u.Ready&&u.Position.DistanceTo(ship.Position)<=1.5f))
                {sim.Finished=true;sim.Winner=0;sim.EndReason="Naval training complete: shipyard, launch, movement, combat and service.";}
                break;
        }
    }
    private void UpdateNavalTrainingUI()
    {
        if(!navalTraining||!running||sim.Finished)return;
        hud.Text=Loc.F("NAVAL TRAINING {0}/5 / {1}\nCREDITS ${2} / POWER {3}/{4}",navalStage+1,Loc.T(NavalSteps[navalStage]),(int)sim.Teams[0].Credits,sim.Demand(0),sim.Supply(0));
        economyHint.Text=NavalSteps[navalStage];feed.Text=NavalInstructions[navalStage];
    }
}
