// MusicAudit.cs — 检查音乐播放控制和音频状态。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditMusic。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：检查音乐播放控制和音频状态；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditMusic()
    {
        try
        {
            if(music.Bed==null||music.Pulse==null)throw new Exception("Music streams absent");
            // The layered-score checks below need the synthesized themes, whatever the saved jukebox choice is.
            music.SetMode(BattleMusic.RotateMode);
            await ToSignal(GetTree().CreateTimer(.2),SceneTreeTimer.SignalName.Timeout);
            double loopSeconds=(double)MusicSynthesis.Frames/MusicSynthesis.Rate;
            double phaseGap=Math.Abs(music.Bed.GetPlaybackPosition()-music.Pulse.GetPlaybackPosition());
            phaseGap=Math.Min(phaseGap,Math.Abs(loopSeconds-phaseGap));
            if(phaseGap>.03)throw new Exception("Music stems started on different beat grids: "+phaseGap);
            GD.Print($"MUSIC_PHASE_OK sampledGapSeconds={phaseGap:F6}");
            mutedAudio=false;effectsVolume=.001f;musicVolume=.3f;running=false;paused=false;
            foreach(var voice in voices)voice.Stop();
            UpdateMusic(.1);
            if(!music.Bed.Playing||!music.Pulse.Playing||music.Bed.VolumeDb<=-80||music.Pulse.VolumeDb>-79)
                throw new Exception("Menu music did not start quietly without battle pulse");
            float normal=music.Bed.VolumeDb;
            PlayCue("warning");UpdateMusic(0);
            if(music.Bed.VolumeDb>normal-9)throw new Exception("Music masks important warning");
            foreach(var voice in voices)voice.Stop();
            mutedAudio=true;UpdateMusic(0);
            if(music.Bed.VolumeDb>-79||music.Pulse.VolumeDb>-79)throw new Exception("Global mute leaked music");
            mutedAudio=false;musicVolume=0;UpdateMusic(0);
            if(music.Bed.VolumeDb>-79)throw new Exception("Independent music slider cannot silence score");
            musicVolume=.3f;sim=new Simulation{ComputerEnabled=false};running=true;
            sim.Shots.Add(new(sim.Base(0).Position,sim.Base(0).Position,false,sim.Time));
            sim.RefreshVision();for(int i=0;i<30;i++)UpdateMusic(.1);
            if(music.Intensity<.8f||music.Pulse.VolumeDb<=-79)throw new Exception("Visible combat did not bring in rhythmic layer");
            paused=true;for(int i=0;i<80;i++)UpdateMusic(.1);
            if(music.Intensity>.01f)throw new Exception("Paused battle did not fade combat rhythm");
            var directory=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--capture-dir="))?["--capture-dir=".Length..];
            byte[][] rendered=new byte[2][];int layerIndex=0;
            foreach(var layer in new[]{music.Bed,music.Pulse})
            {
                var stream=(AudioStreamWav)layer.Stream;
                var pcm=stream.Data;rendered[layerIndex++]=pcm;int peak=0;double energy=0;
                for(int i=0;i<pcm.Length;i+=2){int value=(short)(pcm[i]|pcm[i+1]<<8);peak=Math.Max(peak,Math.Abs(value));energy+=(double)value*value;}
                for(int channel=0;channel<2;channel++)
                {
                    int end=pcm.Length-4+channel*2;
                    int first=(short)(pcm[channel*2]|pcm[channel*2+1]<<8),last=(short)(pcm[end]|pcm[end+1]<<8);
                    if(Math.Abs(first-last)>1200)throw new Exception("Audible discontinuity at loop boundary");
                }
                if(peak>=30000||energy<=0||stream.LoopEnd!=MusicSynthesis.Frames||!stream.Stereo)
                    throw new Exception("Music clipping, silence or loop configuration failed");
                string name=layer==music.Bed?"ambient":"combat";
                if(directory!=null){Directory.CreateDirectory(directory);if(stream.SaveToWav(Path.Combine(directory,name+".wav"))!=Error.Ok)throw new Exception("Cannot export review audio");}
                GD.Print($"MUSIC_LAYER_OK {name} frames={pcm.Length/4} peak={peak} rms={Math.Sqrt(energy/(pcm.Length/2)):F1} stereo=true");
            }
            // Review the maximum authored stem blend, not two isolated peaks.
            // Effect voices are deliberately excluded from this music-only bound.
            var mix=new byte[rendered[0].Length];int mixPeak=0;
            for(int i=0;i<mix.Length;i+=2)
            {
                int bed=(short)(rendered[0][i]|rendered[0][i+1]<<8);
                int pulse=(short)(rendered[1][i]|rendered[1][i+1]<<8);
                int value=(int)(bed*.65+pulse*.6);mixPeak=Math.Max(mixPeak,Math.Abs(value));
                if(Math.Abs(value)>=30000)throw new Exception("Layered music exhausted headroom");
                mix[i]=(byte)value;mix[i+1]=(byte)(value>>8);
            }
            if(directory!=null)
            {
                using var combined=new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,Stereo=true,MixRate=MusicSynthesis.Rate,Data=mix};
                if(combined.SaveToWav(Path.Combine(directory,"combined.wav"))!=Error.Ok)throw new Exception("Cannot export combined review score");
            }
            GD.Print($"MUSIC_BLEND_OK peak={mixPeak} musicOnly=true");
            // Jukebox: every theme renders a clean loop, a fixed theme plays and stays, rotation moves on per match,
            // and soundtrack mode needs files (none ship), so it falls back to rotation.
            for(int theme=0;theme<MusicSynthesis.Themes.Length;theme++)
            {
                music.SetMode(BattleMusic.ThemePrefix+theme);
                for(int wait=0;wait<200&&music.ThemeIndex!=theme;wait++){await ToSignal(GetTree().CreateTimer(.05),SceneTreeTimer.SignalName.Timeout);UpdateMusic(.05);}
                if(music.ThemeIndex!=theme||!music.Bed.Playing||!music.Pulse.Playing)throw new Exception($"Theme {theme} did not start");
                foreach(var layer in new[]{music.Bed,music.Pulse})
                {
                    var pcm=((AudioStreamWav)layer.Stream).Data;int peak=0;
                    for(int i=0;i<pcm.Length;i+=2)peak=Math.Max(peak,Math.Abs((int)(short)(pcm[i]|pcm[i+1]<<8)));
                    if(peak<1000||peak>=30000||((AudioStreamWav)layer.Stream).LoopEnd!=MusicSynthesis.Frames)throw new Exception($"Theme {theme} stem is silent, clipped or not looping");
                }
            }
            var fixedWorld=sim;sim=new Simulation{ComputerEnabled=false};UpdateMusic(.1);
            if(music.ThemeIndex!=MusicSynthesis.Themes.Length-1)throw new Exception("A fixed theme changed with the match");
            music.SetMode(BattleMusic.RotateMode);int before=music.ThemeIndex;sim=fixedWorld;UpdateMusic(.1);
            if(music.ThemeIndex==before)throw new Exception("Rotation did not move to another theme for a new match");
            music.SetMode(BattleMusic.SoundtrackMode);
            if(music.SoundtrackTitles.Count==0&&music.Mode!=BattleMusic.RotateMode)throw new Exception("Soundtrack mode without files did not fall back");
            if(music.SoundtrackTitles.Count>0)
            {
                // Shipped soundtrack: it plays instead of the score, skips on request, and auto picks it.
                for(int i=0;i<3;i++)UpdateMusic(.1);
                if(music.Track is not {Playing:true}||music.Bed.VolumeDb>-79||music.Track.VolumeDb<=-80)throw new Exception("Soundtrack mode did not play a track over a silent score");
                string first=music.NowPlaying;music.NextTrack();
                if(music.NowPlaying==first||!music.Track.Playing)throw new Exception("Next track did not move on");
                if(music.SoundtrackTitles.Any(t=>t.Length==0||char.IsDigit(t[0])))throw new Exception("Soundtrack titles kept their file prefixes: "+string.Join(", ",music.SoundtrackTitles));
                music.SetMode(BattleMusic.AutoMode);
                if(music.Mode!=BattleMusic.SoundtrackMode)throw new Exception("Auto did not choose the shipped soundtrack");
                music.SetMode(BattleMusic.RotateMode);
                if(music.Track.Playing)throw new Exception("Leaving soundtrack mode left a track playing");
            }
            GD.Print($"MUSIC_JUKEBOX_OK themes={MusicSynthesis.Themes.Length} ({string.Join(", ",MusicSynthesis.Themes.Select(t=>t.Name))}) soundtrack={music.SoundtrackTitles.Count}");
            running=false;paused=false;mutedAudio=true;UpdateMusic(0);ShowMenu();UpdateEconomyUI();ToggleAudioSettings();
            if(DisplayServer.GetName()!="headless"&&directory!=null)
            {
                for(int i=0;i<4;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var frame=GetViewport().GetTexture().GetImage();
                if(frame.SavePng(Path.Combine(directory,"music-settings.png"))!=Error.Ok)throw new Exception("Cannot capture music settings");
            }
            GD.Print("MUSIC_AUDIT_OK: independent volume, master mute, alert ducking, combat entry, pause fade and seamless loop bounds");
            QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr(e);QuitWithAudio(1);}
    }
}
