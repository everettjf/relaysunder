// VoiceSynthesisTests.cs — 检查合成语音应答与播报：非静音、不削顶、可复现、各兵种族群可区分。
// 学习顺序：Scripts/Presentation/Audio/VoiceSynthesis.cs → 当前测试。
// 使用方式：自检入口运行；只计算 PCM，不播放音频。
using System;
using System.Linq;
namespace SignalFront;
internal static class VoiceSynthesisTests
{
    private static (double Rms,int Peak) Level(byte[] pcm)
    {
        double sum=0;int peak=0;int count=pcm.Length/2;
        for(int i=0;i<count;i++){short s=(short)(pcm[i*2]|(pcm[i*2+1]<<8));sum+=(double)s*s;peak=Math.Max(peak,Math.Abs((int)s));}
        return (Math.Sqrt(sum/Math.Max(1,count)),peak);
    }
    internal static void Run(Action<bool,string> check)
    {
        bool audible=true,bounded=true,stable=true;
        foreach(var family in VoiceSynthesis.Families)
            foreach(var action in VoiceSynthesis.Actions)
                for(int variant=0;variant<VoiceSynthesis.Variants;variant++)
                {
                    var pcm=VoiceSynthesis.Pcm(family,action,variant);var (rms,peak)=Level(pcm);
                    audible&=rms>600&&pcm.Length>VoiceSynthesis.Rate/10;bounded&=peak<32000;
                    stable&=pcm.SequenceEqual(VoiceSynthesis.Pcm(family,action,variant));
                }
        check(audible,"voices: every unit acknowledgement is audible and at least a tenth of a second long");
        check(bounded,"voices: no acknowledgement clips");
        check(stable,"voices: acknowledgements are identical every time they are generated");
        var armor=VoiceSynthesis.Pcm("armor","move",0);var infantry=VoiceSynthesis.Pcm("infantry","move",0);var air=VoiceSynthesis.Pcm("air","move",0);
        check(!armor.SequenceEqual(infantry)&&!infantry.SequenceEqual(air)&&armor.Length!=air.Length,"voices: armor, infantry and aircraft answer in different voices");
        check(VoiceSynthesis.Announcements.All(key=>Level(VoiceSynthesis.Announcement(key)).Rms>600),"voices: every announcer event has an audible cue");
        check(!VoiceSynthesis.Announcement("unit_lost").SequenceEqual(VoiceSynthesis.Announcement("unit_ready")),"voices: losses and good news sound different");
    }
}
