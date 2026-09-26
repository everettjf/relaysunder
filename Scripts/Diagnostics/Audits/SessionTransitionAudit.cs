// SessionTransitionAudit.cs — 验证切换对局时旧任务和界面状态被清理。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditSessionTransitions、AuditBattlefieldTransitions。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;

// 本分文件负责：验证切换对局时旧任务和界面状态被清理；与同名 partial 类型共享状态。
public partial class Main
{
    // Native lifecycle fixture, not a natural match/endurance/FPS benchmark. Seed
    // presentation-only state before each real transition and require synchronous
    // cleanup before another draw could hide a stale-cache bug.
    private async Task AuditBattlefieldTransitions(Func<string,Task> capture)
    {
        if(DisplayServer.GetName()=="headless")throw new Exception("Battlefield transitions require native rendering");
        SetProcess(false);SetProcessUnhandledInput(false);
        models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
        var maskId=landscapeBuildingMask!.GetInstanceId();
        var treeId=landscapeTreeAtlas!.GetInstanceId();
        var buildingId=landscapeBuildingAtlas!.GetInstanceId();
        var retired=new System.Collections.Generic.List<WeakReference>();
        var samples=new System.Collections.Generic.List<object>();
        using var process=System.Diagnostics.Process.GetCurrentProcess();
        void Dirty()
        {
            var actor=sim.Units.First(u=>u.Alive&&!u.Building);
            var track=new MovementFeedbackCache.Track(actor.Position,actor.Position+Vector2.One*.1f,sim.Time,MovementFeedbackCache.Surface.Soil);
            movementFeedback.Observe(sim,ViewOwner,cityDistrict.Roads);
            movementFeedback.Tracks.Enqueue(track);
            movementFeedback.Puffs.Enqueue(new(actor.Position,Vector2.Right,sim.Time,MovementFeedbackCache.Surface.Soil));
            groundDecorations.Add(new(0,null,track));
            landscapeFocusUnits.Add((actor,Vector2.Zero,0));landscapeOccludedUnits.Add(actor.Id);
            PrepareBuildingVisualStates();smokeDensity[new(1,1)]=1;
            EnsureOfficeIndex();
            hoveredOfficeId=selection.OfficeId=sim.Offices.FirstOrDefault()?.Plot.Id??123;
        }
        void CheckClear(string transition)
        {
            if(movementFeedback.Tracks.Count!=0||movementFeedback.Puffs.Count!=0||groundDecorations.Count!=0||
                landscapeFocusUnits.Count!=0||landscapeOccludedUnits.Count!=0||buildingVisualStates.Count!=0||smokeDensity.Count!=0)
                throw new Exception("Old battlefield feedback survived "+transition);
            if(hoveredOfficeId!=-1||selection.OfficeId!=-1||officeIndexWorld!=null&&officeIndexWorld!=sim)
                throw new Exception("Old office interaction/index survived "+transition);
            if(landscapeBuildingMask!.GetInstanceId()!=maskId||landscapeTreeAtlas!.GetInstanceId()!=treeId||landscapeBuildingAtlas!.GetInstanceId()!=buildingId)
                throw new Exception("Shared landscape resources were reloaded on "+transition);
        }
        int[] maps={13,20,21,27,31};
        for(int cycle=0;cycle<10;cycle++)
        {
            int mapIndex=maps[cycle%maps.Length];
            var config=new MatchParticipants(MatchParticipants.FreeForAll(Maps.All[mapIndex].Players,false).Players,
                battlefield:(ParticipantMap)(mapIndex-WorldAtlas.FirstIndex+5));
            StartParticipantMatch(config);CheckClear("new match");
            sim.ComputerEnabled=false;paused=true;
            // Exercise real occupied/damaged office snapshots, not only empty
            // opening worlds. Commands enter existing game rules at a staged door.
            int capacity=new[]{2,4,6}[cycle%3];
            var site=sim.Offices.FirstOrDefault(o=>o.Plot.Capacity==capacity)??sim.Offices.FirstOrDefault();
            if(site!=null)
            {
                for(int slot=0;slot<site.Plot.Capacity;slot++)
                {
                    var soldier=sim.Spawn(0,Kind.Infantry,site.Plot.Entrance);
                    sim.RefreshVision();
                    if(!battle.Commands.Execute(new EnterOfficeCommand(0,soldier.Id,site.Plot.Id),out var failure))
                        throw new Exception("Lifecycle office entry failed: "+failure);
                }
                sim.Tick(1f/30);
                if(site.Occupants.Count!=site.Plot.Capacity)throw new Exception("Lifecycle office did not fill");
                site.ResolveDamage(site.Plot.MaximumHealth*.45f);sim.RefreshVision();
            }
            int officeId=site?.Plot.Id??-1,officeOwner=site?.Owner??-1;
            float officeHealth=site?.Health??0;
            int[] crewIds=site?.Occupants.Select(u=>u.Id).OrderBy(id=>id).ToArray()??Array.Empty<int>();
            void CheckOffice(string phase)
            {
                var current=sim.Offices.FirstOrDefault(o=>o.Plot.Id==officeId);
                if(officeId<0){if(sim.Offices.Count!=0)throw new Exception("Unexpected office after "+phase);return;}
                if(current==null||current.Owner!=officeOwner||current.Health!=officeHealth||
                    !current.Occupants.Select(u=>u.Id).OrderBy(id=>id).SequenceEqual(crewIds))
                    throw new Exception("Occupied office changed across "+phase);
            }
            var saved=sim.Snapshot(RulesOnlyModel);
            retired.Add(new WeakReference(sim));Dirty();
            var token=session.Token;
            ApplyLoadedGame(saved);CheckClear("load");
            CheckOffice("load");
            if(!token.IsCancellationRequested)throw new Exception("Load kept old cancellation token");
            var recorder=new ReplayRecorder(SaveGame.Encode);
            recorder.Start(sim,RulesOnlyModel,true,1,false);
            var log=recorder.Finish(sim,RulesOnlyModel,true,1);
            retired.Add(new WeakReference(sim));Dirty();
            StartReplayPlayback("battlefield-transition-audit",log);CheckClear("replay");
            CheckOffice("replay");
            paused=true;terrainComparisonCapture=true;
            camera.Zoom=.8f;
            camera.Offset=ScreenSize*.5f-BattleCameraTransform.Project(ScenicAnchor(sim.Map,2),ViewportOrigin())*camera.Zoom;
            ulong hash=sim.WorldHash();
            for(int settle=0;settle<2;settle++)
            {
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);QueueRedraw();
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            await capture($"transition-{cycle:00}-map-{mapIndex}");
            if(sim.WorldHash()!=hash)throw new Exception("Transition capture changed simulation");
            if(landscape.Length!=(sim.Map.Landscape?.Length??0))throw new Exception("Landscape from another map survived");
            process.Refresh();
            samples.Add(new{cycle,mapIndex,managedBytes=GC.GetTotalMemory(false),residentBytes=process.WorkingSet64,
                treeId,buildingId,maskId,officeId,officeOwner,officeHealth,crewIds,focused=GetWindow().HasFocus()});
            Dirty();ShowMenu();CheckClear("menu");
            // The session deliberately keeps its most recent world in the menu.
            // After the next match replaces it, no diagnostic strong reference remains.
            if(cycle<9)retired.Add(new WeakReference(sim));
            GD.Print($"BATTLEFIELD_TRANSITION_CYCLE_OK cycle={cycle} map={mapIndex} new/load/replay/menu");
        }
        GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
        process.Refresh();
        int alive=retired.Count(reference=>reference.IsAlive);
        var path=ProjectSettings.GlobalizePath("res://.build-cache/battlefield-transitions.json");
        System.IO.File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{samples,retiredWorlds=retired.Count,
            retainedRetiredWorlds=alive,postCollectionManagedBytes=GC.GetTotalMemory(false),
            postCollectionResidentBytes=process.WorkingSet64},new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
        if(alive!=0)throw new Exception($"Retained {alive} retired worlds after lifecycle audit");
        GD.Print("BATTLEFIELD_TRANSITIONS_OK 10 cycles; native captures; 29 retired worlds collected; shared atlas/mask identities stable");
    }

    private void AuditSessionTransitions()
    {
        models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
        StartMatch();
        var saved=sim.Snapshot(RulesOnlyModel);
        var actor=sim.Units.First(u=>u.Team==LocalOwner&&!u.Building);
        selected.Add(actor.Id);groups[1]=new[]{actor.Id};placing=Kind.PowerPlant;
        attackMove=true;dragging=true;accumulator=.05f;
        var obsolete=new TaskCompletionSource<BrainResult>();
        var cancellation=session.Token;
        modelDecisions.Start(new[]{actor},session.Token,_=>obsolete.Task);
        ApplyLoadedGame(saved);
        if(!cancellation.IsCancellationRequested||pending!=null||!paused||selected.Count!=0||groups.Count!=0||
            placing!=null||attackMove||dragging||accumulator!=0)
            throw new Exception("Loaded session retained old inference or interaction state");
        ulong loadedHash=sim.WorldHash();
        obsolete.SetResult(new(new(){new(actor.Id,actor.Revision,"attack",sim.Base(1).Id,"obsolete")},0,""));
        ApplyCompletedDecision();
        if(sim.WorldHash()!=loadedHash)throw new Exception("Detached old-world response mutated loaded world");

        var recorder=new ReplayRecorder(SaveGame.Encode);
        recorder.Start(sim,RulesOnlyModel,true,1,false);
        var log=recorder.Finish(sim,RulesOnlyModel,true,1);
        StartReplayPlayback("session-transition-audit",log);
        if(replayUi.Session==null||battle.Mode!=BattleMode.Replay||paused||!running)
            throw new Exception("Playback did not enter replay mode");
        StartMatch();
        if(replayUi.Session!=null||battle.Mode!=BattleMode.Live||!running||paused)
            throw new Exception("New match retained replay mode");
        ShowMenu();
        if(running||!menu.Visible||sidebar.Visible||replayUi.Session!=null||pending!=null)
            throw new Exception("Menu transition retained a live session");
        GD.Print("SESSION_TRANSITIONS_OK new/load/replay/new/menu; old response cancelled and discarded");
    }
}
