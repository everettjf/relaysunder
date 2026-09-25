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
    private void AuditAudioPriority()
    {
        bool previousMute=mutedAudio;float previousVolume=effectsVolume;
        var previousCueTimes=cueNextAt.ToArray();cueNextAt.Clear();
        try
        {
            foreach(var voice in voices)voice.Stop();
            mutedAudio=false;effectsVolume=.001f;
            foreach(string cue in new[]{"photon","repair","airshot"})PlayCue(cue,0);
            foreach(string cue in new[]{"photon","repair","airshot"})
                if(!voices.Any(v=>v.Playing&&v.Stream==cues[cue]))throw new Exception("Role-specific audio stream did not start: "+cue);
            foreach(var voice in voices)voice.Stop();
            GD.Print("ROLE_AUDIO_OK photon, repair and airborne streams play");
            foreach(string cue in new[]{"incoming","missile","naval","explosion","explosion_big"})
            {
                foreach(var channel in voices)channel.Stop();cueNextAt.Clear();
                for(int i=0;i<20;i++)PlayCue(cue);
                if(voices.Count(v=>v.Playing&&v.Stream==cues[cue])!=1)
                    throw new Exception("Simultaneous repeated audio was not coalesced: "+cue);
            }
            cueNextAt.Clear();
            GD.Print("AUDIO_BURST_LIMIT_OK incoming, missile, naval and explosion bursts each use one voice");
            for(int i=0;i<voices.Count;i++)PlayCue("shot");
            if(voices.Any(v=>!v.Playing))throw new Exception("Audio pressure fixture did not fill channels");
            PlayCue("warning");
            if(voices.Count(v=>v.Stream==cues["warning"])!=1)throw new Exception("Combat suppressed warning");
            PlayCue("ready");
            if(voices.Count(v=>v.Stream==cues["ready"])!=1)throw new Exception("Combat suppressed production notice");
            for(int i=0;i<20;i++)PlayCue("impact");
            if(voices.Count(v=>v.Stream==cues["warning"])!=1||voices.Count(v=>v.Stream==cues["ready"])!=1)
                throw new Exception("Combat replaced a higher-priority cue");
            for(int i=0;i<voices.Count;i++)PlayCue("warning");
            PlayCue("victory");
            if(!voices.Any(v=>v.Stream==cues["victory"]))throw new Exception("Warnings suppressed result");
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
                if(voices.Count(v=>v.Playing)!=1||!voices.Any(v=>v.Playing&&v.Stream==cues["victory"]))
                    throw new Exception("Result retained combat or production audio");
                foreach(var voice in voices)voice.Stop();
                UpdateAudio();
                if(voices.Any(v=>v.Playing))throw new Exception("Result audio replayed on a later frame");
                PlayCue("defeat");sim=new Simulation{ComputerEnabled=false};UpdateAudio();
                if(voices.Any(v=>v.Playing))throw new Exception("New match retained previous result audio");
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
