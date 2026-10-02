// BattleMusic.cs — 管理战斗音乐：三首原创合成主题（建设层与交战层同拍）、点唱模式（轮换、固定主题、原声曲目）与流资源的生命周期。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Shared/MusicSynthesis.cs → 当前文件 → Scripts/Presentation/Audio/BackgroundMusic.cs。
// 使用方式：只在游戏线程创建和切换播放器；第 2、3 首主题在后台线程合成 PCM，完成后才在游戏线程建成音频流。原声曲目放在 Assets/Audio/Music/，有文件时才出现“原声”模式。
// 阅读入口：Setup、Update、SetMode、NextTrack、Stop。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、Assets/Audio/Music/README.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;

/// <summary>管理战斗音乐播放状态与流资源的生命周期。</summary>
internal sealed class BattleMusic
{
    public const string RotateMode="rotate",SoundtrackMode="soundtrack",ThemePrefix="theme:",AutoMode="auto";
    private const string SoundtrackDirectory="res://Assets/Audio/Music/";
    public AudioStreamPlayer? Bed { get; private set; }
    public AudioStreamPlayer? Pulse { get; private set; }
    public AudioStreamPlayer? Track { get; private set; }
    public float Intensity { get; private set; }
    /// <summary>rotate (a new theme each match), theme:N (always that theme) or soundtrack (the files in Assets/Audio/Music).</summary>
    public string Mode { get; private set; }=RotateMode;
    public int ThemeIndex { get; private set; }
    // "01-iron-march.ogg" reads as "Iron March": the order prefix is dropped and the words capitalized.
    public IReadOnlyList<string> SoundtrackTitles=>soundtrack.Select(path=>System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(
        System.Text.RegularExpressions.Regex.Replace(System.IO.Path.GetFileNameWithoutExtension(path),@"^\d+[-_ ]*","").Replace('_',' ').Replace('-',' '))).ToList();
    private readonly List<string> soundtrack=new();
    // Per-file playback trim from Assets/Audio/Music/tracks.json, so tracks from different sources play at one level.
    private readonly Dictionary<string,float> trackGainDb=new();
    private int trackIndex=-1;
    private readonly Task<(byte[] Bed,byte[] Pulse)>?[] rendering=new Task<(byte[],byte[])>?[MusicSynthesis.Themes.Length];
    private readonly AudioStreamWav?[] beds=new AudioStreamWav?[MusicSynthesis.Themes.Length],pulses=new AudioStreamWav?[MusicSynthesis.Themes.Length];
    private object? world;
    private double threatUntil;

    public string NowPlaying=>Mode==SoundtrackMode&&trackIndex>=0&&trackIndex<soundtrack.Count?SoundtrackTitles[trackIndex]:MusicSynthesis.Themes[ThemeIndex].Name;

    private static AudioStreamWav Stem(byte[] pcm)=>new(){Format=AudioStreamWav.FormatEnum.Format16Bits,Stereo=true,MixRate=MusicSynthesis.Rate,Data=pcm,
        LoopMode=AudioStreamWav.LoopModeEnum.Forward,LoopBegin=0,LoopEnd=MusicSynthesis.Frames};

    public void Setup(Node parent)
    {
        AudioStreamPlayer Player(){var player=new AudioStreamPlayer{VolumeDb=-80};parent.AddChild(player);return player;}
        // Both stems of the first theme exist before playback: synthesizing the second after starting the first
        // would offset their shared musical grid. The other themes render off the game thread meanwhile.
        beds[0]=Stem(MusicSynthesis.Render(false,0));pulses[0]=Stem(MusicSynthesis.Render(true,0));
        for(int theme=1;theme<MusicSynthesis.Themes.Length;theme++)
        {
            int index=theme;
            rendering[theme]=Task.Run(()=>(MusicSynthesis.Render(false,index),MusicSynthesis.Render(true,index)));
        }
        Bed=Player();Pulse=Player();Track=Player();
        Bed.Stream=beds[0];Pulse.Stream=pulses[0];
        Bed.Play();Pulse.Play();
        Track.Finished+=NextTrack;
        DiscoverSoundtrack();
    }

    // Exported builds list imported audio by its .import remap, so both spellings count.
    private void DiscoverSoundtrack()
    {
        soundtrack.Clear();trackGainDb.Clear();
        if(FileAccess.FileExists(SoundtrackDirectory+"tracks.json"))
        {
            try
            {
                using var document=System.Text.Json.JsonDocument.Parse(FileAccess.GetFileAsString(SoundtrackDirectory+"tracks.json"));
                foreach(var entry in document.RootElement.GetProperty("gainDb").EnumerateObject())
                    if(entry.Value.TryGetSingle(out float db)&&float.IsFinite(db))trackGainDb[entry.Name]=Math.Clamp(db,-24,12);
            }
            catch(Exception error)when(error is System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException){GD.PushWarning("Ignoring Assets/Audio/Music/tracks.json: "+error.Message);}
        }
        using var dir=DirAccess.Open(SoundtrackDirectory);
        if(dir==null)return;
        foreach(var name in dir.GetFiles().Select(f=>f.EndsWith(".import",StringComparison.Ordinal)?f[..^".import".Length]:f).Distinct()
                    .Where(f=>f.EndsWith(".ogg",StringComparison.OrdinalIgnoreCase)||f.EndsWith(".mp3",StringComparison.OrdinalIgnoreCase)||f.EndsWith(".wav",StringComparison.OrdinalIgnoreCase))
                    .OrderBy(f=>f,StringComparer.Ordinal))
            if(ResourceLoader.Exists(SoundtrackDirectory+name))soundtrack.Add(SoundtrackDirectory+name);
    }

    private bool ThemeReady(int theme)
    {
        if(beds[theme]!=null)return true;
        var task=rendering[theme];
        if(task==null||!task.IsCompletedSuccessfully)return false;
        beds[theme]=Stem(task.Result.Bed);pulses[theme]=Stem(task.Result.Pulse);rendering[theme]=null;
        return true;
    }

    private void PlayTheme(int theme)
    {
        if(Bed==null||Pulse==null||!ThemeReady(theme))return;
        ThemeIndex=theme;
        if(Bed.Stream==beds[theme])return;
        Bed.Stop();Pulse.Stop();Bed.Stream=beds[theme];Pulse.Stream=pulses[theme];Bed.Play();Pulse.Play();
    }

    /// <summary>Change the jukebox mode; an unknown or unavailable mode falls back to rotating themes.</summary>
    public void SetMode(string mode)
    {
        // The default: the soundtrack when one ships, otherwise the synthesized themes in rotation.
        if(mode==AutoMode)mode=soundtrack.Count>0?SoundtrackMode:RotateMode;
        if(mode==SoundtrackMode&&soundtrack.Count==0)mode=RotateMode;
        if(mode.StartsWith(ThemePrefix,StringComparison.Ordinal)&&!(int.TryParse(mode[ThemePrefix.Length..],out int fixedTheme)&&fixedTheme>=0&&fixedTheme<MusicSynthesis.Themes.Length))mode=RotateMode;
        Mode=mode;
        if(Mode==SoundtrackMode){if(Track is {Playing:false})NextTrack();}
        else
        {
            Track?.Stop();
            if(Mode.StartsWith(ThemePrefix,StringComparison.Ordinal))PlayTheme(int.Parse(Mode[ThemePrefix.Length..]));
        }
    }

    /// <summary>The next soundtrack file, or the next theme when playing the synthesized score.</summary>
    public void NextTrack()
    {
        if(Mode==SoundtrackMode&&soundtrack.Count>0&&Track!=null)
        {
            trackIndex=(trackIndex+1)%soundtrack.Count;
            Track.Stream=GD.Load<AudioStream>(soundtrack[trackIndex]);Track.Play();
            return;
        }
        for(int step=1;step<=MusicSynthesis.Themes.Length;step++)
        {
            int next=(ThemeIndex+step)%MusicSynthesis.Themes.Length;
            if(ThemeReady(next)){PlayTheme(next);if(Mode.StartsWith(ThemePrefix,StringComparison.Ordinal))Mode=ThemePrefix+next;return;}
        }
    }

    public void Update(object currentWorld,double delta,double now,bool running,bool finished,
        bool suspended,bool visibleCombat,bool muted,float volume,bool importantCue)
    {
        if(Bed==null||Pulse==null||Track==null)return;
        if(world!=currentWorld)
        {
            world=currentWorld;threatUntil=0;Intensity=0;
            // A new match, a new theme when rotating; a fixed theme is picked up once it has rendered.
            if(Mode==RotateMode&&running)NextTrack();
        }
        if(Mode.StartsWith(ThemePrefix,StringComparison.Ordinal)&&Bed.Stream!=beds[int.Parse(Mode[ThemePrefix.Length..])])PlayTheme(int.Parse(Mode[ThemePrefix.Length..]));
        bool active=running&&!finished&&!suspended;
        if(active&&visibleCombat)threatUntil=now+8;
        float target=active&&now<threatUntil?1:0;
        Intensity=Mathf.Lerp(Intensity,target,1-MathF.Exp(-(float)Math.Min(delta,.25)*.7f));
        float gain=muted?0:volume*(suspended?.35f:1)*(running&&finished?.3f:1);
        if(importantCue)gain*=.3f;
        bool tracks=Mode==SoundtrackMode;
        Bed.VolumeDb=tracks||gain<=.0001f?-80:Mathf.LinearToDb(gain*.65f);
        Pulse.VolumeDb=tracks||gain*Intensity<=.0001f?-80:Mathf.LinearToDb(gain*Intensity*.6f);
        float trim=trackIndex>=0&&trackIndex<soundtrack.Count?trackGainDb.GetValueOrDefault(System.IO.Path.GetFileName(soundtrack[trackIndex])):0;
        Track.VolumeDb=!tracks||gain<=.0001f?-80:Mathf.LinearToDb(gain*.7f)+trim;
    }

    // The caller retains streams until the audio mixer has drained its references.
    public IReadOnlyList<AudioStream> Stop()
    {
        var streams=new List<AudioStream>();
        foreach(var player in new[]{Bed,Pulse,Track})
        {
            if(player==null)continue;
            player.Stop();
            if(player.Stream!=null)streams.Add(player.Stream);
            player.Stream=null;
        }
        streams.AddRange(beds.Concat(pulses).Where(s=>s!=null).Cast<AudioStream>().Except(streams));
        Bed=null;Pulse=null;Track=null;
        return streams;
    }
}
