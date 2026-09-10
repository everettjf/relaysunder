using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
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
        quittingApplication=true;SetProcess(false);SetProcessInput(false);SetProcessUnhandledInput(false);
        var streams=StopAudioPlayback();
        try
        {
            // Stop() queues mixer retirement. Keep the scene tree updating until
            // AudioServer releases the playback references, rather than assuming
            // a fixed delay covers every driver and startup/shutdown timing.
            ulong deadline=Time.GetTicksMsec()+2000;
            while(streams.Any(stream=>stream.GetReferenceCount()>1)&&Time.GetTicksMsec()<deadline)
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            int retained=streams.Count(stream=>stream.GetReferenceCount()>1);
            if(retained>0){GD.PrintErr($"Audio shutdown retained {retained} streams after mixer drain");code=1;}
        }
        catch(Exception error){GD.PrintErr("Audio shutdown: "+error.Message);code=1;}
        finally{foreach(var stream in streams)stream.Dispose();}
        GetTree().Quit(code);
    }
}
