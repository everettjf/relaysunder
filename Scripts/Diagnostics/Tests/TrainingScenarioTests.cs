using System;
using System.Linq;
namespace SignalFront;

public static class TrainingScenarioTests
{
    public static void Run(Action<bool,string> check)
    {
        var siege=new SiegeTrainingScenario(Faction.Veil,Faction.Resonance);
        check(!siege.World.ComputerEnabled&&siege.World.Get(siege.TankId)?.Faction==Faction.Veil,
            "siege scenario owns its world and preserves player faction");
        siege.World.Get(siege.BatteryId)!.Hp=0;siege.Advance();
        check(siege.World.Finished&&siege.World.Winner==0,"siege scenario resolves destroyed battery without UI");
        var retry=new SiegeTrainingScenario(Faction.Veil,Faction.Resonance);
        retry.World.Get(retry.TankId)!.Hp=0;retry.Advance();
        check(retry.World.Finished&&retry.World.Winner==1&&siege.World.Winner==0,"siege retry has independent state and resolves tank loss");
        var naval=new NavalTrainingScenario(Faction.Veil,Faction.Resonance);
        check(naval.Stage==0&&naval.ShipId==-1&&!naval.World.ComputerEnabled&&naval.World.Teams[0].Credits==2600,
            "naval scenario begins with a fresh lesson and supported economy");
        var world=new Simulation();var tutorial=new TutorialProgress();tutorial.Initialize(world);
        check(!world.ComputerEnabled&&!world.Units.Any(u=>u.Team==1&&u.Alive&&!u.Building)&&
            world.Units.Where(u=>u.Team==0&&u.Armed&&!u.Building).All(u=>float.IsPositiveInfinity(u.LockUntil)),
            "guided scenario disables enemy attacks and requires initial manual input");
    }
}
