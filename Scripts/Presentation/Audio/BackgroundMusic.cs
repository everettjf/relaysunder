using Godot;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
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
