// MusicSynthesis.cs — 合成循环环境音乐的采样数据。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Render。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
namespace SignalFront;

// Original looping ambience: a low industrial drone, not a melody and not a rhythm. A detuned root
// stack, a fifth and an octave beat slowly against each other, with a quiet low rumble underneath;
// the combat layer adds a lower, tenser drone with a slow tremolo. Every frequency is snapped to an
// exact multiple of the loop rate, so the loop is phase continuous and the seam is inaudible.
// Rendered once to PCM at startup; nothing is synthesized per frame.
internal static class MusicSynthesis
{
    internal const int Rate=22050;
    internal const int Frames=529200; // 24 s at 22.05 kHz.
    private static double LoopSeconds=>(double)Frames/Rate;
    private static double Snap(double frequency)=>Math.Max(1,Math.Round(frequency*LoopSeconds))/LoopSeconds;

    internal static byte[] Render(bool combat)
    {
        var left=new float[Frames];var right=new float[Frames];
        (double Frequency,float Gain,float Pan)[] voices=combat
            ?new[]{(41.0,.34f,0f),(55.0,.30f,0f),(58.3,.22f,0f),(82.4,.16f,-.35f),(87.3,.14f,.35f),(110.0,.08f,.2f),(123.5,.06f,-.2f)}
            :new[]{(36.7,.34f,0f),(55.0,.26f,0f),(82.4,.18f,-.3f),(110.0,.10f,.3f),(164.8,.05f,0f)};
        double swell=Snap(combat?.11:.07),tremolo=Snap(.55);
        foreach(var voice in voices)
        {
            double frequency=Snap(voice.Frequency),phase=0;
            for(int i=0;i<Frames;i++)
            {
                double time=(double)i/Rate;
                phase+=2*Math.PI*frequency/Rate;
                double breathing=.78+.22*Math.Sin(2*Math.PI*swell*time);
                double pulse=combat?1+.28*Math.Sin(2*Math.PI*tremolo*time):1;
                float value=(float)(Math.Sin(phase)*breathing*pulse)*voice.Gain;
                left[i]+=value*MathF.Sqrt((1-voice.Pan)*.5f);
                right[i]+=value*MathF.Sqrt((1+voice.Pan)*.5f);
            }
        }
        // Low rumble built from bin-snapped tones with fixed phases, so it loops without a seam and
        // reads as machinery rather than as hiss.
        for(int n=0;n<6;n++)
        {
            double frequency=Snap(18+n*11+(combat?3:0)),phase=(n*1.7+.3)%(2*Math.PI);
            float gain=(combat?.05f:.032f)/(1+n*.35f);
            for(int i=0;i<Frames;i++)
            {
                phase+=2*Math.PI*frequency/Rate;
                float value=(float)Math.Sin(phase)*gain;
                left[i]+=value;right[i]+=value*(n%2==0?1f:.92f);
            }
        }
        float peak=0;
        for(int i=0;i<Frames;i++)peak=Math.Max(peak,Math.Max(Math.Abs(left[i]),Math.Abs(right[i])));
        float normalization=peak>.65f?.65f/peak:1;
        var pcm=new byte[Frames*4];
        for(int i=0;i<Frames;i++)
        {
            short l=(short)(left[i]*normalization*32767),r=(short)(right[i]*normalization*32767);
            pcm[i*4]=(byte)l;pcm[i*4+1]=(byte)(l>>8);pcm[i*4+2]=(byte)r;pcm[i*4+3]=(byte)(r>>8);
        }
        return pcm;
    }
}
