using Godot;
using System;
namespace SignalFront;
public partial class Main
{
    private void UpdateCatalogProgress(Button button,float? fraction,bool waiting)
    {
        var bar=catalogProgress[button];bar.Visible=fraction.HasValue&&running&&!sim.Finished;
        if(!bar.Visible)return;
        bar.Value=Mathf.Clamp(fraction!.Value,0,1);
        bar.FillColor=waiting?new Color("edc780"):cyan;
    }
    private string ProductionSummary(Unit? producer)
    {
        if(producer==null)return Loc.T("Select a producer to view its queue.\nRecruit buttons use an available producer.");
        if(!IsProductionBuilding(producer))return Loc.F("{0} / No recruitment\nSelect a producer to view its queue.",producer.Name);
        if(!producer.Ready)return Loc.F("{0}\nUnder construction / {1}s\nRecruitment available when complete.",producer.Name,Math.Ceiling(producer.Construction));
        string state=BattleSuspended?Loc.T("PAUSED"):producer.DisabledUntil>sim.Time?Loc.F("BLACKOUT / {0}s",Math.Ceiling(producer.DisabledUntil-sim.Time)):
            producer.Queue.Count>0&&producer.Queue[0].Remaining<=0?Loc.T("EXIT BLOCKED / clear the launch area"):
            Loc.T(sim.BuildingEfficiency(producer)<1?"LOW POWER / 35% speed":"Production active");
        if(producer.Queue.Count==0)return Loc.F("{0}\nQueue empty",producer.Name)+(producer.Kind==Kind.Refinery?Loc.T(producer.MiningRally<0?" / Auto mining":" / Ore rally set"):"")+(Loc.T("Production active")==state?"":"\n"+state);
        var job=producer.Queue[0];float efficiency=sim.BuildingEfficiency(producer);
        string time=BattleSuspended||efficiency<=0?Loc.F("{0:F1}s work",job.Remaining):job.Remaining<=0?Loc.T("Ready"):Loc.F("{0:F1}s left",job.Remaining/efficiency);
        return Loc.F("{0} / {1} queued\n{2} / {3}\n{4}",producer.Name,producer.Queue.Count,Factions.UnitName(job.Kind,producer.Faction),time,state);
    }
    private void AuditProductionFeedback()
    {
        var previous=sim;bool previousPause=paused;var ids=System.Linq.Enumerable.ToArray(selected);
        try
        {
            sim=new Simulation{ComputerEnabled=false};sim.Teams[0].Credits=5000;paused=false;selected.Clear();
            var plant=sim.Spawn(0,Kind.PowerPlant,new(3,12));selected.Add(plant.Id);UpdateEconomyUI();
            var rally=plant.Rally;
            if(!queueInfo.Text.Contains("No recruitment")||EconomyInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Right,Position=new(500,300)})||plant.Rally!=rally)
                throw new Exception("Non-producer exposes recruitment or consumes rally input");
            sim.Units.Remove(plant);selected.Clear();
            var barracks=sim.Spawn(0,Kind.Barracks,new(4,12));sim.Spawn(0,Kind.Factory,new(6,12));selected.Add(barracks.Id);
            barracks.Construction=5;UpdateEconomyUI();
            if(!queueInfo.Text.Contains("Under construction")||EconomyInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Right,Position=new(500,300)}))
                throw new Exception("Unfinished producer exposes active production or rally input");
            barracks.Construction=0;
            sim.Enqueue(0,Kind.Infantry,barracks.Id,out _);sim.Tick(1);UpdateEconomyUI();
            if(!queueInfo.Text.Contains("16.1s left")||!queueInfo.Text.Contains("LOW POWER")||!trainButtons[Kind.Infantry].Text.Contains("35% speed"))throw new Exception("Low-power ETA does not reflect actual production speed");
            var bar=catalogProgress[trainButtons[Kind.Infantry]];
            if(!bar.Visible||Math.Abs(bar.Value-(1-barracks.Queue[0].Remaining/Content.Get(Kind.Infantry).Seconds))>.001)
                throw new Exception("Recruit progress bar does not match actual paid production work");
            float progress= (float)bar.Value;
            float work=barracks.Queue[0].Remaining;barracks.DisabledUntil=sim.Time+10;sim.Tick(1);UpdateEconomyUI();
            if(barracks.Queue[0].Remaining!=work||!queueInfo.Text.Contains("BLACKOUT")||queueInfo.Text.Contains("s left"))throw new Exception("Blackout progress or feedback is incorrect");
            if(Math.Abs(bar.Value-progress)>.001)throw new Exception("Blackout advanced displayed production progress");
            barracks.Queue[0].Remaining=0;UpdateEconomyUI();
            if(queueInfo.Text.Contains("EXIT BLOCKED"))throw new Exception("Blackout is incorrectly reported as an exit blockage");
            barracks.DisabledUntil=0;UpdateEconomyUI();
            foreach(var direction in new[]{Vector2.Right,Vector2.Down,Vector2.Left,Vector2.Up})sim.Rocks.Add(Simulation.Cell(barracks.Position+direction*1.2f));
            sim.Tick(1);UpdateEconomyUI();
            if(!queueInfo.Text.Contains("EXIT BLOCKED")||!queueInfo.Text.Contains("clear the launch area"))throw new Exception("Ready production does not explain exit wait");
            paused=true;UpdateEconomyUI();if(!queueInfo.Text.Contains("PAUSED"))throw new Exception("Paused queue still claims to be producing");
            paused=false;foreach(var direction in new[]{Vector2.Right,Vector2.Down,Vector2.Left,Vector2.Up})sim.Rocks.Remove(Simulation.Cell(barracks.Position+direction*1.2f));
            sim.Tick(1);UpdateEconomyUI();if(barracks.Queue.Count!=0||!queueInfo.Text.Contains("Queue empty"))throw new Exception("Cleared exit did not release completed unit");
            if(bar.Visible)throw new Exception("Completed queue retained its production bar");
            AuditMixedProducerOrders(barracks);
            sim=new Simulation{ComputerEnabled=false};sim.Rocks.Clear();sim.Units.RemoveAll(u=>!u.Building);
            sim.Ores.Clear();sim.Ores.Add(new(10000,new(3,6)));sim.Ores.Add(new(10001,new(10,14)));
            var home=sim.Spawn(0,Kind.Refinery,new(3,8));var forward=sim.Spawn(0,Kind.Refinery,new(10,12));
            sim.Teams[0].Credits=2000;sim.RefreshVision();
            var worker=sim.Spawn(0,Kind.Harvester,new(3,7));sim.AssignMining(worker,10000,out _);
            selected.Clear();UpdateEconomyUI();
            trainButtons[Kind.Harvester].EmitSignal(Button.SignalName.Pressed);
            if(forward.Queue.Count!=1||home.Queue.Count!=0||!selected.Contains(forward.Id))
                throw new Exception("Automatic worker recruitment did not use the unstaffed expansion");
            selected.Clear();selected.Add(home.Id);UpdateEconomyUI();
            trainButtons[Kind.Harvester].EmitSignal(Button.SignalName.Pressed);
            if(home.Queue.Count!=1||forward.Queue.Count!=1)
                throw new Exception("Explicit refinery selection did not retain production control");
            if(!EconomyInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Right,Position=Project(new(3,6))})||home.MiningRally!=10000)
                throw new Exception("Refinery right-click did not assign the known ore field");
            if(!EconomyInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Right,Position=Project(home.Position)})||home.MiningRally!=-1)
                throw new Exception("Refinery right-click did not restore automatic mining");
            GD.Print("REFINERY_RALLY_UI_OK: actual ore-target and refinery-reset mouse input");
            GD.Print("MINING_PRODUCER_UI_OK: actual automatic and explicitly selected paid recruit buttons");
            sim=new Simulation{ComputerEnabled=false};sim.Rocks.Clear();sim.Units.RemoveAll(u=>!u.Building);
            var rallyFactory=sim.Spawn(0,Kind.Factory,new(6,8));selected.Clear();selected.Add(rallyFactory.Id);
            var isolated=new Vector2(12,10);var originalRally=rallyFactory.Rally;
            foreach(var d in new[]{Vector2I.Right,Vector2I.Down,Vector2I.Left,Vector2I.Up})sim.Rocks.Add(Simulation.Cell(isolated)+d);
            EconomyInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Right,Position=Project(isolated)});
            if(rallyFactory.Rally!=originalRally||!lastEvent.Contains("reachable terrain"))throw new Exception("Unreachable rally changed the factory order or lacked feedback");
            EconomyInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Right,Position=Project(new(3,8))});
            if(rallyFactory.Rally!=new Vector2(3,8))throw new Exception("Reachable factory rally input failed");
            GD.Print("PRODUCTION_RALLY_UI_OK: unreachable point preserves rally and explains rejection; connected point accepted");
            GD.Print("PRODUCTION_FEEDBACK_OK: actual low-power ETA, frozen blackout work, state priority, launch wait and pause");
        }
        finally{sim=previous;paused=previousPause;selected.Clear();foreach(int id in ids)selected.Add(id);UpdateEconomyUI();}
    }
    private void AuditMixedProducerOrders(Unit barracks)
    {
        var oldOffset=battleOffset;float oldZoom=battleZoom;bool oldAttack=attackMove;
        try
        {
            battleOffset=Vector2.Zero;battleZoom=1;attackMove=false;sim.Rocks.Clear();
            var soldier=sim.Spawn(0,Kind.Infantry,new(5,9));
            selected.Clear();selected.Add(barracks.Id);
            var destination=new Vector2(6,9);
            var click=new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Right,Position=Project(destination)};
            _UnhandledInput(click);
            _UnhandledInput(new InputEventMouseButton{Pressed=false,ButtonIndex=MouseButton.Right,Position=Project(destination)});
            if(barracks.Rally.DistanceTo(destination)>.01f)throw new Exception("Producer-only selection lost rally control");
            var rally=barracks.Rally;selected.Add(soldier.Id);
            _UnhandledInput(click);
            _UnhandledInput(new InputEventMouseButton{Pressed=false,ButtonIndex=MouseButton.Right,Position=Project(destination)});
            if(soldier.Source!="Player"||soldier.Action!="move"||barracks.Rally!=rally)
                throw new Exception("Mixed producer selection swallowed troop move order");
            _UnhandledInput(new InputEventKey{Pressed=true,Keycode=Key.A});
            _UnhandledInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Right,Position=Project(new(7,9))});
            _UnhandledInput(new InputEventMouseButton{Pressed=false,ButtonIndex=MouseButton.Right,Position=Project(new(7,9))});
            if(soldier.Action!="advance"||attackMove||barracks.Rally!=rally)
                throw new Exception("Mixed producer selection swallowed attack-move or changed rally");
            _UnhandledInput(new InputEventKey{Pressed=true,Keycode=Key.A});UpdateEconomyUI();
            if(!feed.Text.Contains("ATTACK MOVE"))throw new Exception("Attack-move targeting hint is overwritten");
            _UnhandledInput(new InputEventKey{Pressed=true,Keycode=Key.Escape});
            if(attackMove||paused)throw new Exception("Escape did not cancel targeting before pause");
            _UnhandledInput(new InputEventKey{Pressed=true,Keycode=Key.A});Hold();
            if(attackMove)throw new Exception("Hold retained stale attack-move targeting");
            _UnhandledInput(new InputEventKey{Pressed=true,Keycode=Key.A});Autonomy();
            if(attackMove)throw new Exception("AI control retained stale attack-move targeting");
            selected.Clear();selected.Add(barracks.Id);
            _UnhandledInput(new InputEventKey{Pressed=true,Keycode=Key.A});
            if(attackMove)throw new Exception("Building-only selection entered troop targeting mode");
            GD.Print("ATTACK_MOVE_TARGETING_OK: visible hint, Escape cancellation, Hold/AI override, troop selection required");
            GD.Print("MIXED_PRODUCER_ORDERS_OK: producer-only rally, mixed troop move and attack-move through input");
        }
        finally{battleOffset=oldOffset;battleZoom=oldZoom;attackMove=oldAttack;}
    }
}
