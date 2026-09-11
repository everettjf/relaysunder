using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private AudioStreamPlayer? musicBed,musicPulse;
    // The ambience is a low drone, so it sits well below the effects bed. 0.3 was the shipped
    // default before; a saved value equal to that old default is migrated rather than kept, so
    // players who never touched the slider get the quieter mix.
    private const float DefaultMusicVolume=.18f,LegacyDefaultMusicVolume=.3f;
    private float musicVolume=DefaultMusicVolume,musicIntensity;
    private double musicThreatUntil;
    private Simulation? musicWorld;
    private void SetupMusic()
    {
        // Simulation-only commands exit before audio setup. Native/headless UI
        // lifecycle tests exercise the same real stream setup as ordinary play.
        AudioStreamPlayer Layer(bool combat)
        {
            var stream=new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,Stereo=true,
                MixRate=MusicSynthesis.Rate,Data=MusicSynthesis.Render(combat),
                LoopMode=AudioStreamWav.LoopModeEnum.Forward,LoopBegin=0,LoopEnd=MusicSynthesis.Frames};
            var player=new AudioStreamPlayer{Stream=stream,VolumeDb=-80};AddChild(player);player.Play();return player;
        }
        musicBed=Layer(false);musicPulse=Layer(true);
    }
    private void UpdateMusic(double delta)
    {
        if(musicBed==null||musicPulse==null)return;
        double now=Time.GetTicksMsec()/1000.0;
        if(musicWorld!=sim){musicWorld=sim;musicThreatUntil=0;musicIntensity=0;}
        if(running&&!sim.Finished&&!BattleSuspended&&sim.Shots.Any(s=>!s.Heal&&sim.IsVisible(0,s.To)))musicThreatUntil=now+8;
        float target=running&&!sim.Finished&&!BattleSuspended&&now<musicThreatUntil?1:0;
        musicIntensity=Mathf.Lerp(musicIntensity,target,1-MathF.Exp(-(float)Math.Min(delta,.25)*.7f));
        float gain=mutedAudio?0:musicVolume*(BattleSuspended?.35f:1)*(running&&sim.Finished?.3f:1);
        // Music ducks below important cues without occupying their voice pool.
        if(voices.Any(v=>v.Playing&&voicePriorities.GetValueOrDefault(v)>=2))gain*=.3f;
        musicBed.VolumeDb=gain<=.0001f?-80:Mathf.LinearToDb(gain*.65f);
        musicPulse.VolumeDb=gain*musicIntensity<=.0001f?-80:Mathf.LinearToDb(gain*musicIntensity*.6f);
    }
}
