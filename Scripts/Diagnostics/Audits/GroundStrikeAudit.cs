// GroundStrikeAudit.cs — 三阵营在陆地与原创跨河地图对照前排战损后的规则电脑小队。
// 学习顺序：GroundStandingOrders.cs → GroundStrikeReinforcements.cs → 当前审计。
// 使用：开发构建的 --ground-strike-audit；无模型，固定 30 Hz，注入可复现的前排战损。
using Godot;
using System;
using System.IO;
using System.Linq;

namespace SignalFront;

internal static class GroundStrikeAudit
{
    private const string Strike = "Standing mission: advance with ground strike group";
    private const string Regroup = "Standing mission: regroup artillery with a front line";

    internal static void Run(SceneTree tree)
    {
        try
        {
            string folder = ProjectSettings.GlobalizePath("res://tests/fixtures/ra2-import/yr-river-high");
            var river = RedAlert2MapImport.Read(Path.Combine(folder, "battlefield.yrm"), Path.Combine(folder, "theater.ini"),
                Directory.GetFiles(folder).Where(RedAlert2MapImport.IsTerrainTileFile).ToArray()).Map;
            foreach (var faction in Factions.Playable)
            {
                Verify(faction, null);
                Verify(faction, river);
            }
            GD.Print("GROUND_STRIKE_AUDIT_OK cases=6");
            tree.Quit();
        }
        catch(Exception error)
        {
            GD.PrintErr("GROUND_STRIKE_AUDIT_FAILED " + error);
            tree.Quit(1);
        }
    }

    private sealed record Opening(Simulation World, Unit Artillery, Unit[] Screen, Unit[] Guard, Unit Manual, Unit Model, Unit Factory);

    private static Opening Create(Faction faction, CustomMap? river, bool legacy)
    {
        var seats = new MatchParticipants(new ParticipantConfig[]
        {
            new(0,0,ParticipantController.LocalHuman,Factions.DefaultOpponent(faction),0,0),
            new(1,1,ParticipantController.Computer,faction,1,1)
        });
        var map = (river ?? CustomMap.Blank(96,72)) with { Id = "9157ce2dd33d41c8b3be5b0cc795830c" };
        var world = new Simulation(customMap:map,participants:seats,adaptiveParticipantLayout:true) { Time=155, LegacyGroundStrike=legacy };
        world.MutableUnits.RemoveAll(unit=>!unit.Building);
        Vector2 home = world.Units.Single(unit=>unit.Kind==Kind.Base&&unit.Team==1).Position;
        var factory = world.Spawn(1,Kind.Factory,home+new Vector2(5,4));
        world.Spawn(1,Kind.Barracks,home+new Vector2(5,-3));
        world.Spawn(1,Kind.PowerPlant,home+new Vector2(9,-4));
        var guard = Enumerable.Range(0,6).Select(i=>world.Spawn(1,i%2==0?Kind.Infantry:Kind.Rocket,
            home+new Vector2(4+i%2,-1+i/2))).ToArray();
        var assemble = river == null ? home+new Vector2(-7,0) : (Vector2)river.Definition.AuthoredBridges!.Single().EndB+new Vector2(7,-3);
        var screen = new[]
        {
            world.Spawn(1,Kind.Tank,assemble+new Vector2(-1,-1)),
            world.Spawn(1,Kind.Tank,assemble+new Vector2(1,-1)),
            world.Spawn(1,Kind.Rocket,assemble+new Vector2(-1,1))
        };
        var artillery = world.Spawn(1,Kind.Artillery,assemble+new Vector2(1,1));
        var manual = world.Spawn(1,Kind.Tank,home+new Vector2(1,-6));
        var model = world.Spawn(1,Kind.Artillery,home+new Vector2(3,-7));
        var commands = new BattleCommands(world);
        Require(commands.Execute(new PlayerControlCommand(1,manual.Id,PlayerControl.Guard),out _),"manual guard accepted");
        Require(world.Apply(model.Id,model.Revision,"hold",-1,"Explicit model hold",true),"model hold accepted");
        // Keep the model order current throughout this short drill, as if the model renewed it.
        model.LockUntil = world.Time + 90;
        world.RefreshVision();
        return new(world,artillery,screen,guard,manual,model,factory);
    }

    private static void Verify(Faction faction, CustomMap? river)
    {
        string label = faction + "/" + (river == null ? "land" : "bridge");
        var before = Create(faction,river,legacy:true);
        var after = Create(faction,river,legacy:false);
        void StartStrike(Opening opening)
        {
            // The casualty state begins with a real advance order and after both layouts launch a squad.
            for(int tick=0;tick<180&&opening.Artillery.Reason!=Strike;tick++)
            {
                opening.World.TickGroundStandingOrders();
                if(opening.Artillery.Reason==Strike)break;
                opening.World.Tick(1f/30);
            }
            Require(opening.Artillery.Reason==Strike&&opening.Artillery.CurrentAction==UnitAction.Advance,
                label+" initial strike never launched; "+opening.Artillery.Reason);
        }
        StartStrike(before);
        StartStrike(after);
        foreach(var opening in new[]{before,after})
        {
            foreach(var front in opening.Screen)front.Hp=0;
            opening.World.TickGroundStandingOrders();
        }
        Require(before.Artillery.Reason==Strike,label+" baseline battery should retain its old advance");
        Require(after.Artillery.Reason==Regroup,label+" isolated artillery did not regroup");
        int manualRevision=after.Manual.Revision,modelRevision=after.Model.Revision;
        var world=after.World;
        var startingIds=world.Units.Select(unit=>unit.Id).ToHashSet();
        bool paidTank=false;
        bool newArmor=false;
        bool resumed=false;
        for(int tick=0;tick<2700&&!(resumed&&newArmor);tick++)
        {
            world.TickHybridAi();
            world.Tick(1f/30);
            paidTank|=after.Factory.Queue.Any(job=>job.Kind==Kind.Tank);
            newArmor|=world.Units.Any(unit=>!startingIds.Contains(unit.Id)&&unit.Team==1&&unit.Kind==Kind.Tank);
            resumed|=after.Artillery.Action=="advance"&&after.Artillery.Reason==Strike&&
                world.Units.Any(unit=>!startingIds.Contains(unit.Id)&&unit.Team==1&&unit.Kind is Kind.Tank or Kind.Rocket or Kind.Infantry&&unit.Reason==Strike);
        }
        var core=world.Units.Single(unit=>unit.Kind==Kind.Base&&unit.Team==1);
        int homeGuard=after.Guard.Count(unit=>unit.Ready&&unit.Reason!=Strike&&
            unit.Position.DistanceSquaredTo(core.Position)<=Simulation.HomeGuardRadius*Simulation.HomeGuardRadius);
        if(!resumed)
            foreach(var unit in world.Units.Where(unit=>unit.Team==1&&unit.Ready&&!unit.Building&&unit.Armed))
                GD.Print($"GROUND_STRIKE_WAIT {label} {unit.Id} {unit.Kind} {unit.Position} {unit.Action}/{unit.Reason} goal={unit.Goal} path={unit.Path.Count}");
        Require(paidTank&&newArmor&&resumed,label+$" paid reinforcement did not resume the strike; tank={paidTank}/{newArmor}, artillery={after.Artillery.Action}/{after.Artillery.Reason} at {after.Artillery.Position}, queue={after.Factory.Queue.Count}");
        Require(homeGuard>=3,label+$" too few guards stayed behind: {homeGuard}");
        Require(after.Manual.Guarding&&after.Manual.Revision==manualRevision&&
            after.Model.Source=="Ollama"&&after.Model.Revision==modelRevision,label+" explicit order was replaced");
        bool crossed=false;
        if(river!=null)
        {
            var bank=river.Definition.AuthoredBridges!.Single().EndA;
            for(int tick=0;tick<900&&!crossed;tick++)
            {
                world.TickHybridAi();
                world.Tick(1f/30);
                crossed=world.Units.Any(unit=>!startingIds.Contains(unit.Id)&&unit.Team==1&&unit.Ready&&!unit.Building&&
                    !unit.Airborne&&!unit.Seaborne&&unit.Reason==Strike&&unit.Position.X<bank.X);
            }
            Require(crossed,label+" the reinforced group never crossed the bridge");
        }
        GD.Print($"GROUND_STRIKE_CASE_OK {label} baseline=isolated-advance regroup=true queuedTank={paidTank} producedTank={newArmor} resumed={resumed} crossed={crossed} guards={homeGuard} time={world.Time:F1}");
    }

    private static void Require(bool condition,string reason)
    {
        if(!condition)throw new InvalidDataException(reason);
    }
}
