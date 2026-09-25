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
            // Settle the native fullscreen transition before constructing the measured world.
            // Otherwise macOS can report the old window dimensions or drop focus mid-warmup.
            // MovieWriter fixes its capture dimensions at launch; preserve its configured window.
            if(!OS.GetCmdlineArgs().Contains("--write-movie"))
                await WaitForWindowMode(Window.ModeEnum.Fullscreen);
            await ToSignal(GetTree().CreateTimer(.75),SceneTreeTimer.SignalName.Timeout);
            GetWindow().GrabFocus();
            await ToSignal(GetTree().CreateTimer(.5),SceneTreeTimer.SignalName.Timeout);
            pauseWhenUnfocused=false;metrics.measureDrawSubmission=true;metrics.profileUnitDrawing=true;metrics.unitDrawTotals.Clear();
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            var config=new MatchParticipants(MatchParticipants.FreeForAll(6,false).Players.Select(p=>p with{RuleSet=(RuleSet)(p.Id%4),Faction=OS.GetCmdlineUserArgs().Contains("--three-factions")?Factions.FromChoice(p.Id%3):p.Faction}));
            StartParticipantMatch(config);
            if(OS.GetCmdlineUserArgs().Contains("--stress-player-view"))spectatorOwner=0;
            sim.MutableUnits.RemoveAll(u=>!u.Building);
            Kind[] kinds={Kind.Infantry,Kind.Tank,Kind.Rocket,Kind.Artillery};
            for(int owner=0;owner<6;owner++)for(int i=0;i<64;i++)
            {
                var unit=sim.Spawn(owner,i<2?Kind.Harvester:kinds[i%4],sim.Base(owner).Position+new Vector2(i%8-4,i/8-4));unit.Construction=0;
                if(unit.Kind!=Kind.Harvester)sim.Order(unit,"advance",-1,sim.RelayPosition,"Native stress fixture",false);
            }
            foreach(var u in sim.Units)u.Hp=100000000;
            sim.RefreshVision();GetWindow().GrabFocus();SetProcess(true);
            // Optional art-review framing; ordinary performance runs keep their original camera.
            if(OS.GetCmdlineUserArgs().Contains("--visual-review-camera"))
            {
                camera.Zoom=.75f;camera.Offset=Vector2.Zero;
                camera.Offset=battleCenter-Project(sim.RelayPosition);
            }
            RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(),true);
            using(var shot=await TerrainShot())SaveTerrainShot(shot,factionTankAtlasEnabled?"native-stress-tank-atlas":"native-stress-tank-procedural");
            var environment=new{window=GetWindow().Size.ToString(),vsync=DisplayServer.WindowGetVsyncMode().ToString(),maxFps=Engine.MaxFps,refreshHz=DisplayServer.ScreenGetRefreshRate()};
            var world=sim;var frames=new List<double>();var samples=new List<object>();
            var frameTrace=new List<(double Wall,double Interval,bool Focused,bool Transition,double Process,double Draw,int Gen0,int Gen1,int Gen2,Vector4 Phases,Vector4 Additional,Vector4 Minimap)>(seconds*60);
            int gc0=GC.CollectionCount(0),gc1=GC.CollectionCount(1),gc2=GC.CollectionCount(2);
            var focusedFrames=new List<double>();var unfocusedFrames=new List<double>();var transitionFrames=new List<double>();
            bool previousFocus=GetWindow().HasFocus();
            var timer=Stopwatch.StartNew();long previous=Stopwatch.GetTimestamp();int focused=0,minimum=384,maximum=384;double nextSample=0;
            using var process=Process.GetCurrentProcess();
            while(timer.Elapsed.TotalSeconds<seconds+5)
            {
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                long now=Stopwatch.GetTimestamp();double interval=Stopwatch.GetElapsedTime(previous,now).TotalMilliseconds;previous=now;
                if(world!=sim||sim.Finished||BattleSuspended)throw new Exception("Native stress was interrupted");
                foreach(var u in sim.Units)if(u.Alive)u.Hp=100000000;
                bool currentFocus=GetWindow().HasFocus();
                if(timer.Elapsed.TotalSeconds>=5)
                {
                    frames.Add(interval);if(currentFocus)focused++;
                    frameTrace.Add((timer.Elapsed.TotalSeconds,interval,currentFocus,currentFocus!=previousFocus,LastProcessMilliseconds,LastDrawMilliseconds,GC.CollectionCount(0)-gc0,GC.CollectionCount(1)-gc1,GC.CollectionCount(2)-gc2,metrics.drawPhaseMilliseconds,drawAdditionalPhaseMilliseconds,minimapPhaseMilliseconds));
                    (currentFocus!=previousFocus?transitionFrames:currentFocus?focusedFrames:unfocusedFrames).Add(interval);
                }
                gc0=GC.CollectionCount(0);gc1=GC.CollectionCount(1);gc2=GC.CollectionCount(2);
                previousFocus=currentFocus;
                int mobile=sim.Units.Count(u=>u.Alive&&!u.Building);minimum=Math.Min(minimum,mobile);maximum=Math.Max(maximum,mobile);
                if(timer.Elapsed.TotalSeconds>=nextSample)
                {
                    process.Refresh();
                    var sample=new{wall=timer.Elapsed.TotalSeconds,game=sim.Time,mobile,managedBytes=GC.GetTotalMemory(false),residentBytes=process.WorkingSet64,
                        textureBytes=Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed),focused=GetWindow().HasFocus(),processMs=LastProcessMilliseconds,drawMs=LastDrawMilliseconds,
                        engineRenderCpuMs=RenderingServer.ViewportGetMeasuredRenderTimeCpu(GetViewport().GetViewportRid()),
                        engineRenderGpuMs=RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()),
                        engineSetupCpuMs=RenderingServer.GetFrameSetupTimeCpu(),
                        drawCalls=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),
                        primitives=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame),
                        phases=new{waterMs=metrics.drawPhaseMilliseconds.X,unitsMs=metrics.drawPhaseMilliseconds.Y,effectsFogMs=metrics.drawPhaseMilliseconds.Z,labelsMs=metrics.drawPhaseMilliseconds.W},
                        pendingPaths=Enumerable.Range(0,6).Select(id=>new{owner=id,count=sim.Units.Count(u=>u.Team==id&&sim.PathPending(u))}).ToArray(),sim.PathSearches,sim.PathExpansions};
                    samples.Add(sample);GD.Print("PARTICIPANT_NATIVE_STRESS_SAMPLE "+JsonSerializer.Serialize(sample));nextSample+=Math.Min(30,seconds/4.0);
                    GetWindow().GrabFocus();
                }
            }
            Directory.CreateDirectory(".build-cache");
            string tracePath=$".build-cache/participant-native-stress-{seconds}-frames.json";
            File.WriteAllText(tracePath,JsonSerializer.Serialize(new{
                schema=5,scope="Post-warmup intervals; endpoint focus and last process/draw timings; GC count changes since prior frame (correlation, not exclusive attribution)",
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
            var result=new{frameTracePath=tracePath,scope="Native protected 384-unit ground fixture, rules only, real-time simulation and rendering",viewOwner=ViewOwner,smoothFog=smoothFogEnabled,artilleryAtlasEnabled=factionArtilleryAtlasEnabled,tankAtlasEnabled=factionTankAtlasEnabled,factions=config.Players.Select(p=>p.Faction.ToString()).ToArray(),tankCache=new{enabled=tankPoseCacheEnabled,hits=tankCacheHits,misses=tankCacheMisses,bakes=tankCacheBakes,evictions=tankCacheEvictions,entries=tankTextures.Count,failedPoses=failedTankPoses.Count},environment,requestedSeconds=seconds,wallSeconds=timer.Elapsed.TotalSeconds,
                gameSeconds=sim.Time,frames=frames.Count,minimum,maximum,p95Ms=Q(.95),p99Ms=Q(.99),maxMs=frames[^1],over33msPercent=100.0*frames.Count(ms=>ms>1000.0/30)/frames.Count,
                focusedPercent=100.0*focused/frames.Count,
                focusBreakdown=new{classification="Focus sampled at interval endpoints; transitions reported separately; changes between endpoints may be missed",
                    focused=FocusSummary(focusedFrames),unfocused=FocusSummary(unfocusedFrames),transition=FocusSummary(transitionFrames)},
                pathWait=new{classification="Simulated seconds from a deferred request being queued to its path being computed; immediate requests never waited and superseded drop-outs are excluded, so samples are the queue latency that pendingPaths snapshots could only guess at",
                    samples=sim.PathWaitSamples,computed=sim.RepathComputations,deferredShare=sim.RepathComputations==0?0:(double)sim.PathWaitSamples/sim.RepathComputations,
                    p50Seconds=sim.PathWaitQuantile(.5),p95Seconds=sim.PathWaitQuantile(.95),p99Seconds=sim.PathWaitQuantile(.99),maxSeconds=sim.PathWaitMaxSeconds,
                    drainSuperseded=sim.DrainSuperseded,drainGone=sim.DrainGone,drainAlready=sim.DrainAlready,drainGoalChanged=sim.DrainGoalChanged},
                samples,unitDrawingIncludingWarmup=metrics.unitDrawTotals.Select(pair=>new{kind=pair.Key.ToString(),totalMs=pair.Value.Milliseconds,draws=pair.Value.Draws}).ToArray(),hash=sim.WorldHash()};
            Directory.CreateDirectory(".build-cache");File.WriteAllText($".build-cache/participant-native-stress-{seconds}.json",JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
            if(minimum<384)throw new Exception("Native stress lost required unit population");
            GD.Print("PARTICIPANT_NATIVE_STRESS_COMPLETE "+JsonSerializer.Serialize(result));QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr(e);QuitWithAudio(1);}
    }
}
