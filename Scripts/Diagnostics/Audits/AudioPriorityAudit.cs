// AudioPriorityAudit.cs — 检查高优先级音效是否挤占低优先级声音。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditAudioPriority。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：检查高优先级音效是否挤占低优先级声音；与同名 partial 类型共享状态。
public partial class Main
{
    // Original PCM previews are optional local artifacts, never loaded as a new
    // simulation dependency. The normal audio audit also verifies variant routing.
    private void AuditCombatAudioVariations()
    {
        bool oldMute=mutedAudio;float oldVolume=effectsVolume;
        try
        {
            ResetBattleAudio();mutedAudio=false;effectsVolume=.001f;
            foreach(string cue in SoundSynthesis.CombatCues)
            {
                for(int variant=0;variant<SoundSynthesis.CombatVariants;variant++)
                {
                    foreach(var voice in voices)voice.Stop();cueNextAt.Remove(cue);
                    if(!PlayCue(cue)||!voices.Any(v=>v.Playing&&v.Stream==cues[variant==0?cue:$"{cue}_v{variant}"]))
                        throw new Exception("Combat variant did not rotate: "+cue+variant);
                    int next=combatVariantNext[cue];
                    if(PlayCue(cue)||combatVariantNext[cue]!=next)throw new Exception("Variant bypassed shared cue cooldown");
                }
            }
            const string previewFlag="--sound-preview-dir";
            var preview=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith(previewFlag+"=",StringComparison.Ordinal));
            if(preview!=null)
            {
                string folder=ProjectSettings.GlobalizePath(preview[(previewFlag.Length+1)..]);
                System.IO.Directory.CreateDirectory(folder);
                void Wave(string name,byte[] pcm)
                {
                    using var file=System.IO.File.Create(System.IO.Path.Combine(folder,name+".wav"));
                    using var writer=new System.IO.BinaryWriter(file);
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+pcm.Length);
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);
                    writer.Write(22050);writer.Write(44100);writer.Write((short)2);writer.Write((short)16);
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(pcm.Length);writer.Write(pcm);
                }
                foreach(string cue in SoundSynthesis.CombatCues)
                    for(int variant=0;variant<SoundSynthesis.CombatVariants;variant++)Wave($"{cue}-{variant}",SoundSynthesis.Pcm(cue,variant));
                using var montage=new System.IO.MemoryStream();
                foreach(string cue in new[]{"cannon","rifle","rocket","impact_metal","impact_earth","impact_energy","ricochet","air_burst","building_collapse"})
                    for(int variant=0;variant<2;variant++)
                    {
                        var pcm=SoundSynthesis.Pcm(cue,variant);montage.Write(pcm);
                        montage.Write(new byte[(int)(22050*.22)*2]);
                    }
                Wave("combat-sound-preview",montage.ToArray());
                GD.Print($"COMBAT_AUDIO_PREVIEWS cues={SoundSynthesis.CombatCues.Length} variants={SoundSynthesis.CombatVariants} folder={folder}");
            }
            GD.Print("COMBAT_AUDIO_VARIANTS_OK rotation and shared cooldown for every combat family");
        }
        finally{ResetBattleAudio();mutedAudio=oldMute;effectsVolume=oldVolume;}
    }
    // Native routing fixture: no OS input or listening claim. Commands use the
    // same world-coordinate entry point as battlefield/minimap interaction.
    private void AuditUnitAcknowledgements()
    {
        var oldWorld=sim;var oldSelection=selected.ToArray();
        bool oldRunning=running,oldPaused=paused,oldMute=mutedAudio;
        float oldVolume=effectsVolume;
        try
        {
            sim=new Simulation{ComputerEnabled=false};running=true;paused=false;mutedAudio=false;effectsVolume=.001f;
            ResetBattleAudio();UpdateAudio();
            foreach(var fixture in new[]{(Kind.Infantry,"infantry"),(Kind.Tank,"armor"),(Kind.Wisp,"air")})
            {
                var unit=sim.Spawn(0,fixture.Item1,new Vector2(10,10));
                selected.Clear();selected.Add(unit.Id);
                foreach(string action in new[]{"select","move","attack","order","reject"})
                {
                    ResetBattleAudio();PlayUnitAcknowledgement(action);
                    if(voices.Count(v=>v.Playing)!=1||!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,$"ack_{fixture.Item2}_{action}_0")))
                        throw new Exception("Missing unit acknowledgement: "+fixture+action);
                    PlayUnitAcknowledgement(action);
                    if(voices.Count(v=>v.Playing&&v.Stream!=cues["click"])!=1||voices.Count(v=>v.Playing&&MatchesCue(v.Stream,"click"))!=1)throw new Exception("Rapid acknowledgement must retain one voice and one short confirmation");
                    PlayUnitAcknowledgement(action);
                    if(voices.Count(v=>v.Playing)!=2)throw new Exception("Rapid confirmation bypassed click cooldown");
                    foreach(var voice in voices)voice.Stop();acknowledgementNextAt=0;
                    PlayUnitAcknowledgement(action);
                    if(!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,$"ack_{fixture.Item2}_{action}_1")))
                        throw new Exception("Acknowledgement variant did not alternate");
                }
            }
            selected.Clear();foreach(var unit in sim.Units.Where(u=>u.Alive&&u.Team==0&&!u.Building))selected.Add(unit.Id);
            ResetBattleAudio();PlayUnitAcknowledgement("select");
            if(voices.Count(v=>v.Playing)!=1)throw new Exception("Multiselect acknowledgement stacked voices");
            ResetBattleAudio();mutedAudio=true;PlayUnitAcknowledgement("select");
            if(voices.Any(v=>v.Playing)||acknowledgementNextAt!=0)throw new Exception("Muted acknowledgement played or consumed cooldown");
            mutedAudio=false;paused=true;PlayUnitAcknowledgement("select");
            if(voices.Any(v=>v.Playing))throw new Exception("Paused acknowledgement played");
            paused=false;for(int i=0;i<voices.Count;i++)PlayCue("warning");
            PlayUnitAcknowledgement("attack");
            if(voices.Count(v=>v.Playing&&MatchesCue(v.Stream,"warning"))!=voices.Count||acknowledgementNextAt!=0)
                throw new Exception("Unit acknowledgement displaced critical warning or consumed denied playback cooldown");
            ResetBattleAudio();selected.Clear();
            using var button=new InputEventMouseButton{Position=new Vector2(10,10)};
            IssueBattleOrder(new Vector2(10,10),button,true);
            if(!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,"ack_armor_reject_0")))
                throw new Exception("Empty selection command lacks rejection audio");
            ResetBattleAudio();var air=sim.Units.First(u=>u.Team==0&&u.Kind==Kind.Wisp);selected.Add(air.Id);
            IssueBattleOrder(new Vector2(13,13),button,true);
            if(!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,"ack_air_move_0")))
                throw new Exception("Accepted movement command lacks acknowledgement");
            ResetBattleAudio();selected.Clear();var tank=sim.Units.First(u=>u.Team==0&&u.Kind==Kind.Tank);selected.Add(tank.Id);
            var enemy=sim.Spawn(1,Kind.Tank,new Vector2(16,16));sim.Visible[0,16,16]=true;
            IssueBattleOrder(enemy.Position,button,true);
            if(!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,"ack_armor_attack_0")))
                throw new Exception("Accepted hostile-target command lacks attack acknowledgement");
            button.ShiftPressed=true;
            for(int i=0;i<8;i++)IssueBattleOrder(enemy.Position,button,true);
            ResetBattleAudio();IssueBattleOrder(enemy.Position,button,true);
            if(!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,"ack_armor_reject_0")))
                throw new Exception("Full command queue incorrectly acknowledged success");
            void ExpectAction(Action action,string cue)
            {
                ResetBattleAudio();UpdateAudio();action();UpdateAudio();
                if(voices.Count(v=>v.Playing)!=1||!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,cue)))
                    throw new Exception("Incorrect shortcut/transport acknowledgement: "+cue+" playing="+string.Join(",",voices.Where(v=>v.Playing).Select(v=>cues.FirstOrDefault(pair=>pair.Value==v.Stream).Key)));
            }
            selected.Clear();selected.Add(tank.Id);
            ExpectAction(StopOrder,"ack_armor_order_0");
            ExpectAction(GuardOrder,"ack_armor_order_0");
            ExpectAction(ScatterOrder,"ack_armor_order_0");
            ExpectAction(DeployOrder,"ack_armor_reject_0");
            var artillery=sim.Spawn(0,Kind.Artillery,new Vector2(12,12));
            selected.Clear();selected.Add(artillery.Id);
            // Siege crawlers answer in their own voice family (VoiceSynthesis.Family).
            ExpectAction(DeployOrder,"ack_siege_order_0");
            selected.Clear();ExpectAction(StopOrder,"ack_armor_reject_0");
            var lifter=sim.Spawn(0,Kind.Lifter,sim.Base(0).Position+new Vector2(-8,10));
            var rider=sim.Spawn(0,Kind.Infantry,lifter.Position);selected.Add(rider.Id);
            ExpectAction(()=>{if(!TryLoadOnto(lifter)||lifter.Passengers.Count!=1)throw new Exception("Transport load fixture failed");},"ack_air_order_0");
            ExpectAction(UnloadSelectedTransport,"ack_air_order_0");
            if(lifter.Passengers.Count!=0||!sim.Units.Contains(rider))throw new Exception("Unload acknowledgement did not match cargo result");
            ExpectAction(UnloadSelectedTransport,"ack_air_reject_0");
            selected.Clear();ExpectAction(UnloadSelectedTransport,"ack_armor_reject_0");
            // Ineligible loading must not emit a rejection before the existing
            // right-click fallback can issue a valid ordinary movement command.
            selected.Add(tank.Id);ResetBattleAudio();UpdateAudio();
            if(TryLoadOnto(lifter)||voices.Any(v=>v.Playing))throw new Exception("Failed load consumed final command's audio response");
            GD.Print("UNIT_SHORTCUT_TRANSPORT_AUDIO_OK stop, guard, scatter, deploy, load, unload, rejected/empty actions, no duplicate Notice and silent load fallback");
            ResetBattleAudio();sim=new Simulation(participants:MatchParticipants.FreeForAll(2,false)){ComputerEnabled=false};
            PlayUnitAcknowledgement("reject");
            if(voices.Any(v=>v.Playing))throw new Exception("Observer received command acknowledgement");
            GD.Print("UNIT_ACKNOWLEDGEMENT_OK three roles, five actions, two variants, one multiselect voice, cooldown, mute, pause, alert priority, command routing and observer silence");
        }
        finally
        {
            ResetBattleAudio();sim=oldWorld;running=oldRunning;paused=oldPaused;mutedAudio=oldMute;effectsVolume=oldVolume;
            selected.Clear();foreach(int id in oldSelection)selected.Add(id);
        }
    }
    // Exercise supply transitions through the production audio update, with
    // actual six-seat economies and voice pressure; no mixer-listening claim.
    private void AuditPowerAudio()
    {
        var oldWorld=sim;bool oldRunning=running,oldPaused=paused,oldMute=mutedAudio;float oldVolume=effectsVolume;
        try
        {
            running=true;paused=false;mutedAudio=false;effectsVolume=.001f;
            bool Playing()=>voices.Any(v=>v.Playing&&MatchesCue(v.Stream,"power_low"));
            void Quiet(){foreach(var voice in voices)voice.Stop();}
            for(int owner=0;owner<6;owner++)
            {
                var config=new MatchParticipants(MatchParticipants.FreeForAll(6,false).Players.Select(p=>p with
                    {Controller=p.Id==owner?ParticipantController.LocalHuman:ParticipantController.Computer}));
                sim=new Simulation(participants:config){ComputerEnabled=false,Time=10};
                sim.Spawn(owner,Kind.Factory,sim.Base(owner).Position+new Vector2(-3,3));
                if(sim.Supply(owner)>=sim.Demand(owner))throw new Exception("Power fixture lacks opening demand");
                ResetBattleAudio();UpdateAudio();
                if(Playing())throw new Exception("Already-low opening replayed power alert");
                var power=sim.Spawn(owner,Kind.PowerPlant,sim.Base(owner).Position+new Vector2(3,3));UpdateAudio();
                // The neighboring economy must not affect the local player's warning.
                var foreign=sim.Spawn((owner+1)%6,Kind.PowerPlant,sim.Base((owner+1)%6).Position+new Vector2(3,3));
                sim.Spawn((owner+1)%6,Kind.Factory,sim.Base((owner+1)%6).Position+new Vector2(-3,3));
                UpdateAudio();foreign.Hp=0;UpdateAudio();
                if(Playing())throw new Exception("Another seat's power failure leaked into audio");
                power.Hp=0;UpdateAudio();
                if(!Playing())throw new Exception("Local power failure silent for seat "+owner);
                Quiet();sim.Time=11;UpdateAudio();
                if(Playing())throw new Exception("Persistent outage repeated alert");
                power.Hp=power.MaxHp;UpdateAudio();power.Hp=0;UpdateAudio();
                if(Playing())throw new Exception("Power toggling bypassed cooldown");
                power.Hp=power.MaxHp;UpdateAudio();sim.Time=30;UpdateAudio();
                if(Playing())throw new Exception("Restored supply retained queued warning");
                paused=true;power.Hp=0;UpdateAudio();
                if(Playing())throw new Exception("Paused power transition sounded");
                paused=false;UpdateAudio();if(!Playing())throw new Exception("Resumed outage was not observed");
                Quiet();power.Hp=power.MaxHp;UpdateAudio();sim.Time=50;mutedAudio=true;power.Hp=0;UpdateAudio();
                mutedAudio=false;UpdateAudio();if(Playing())throw new Exception("Muted outage replayed after unmute");
                power.Hp=power.MaxHp;UpdateAudio();sim.Time=70;
                for(int i=0;i<voices.Count;i++){cueNextAt.Remove("explosion_big");PlayCue("explosion_big");}
                power.Hp=0;UpdateAudio();if(!Playing())throw new Exception("Heavy combat suppressed low-power warning");
                Quiet();power.Hp=power.MaxHp;UpdateAudio();sim.Time=90;
                for(int i=0;i<voices.Count;i++)PlayCue("warning");
                power.Hp=0;UpdateAudio();if(Playing())throw new Exception("Power cue displaced equal-priority core alerts");
                Quiet();UpdateAudio();if(!Playing())throw new Exception("Saturated power warning never retried");
            }
            sim=new Simulation(participants:MatchParticipants.FreeForAll(6,false)){ComputerEnabled=false};ResetBattleAudio();
            var observerPower=sim.Spawn(0,Kind.PowerPlant,sim.Base(0).Position+new Vector2(3,3));UpdateAudio();
            sim.Spawn(0,Kind.Factory,sim.Base(0).Position+new Vector2(-3,3));UpdateAudio();
            observerPower.Hp=0;UpdateAudio();if(Playing())throw new Exception("Observer received personal power warning");
            GD.Print("POWER_AUDIO_OK six local seats, silent baseline, foreign economy, outage edges, cooldown, recovery, pause/resume, mute, priority, retry and observer");
        }
        finally{ResetBattleAudio();sim=oldWorld;running=oldRunning;paused=oldPaused;mutedAudio=oldMute;effectsVolume=oldVolume;}
    }
    private void AuditAudioPriority()
    {
        bool previousMute=mutedAudio;float previousVolume=effectsVolume;
        var previousCueTimes=cueNextAt.ToArray();cueNextAt.Clear();
        try
        {
            combatVariantNext.Clear();
            foreach(var voice in voices)voice.Stop();
            mutedAudio=false;effectsVolume=.001f;
            foreach(string cue in new[]{"photon","repair","airshot"})PlayCue(cue,0);
            foreach(string cue in new[]{"photon","repair","airshot"})
                if(!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,cue)))throw new Exception("Role-specific audio stream did not start: "+cue);
            foreach(var voice in voices)voice.Stop();
            GD.Print("ROLE_AUDIO_OK photon, repair and airborne streams play");
            foreach(string cue in new[]{"incoming","missile","naval","explosion","explosion_big"})
            {
                foreach(var channel in voices)channel.Stop();cueNextAt.Clear();combatVariantNext.Clear();
                for(int i=0;i<20;i++)PlayCue(cue);
                if(voices.Count(v=>v.Playing&&MatchesCue(v.Stream,cue))!=1)
                    throw new Exception("Simultaneous repeated audio was not coalesced: "+cue);
            }
            cueNextAt.Clear();
            GD.Print("AUDIO_BURST_LIMIT_OK incoming, missile, naval and explosion bursts each use one voice");
            for(int i=0;i<voices.Count;i++){cueNextAt.Remove("shot");PlayCue("shot");}
            if(voices.Any(v=>!v.Playing))throw new Exception("Audio pressure fixture did not fill channels");
            PlayCue("warning");
            if(voices.Count(v=>MatchesCue(v.Stream,"warning"))!=1)throw new Exception("Combat suppressed warning");
            PlayCue("ready");
            if(voices.Count(v=>MatchesCue(v.Stream,"ready"))!=1)throw new Exception("Combat suppressed production notice");
            for(int i=0;i<20;i++)PlayCue("impact");
            if(voices.Count(v=>MatchesCue(v.Stream,"warning"))!=1||voices.Count(v=>MatchesCue(v.Stream,"ready"))!=1)
                throw new Exception("Combat replaced a higher-priority cue");
            for(int i=0;i<voices.Count;i++)PlayCue("warning");
            PlayCue("victory");
            if(!voices.Any(v=>MatchesCue(v.Stream,"victory")))throw new Exception("Warnings suppressed result");
            foreach(var voice in voices)voice.Stop();
            // Force full high-priority combat pressure independently of the burst
            // limiter, which is tested above. Inspect playback, not stale Stream fields.
            for(int i=0;i<voices.Count;i++)
            {cueNextAt.Remove("explosion_big");PlayCue("explosion_big");}
            if(voices.Count(v=>v.Playing&&MatchesCue(v.Stream,"explosion_big"))!=voices.Count)
                throw new Exception("Heavy-combat priority fixture did not fill all voices");
            PlayCue("warning");
            if(!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,"warning")))
                throw new Exception("Heavy explosions suppressed critical warning");
            for(int i=0;i<voices.Count;i++)
            {cueNextAt.Remove("explosion_big");PlayCue("explosion_big");}
            if(!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,"warning")))
                throw new Exception("Heavy explosions displaced critical warning");
            foreach(var voice in voices)voice.Stop();
            for(int i=0;i<voices.Count;i++)PlayCue("warning");
            PlayCue("defeat");
            if(!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,"defeat")))
                throw new Exception("Critical warnings suppressed defeat result");
            GD.Print("AUDIO_CRITICAL_PRESSURE_OK warning preempts heavy combat; combat cannot replace warning; result preempts warnings");
            foreach(var voice in voices)voice.Stop();
            mutedAudio=true;PlayCue("warning");
            if(voices.Any(v=>v.Playing))throw new Exception("Priority bypassed mute");
            var previousWorld=sim;bool previousRunning=running,previousPaused=paused;
            try
            {
                sim=new Simulation{ComputerEnabled=false};running=true;paused=false;mutedAudio=false;
                UpdateAudio();PlayCue("shot");PlayCue("warning");
                sim.Notice="Production finished";sim.Finished=true;sim.Winner=0;
                UpdateAudio();
                if(voices.Count(v=>v.Playing)!=1||!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,"victory")))
                    throw new Exception("Result retained combat or production audio");
                foreach(var voice in voices)voice.Stop();
                UpdateAudio();
                if(voices.Any(v=>v.Playing))throw new Exception("Result audio replayed on a later frame");
                PlayCue("defeat");sim=new Simulation{ComputerEnabled=false};UpdateAudio();
                if(voices.Any(v=>v.Playing))throw new Exception("New match retained previous result audio");
                foreach(string expected in new[]{"victory","defeat","ready"})
                {
                    var config=new MatchParticipants(MatchParticipants.FreeForAll(4,false).Players.Select(p=>p with
                        {AllianceId=p.Id/2,Controller=p.Id==3?ParticipantController.LocalHuman:ParticipantController.Computer}));
                    sim=new Simulation(participants:config){ComputerEnabled=false};
                    foreach(var player in config.Players)
                        if(expected=="ready"||expected=="victory"&&player.AllianceId==0||expected=="defeat"&&player.AllianceId==1)
                            sim.Base(player.Id).Hp=0;
                    sim.Tick(1f/30);UpdateAudio();
                    if(!sim.Finished||voices.Count(v=>v.Playing)!=1||!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,expected)))
                        throw new Exception("Nonzero local seat's alliance result cue is wrong: "+expected);
                }
                sim=new Simulation(participants:MatchParticipants.FreeForAll(2,false)){ComputerEnabled=false};
                sim.Base(0).Hp=0;sim.Tick(1f/30);UpdateAudio();
                if(!sim.Finished||!voices.Any(v=>v.Playing&&MatchesCue(v.Stream,"ready")))
                    throw new Exception("Full observer received a partisan result cue");
                GD.Print("AUDIO_ALLIANCE_RESULT_OK local seat 4, allied victory, defeat, simultaneous draw and neutral observer completion");
            }
            finally{sim=previousWorld;running=previousRunning;paused=previousPaused;audioWorld=null;}
            GD.Print("AUDIO_SETTLEMENT_OK result isolation, once-only playback, new-world reset");
            GD.Print("AUDIO_PRIORITY_OK combat pressure, notices, warnings, results and mute");
        }
        finally
        {
            foreach(var voice in voices)voice.Stop();
            voicePriorities.Clear();mutedAudio=previousMute;effectsVolume=previousVolume;
            cueNextAt.Clear();foreach(var entry in previousCueTimes)cueNextAt[entry.Key]=entry.Value;
        }
    }
}
