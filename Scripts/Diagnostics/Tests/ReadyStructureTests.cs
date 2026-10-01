// ReadyStructureTests.cs — 验证 revision 24 侧栏建造：付费、通道占用、就绪、放置、退款、存档与回放。
// 学习顺序：Scripts/Simulation/ReadyStructures.cs → Scripts/Application/Commands/BattleCommands.cs → 当前测试。
// 使用方式：自检入口以固定模拟步运行；同时确认 revision 23 仍拒绝侧栏建造，不连接模型。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class ReadyStructureTests
{
    private static Simulation World(int revision)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=revision};
        s.Teams[0].Credits=5000;
        return s;
    }
    private static void Step(Simulation s,float seconds){for(int i=0;i<(int)MathF.Ceiling(seconds*30);i++)s.Tick(1f/30);}
    private static Vector2 Site(Simulation s,Kind kind)
    {
        var home=s.Base(0).Position;
        return Enumerable.Range(-8,17).SelectMany(x=>Enumerable.Range(-8,17).Select(y=>home+new Vector2(x,y)))
            .Where(p=>s.BuildSiteRequirement(0,kind,p)=="").OrderBy(p=>p.DistanceSquaredTo(home)).ThenBy(p=>p.X).ThenBy(p=>p.Y).First();
    }

    internal static void Run(Action<bool,string> check)
    {
        var old=World(23);var oldCommands=new BattleCommands(old);
        check(!oldCommands.Execute(new PrepareStructureCommand(0,Kind.PowerPlant),out _),"sidebar construction: revision 23 keeps on-site construction only");

        var s=World(24);var commands=new BattleCommands(s);
        var def=Content.Get(Kind.PowerPlant);float credits=s.Teams[0].Credits;
        check(commands.Execute(new PrepareStructureCommand(0,Kind.PowerPlant),out _)&&Math.Abs(s.Teams[0].Credits-(credits-def.Cost))<.01f,"sidebar construction: preparing pays the full price up front");
        check(!commands.Execute(new PrepareStructureCommand(0,Kind.Refinery),out var busy)&&busy=="Another structure is already being built.","sidebar construction: one structure per lane");
        check(commands.Execute(new PrepareStructureCommand(0,Kind.Turret),out _)||s.BuildRequirement(0,Kind.Turret)!="","sidebar construction: the defense lane is independent of the structure lane");
        var site=Site(s,Kind.PowerPlant);
        check(!commands.Execute(new PlaceStructureCommand(0,Kind.PowerPlant,site),out _),"sidebar construction: an unfinished structure cannot be placed");
        Step(s,def.Seconds+.1f);
        check(s.Teams[0].LaneKind[0]==(int)Kind.PowerPlant&&s.Teams[0].LaneRemaining[0]<=0,"sidebar construction: the structure waits as ready after its build time");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(s.Snapshot())));
        check(restored.Teams[0].LaneKind[0]==(int)Kind.PowerPlant&&restored.Teams[0].LaneRemaining[0]<=0&&restored.WorldHash()==s.WorldHash(),"sidebar construction: a ready structure survives save and load");
        var water=s.Water.FirstOrDefault(p=>true,new Vector2I(-1,-1));
        if(water.X>=0)check(!commands.Execute(new PlaceStructureCommand(0,Kind.PowerPlant,water),out _),"sidebar construction: placement still validates the site");
        int count=s.Units.Count;
        check(commands.Execute(new PlaceStructureCommand(0,Kind.PowerPlant,site),out _)&&s.Units.Count==count+1&&s.Teams[0].LaneKind[0]==-1,"sidebar construction: placing puts the structure down and frees the lane");
        var plant=s.Units[^1];
        check(plant.Kind==Kind.PowerPlant&&!plant.Ready&&plant.Construction<=Simulation.PlacementBuildup+.001f,"sidebar construction: placement is followed only by a short buildup");
        Step(s,Simulation.PlacementBuildup+.1f);
        check(plant.Ready&&Math.Abs(plant.Hp-plant.MaxHp)<.5f,"sidebar construction: after the buildup the structure is complete at full health");
        credits=s.Teams[0].Credits;
        commands.Execute(new PrepareStructureCommand(0,Kind.Refinery),out _);
        check(commands.Execute(new CancelStructureCommand(0,0),out _)&&Math.Abs(s.Teams[0].Credits-credits)<.01f&&s.Teams[0].LaneKind[0]==-1,"sidebar construction: cancelling before placement refunds the full price");
        check(!commands.Execute(new CancelStructureCommand(0,0),out _),"sidebar construction: an empty lane cannot be cancelled");

        // Production hold (revision 24): a held job keeps its progress and makes no more until resumed.
        var hold=World(24);var holdCommands=new BattleCommands(hold);
        var barracks=hold.Spawn(0,Kind.Barracks,hold.Base(0).Position+new Vector2(-3,3));
        holdCommands.Execute(new RecruitCommand(0,barracks.Id,Kind.Infantry),out _);
        Step(hold,1);float remaining=barracks.Queue[0].Remaining;
        check(holdCommands.Execute(new ProductionHoldCommand(0,barracks.Id,true),out _)&&barracks.ProductionHeld,"production hold: a running job can be put on hold");
        Step(hold,3);
        check(Math.Abs(barracks.Queue[0].Remaining-remaining)<.001f,"production hold: a held job makes no progress");
        var held=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(hold.Snapshot())));
        check(held.Get(barracks.Id)!.ProductionHeld&&held.WorldHash()==hold.WorldHash(),"production hold: the hold survives save and load");
        check(holdCommands.Execute(new ProductionHoldCommand(0,barracks.Id,false),out _),"production hold: a held job resumes");
        Step(hold,1);
        check(barracks.Queue[0].Remaining<remaining,"production hold: a resumed job continues from where it stopped");
        holdCommands.Execute(new ProductionHoldCommand(0,barracks.Id,true),out _);
        holdCommands.Execute(new BuildingCommand(0,barracks.Id,BuildingOperation.CancelProduction),out _);
        check(!barracks.ProductionHeld&&barracks.Queue.Count==0,"production hold: cancelling the last job clears the hold");
        var legacy=World(23);var legacyBarracks=legacy.Spawn(0,Kind.Barracks,legacy.Base(0).Position+new Vector2(-3,3));var legacyCommands=new BattleCommands(legacy);
        legacyCommands.Execute(new RecruitCommand(0,legacyBarracks.Id,Kind.Infantry),out _);
        check(!legacyCommands.Execute(new ProductionHoldCommand(0,legacyBarracks.Id,true),out _),"production hold: revision 23 has no hold");

        var (log,report)=ReplayRunner.RecordAndVerify("sidebar-construction",()=>{var world=World(24);world.Spawn(0,Kind.Barracks,world.Base(0).Position+new Vector2(-3,3));return world;},420,(world,tick)=>
        {
            var gateway=new BattleCommands(world);var yard=world.Units.First(u=>u.Team==0&&u.Kind==Kind.Barracks);
            if(tick==30)gateway.Execute(new RecruitCommand(0,yard.Id,Kind.Infantry),out _);
            if(tick==60)gateway.Execute(new ProductionHoldCommand(0,yard.Id,true),out _);
            if(tick==120)gateway.Execute(new ProductionHoldCommand(0,yard.Id,false),out _);
            if(tick==0)gateway.Execute(new PrepareStructureCommand(0,Kind.PowerPlant),out _);
            if(tick==10)gateway.Execute(new CancelStructureCommand(0,0),out _);
            if(tick==20)gateway.Execute(new PrepareStructureCommand(0,Kind.PowerPlant),out _);
            if(tick==300)gateway.Execute(new PlaceStructureCommand(0,Kind.PowerPlant,Site(world,Kind.PowerPlant)),out _);
        },_=>{},hybridRuleLayer:false);
        check(log.Entries.Count(e=>e.Action.StartsWith("prepare:",StringComparison.Ordinal))==2&&log.Entries.Any(e=>e.Action=="cancel-structure:0")&&log.Entries.Count(e=>e.Action=="hold-production")==2&&log.Entries.Any(e=>e.Action.StartsWith("place:",StringComparison.Ordinal))&&
            report.Contains("REPLAY_MATCH_OK"),"sidebar construction and production hold: prepare, cancel, place, hold and resume replay exactly: "+report);
    }
}
