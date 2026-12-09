// TutorialFlowAudit.cs — 逐阶段验证教学完成流程。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；RA7_TUTORIAL_MAP_RANGE=start:end 可让独立进程覆盖连续地图段，=count 只打印地图数量（供并行拆分）。
// 阅读入口：AuditTutorialFlow。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：逐阶段验证教学完成流程；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditTutorialFlow()
    {
        try
        {
            pauseWhenUnfocused=false;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            int firstMap=0,lastMap=Maps.All.Length;
            // Separate processes can cover disjoint map ranges while keeping each real training flow intact.
            var mapRange=System.Environment.GetEnvironmentVariable("RA7_TUTORIAL_MAP_RANGE");
            // "count" lets a caller split the catalog across parallel processes without knowing its size.
            if(mapRange=="count"){GD.Print($"TUTORIAL_MAP_COUNT {Maps.All.Length}");QuitWithAudio();return;}
            if(!string.IsNullOrEmpty(mapRange))
            {
                var endpoints=mapRange.Split(':');
                if(endpoints.Length!=2||!int.TryParse(endpoints[0],out firstMap)||!int.TryParse(endpoints[1],out lastMap)||
                   firstMap<0||lastMap<=firstMap||lastMap>Maps.All.Length)
                    throw new ArgumentException("RA7_TUTORIAL_MAP_RANGE must be start:end within the map catalog");
            }
            for(int map=firstMap;map<lastMap;map++)for(int faction=0;faction<Factions.Playable.Count;faction++)
            {
                buildReadyThenPlace=faction!=1;leftClickOrders=faction==1;
                mapChoice.Select(map);factionChoice.Select(faction);UpdateMenuStartHint();
                if(!menuStartHint.Text.Contains(Loc.T(Factions.FromChoice(faction).ToString())))throw new Exception("Training start summary describes wrong faction");
                MenuButton("GUIDED TRAINING").EmitSignal(Button.SignalName.Pressed);
                if(tutorial==null||sim.ComputerEnabled||sim.Teams[0].Credits!=startingFunds||sim.Teams[0].Faction!=Factions.FromChoice(faction))throw new Exception("Training opening differs from real starting economy");
                void StepTo(int stage,float limit=120)
                {
                    float deadline=sim.Time+limit;
                    while(tutorial.Stage<stage&&sim.Time<deadline&&!sim.Finished)_Process(1d/30);
                    if(tutorial.Stage!=stage)throw new Exception($"Training stalled: map={map}, faction={faction}, stage={tutorial.Stage}, expected={stage}, time={sim.Time}, credits={sim.Teams[0].Credits}");
                }
                void Focus(Vector2 point)=>CameraInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,Position=minimapOrigin+point*minimapCell});
                void IssueOrder(Vector2 point){Focus(point);var button=leftClickOrders?MouseButton.Left:MouseButton.Right;_UnhandledInput(new InputEventMouseButton{ButtonIndex=button,Pressed=true,Position=Project(point)});_UnhandledInput(new InputEventMouseButton{ButtonIndex=button,Pressed=false,Position=Project(point)});}
                void Build(Kind kind,int stage)
                {
                    UpdateEconomyUI();buildModeButton.EmitSignal(Button.SignalName.Pressed);buildButtons[kind].EmitSignal(Button.SignalName.Pressed);
                    if(SidebarConstruction)
                    {
                        int lane=Simulation.StructureLane(kind);
                        if(sim.Teams[0].LaneKind[lane]!=(int)kind)throw new Exception("Card did not queue the training structure: "+lastEvent);
                        float timeout=sim.Time+120;
                        while(sim.Teams[0].LaneRemaining[lane]>0&&sim.Time<timeout)_Process(1d/30);
                        UpdateTutorialUI();
                        if(!feed.Text.Contains(ConstructionLaneHint(kind)))throw new Exception("Training omitted the ready-card instruction");
                        buildButtons[kind].EmitSignal(Button.SignalName.Pressed);
                    }
                    if(placing!=kind)throw new Exception($"Training cannot select {kind}: {lastEvent}");
                    var sites=from x in Enumerable.Range(0,sim.Width) from y in Enumerable.Range(0,sim.Height)
                              let p=new Vector2(x,y) where PlacementCheck(kind,p)=="" orderby p.DistanceSquaredTo(sim.Base(0).Position) select p;
                    var site=sites.First();Focus(site);
                    _UnhandledInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,Position=Project(site)});
                    if(placing!=null||!sim.Units.Any(u=>u.Team==0&&u.Kind==kind))throw new Exception("Training placement input failed: "+lastEvent);
                    StepTo(stage);
                }
                void Recruit(Kind kind,int stage)
                {
                    UpdateEconomyUI();(kind==Kind.Infantry?infantryModeButton:trainModeButton).EmitSignal(Button.SignalName.Pressed);
                    if(trainButtons[kind].Disabled)throw new Exception("Training recruit unavailable: "+trainButtons[kind].Text);
                    trainButtons[kind].EmitSignal(Button.SignalName.Pressed);StepTo(stage);
                }
                _UnhandledInput(new InputEventKey{Keycode=Key.Tab,Pressed=true});StepTo(1);
                var guard=sim.Units.First(u=>selected.Contains(u.Id)&&u.Kind==Kind.Infantry);
                // Look for the same nearest reachable cell without searching routes to the entire map.
                var destination=(from x in Enumerable.Range(0,sim.Width) from y in Enumerable.Range(0,sim.Height) let p=new Vector2(x,y)
                                 where p.DistanceTo(guard.Position)>2&&sim.Walkable(Simulation.Cell(p))
                                 orderby p.DistanceSquaredTo(guard.Position) select p)
                                 .First(p=>sim.FindPath(guard.Position,p).Count>0);
                IssueOrder(destination);StepTo(2);
                Build(Kind.PowerPlant,3);Build(Kind.Refinery,4);StepTo(5);
                Build(Kind.Barracks,6);Recruit(Kind.Infantry,7);
                Build(Kind.Factory,8);Recruit(Kind.Tank,9);
                _UnhandledInput(new InputEventKey{Keycode=Key.Tab,Pressed=true});IssueOrder(sim.RelayPosition);StepTo(10,180);
                _UnhandledInput(new InputEventKey{Keycode=Key.Q,Pressed=true});StepTo(11);
                _Process(0);
                if(!sim.Finished||sim.Winner!=0||!result.Visible||pending!=null||sim.Teams[0].Credits<0)
                    throw new Exception("Training completion did not reach rules-only victory");
                GD.Print($"TUTORIAL_FLOW_CASE_OK map={map} faction={sim.Teams[0].Faction} time={sim.Time:F1} earned={sim.Teams[0].Earned} spent={sim.Teams[0].Spent} stages={tutorial.Stage}");
                if(!debriefSkirmish.Visible||outcome.Text!="TRAINING COMPLETE")throw new Exception("Training completion has no clear next-match action");
                debriefSkirmish.EmitSignal(Button.SignalName.Pressed);
                if(tutorial!=null||drillMode||navalTraining||sim.Finished||!sim.ComputerEnabled||sim.Time!=0||sim.Teams[0].Credits!=startingFunds||sim.MapIndex!=map||sim.Teams[0].Faction!=Factions.FromChoice(faction)||result.Visible)
                    throw new Exception("Graduation failed to start a fresh ordinary skirmish");
                ShowMenu();
                // Drain UI updates between cases instead of queueing 33 complete matches in one frame.
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            GD.Print($"TUTORIAL_FLOW_OK: {(lastMap-firstMap)*Factions.Playable.Count} map/faction cases, maps {firstMap}:{lastMap}, ordinary resources, actual command/placement/recruit handlers, paid construction/production, delivery, relay capture and rules delegation");
            await ToSignal(GetTree().CreateTimer(.8),SceneTreeTimer.SignalName.Timeout);QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
    }
}
