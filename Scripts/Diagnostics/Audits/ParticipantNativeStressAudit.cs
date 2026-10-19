// ParticipantNativeStressAudit.cs — 在原生场景中施加多参与者负载。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditParticipantNativeStress。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace SignalFront;
// 本分文件负责：在原生场景中施加多参与者负载；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditParticipantNativeStress(int seconds)
    {
        try
        {
            if(DisplayServer.GetName()=="headless"||seconds<10||seconds>1800)throw new ArgumentException("Native stress requires a window and 10–1800 seconds.");
            var args=OS.GetCmdlineUserArgs();
            const string stressMapFlag="--stress-map";
            var mapArg=args.FirstOrDefault(a=>a.StartsWith(stressMapFlag+"=",StringComparison.Ordinal));
            int mapIndex=mapArg==null?-1:int.Parse(mapArg.Split('=')[1]);
            if(mapIndex!=-1&&(mapIndex<WorldAtlas.FirstIndex||mapIndex>=Maps.All.Length))throw new ArgumentException("Stress map must be an atlas map");
            const string stressFramesFlag="--stress-fixed-frames";
            var framesArg=args.FirstOrDefault(a=>a.StartsWith(stressFramesFlag+"=",StringComparison.Ordinal));
            int fixedFrames=framesArg==null?0:int.Parse(framesArg.Split('=')[1]);
            if(fixedFrames!=0&&(fixedFrames<120||fixedFrames>72000))throw new ArgumentException("Fixed stress requires 120–72000 measured frames");
            bool windowed=args.Contains("--stress-windowed"),mixed=args.Contains("--stress-mixed");
            bool officeStress=args.Contains("--stress-offices");
            if(mixed&&mapIndex<0)throw new ArgumentException("Mixed stress requires an atlas map with water");
            if(officeStress&&(mapIndex<0||args.Contains("--stress-player-view")))throw new ArgumentException("Office stress requires an atlas map and observer view");
            int seats=mapIndex<0?6:Maps.All[mapIndex].Players;
            int requiredMobile=seats*64;
            // Settle the native fullscreen transition before constructing the measured world.
            // Otherwise macOS can report the old window dimensions or drop focus mid-warmup.
            // MovieWriter fixes its capture dimensions at launch; preserve its configured window.
            if(!OS.GetCmdlineArgs().Contains("--write-movie"))
                await WaitForWindowMode(windowed?Window.ModeEnum.Windowed:Window.ModeEnum.Fullscreen);
            if(windowed)GetWindow().Size=new Vector2I(1280,800);
            await ToSignal(GetTree().CreateTimer(.75),SceneTreeTimer.SignalName.Timeout);
            GetWindow().GrabFocus();
            await ToSignal(GetTree().CreateTimer(.5),SceneTreeTimer.SignalName.Timeout);
            pauseWhenUnfocused=false;metrics.measureDrawSubmission=true;metrics.profileUnitDrawing=true;metrics.unitDrawTotals.Clear();
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            var config=new MatchParticipants(MatchParticipants.FreeForAll(seats,false).Players.Select(p=>p with{RuleSet=(RuleSet)(p.Id%4),Faction=args.Contains("--three-factions")?Factions.FromChoice(p.Id%3):p.Faction}),
                battlefield:mapIndex<0?ParticipantMap.Convergence:(ParticipantMap)(mapIndex-WorldAtlas.FirstIndex+5));
            StartParticipantMatch(config);
            if(OS.GetCmdlineUserArgs().Contains("--stress-player-view"))spectatorOwner=0;
            sim.MutableUnits.RemoveAll(u=>!u.Building);
            Kind[] kinds={Kind.Infantry,Kind.Tank,Kind.Rocket,Kind.Artillery};
            var anchor=mapIndex<0?sim.RelayPosition:ScenicAnchor(sim.Map,2);
            var stressOffices=officeStress?ParticipantStressAudit.SelectStressOffices(sim,anchor):Array.Empty<OfficeGarrison>();
            if(officeStress)anchor=ParticipantStressAudit.StressOfficeAnchor(stressOffices);
            var ground=(from x in Enumerable.Range(1,sim.Width-2) from y in Enumerable.Range(1,sim.Height-2)
                        let cell=new Vector2I(x,y) where sim.Terrain(cell)&&sim.ElevationAt(cell)==0
                        orderby ((Vector2)cell).DistanceSquaredTo(anchor),x,y select (Vector2)cell).Take(requiredMobile*2).ToArray();
            var water=sim.Water.OrderBy(cell=>((Vector2)cell).DistanceSquaredTo(anchor)).ThenBy(c=>c.X).ThenBy(c=>c.Y).Select(cell=>(Vector2)cell).ToArray();
            if(mapIndex>=0&&(ground.Length<requiredMobile||mixed&&water.Length<seats*8))throw new Exception("Stress fixture lacks legal ground/water capacity");
            int groundSlot=0,seaSlot=0;
            for(int owner=0;owner<seats;owner++)for(int i=0;i<64;i++)
            {
                var kind=mixed&&i>=56?Kind.Tidebreaker:mixed&&i>=40?(i%2==0?Kind.Hornet:Kind.Wisp):i<2?Kind.Harvester:kinds[i%4];
                bool sea=kind==Kind.Tidebreaker,air=kind is Kind.Wisp or Kind.Hornet;
                var position=mapIndex<0?sim.Base(owner).Position+new Vector2(i%8-4,i/8-4):
                    sea?water[seaSlot++]:air?anchor+new Vector2((i-40)%4*2-3,owner*2-seats):ground[groundSlot++];
                var unit=sim.Spawn(owner,kind,position);unit.Construction=0;
                var target=mapIndex<0?sim.RelayPosition:sea?water[(seaSlot+seats*8)%water.Length]:ground[(owner*17+64)%ground.Length];
                if(unit.Kind!=Kind.Harvester)sim.Order(unit,"advance",-1,target,"Native stress fixture",false);
            }
            foreach(var u in sim.Units)u.Hp=100000000;
            if(officeStress)ParticipantStressAudit.StageStressOffices(sim,stressOffices);
            if(fixedFrames>0){sim.ComputerEnabled=false;reduceEnvironmentMotion=false;mutedAudio=true;}
            sim.RefreshVision();GetWindow().GrabFocus();SetProcess(fixedFrames==0);
            // Optional art-review framing; ordinary performance runs keep their original camera.
            if(mapIndex>=0||OS.GetCmdlineUserArgs().Contains("--visual-review-camera"))
            {
                camera.Zoom=mapIndex>=0?.8f:.75f;camera.Offset=Vector2.Zero;
                camera.Offset=battleCenter-Project(anchor);
            }
            if(officeStress)
            {
                var bounds=new Rect2(Vector2.Zero,new Vector2(BattleRight,BattleBottom));
                foreach(var office in stressOffices)
                    if(!bounds.Encloses(LandscapeBuildingBounds(sim.Map.Landscape![office.Plot.Id-1])))
                        throw new Exception("Office stress selected a clipped building outside the battlefield viewport");
            }
            RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(),true);
            using(var shot=await TerrainShot())SaveTerrainShot(shot,factionTankAtlasEnabled?"native-stress-tank-atlas":"native-stress-tank-procedural");
            GetViewport().WarpMouse(battleCenter);SetProcessUnhandledInput(false);
            var fixtureHash=sim.WorldHash();
            int initialAir=sim.Units.Count(u=>u.Alive&&u.Airborne),initialSea=sim.Units.Count(u=>u.Alive&&u.Seaborne);
            var measuredWindow=GetWindow().Size;var measuredMode=GetWindow().Mode;
            var environment=new{mapIndex,seats,mixed,officeStress,fixedFrames,cadence=fixedFrames>0?"Fixed 1/60 update per rendered frame, normal 30 Hz simulation":"Realtime",window=GetWindow().Size.ToString(),vsync=DisplayServer.WindowGetVsyncMode().ToString(),maxFps=Engine.MaxFps,refreshHz=DisplayServer.ScreenGetRefreshRate()};
            var world=sim;var frames=new List<double>();var samples=new List<object>();
            var stepPhases=new Dictionary<string,(double Total,double Max,int Calls)>();
            battle.StepMeasured=(phase,ms)=>
            {
                var value=stepPhases.GetValueOrDefault(phase);
                stepPhases[phase]=(value.Total+ms,Math.Max(value.Max,ms),value.Calls+1);
            };
            sim.StepMeasured=battle.StepMeasured;
            bool sparseTrace=seconds>120&&fixedFrames==0;
            var frameTrace=new List<(double Wall,double Interval,bool Focused,bool Transition,double Process,double Draw,int Gen0,int Gen1,int Gen2,Vector4 Phases,Vector4 Additional,Vector4 Minimap)>(sparseTrace?seconds+1:seconds*60);
            // Long-run diagnostics must not accumulate a large tuple per frame.
            // Aggregate interval lists remain; detailed trace is sampled once/sec.
            double nextTraceAt=0,lastCombatAt=0,longestQuietSeconds=0;
            long observedShots=0,observedOfficeShots=0,observedShells=0,previousSampleShots=0,previousSampleShells=0;
            var officeShotCounts=new Dictionary<int,long>();
            var visibleShotRecords=new HashSet<Shot>();var visibleShellRecords=new HashSet<Shell>();
            int gc0=GC.CollectionCount(0),gc1=GC.CollectionCount(1),gc2=GC.CollectionCount(2);
            var focusedFrames=new List<double>();var unfocusedFrames=new List<double>();var transitionFrames=new List<double>();
            bool previousFocus=GetWindow().HasFocus();
            var timer=Stopwatch.StartNew();long previous=Stopwatch.GetTimestamp();int focused=0,minimum=requiredMobile,maximum=requiredMobile,frameIndex=0;double nextSample=0;
            using var process=Process.GetCurrentProcess();
            while(fixedFrames>0?frameIndex<fixedFrames+300:timer.Elapsed.TotalSeconds<seconds+5)
            {
                if(fixedFrames>0)_Process(1.0/60);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                long now=Stopwatch.GetTimestamp();double interval=Stopwatch.GetElapsedTime(previous,now).TotalMilliseconds;previous=now;
                if(world!=sim||sim.Finished||BattleSuspended||GetWindow().Size!=measuredWindow||GetWindow().Mode!=measuredMode)throw new Exception("Native stress was interrupted or changed resolution");
                foreach(var u in sim.Units)if(u.Alive)u.Hp=100000000;
                bool combatObserved=false;
                foreach(var shot in sim.Shots)if(!shot.Heal&&visibleShotRecords.Add(shot))
                {
                    observedShots++;combatObserved=true;
                    if(shot.SourceOfficeId>0){observedOfficeShots++;officeShotCounts[shot.SourceOfficeId]=officeShotCounts.GetValueOrDefault(shot.SourceOfficeId)+1;}
                }
                foreach(var shell in sim.Shells)if(visibleShellRecords.Add(shell)){observedShells++;combatObserved=true;}
                visibleShotRecords.IntersectWith(sim.Shots);visibleShellRecords.IntersectWith(sim.Shells);
                if(observedShots+observedShells>0)
                {
                    if(lastCombatAt>0)longestQuietSeconds=Math.Max(longestQuietSeconds,timer.Elapsed.TotalSeconds-lastCombatAt);
                    if(combatObserved)lastCombatAt=timer.Elapsed.TotalSeconds;
                }
                bool currentFocus=GetWindow().HasFocus();
                if(fixedFrames>0?frameIndex>=300:timer.Elapsed.TotalSeconds>=5)
                {
                    frames.Add(interval);if(currentFocus)focused++;
                    if(!sparseTrace||timer.Elapsed.TotalSeconds>=nextTraceAt)
                    {
                        frameTrace.Add((timer.Elapsed.TotalSeconds,interval,currentFocus,currentFocus!=previousFocus,LastProcessMilliseconds,LastDrawMilliseconds,GC.CollectionCount(0)-gc0,GC.CollectionCount(1)-gc1,GC.CollectionCount(2)-gc2,metrics.drawPhaseMilliseconds,drawAdditionalPhaseMilliseconds,minimapPhaseMilliseconds));
                        nextTraceAt=timer.Elapsed.TotalSeconds+1;
                    }
                    (currentFocus!=previousFocus?transitionFrames:currentFocus?focusedFrames:unfocusedFrames).Add(interval);
                }
                gc0=GC.CollectionCount(0);gc1=GC.CollectionCount(1);gc2=GC.CollectionCount(2);
                previousFocus=currentFocus;
                int mobile=officeStress?ParticipantStressAudit.OfficeStressPopulation(sim):sim.Units.Count(u=>u.Alive&&!u.Building);minimum=Math.Min(minimum,mobile);maximum=Math.Max(maximum,mobile);
                if(fixedFrames>0?frameIndex%600==0||frameIndex==fixedFrames+299:timer.Elapsed.TotalSeconds>=nextSample)
                {
                    process.Refresh();
                    var sample=new{frame=frameIndex,wall=timer.Elapsed.TotalSeconds,game=sim.Time,mobile,
                        fieldMobile=sim.Units.Count(u=>u.Alive&&!u.Building),garrisoned=stressOffices.Sum(o=>o.Occupants.Count),observedOfficeShots,
                        officeStates=stressOffices.Select(o=>new{id=o.Plot.Id,capacity=o.Plot.Capacity,crew=o.Occupants.Count,healthFraction=o.Health/o.Plot.MaximumHealth,shots=officeShotCounts.GetValueOrDefault(o.Plot.Id)}).ToArray(),
                        combat=new{observedShots,observedShells,shotsSinceSample=observedShots-previousSampleShots,shellsSinceSample=observedShells-previousSampleShells,lastCombatAgeSeconds=observedShots+observedShells==0?(double?)null:timer.Elapsed.TotalSeconds-lastCombatAt,longestQuietSeconds},
                        presentation=new{tankTextures=tankTextures.Count,heardShots=heardShots.Count,heardShells=heardShells.Count},managedBytes=GC.GetTotalMemory(false),residentBytes=process.WorkingSet64,
                        textureBytes=Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed),focused=GetWindow().HasFocus(),processMs=LastProcessMilliseconds,drawMs=LastDrawMilliseconds,
                        engineRenderCpuMs=RenderingServer.ViewportGetMeasuredRenderTimeCpu(GetViewport().GetViewportRid()),
                        engineRenderGpuMs=RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()),
                        engineSetupCpuMs=RenderingServer.GetFrameSetupTimeCpu(),
                        drawCalls=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),
                        primitives=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame),
                        phases=new{waterMs=metrics.drawPhaseMilliseconds.X,unitsMs=metrics.drawPhaseMilliseconds.Y,effectsFogMs=metrics.drawPhaseMilliseconds.Z,labelsMs=metrics.drawPhaseMilliseconds.W,
                            waterPrepareMs=waterPhaseCosts.X,waterSubmitMs=waterPhaseCosts.Y,waterCoastMs=waterPhaseCosts.Z,waterRipplesMs=waterPhaseCosts.W},
                        // Persist cumulative phase maxima during the run as well as at completion:
                        // an early spike should be diagnosable without waiting for the endurance deadline.
                        stepPhasesIncludingWarmup=stepPhases.Select(pair=>new{phase=pair.Key,totalMs=pair.Value.Total,maxMs=pair.Value.Max,calls=pair.Value.Calls}).ToArray(),
                        pendingPaths=Enumerable.Range(0,seats).Select(id=>new{owner=id,count=sim.Units.Count(u=>u.Team==id&&sim.PathPending(u))}).ToArray(),sim.PathSearches,sim.PathExpansions};
                    previousSampleShots=observedShots;previousSampleShells=observedShells;
                    samples.Add(sample);GD.Print("PARTICIPANT_NATIVE_STRESS_SAMPLE "+JsonSerializer.Serialize(sample));nextSample+=Math.Min(30,seconds/4.0);
                    GetWindow().GrabFocus();
                }
                frameIndex++;
            }
            Directory.CreateDirectory(".build-cache");
            string tracePath=$".build-cache/participant-native-stress-{seconds}-frames.json";
            File.WriteAllText(tracePath,JsonSerializer.Serialize(new{
                schema=6,scope="Post-warmup endpoint intervals; long realtime runs retain one detailed sample/sec; GC deltas describe that interval only",sparseTrace,
                requestedSeconds=seconds,environment,
                frames=frameTrace.Select(f=>new{wallSeconds=f.Wall,intervalMs=f.Interval,focused=f.Focused,transition=f.Transition,processMs=f.Process,drawMs=f.Draw,gen0Collections=f.Gen0,gen1Collections=f.Gen1,gen2Collections=f.Gen2,waterMs=f.Phases.X,unitsMs=f.Phases.Y,effectsFogMs=f.Phases.Z,labelsMs=f.Phases.W,setupMs=f.Additional.X,terrainMs=f.Additional.Y,economyMs=f.Additional.Z,overlaysMs=f.Additional.W,minimapTerrainMs=f.Minimap.X,minimapMarkersMs=f.Minimap.Y,minimapCameraMs=f.Minimap.Z,remainingOverlaysMs=f.Minimap.W})}));
            frames.Sort();double Q(double q)=>frames[Math.Clamp((int)Math.Ceiling(frames.Count*q)-1,0,frames.Count-1)];
            object FocusSummary(List<double> values)
            {
                values.Sort();
                double? Quantile(double q)=>values.Count==0?null:values[Math.Clamp((int)Math.Ceiling(values.Count*q)-1,0,values.Count-1)];
                return new{frames=values.Count,p95Ms=Quantile(.95),p99Ms=Quantile(.99),maxMs=Quantile(1),
                    over33msPercent=values.Count==0?(double?)null:100.0*values.Count(ms=>ms>1000.0/30)/values.Count};
            }
            var result=new{frameTracePath=tracePath,sparseTrace,combat=new{observedShots,observedShells,longestQuietSeconds,classification="Observed unique live shot/shell records; frame sampling may miss events between frames; protected-HP fixture, not a natural match"},scope="Native protected participant fixture; max 64 mobile units per owner; cadence and layers recorded separately",viewOwner=ViewOwner,smoothFog=smoothFogEnabled,artilleryAtlasEnabled=factionArtilleryAtlasEnabled,tankAtlasEnabled=factionTankAtlasEnabled,factions=config.Players.Select(p=>p.Faction.ToString()).ToArray(),tankCache=new{enabled=tankPoseCacheEnabled,hits=tankCacheHits,misses=tankCacheMisses,bakes=tankCacheBakes,evictions=tankCacheEvictions,entries=tankTextures.Count,failedPoses=failedTankPoses.Count},environment,requestedSeconds=seconds,wallSeconds=timer.Elapsed.TotalSeconds,
                fixtureHash=fixtureHash.ToString("X16"),initialAir,initialSea,initialGround=requiredMobile-initialAir-initialSea,observedOfficeShots,
                gameSeconds=sim.Time,frames=frames.Count,meanMs=frames.Average(),minimum,maximum,p95Ms=Q(.95),p99Ms=Q(.99),maxMs=frames[^1],over33msPercent=100.0*frames.Count(ms=>ms>1000.0/30)/frames.Count,
                focusedPercent=100.0*focused/frames.Count,
                focusBreakdown=new{classification="Focus sampled at interval endpoints; transitions reported separately; changes between endpoints may be missed",
                    focused=FocusSummary(focusedFrames),unfocused=FocusSummary(unfocusedFrames),transition=FocusSummary(transitionFrames)},
                pathWait=new{classification="Simulated seconds from a deferred request being queued to its path being computed; immediate requests never waited and superseded drop-outs are excluded, so samples are the queue latency that pendingPaths snapshots could only guess at",
                    samples=sim.PathWaitSamples,computed=sim.RepathComputations,deferredShare=sim.RepathComputations==0?0:(double)sim.PathWaitSamples/sim.RepathComputations,
                    p50Seconds=sim.PathWaitQuantile(.5),p95Seconds=sim.PathWaitQuantile(.95),p99Seconds=sim.PathWaitQuantile(.99),maxSeconds=sim.PathWaitMaxSeconds,
                    drainSuperseded=sim.DrainSuperseded,drainGone=sim.DrainGone,drainAlready=sim.DrainAlready,drainGoalChanged=sim.DrainGoalChanged},
                samples,stepPhasesIncludingWarmup=stepPhases.Select(pair=>new{phase=pair.Key,totalMs=pair.Value.Total,maxMs=pair.Value.Max,calls=pair.Value.Calls,meanMs=pair.Value.Total/pair.Value.Calls}).ToArray(),
                unitDrawingIncludingWarmup=metrics.unitDrawTotals.Select(pair=>new{kind=pair.Key.ToString(),totalMs=pair.Value.Milliseconds,draws=pair.Value.Draws}).ToArray(),
                effectDrawingIncludingWarmup=metrics.effectDrawTotals.OrderByDescending(pair=>pair.Value).Select(pair=>new{group=pair.Key,totalMs=pair.Value,meanMs=pair.Value/Math.Max(1,frameIndex)}).ToArray(),hash=sim.WorldHash()};
            Directory.CreateDirectory(".build-cache");File.WriteAllText($".build-cache/participant-native-stress-{seconds}.json",JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
            if(minimum<requiredMobile)throw new Exception("Native stress lost required unit population");
            if(officeStress&&stressOffices.Any(o=>!o.Alive||o.Occupants.Count!=o.Plot.Capacity||officeShotCounts.GetValueOrDefault(o.Plot.Id)==0))
                throw new Exception("Office stress failed to sustain occupied firing buildings");
            if(fixedFrames>0&&(frames.Count!=fixedFrames||focused!=frames.Count))throw new Exception("Controlled stress lost focus or measured frame count; discard sample");
            GD.Print("PARTICIPANT_NATIVE_STRESS_COMPLETE "+JsonSerializer.Serialize(result));QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr(e);QuitWithAudio(1);}
        finally{battle.StepMeasured=null;sim.StepMeasured=null;}
    }
}
