using Godot;
using System.Linq;
namespace SignalFront;

internal sealed class SiegeTrainingScenario
{
    public Simulation World { get; }
    public int TankId { get; }
    public int BatteryId { get; }
    public SiegeTrainingScenario(Faction player,Faction enemy)
    {
        World=new Simulation(0,player,enemy,expandedMap:false){ComputerEnabled=false};
        foreach(var unit in World.Units.Where(u=>!u.Building))unit.Hp=0;
        var tank=World.Spawn(0,Kind.Tank,new(7,9));var battery=World.Spawn(1,Kind.Artillery,new(11,9));
        World.Order(tank,"hold",-1,tank.Position,"Drill: dodge the marked impact",true);
        World.Order(battery,"hold",-1,battery.Position,"Training battery",true);
        TankId=tank.Id;BatteryId=battery.Id;World.RefreshVision();
    }
    public void Advance()
    {
        if(World.Finished)return;
        if(World.Get(TankId)==null||World.Get(BatteryId)==null)
        {
            World.Finished=true;World.Winner=World.Get(TankId)!=null?0:1;
            World.EndReason=World.Winner==0?"Drill complete: battery destroyed":"Drill failed: tank lost. Try closing the distance.";
        }
    }
}
