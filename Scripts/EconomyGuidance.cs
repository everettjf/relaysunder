using Godot;
using System;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private string EconomyGuidance()
    {
        Unit? Pending(Kind kind)=>sim.Units.Where(u=>u.Team==0&&u.Alive&&u.Kind==kind&&u.Construction>0)
            .OrderBy(u=>u.Construction).FirstOrDefault();
        string? Building(Kind kind,string name)=>Pending(kind) is { } unit?Loc.F("{0} BUILDING / {1}s",Loc.T(name),Math.Ceiling(unit.Construction)):null;
        if(sim.Efficiency(0)<1)return Pending(Kind.PowerPlant) is { } power?Loc.F("LOW POWER / plant ready in {0}s",Math.Ceiling(power.Construction)):Loc.T("LOW POWER / production at 35%");
        if(!sim.Has(0,Kind.PowerPlant))return Building(Kind.PowerPlant,"POWER PLANT")??Loc.T("START: Build a power plant");
        var miners=sim.Units.Where(u=>u.Team==0&&u.Alive&&u.Kind==Kind.Harvester).ToArray();
        bool anyPossibleOre=sim.Ores.Any(o=>!sim.IsExplored(0,o.Position)||sim.KnownOreAmount(0,o)!=0);
        if(!anyPossibleOre&&miners.All(u=>u.Cargo==0))return Loc.T("MINES DEPLETED / conserve credits");
        if(!sim.Has(0,Kind.Refinery))return Building(Kind.Refinery,"REFINERY")??Loc.T("NEXT: Build a refinery");
        if(miners.Length==0)return Loc.T(sim.CountWithQueues(0,Kind.Harvester)>0?"HARVESTER QUEUED / awaiting launch":"NO HARVESTER / recruit at refinery");
        if(miners.All(u=>u.Cargo==0))
        {
            bool localOre=sim.Ores.Any(o=>sim.IsExplored(0,o.Position)&&sim.KnownOreAmount(0,o)!=0&&miners.Any(u=>sim.InHarvestArea(u,o.Position)));
            if(!localOre)return Loc.T("NO LOCAL ORE / scout and expand");
        }
        return !sim.Has(0,Kind.Barracks)?Building(Kind.Barracks,"BARRACKS")??Loc.T("NEXT: Build barracks"):Loc.T("Economy online / recruit & defend");
    }
    private void AuditEconomyGuidance()
    {
        var previous=sim;
        try
        {
            sim=new Simulation{ComputerEnabled=false};
            var power=sim.Spawn(0,Kind.PowerPlant,new(3,12));power.Construction=7;
            if(EconomyGuidance()!="POWER PLANT BUILDING / 7s")throw new Exception("Pending opening generator prompts redundant construction");
            sim.Tick(2);
            if(EconomyGuidance()!="POWER PLANT BUILDING / 5s")throw new Exception("Construction guidance does not follow actual remaining work");
            power.Construction=0;var refinery=sim.Spawn(0,Kind.Refinery,new(5,12));refinery.Construction=12;
            if(EconomyGuidance()!="REFINERY BUILDING / 12s")throw new Exception("Pending refinery prompts redundant construction");
            refinery.Hp=0;
            if(EconomyGuidance()!="NEXT: Build a refinery")throw new Exception("Destroyed construction still promises refinery completion");
            refinery.Hp=refinery.MaxHp;refinery.Construction=0;
            var barracks=sim.Spawn(0,Kind.Barracks,new(7,12));barracks.Construction=10;
            if(EconomyGuidance()!="BARRACKS BUILDING / 10s")throw new Exception("Pending barracks prompts redundant construction");
            power.DisabledUntil=sim.Time+20;var replacement=sim.Spawn(0,Kind.PowerPlant,new(3,15));replacement.Construction=8;
            if(EconomyGuidance()!="LOW POWER / plant ready in 8s")throw new Exception("Power recovery construction is omitted from low-power guidance");
            power.DisabledUntil=0;replacement.Hp=0;
            GD.Print("CONSTRUCTION_GUIDANCE_OK actual countdown, generator/refinery/barracks, destroyed work and power recovery");
            var miner=sim.Units.Single(u=>u.Team==0&&u.Kind==Kind.Harvester);miner.Hp=0;
            if(!EconomyGuidance().StartsWith("NO HARVESTER"))throw new Exception("Missing miner is advertised as a working economy");
            sim.Enqueue(0,Kind.Harvester,refinery.Id,out _);
            if(!EconomyGuidance().StartsWith("HARVESTER QUEUED"))throw new Exception("Paid replacement miner is not acknowledged");
            refinery.Queue.Clear();miner.Hp=miner.MaxHp;
            foreach(var ore in sim.Ores)ore.Amount=0;
            sim.RefreshVision();
            if(EconomyGuidance().StartsWith("MINES DEPLETED"))throw new Exception("Economic guidance reveals unobserved ore depletion");
            foreach(var ore in sim.Ores)sim.Spawn(0,Kind.Wisp,ore.Position);
            sim.RefreshVision();
            if(!EconomyGuidance().StartsWith("MINES DEPLETED"))throw new Exception("Confirmed depletion is not explained");
            miner.Hp=0;
            if(!EconomyGuidance().StartsWith("MINES DEPLETED"))throw new Exception("Exhausted economy recommends a useless replacement miner");
            miner.Hp=miner.MaxHp;miner.Cargo=80;
            if(EconomyGuidance().StartsWith("MINES DEPLETED"))throw new Exception("Deliverable cargo is ignored by economic guidance");
            GD.Print("ECONOMY_GUIDANCE_OK: missing/queued harvester, fog-safe depletion and carried cargo");
        }
        finally{sim=previous;}
    }
}
