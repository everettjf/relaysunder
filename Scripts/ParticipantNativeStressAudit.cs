using Godot;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace SignalFront;
public partial class Main
{
    private async Task AuditParticipantNativeStress(int seconds)
    {
        try
        {
            if(DisplayServer.GetName()=="headless"||seconds<10||seconds>1800)throw new ArgumentException("Native stress requires a window and 10–1800 seconds.");
            pauseWhenUnfocused=false;measureDrawSubmission=true;profileUnitDrawing=true;unitDrawTotals.Clear();
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            var config=new MatchParticipants(MatchParticipants.FreeForAll(6,false).Players.Select(p=>p with{RuleSet=(RuleSet)(p.Id%4)}));
            StartParticipantMatch(config);sim.Units.RemoveAll(u=>!u.Building);
            Kind[] kinds={Kind.Infantry,Kind.Tank,Kind.Rocket,Kind.Artillery};
            for(int owner=0;owner<6;owner++)for(int i=0;i<64;i++)
            {
                var unit=sim.Spawn(owner,i<2?Kind.Harvester:kinds[i%4],sim.Base(owner).Position+new Vector2(i%8-4,i/8-4));unit.Construction=0;
                if(unit.Kind!=Kind.Harvester)sim.Order(unit,"advance",-1,sim.RelayPosition,"Native stress fixture",false);
            }
            foreach(var u in sim.Units)u.Hp=100000000;
            sim.RefreshVision();GetWindow().GrabFocus();SetProcess(true);
            RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(),true);
            var environment=new{window=GetWindow().Size.ToString(),vsync=DisplayServer.WindowGetVsyncMode().ToString(),maxFps=Engine.MaxFps,refreshHz=DisplayServer.ScreenGetRefreshRate()};
            var world=sim;var frames=new List<double>();var samples=new List<object>();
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
                    (currentFocus!=previousFocus?transitionFrames:currentFocus?focusedFrames:unfocusedFrames).Add(interval);
                }
                previousFocus=currentFocus;
                int mobile=sim.Units.Count(u=>u.Alive&&!u.Building);minimum=Math.Min(minimum,mobile);maximum=Math.Max(maximum,mobile);
                if(timer.Elapsed.TotalSeconds>=nextSample)
                {
                    process.Refresh();
                    var sample=new{wall=timer.Elapsed.TotalSeconds,game=sim.Time,mobile,managedBytes=GC.GetTotalMemory(false),residentBytes=process.WorkingSet64,
                        focused=GetWindow().HasFocus(),processMs=LastProcessMilliseconds,drawMs=LastDrawMilliseconds,
                        engineRenderCpuMs=RenderingServer.ViewportGetMeasuredRenderTimeCpu(GetViewport().GetViewportRid()),
                        engineRenderGpuMs=RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()),
                        engineSetupCpuMs=RenderingServer.GetFrameSetupTimeCpu(),
                        drawCalls=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),
                        primitives=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame),
                        phases=new{waterMs=drawPhaseMilliseconds.X,unitsMs=drawPhaseMilliseconds.Y,effectsFogMs=drawPhaseMilliseconds.Z,labelsMs=drawPhaseMilliseconds.W},
                        pendingPaths=Enumerable.Range(0,6).Select(id=>new{owner=id,count=sim.Units.Count(u=>u.Team==id&&sim.PathPending(u))}).ToArray(),sim.PathSearches,sim.PathExpansions};
                    samples.Add(sample);GD.Print("PARTICIPANT_NATIVE_STRESS_SAMPLE "+JsonSerializer.Serialize(sample));nextSample+=Math.Min(30,seconds/4.0);
                    GetWindow().GrabFocus();
                }
            }
            frames.Sort();double Q(double q)=>frames[Math.Clamp((int)Math.Ceiling(frames.Count*q)-1,0,frames.Count-1)];
            object FocusSummary(List<double> values)
            {
                values.Sort();
                double? Quantile(double q)=>values.Count==0?null:values[Math.Clamp((int)Math.Ceiling(values.Count*q)-1,0,values.Count-1)];
                return new{frames=values.Count,p95Ms=Quantile(.95),p99Ms=Quantile(.99),maxMs=Quantile(1),
                    over33msPercent=values.Count==0?(double?)null:100.0*values.Count(ms=>ms>1000.0/30)/values.Count};
            }
            var result=new{scope="Native protected 384-unit ground fixture, rules only, real-time simulation and rendering",tankCache=new{enabled=tankPoseCacheEnabled,hits=tankCacheHits,misses=tankCacheMisses,bakes=tankCacheBakes,evictions=tankCacheEvictions,entries=tankTextures.Count,failedPoses=failedTankPoses.Count},environment,requestedSeconds=seconds,wallSeconds=timer.Elapsed.TotalSeconds,
                gameSeconds=sim.Time,frames=frames.Count,minimum,maximum,p95Ms=Q(.95),p99Ms=Q(.99),maxMs=frames[^1],over33msPercent=100.0*frames.Count(ms=>ms>1000.0/30)/frames.Count,
                focusedPercent=100.0*focused/frames.Count,
                focusBreakdown=new{classification="Focus sampled at interval endpoints; transitions reported separately; changes between endpoints may be missed",
                    focused=FocusSummary(focusedFrames),unfocused=FocusSummary(unfocusedFrames),transition=FocusSummary(transitionFrames)},
                samples,unitDrawingIncludingWarmup=unitDrawTotals.Select(pair=>new{kind=pair.Key.ToString(),totalMs=pair.Value.Milliseconds,draws=pair.Value.Draws}).ToArray(),hash=sim.WorldHash()};
            Directory.CreateDirectory(".build-cache");File.WriteAllText($".build-cache/participant-native-stress-{seconds}.json",JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
            if(minimum<384)throw new Exception("Native stress lost required unit population");
            GD.Print("PARTICIPANT_NATIVE_STRESS_COMPLETE "+JsonSerializer.Serialize(result));QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr(e);QuitWithAudio(1);}
    }
}
