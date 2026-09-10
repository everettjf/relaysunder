using Godot;
using System;
using System.Linq;
namespace SignalFront;
public static class ComputerSupportTests
{
    public static void Run(Action<bool,string> check)
    {
        Simulation Ready()
        {
            var s=new Simulation(0,Faction.Bastion,Faction.Veil,expandedMap:false){Time=200};
            s.Rocks.Clear();s.Units.RemoveAll(u=>!u.Building);s.Teams[1].Credits=500;
            s.Spawn(1,Kind.Factory,new(19,13));s.Spawn(1,Kind.Refinery,new(21,13));
            s.Spawn(1,Kind.Barracks,new(19,16));s.Spawn(1,Kind.PowerPlant,new(23,13));
            s.Spawn(1,Kind.DroneBay,new(23,10));s.Spawn(1,Kind.PowerPlant,new(23,16));
            s.Spawn(1,Kind.Harvester,new(20,12));s.Spawn(1,Kind.Harvester,new(21,12));
            for(int i=0;i<4;i++)s.Spawn(1,Kind.Infantry,new(19+i,14));
            s.Spawn(1,Kind.Wisp,new(15,8));s.Spawn(0,Kind.PowerPlant,new(13,8));
            s.RefreshVision();return s;
        }
        var s=Ready();var target=s.ComputerSupportTarget(1);
        check(target?.Kind==Kind.PowerPlant&&s.ComputerSupportReserve(1,target)==650,"support budget: visible generator and established army justify cast savings");
        s.Tick(.1f);
        check(s.Units.Where(u=>u.Team==1&&u.Kind is Kind.Factory or Kind.Barracks).All(u=>u.Queue.Count==0)&&s.Supports.Count==0,
            "support budget: ground production preserves incomplete support fund");
        s.Teams[1].Credits=650;s.Tick(3.1f);
        check(s.Supports.Count==1&&s.Supports[0].Target==target!.Position&&s.Teams[1].SupportReadyAt>s.Time&&s.Teams[1].Credits>=0,
            "support budget: director pays for visible generator strike at threshold");
        check(s.ComputerSupportTarget(1)==null&&s.ComputerSupportReserve(1,s.ComputerSupportTarget(1))==0,
            "support budget: cooldown releases savings");
        s=Ready();s.Spawn(0,Kind.Tank,new(19,10));s.RefreshVision();
        check(s.ComputerSupportReserve(1,s.ComputerSupportTarget(1))==0,"support budget: visible base raid releases savings");
        s=Ready();foreach(var u in s.Units.Where(u=>u.Team==1&&!u.Building))u.Position=new(23,16);s.RefreshVision();
        check(s.ComputerSupportTarget(1)==null,"support budget: lost vision releases target instead of using explored memory");
        s=Ready();s.Units.First(u=>u.Team==1&&u.Kind==Kind.Harvester).Hp=0;
        check(s.ComputerSupportTarget(1)==null,"support budget: damaged mining economy retains priority");
        s=Ready();s.Units.First(u=>u.Team==1&&u.Kind==Kind.Factory).DisabledUntil=s.Time+10;
        check(s.ComputerSupportTarget(1)==null,"support budget: disabled caster cannot reserve money");
        s=Ready();s.Time=240;
        check(s.ComputerTechnologyReserve(1)==900&&s.ComputerSupportReserve(1,s.ComputerSupportTarget(1))==0,
            "support budget: required missile technology keeps its funding priority");
        s=Ready();s.Difficulty=OpponentDifficulty.Relaxed;
        check(s.ComputerSupportTarget(1)==null,"support budget: relaxed difficulty respects later support timing");
        s=Ready();s.Units.RemoveAll(u=>u.Team==1&&u.Kind==Kind.DroneBay);s.Teams[1].Credits=650;s.Tick(.1f);
        check(s.Units.Any(u=>u.Team==1&&u.Kind==Kind.DroneBay&&!u.Ready)&&s.Supports.Count==0,
            "support budget: initial air infrastructure may spend before optional support");
    }
}
