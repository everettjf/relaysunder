// BackgroundMusic.cs — 在主场景中初始化并更新背景音乐。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：UpdateMusic。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：在主场景中初始化并更新背景音乐；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly BattleMusic music=new();
    private const float DefaultMusicVolume=.18f,LegacyDefaultMusicVolume=.3f;
    private float musicVolume=DefaultMusicVolume;
    private void SetupMusic()=>music.Setup(this);
    private void UpdateMusic(double delta)=>music.Update(sim,delta,Time.GetTicksMsec()/1000.0,
        running,sim.Finished,BattleSuspended,sim.Shots.Any(s=>!s.Heal&&ViewerVisible(s.To)),
        mutedAudio,musicVolume,voices.Any(v=>v.Playing&&voicePriorities.GetValueOrDefault(v)>=2));
}
