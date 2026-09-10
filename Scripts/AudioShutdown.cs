using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace SignalFront;
public partial class Main
{
    private bool quittingApplication;
    private List<AudioStream> StopAudioPlayback()
    {
        var streams=new List<AudioStream>(cues.Values);
        foreach(var player in voices){player.Stop();player.Stream=null;}
        foreach(var player in new[]{musicBed,musicPulse})
        {
            if(player==null)continue;
            player.Stop();if(player.Stream!=null)streams.Add(player.Stream);player.Stream=null;
        }
        musicBed=null;musicPulse=null;cues.Clear();return streams;
    }
    private async void QuitWithAudio(int code=0)
    {
        if(quittingApplication)return;
        quittingApplication=true;SetProcess(false);
        var streams=StopAudioPlayback();
        try
        {
            // AudioServer retires stopped playbacks on its mixing thread. Let that
            // handoff finish before unloading managed wrappers and the scene tree.
            await ToSignal(GetTree().CreateTimer(.15),SceneTreeTimer.SignalName.Timeout);
        }
        catch(Exception error){GD.PrintErr("Audio shutdown: "+error.Message);code=1;}
        finally{foreach(var stream in streams)stream.Dispose();}
        GetTree().Quit(code);
    }
}
