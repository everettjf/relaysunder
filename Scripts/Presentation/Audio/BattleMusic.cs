using Godot;
using System;
using System.Collections.Generic;

namespace SignalFront;

internal sealed class BattleMusic
{
    public AudioStreamPlayer? Bed { get; private set; }
    public AudioStreamPlayer? Pulse { get; private set; }
    public float Intensity { get; private set; }
    private object? world;
    private double threatUntil;

    public void Setup(Node parent)
    {
        AudioStreamPlayer Layer(bool combat)
        {
            var stream=new AudioStreamWav { Format=AudioStreamWav.FormatEnum.Format16Bits,Stereo=true,
                MixRate=MusicSynthesis.Rate,Data=MusicSynthesis.Render(combat),
                LoopMode=AudioStreamWav.LoopModeEnum.Forward,LoopBegin=0,LoopEnd=MusicSynthesis.Frames };
            var player=new AudioStreamPlayer { Stream=stream,VolumeDb=-80 };
            parent.AddChild(player);
            player.Play();
            return player;
        }
        Bed=Layer(false);
        Pulse=Layer(true);
    }

    public void Update(object currentWorld,double delta,double now,bool running,bool finished,
        bool suspended,bool visibleCombat,bool muted,float volume,bool importantCue)
    {
        if(Bed==null||Pulse==null)return;
        if(world!=currentWorld){world=currentWorld;threatUntil=0;Intensity=0;}
        bool active=running&&!finished&&!suspended;
        if(active&&visibleCombat)threatUntil=now+8;
        float target=active&&now<threatUntil?1:0;
        Intensity=Mathf.Lerp(Intensity,target,1-MathF.Exp(-(float)Math.Min(delta,.25)*.7f));
        float gain=muted?0:volume*(suspended?.35f:1)*(running&&finished?.3f:1);
        if(importantCue)gain*=.3f;
        Bed.VolumeDb=gain<=.0001f?-80:Mathf.LinearToDb(gain*.65f);
        Pulse.VolumeDb=gain*Intensity<=.0001f?-80:Mathf.LinearToDb(gain*Intensity*.6f);
    }

    // The caller retains streams until the audio mixer has drained its references.
    public IReadOnlyList<AudioStream> Stop()
    {
        var streams=new List<AudioStream>();
        foreach(var player in new[]{Bed,Pulse})
        {
            if(player==null)continue;
            player.Stop();
            if(player.Stream!=null)streams.Add(player.Stream);
            player.Stream=null;
        }
        Bed=null;Pulse=null;
        return streams;
    }
}
