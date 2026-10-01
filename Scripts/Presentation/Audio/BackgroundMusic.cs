// BackgroundMusic.cs — 在主场景中初始化并更新背景音乐。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：UpdateMusic。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：在主场景中初始化并更新背景音乐；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly BattleMusic music=new();
    private const float DefaultMusicVolume=.18f,LegacyDefaultMusicVolume=.3f;
    private float musicVolume=DefaultMusicVolume;
    private string musicMode=BattleMusic.RotateMode;
    private OptionButton? musicModeChoice;
    private void SetupMusic(){music.Setup(this);music.SetMode(musicMode);}
    // Jukebox choices: rotate the themes, one theme, or the soundtrack files when any ship in Assets/Audio/Music.
    private string[] MusicModes()=>new[]{BattleMusic.RotateMode}.Concat(Enumerable.Range(0,MusicSynthesis.Themes.Length).Select(i=>BattleMusic.ThemePrefix+i))
        .Concat(music.SoundtrackTitles.Count>0?new[]{BattleMusic.SoundtrackMode}:Array.Empty<string>()).ToArray();
    private string MusicModeLabel(string mode)=>mode==BattleMusic.RotateMode?Loc.T("Music: rotate themes"):mode==BattleMusic.SoundtrackMode?Loc.F("Music: soundtrack ({0} tracks)",music.SoundtrackTitles.Count):
        Loc.F("Music: {0}",MusicSynthesis.Themes[int.Parse(mode[BattleMusic.ThemePrefix.Length..])].Name);
    private void BuildMusicChoice(Control box,Vector2 position,Vector2 size)
    {
        musicModeChoice=new OptionButton{Position=position,Size=size,FocusMode=Control.FocusModeEnum.All};box.AddChild(musicModeChoice);
        var modes=MusicModes();
        foreach(var mode in modes)musicModeChoice.AddItem(MusicModeLabel(mode));
        musicModeChoice.Select(Math.Max(0,Array.IndexOf(modes,music.Mode)));
        musicModeChoice.ItemSelected+=i=>{musicMode=modes[i];music.SetMode(musicMode);UpdateMusicChoiceTooltip();};
        UpdateMusicChoiceTooltip();
    }
    private void UpdateMusicChoiceTooltip(){if(musicModeChoice!=null)musicModeChoice.TooltipText=Loc.F("Now playing: {0}",music.NowPlaying);}
    private void NextMusicTrack(){music.NextTrack();musicMode=music.Mode;if(musicModeChoice!=null)musicModeChoice.Select(Math.Max(0,Array.IndexOf(MusicModes(),music.Mode)));UpdateMusicChoiceTooltip();}
    private void UpdateMusic(double delta)=>music.Update(sim,delta,Time.GetTicksMsec()/1000.0,
        running,sim.Finished,BattleSuspended,sim.Shots.Any(s=>!s.Heal&&ViewerVisible(s.To)),
        mutedAudio,musicVolume,voices.Any(v=>v.Playing&&voicePriorities.GetValueOrDefault(v)>=2));
}
