using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
public partial class Main
{
    private bool nativeMatchAudit;
    private int nativeSupportDecisions,nativeSupportApplied;
    private void AuditSupportDecision(Decision decision,bool accepted)
    {
        if(nativeMatchAudit)GD.Print($"NATIVE_MODEL_ORDER unit={decision.Id} action={decision.Action} target={decision.Target} accepted={accepted}");
        if(!nativeMatchAudit||sim.Get(decision.Id)?.Kind!=Kind.Medic)return;
        nativeSupportDecisions++;if(accepted)nativeSupportApplied++;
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
            nativeMatchAudit=true;pauseWhenUnfocused=false;mutedAudio=false;effectsVolume=.015f;musicVolume=.015f;
            GetWindow().Mode=Window.ModeEnum.Fullscreen;
            await ToSignal(GetTree().CreateTimer(2),SceneTreeTimer.SignalName.Timeout);
            var modelArgument=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--audit-model="));
            string auditModel=modelArgument==null?RulesOnlyModel:modelArgument["--audit-model=".Length..];
            bool hybrid=auditModel!=RulesOnlyModel;
            if(hybrid&&!(await brain.Models(lifetime.Token)).Contains(auditModel))
                throw new Exception("Requested audit model is not installed locally");
            models.Clear();models.AddItem(auditModel);models.Select(0);
            string Choice(string name,string fallback)=>OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith(name+"=")) is { } arg?arg[(name.Length+1)..]:fallback;
            int auditMap=Choice("--audit-map","ashen") switch{"ashen"=>0,"split"=>1,"tidal"=>2,"frontier"=>3,"iron"=>4,"tempest"=>5,_=>throw new Exception("Unknown audit map; use ashen, split, tidal, frontier, iron or tempest")};
            int auditFaction=Choice("--audit-faction","bastion") switch{"bastion"=>0,"veil"=>1,_=>throw new Exception("Unknown audit faction; use bastion or veil")};
            string policy=Choice("--audit-policy","baseline");
            bool fortified=policy=="fortified";
            bool combined=policy switch{"baseline"=>false,"combined-arms" or "fortified"=>true,_=>throw new Exception("Unknown audit policy")};
            bool opening=OS.GetCmdlineUserArgs().Contains("--audit-opening");
            mapChoice.Select(auditMap);factionChoice.Select(auditFaction);difficultyChoice.Select((int)OpponentDifficulty.Standard);level.Select(0);
            StartMatch();
            if(opening){battleZoom=DefaultBattleZoom;battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(sim.Base(0).Position+new Vector2(3,0));selected.Clear();selected.Add(sim.Base(0).Id);}
            var world=sim;
            var frames=new List<double>();var timer=Stopwatch.StartNew();long previous=Stopwatch.GetTimestamp();
            float commandAt=0,sampleAt=30,healsObservedAt=-1;int audioFrames=0,maxLiving=0,maxNaval=0,repairPulses=0;long peakManaged=0;
            var observedSiege=new HashSet<Shell>();var siegeLaunches=new int[2];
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
            while(!sim.Finished)
            {
                if(timer.Elapsed.TotalSeconds>1000||sim.Time>900){NativeTacticalSnapshot("timeout");throw new Exception("Native full-match timeout");}
                if(sim!=world||BattleSuspended||!hybrid&&(pending!=null||requests!=0))throw new Exception("Native match interrupted or unexpected inference");
                if(sim.Time>=commandAt)
                {
                    if(combined)CombinedArmsPlayer.Tick(sim,fortified);else SkirmishBenchmark.PlayerCommands(sim,false,false);commandAt=sim.Time+3;
                }
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                long now=Stopwatch.GetTimestamp();frames.Add(Stopwatch.GetElapsedTime(previous,now).TotalMilliseconds);previous=now;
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
                    GD.Print($"NATIVE_MATCH_SAMPLE game={sim.Time:F1} wall={timer.Elapsed.TotalSeconds:F1} living={sim.MobileCount(0)+sim.MobileCount(1)} cores={sim.Base(0).Hp:F0}/{sim.Base(1).Hp:F0} managedMB={memory/1048576.0:F1} audioFrames={audioFrames} requests={requests} applied={sim.Applied} failures={failedCalls} cancelled={cancelledObsoleteCalls} inFlight={inFlight.Length}");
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
            if(OS.GetCmdlineUserArgs().Contains("--support-cohorts")&&(nativeSupportApplied==0||repairPulses==0))throw new Exception("Support cohort native audit did not exercise applied support decisions and paid repair");
            GD.Print($"NATIVE_SUPPORT_RESULT decisions={nativeSupportDecisions} applied={nativeSupportApplied} repairPulses={repairPulses}; pulses include local-rule repairs");
            GD.Print($"NATIVE_SIEGE_LAUNCHES player={siegeLaunches[0]} computer={siegeLaunches[1]}");
            GD.Print($"NATIVE_MATCH_AI model={auditModel} requests={requests} applied={sim.Applied} failures={failedCalls} cancelled={cancelledObsoleteCalls} rejected={rejectedOrders}");
            frames.Sort();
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
