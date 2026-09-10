using Godot;
using System;
namespace SignalFront;
public static class ModernFactionTests
{
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(2,Faction.Bastion,Faction.Veil,expandedMap:false){ComputerEnabled=false};
        foreach(var kind in new[]{Kind.Tidebreaker,Kind.Atlas})
        {
            var a=sim.Spawn(0,kind,kind==Kind.Tidebreaker?new(6,3):new(6,9));
            var b=sim.Spawn(1,kind,kind==Kind.Tidebreaker?new(16,3):new(16,9));
            check(Math.Abs(a.MaxHp-Content.Get(kind).Health*1.15f)<.01f&&a.Hp==a.MaxHp&&b.MaxHp==Content.Get(kind).Health,$"{kind} Bastion armor applies at spawn without granting Veil extra health");
            check(Math.Abs(b.Speed-a.Speed*1.15f)<.001f,$"{kind} Veil retains distinct mobility advantage");
        }
        var air=sim.Spawn(0,Kind.Kestrel,new(5,5));
        check(air.MaxHp==Content.Get(Kind.Kestrel).Health,"Bastion surface armor does not silently buff aircraft");
        var saved=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        foreach(var u in sim.Units)
            check(saved.Get(u.Id)!.MaxHp==u.MaxHp&&saved.Get(u.Id)!.Hp==u.Hp&&saved.Get(u.Id)!.Speed==u.Speed,"faction attributes survive modern-unit save round trip");
    }
}
