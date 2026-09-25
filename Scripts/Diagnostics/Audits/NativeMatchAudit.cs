// NativeMatchAudit.cs — 在原生对局中采集战术快照与运行证据。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditSupportDecision、NativeTacticalSnapshot、AuditNativeMatch。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：在原生对局中采集战术快照与运行证据；与同名 partial 类型共享状态。
public partial class Main
{
    // Keep the slowest frames with enough context to tell a collection from a scheduling stall: the
    // interval, the collection count observed inside it and how many units were alive. Without this a lone
    // 56 ms frame cannot be attributed to anything.
    private readonly List<(int Frame,double Ms,int Collections,int Living,double ProcessMs,double DrawMs)> slowFrames=new();
    private const double slowFrameThreshold=33.3;
    private int frameIndex,collectionsAtFrameStart,livingAtFrame;
    partial void AuditSupportDecision(Decision decision,bool accepted)
    {
        if(metrics.nativeMatchAudit)GD.Print($"NATIVE_MODEL_ORDER unit={decision.Id} action={decision.Action} target={decision.Target} accepted={accepted}");
        if(!metrics.nativeMatchAudit||sim.Get(decision.Id)?.Kind!=Kind.Medic)return;
        metrics.nativeSupportDecisions++;if(accepted)metrics.nativeSupportApplied++;
        GD.Print($"NATIVE_SUPPORT_DECISION unit={decision.Id} action={decision.Action} target={decision.Target} accepted={accepted}");
    }
    private void NativeTacticalSnapshot(string cause)
    {
        GD.Print("NATIVE_TACTICAL_STATE "+System.Text.Json.JsonSerializer.Serialize(new{
            cause,seconds=sim.Time,relay=sim.RelayOwner,
            ores=sim.Ores.Select(o=>new{o.Id,o.Position.X,o.Position.Y,o.Amount}),
            units=sim.Units.Where(u=>u.Alive).Select(u=>new{u.Id,u.Team,kind=u.Kind.ToString(),u.Hp,u.MaxHp,
                x=u.Position.X,y=u.Position.Y,u.Action,u.Source,u.Reason,u.Target,u.Cargo,u.Deployed,
                goalX=u.Goal.X,goalY=u.Goal.Y,path=u.Path.Count,u.Revision,u.LockUntil,
                visibleEnemies=sim.Units.Where(e=>e.Team!=u.Team&&e.Ready&&sim.CanSee(u.Team,e)).Select(e=>e.Id).ToArray()})
        },new System.Text.Json.JsonSerializerOptions{NumberHandling=System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals}));
    }
    private async Task AuditNativeMatch()
    {
        try
        {
            if(DisplayServer.GetName()=="headless")throw new Exception("Native match audit requires a renderer");
            metrics.nativeMatchAudit=true;pauseWhenUnfocused=false;mutedAudio=false;effectsVolume=.015f;musicVolume=.015f;
            GetWindow().Mode=Window.ModeEnum.Fullscreen;
            await ToSignal(GetTree().CreateTimer(2),SceneTreeTimer.SignalName.Timeout);
            var modelArgument=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--audit-model="));
            string auditModel=modelArgument==null?RulesOnlyModel:modelArgument["--audit-model=".Length..];
            bool hybrid=auditModel!=RulesOnlyModel;
            if(hybrid&&!(await brain.Models(lifetime.Token)).Contains(auditModel))
                throw new Exception("Requested audit model is not installed locally");
            models.Clear();AddModelChoice(auditModel);models.Select(0);
            string Choice(string name,string fallback)=>OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith(name+"=")) is { } arg?arg[(name.Length+1)..]:fallback;
            int auditMap=Choice("--audit-map","ashen") switch{"ashen"=>0,"split"=>1,"tidal"=>2,"frontier"=>3,"iron"=>4,"tempest"=>5,"mesa"=>10,_=>throw new Exception("Unknown audit map; use ashen, split, tidal, frontier, iron, tempest or mesa")};
            int auditFaction=Choice("--audit-faction","bastion") switch{"bastion"=>0,"veil"=>1,"resonance"=>2,_=>throw new Exception("Unknown audit faction; use bastion, veil or resonance")};
            string policy=Choice("--audit-policy","baseline");
            bool fortified=policy=="fortified";
            bool combined=policy switch{"baseline"=>false,"combined-arms" or "fortified"=>true,_=>throw new Exception("Unknown audit policy")};
            bool opening=OS.GetCmdlineUserArgs().Contains("--audit-opening");
            mapChoice.Select(auditMap);factionChoice.Select(auditFaction);difficultyChoice.Select((int)OpponentDifficulty.Standard);level.Select(0);
            StartMatch();
            if(opening){camera.Zoom=DefaultBattleZoom;camera.Offset=Vector2.Zero;camera.Offset+=battleCenter-Project(sim.Base(0).Position+new Vector2(3,0));selected.Clear();selected.Add(sim.Base(0).Id);}
            var world=sim;
            var frames=new List<double>();var timer=Stopwatch.StartNew();long previous=Stopwatch.GetTimestamp();
            // Model concurrency accounting: pacing while a request is in flight versus idle, and
            // the game time that still advances during inference. Window focus is recorded too,
            // because an unfocused window changes the pacing regime on this machine.
            var idleFrames=new List<double>();var inferenceFrames=new List<double>();
            int pendingFrames=0,focusedFrames=0,maxBatchUnits=0;double inferenceWallSeconds=0,inferenceSimSeconds=0,focusedWallSeconds=0;
            float previousSim=sim.Time;
            long baselineResident=0,peakResident=0;
            using var auditProcess=System.Diagnostics.Process.GetCurrentProcess();
            // In-process CPU accounting. Per-process samplers (ps/top) are unavailable in this
            // environment, and total processor time separates "the game is busy" from "the game
            // is waiting on the GPU or on scheduling".
            auditProcess.Refresh();TimeSpan previousCpu=auditProcess.TotalProcessorTime;double previousCpuWall=timer.Elapsed.TotalSeconds;
            TimeSpan firstCpu=previousCpu;double firstCpuWall=previousCpuWall;
            float commandAt=0,sampleAt=30,healsObservedAt=-1;int audioFrames=0,maxLiving=0,maxNaval=0,repairPulses=0;long peakManaged=0;
            var observedSiege=new HashSet<Shell>();var siegeLaunches=new int[2];
            string Pace(List<double> values)
            {
                if(values.Count==0)return "n=0";
                var sorted=values.ToArray();Array.Sort(sorted);
                int paceMedian=(sorted.Length-1)/2,paceP95=(int)Math.Ceiling(sorted.Length*.95)-1;
                return $"n={sorted.Length} medianMs={sorted[paceMedian]:F2} p95Ms={sorted[paceP95]:F2} maxMs={sorted[^1]:F2} over33={sorted.Count(v=>v>1000.0/30)} over50={sorted.Count(v=>v>50)}";
            }
            // Printed after a completed match and again before a timeout aborts it, so a stalled
            // match still reports its pacing and CPU evidence instead of losing it.
            void ReportTelemetry()
            {
                var latency=inferenceSamples.OrderBy(x=>x).ToArray();
                foreach(var slow in slowFrames.OrderByDescending(entry=>entry.Ms))
                    GD.Print($"NATIVE_SLOW_FRAME frame={slow.Frame} intervalMs={slow.Ms:F2} processMs={slow.ProcessMs:F2} drawMs={slow.DrawMs:F2} restMs={slow.Ms-slow.ProcessMs-slow.DrawMs:F2} gen0CollectionsInsideFrame={slow.Collections} living={slow.Living}; process and draw are the two measured callbacks, rest is scheduling, present/GPU wait and engine work outside them");
                GD.Print($"NATIVE_MATCH_PACING all[{Pace(frames)}] inferenceInFlight[{Pace(inferenceFrames)}] idle[{Pace(idleFrames)}]; frames whose interval began with a model request in flight, not isolated GPU or display timestamps");
                GD.Print($"NATIVE_MATCH_CONCURRENCY requests={requests} applied={sim.Applied} failed={failedCalls} cancelled={cancelledObsoleteCalls} rejected={rejectedOrders} pendingFrames={pendingFrames} maxBatchUnits={maxBatchUnits} simSecondsDuringInference={inferenceSimSeconds:F2} wallSecondsDuringInference={inferenceWallSeconds:F2} inferenceRealTimeRatio={(inferenceWallSeconds<=0?0:inferenceSimSeconds/inferenceWallSeconds):F3}; measured wall-delta simulation keeps advancing while inference is in flight, requests are serialized by the single pending slot, maxBatchUnits is units per request not concurrent requests");
                GD.Print($"NATIVE_MATCH_MODEL_LATENCY samples={latency.Length} medianS={(latency.Length==0?0:latency[(latency.Length-1)/2]):F2} p95S={(latency.Length==0?0:latency[(int)Math.Ceiling(latency.Length*.95)-1]):F2} maxS={(latency.Length==0?0:latency[^1]):F2}; last {latency.Length} completed requests");
                GD.Print($"NATIVE_MATCH_APPLY replies={metrics.nativeApplyReplies} totalMs={metrics.nativeApplyMilliseconds:F1} meanMs={(metrics.nativeApplyReplies==0?0:metrics.nativeApplyMilliseconds/metrics.nativeApplyReplies):F2} maxMs={metrics.nativeApplyMaxMilliseconds:F2}; time spent applying model decisions inside _Process, including the pathfinding their orders trigger");
                auditProcess.Refresh();var cpuEnd=auditProcess.TotalProcessorTime;double cpuEndWall=timer.Elapsed.TotalSeconds;
                double cpuSeconds=(cpuEnd-firstCpu).TotalSeconds,cpuWallSeconds=cpuEndWall-firstCpuWall;
                GD.Print($"NATIVE_MATCH_CPU_SUMMARY cpuSeconds={cpuSeconds:F2} wallSeconds={cpuWallSeconds:F2} averageCores={cpuSeconds/Math.Max(.001,cpuWallSeconds):F3} cpuMsPerFrame={(frames.Count==0?0:cpuSeconds*1000/frames.Count):F3}; whole process CPU, so a low value beside slow frames means the frame waited outside the game's own CPU work");
                GD.Print($"NATIVE_MATCH_FOCUS frames={frames.Count} focusedFrames={focusedFrames} focusedWallSeconds={focusedWallSeconds:F1} wallSeconds={timer.Elapsed.TotalSeconds:F1}; an unfocused window changes the pacing regime on this machine");
                GD.Print($"NATIVE_MATCH_MEMORY baselineResidentMB={baselineResident/1048576.0:F2} peakSampledResidentMB={peakResident/1048576.0:F2} peakManagedMB={peakManaged/1048576.0:F2}; sparse 30-second samples, not a leak proof or peak GPU memory measurement");
            }
            void OpeningSnapshot(string name)
            {
                GD.Print("NATIVE_OPENING "+System.Text.Json.JsonSerializer.Serialize(new{name,seconds=sim.Time,
                    units=sim.Units.Where(u=>u.Alive).Select(u=>new{u.Id,u.Team,kind=u.Kind.ToString(),u.Hp,u.Construction,u.Deployed,u.Cooldown,x=u.Position.X,y=u.Position.Y,u.Action,u.Source,u.Reason,u.Target,path=u.Path.Count})}));
                var directory=Choice("--capture-dir","");
                if(directory!="")
                {
                    Directory.CreateDirectory(directory);using var capture=GetViewport().GetTexture().GetImage();
                    if(capture.SavePng(Path.Combine(directory,"opening-"+name+".png"))!=Error.Ok)throw new Exception("Could not capture opening checkpoint");
                }
            }
            bool coreHitRecorded=false;
            GD.Print($"NATIVE_MATCH_BEGIN {Maps.All[auditMap].Name} / {(Faction)(auditFaction+1)} / Standard / scripted {policy} / real-time _Process / quiet live audio / model={auditModel} / no resets");
            // This audit measures frame pacing, which Godot throttles when the window is not focused, so it
            // keeps focus itself instead of depending on the terminal that launched it.
            GetWindow().GrabFocus();
            double nextFocusAt=0;
            while(!sim.Finished)
            {
                if(sim.Time>=nextFocusAt){nextFocusAt=sim.Time+5;GetWindow().GrabFocus();}
                bool inferenceInFlight=pending is {IsCompleted:false};
                maxBatchUnits=Math.Max(maxBatchUnits,inFlight.Length);
                if(timer.Elapsed.TotalSeconds>1000||sim.Time>900){NativeTacticalSnapshot("timeout");ReportTelemetry();throw new Exception("Native full-match timeout");}
                if(sim!=world||BattleSuspended||!hybrid&&(pending!=null||requests!=0))throw new Exception("Native match interrupted or unexpected inference");
                if(sim.Time>=commandAt)
                {
                    if(combined)CombinedArmsPlayer.Tick(sim,fortified);else SkirmishBenchmark.PlayerCommands(sim,false,false);commandAt=sim.Time+3;
                }
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                long now=Stopwatch.GetTimestamp();double interval=Stopwatch.GetElapsedTime(previous,now).TotalMilliseconds;frames.Add(interval);previous=now;
                int collectedInFrame=GC.CollectionCount(0)-collectionsAtFrameStart;
                if(interval>slowFrameThreshold)
                {
                    slowFrames.Add((frameIndex,interval,collectedInFrame,livingAtFrame,LastProcessMilliseconds,LastDrawMilliseconds));
                    if(slowFrames.Count>16)slowFrames.RemoveAt(0);
                }
                frameIndex++;collectionsAtFrameStart=GC.CollectionCount(0);
                float advanced=sim.Time-previousSim;previousSim=sim.Time;
                livingAtFrame=sim.Units.Count(u=>u.Alive);
                if(inferenceInFlight){pendingFrames++;inferenceFrames.Add(interval);inferenceWallSeconds+=interval/1000;inferenceSimSeconds+=advanced;}
                else idleFrames.Add(interval);
                if(GetWindow().HasFocus()){focusedFrames++;focusedWallSeconds+=interval/1000;}
                if(voices.Any(v=>v.Playing))audioFrames++;
                repairPulses+=sim.Shots.Count(s=>s.Heal&&s.At>healsObservedAt);healsObservedAt=sim.Time;
                foreach(var shell in sim.Shells.Where(s=>!s.CruiseMissile))if(observedSiege.Add(shell))siegeLaunches[shell.Team]++;
                maxLiving=Math.Max(maxLiving,sim.MobileCount(0)+sim.MobileCount(1));
                maxNaval=Math.Max(maxNaval,sim.Units.Count(u=>u.Ready&&u.Seaborne));
                for(int team=0;team<2;team++)
                    if(sim.Teams[team].Credits<-.01f||sim.ReservedMobileCount(team)>Simulation.UnitCap)
                        throw new Exception("Native match economy/population invariant failed");
                if(opening&&!coreHitRecorded&&sim.Base(0).Hp<sim.Base(0).MaxHp)
                {coreHitRecorded=true;OpeningSnapshot("first-core-hit");}
                if(sim.Time>=sampleAt)
                {
                    long memory=GC.GetTotalMemory(false);peakManaged=Math.Max(peakManaged,memory);
                    auditProcess.Refresh();long resident=auditProcess.WorkingSet64;if(baselineResident==0)baselineResident=resident;peakResident=Math.Max(peakResident,resident);
                    TimeSpan cpuNow=auditProcess.TotalProcessorTime;double cpuWallNow=timer.Elapsed.TotalSeconds;
                    GD.Print($"NATIVE_MATCH_CPU game={sim.Time:F1} windowCores={(cpuNow-previousCpu).TotalSeconds/Math.Max(.001,cpuWallNow-previousCpuWall):F3} averageCores={(cpuNow-firstCpu).TotalSeconds/Math.Max(.001,cpuWallNow-firstCpuWall):F3}; this process only, all threads, not GPU time");
                    previousCpu=cpuNow;previousCpuWall=cpuWallNow;
                    GD.Print($"NATIVE_MATCH_SAMPLE game={sim.Time:F1} wall={timer.Elapsed.TotalSeconds:F1} living={sim.MobileCount(0)+sim.MobileCount(1)} cores={sim.Base(0).Hp:F0}/{sim.Base(1).Hp:F0} managedMB={memory/1048576.0:F1} residentMB={resident/1048576.0:F1} audioFrames={audioFrames} requests={requests} applied={sim.Applied} failures={failedCalls} cancelled={cancelledObsoleteCalls} inFlight={inFlight.Length} focused={GetWindow().HasFocus()}");
                    if(opening&&sampleAt>=90&&sampleAt<=240)OpeningSnapshot($"{sampleAt:F0}");
                    if(combined)
                    {
                        GD.Print("NATIVE_ECONOMY "+System.Text.Json.JsonSerializer.Serialize(new{seconds=sim.Time,teams=Enumerable.Range(0,2).Select(team=>new{team,sim.Teams[team].Earned,sim.Teams[team].Credits,power=sim.Efficiency(team),
                            units=sim.Units.Where(u=>u.Team==team&&u.Ready&&(u.Building||u.Kind==Kind.Harvester)).Select(u=>new{u.Id,kind=u.Kind.ToString(),u.Hp,x=u.Position.X,y=u.Position.Y,u.Action,u.Cargo,path=u.Path.Count})})}));
                        if(sampleAt is 240 or 300 or 360)
                        {
                            var directory=Choice("--capture-dir","");
                            if(directory!="")
                            {
                                Directory.CreateDirectory(directory);
                                using var capture=GetViewport().GetTexture().GetImage();
                                if(capture.SavePng(Path.Combine(directory,$"native-match-{sampleAt:F0}.png"))!=Error.Ok)throw new Exception("Could not capture battle checkpoint");
                            }
                        }
                    }
                    if(sampleAt>=360&&sampleAt%120==0)NativeTacticalSnapshot("late-match");
                    sampleAt+=30;
                }
            }
            // Let the ordinary update settle the debrief, audio and cancellation state.
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if(!result.Visible||sidebar.Visible||!session.IsCancellationRequested||pending!=null||audioFrames==0)
                throw new Exception("Native match failed to settle UI/audio/inference lifecycle");
            using(var frame=GetViewport().GetTexture().GetImage())
            {
                if(frame.GetSize()!=GetWindow().Size)throw new Exception("Native match resolution does not fill window");
                var output=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--capture-dir="));
                if(output!=null)
                {
                    var directory=Path.GetFullPath(output["--capture-dir=".Length..]);Directory.CreateDirectory(directory);
                    if(frame.SavePng(Path.Combine(directory,"native-match-debrief.png"))!=Error.Ok)throw new Exception("Could not capture native debrief");
                }
            }
            if(hybrid&&(requests==0||sim.Applied==0))throw new Exception("Hybrid native match did not apply any real model decisions");
            if(OS.GetCmdlineUserArgs().Contains("--support-cohorts")&&(metrics.nativeSupportApplied==0||repairPulses==0))throw new Exception("Support cohort native audit did not exercise applied support decisions and paid repair");
            GD.Print($"NATIVE_SUPPORT_RESULT decisions={metrics.nativeSupportDecisions} applied={metrics.nativeSupportApplied} repairPulses={repairPulses}; pulses include local-rule repairs");
            GD.Print($"NATIVE_SIEGE_LAUNCHES player={siegeLaunches[0]} computer={siegeLaunches[1]}");
            GD.Print($"NATIVE_MATCH_AI model={auditModel} requests={requests} applied={sim.Applied} failures={failedCalls} cancelled={cancelledObsoleteCalls} rejected={rejectedOrders}");
            frames.Sort();
            ReportTelemetry();
            GD.Print($"NATIVE_MATCH_COMPLETE winner={sim.Winner} reason={sim.EndReason} gameSeconds={sim.Time:F2} wallSeconds={timer.Elapsed.TotalSeconds:F2} frames={frames.Count} medianMs={frames[frames.Count/2]:F2} p95Ms={frames[(int)(frames.Count*.95)]:F2} maxMs={frames[^1]:F2} peakLiving={maxLiving} peakNaval={maxNaval} sampledPeakManagedMB={peakManaged/1048576.0:F1} audioFrames={audioFrames} pixels={GetWindow().Size}");
            debriefReplay.EmitSignal(Button.SignalName.Pressed);
            await ToSignal(GetTree().CreateTimer(.5),SceneTreeTimer.SignalName.Timeout);
            if(sim==world||sim.Finished||result.Visible||!running||paused||sim.Time<=0||session.IsCancellationRequested||selected.Count!=0)
                throw new Exception("Native completed match failed actual replay action");
            GD.Print("NATIVE_MATCH_REPLAY_OK fresh live world after actual debrief button");
            QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
    }
}
