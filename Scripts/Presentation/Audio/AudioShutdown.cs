// AudioShutdown.cs — 停止音频并等待混音器释放引用，协调安全退出。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：StopAudioPlayback、QuitWithAudio。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：停止音频并等待混音器释放引用，协调安全退出；与同名 partial 类型共享状态。
public partial class Main
{
    private bool quittingApplication;
    private List<AudioStream> StopAudioPlayback()
    {
        var streams=new List<AudioStream>(cues.Values);
        foreach(var player in voices){player.Stop();player.Stream=null;}
        streams.AddRange(music.Stop());
        cues.Clear();return streams;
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
