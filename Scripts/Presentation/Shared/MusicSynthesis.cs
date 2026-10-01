// MusicSynthesis.cs — 合成三首原创循环主题，每首的建设层与交战层共用节拍。
// 学习顺序：Scripts/Main.cs → Presentation/Audio/BattleMusic.cs → 当前文件。
// 使用方式：仅在音频初始化时生成 PCM；乐谱、噪声种子和音色独立于模拟状态。
// 阅读入口：Render、Tone、Percussion。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
namespace SignalFront;

// Original 16-bar scores at 96 BPM, in three themes that share one form. Construction carries a four-chord harmonic
// bed and a sparse recurring motif; the synchronized combat stem adds bass,
// percussion, answering stabs and phrase-ending fills. No recordings or borrowed
// themes. Notes crossing the loop end wrap their tails into its beginning, so
// the exported PCM represents the steady repeating score, not a faded excerpt.
internal static class MusicSynthesis
{
    internal const int Rate=22050;
    internal const int Frames=882000; // 16 bars * 4 beats * 60/96 = 40 seconds.
    private const double BeatSeconds=60.0/96;
    private enum Timbre { Pad, Bell, Bass, Stab }

    /// <summary>One original theme: four chord roots (MIDI), which of them are minor, the noise seed and the combat bass line.
    /// Theme 0 is the score the game has always had and renders bit for bit as before.</summary>
    internal sealed record Theme(string Name,int[] Roots,bool[] Minor,int Seed,int[] BassPattern);
    internal static readonly Theme[] Themes=
    {
        new("Signal Front",new[]{50,46,53,48},new[]{true,false,false,false},9701,new[]{0,0,7,0,12,7,0,7}), // Dm Bb F C
        new("Iron Tide",new[]{52,48,55,50},new[]{true,false,false,false},9711,new[]{0,7,0,10,12,7,10,7}),   // Em C G D
        new("Red Mesa",new[]{45,53,48,55},new[]{true,false,false,false},9721,new[]{0,0,12,0,7,0,10,7}),     // Am F C G
    };

    internal static byte[] Render(bool combat,int themeIndex=0)
    {
        var theme=Themes[Math.Clamp(themeIndex,0,Themes.Length-1)];
        var left=new float[Frames];var right=new float[Frames];
        var random=new Random(theme.Seed+(combat?2:0));
        int[] roots=theme.Roots;
        for(int bar=0;bar<16;bar++)
        {
            int chord=bar/2%4,root=roots[chord],third=theme.Minor[chord]?3:4;
            double start=bar*4;
            float section=bar<4?.78f:bar<12?1f:.9f;
            if(!combat)
            {
                foreach(var (interval,pan) in new[]{(0,-.45f),(third,.35f),(7,-.15f),(14,.55f)})
                    Tone(left,right,root+interval,start,4.5,.047f*section,pan,Timbre.Pad);
                Tone(left,right,root-12,start,2.8,.10f,0,Timbre.Bass);
                // A rising answer in the second half of each phrase gives the
                // repeated harmony a destination without filling every beat.
                int answer=bar%4<2?7:12+third;
                Tone(left,right,root+12,start+.5,1.35,.07f,-.3f,Timbre.Bell);
                Tone(left,right,root+answer,start+2.25,1.6,.06f,.3f,Timbre.Bell);
                if(bar>=8&&bar%2==1)
                    Tone(left,right,root+19,start+3.25,.7,.035f,-.1f,Timbre.Bell);
                if(bar>=4)
                    Percussion(left,right,random,start+2,0,.027f,0);
            }
            else
            {
                int[] bassPattern=theme.BassPattern;
                for(int step=0;step<8;step++)
                {
                    Tone(left,right,root-12+bassPattern[(step+(bar%4==3?2:0))%8],start+step*.5,
                        .4,.115f*section,0,Timbre.Bass);
                    if(bar>=2||step%2==0)
                        Percussion(left,right,random,start+step*.5,2,(step%2==0?.033f:.021f)*section,step%2==0?-.35f:.35f);
                }
                foreach(double beat in new[]{0.0,1.5,2.5})Percussion(left,right,random,start+beat,0,.19f*section,0);
                foreach(double beat in new[]{1.0,3.0})Percussion(left,right,random,start+beat,1,.095f*section,.12f);
                foreach(int interval in new[]{0,third,7})
                {
                    Tone(left,right,root+12+interval,start+.75,.28,.033f*section,-.25f,Timbre.Stab);
                    if(bar>=4)Tone(left,right,root+interval,start+2.75,.36,.037f*section,.25f,Timbre.Stab);
                }
                if(bar%4==3)
                    for(int fill=0;fill<3;fill++)
                        Percussion(left,right,random,start+3.25+fill*.25,1,.037f,fill*.35f-.35f);
            }
        }
        float peak=0;
        for(int i=0;i<Frames;i++)peak=Math.Max(peak,Math.Max(Math.Abs(left[i]),Math.Abs(right[i])));
        // Give both arrangements the same export peak; their maximum playback
        // gains (.65/.6) leave at least 6 dB of music-only headroom when layered.
        // Effects and perceived loudness still require a separate listening mix.
        float normalization=peak>0?.4f/peak:1;
        var pcm=new byte[Frames*4];
        for(int i=0;i<Frames;i++)
        {
            short l=(short)(left[i]*normalization*32767),r=(short)(right[i]*normalization*32767);
            pcm[i*4]=(byte)l;pcm[i*4+1]=(byte)(l>>8);pcm[i*4+2]=(byte)r;pcm[i*4+3]=(byte)(r>>8);
        }
        return pcm;
    }

    // Beat coordinates refer to the authored loop, never simulation time. Each
    // note has finite attack/release and wraps sample indices across the seam.
    private static void Tone(float[] left,float[] right,int note,double beat,double length,float gain,float pan,Timbre timbre)
    {
        double frequency=440*Math.Pow(2,(note-69)/12.0),duration=length*BeatSeconds;
        double attack=timbre==Timbre.Pad?.3:.008,release=timbre==Timbre.Pad?.65:.07;
        int start=(int)Math.Round(beat*BeatSeconds*Rate),count=(int)Math.Round(duration*Rate);
        float l=MathF.Sqrt((1-pan)*.5f)*gain,r=MathF.Sqrt((1+pan)*.5f)*gain;
        for(int i=0;i<count;i++)
        {
            double t=(double)i/Rate,phase=2*Math.PI*frequency*t;
            double envelope=Math.Min(1,t/attack)*Math.Min(1,(duration-t)/release);
            double wave=timbre switch
            {
                Timbre.Pad=>.65*Math.Sin(phase)+.2*Math.Sin(phase*1.002)+.12*Math.Sin(phase*2),
                Timbre.Bell=>(.72*Math.Sin(phase)+.2*Math.Sin(phase*2)+.08*Math.Sin(phase*3))*Math.Exp(-2.8*t/duration),
                Timbre.Bass=>(.82*Math.Sin(phase)+.18*Math.Sin(phase*2))*Math.Exp(-1.8*t/duration),
                _=>(.6*Math.Sin(phase)+.25*Math.Sin(phase*2)+.15*Math.Sin(phase*3))*Math.Exp(-3*t/duration)
            };
            int index=(start+i)%Frames;float sample=(float)(wave*envelope);
            left[index]+=sample*l;right[index]+=sample*r;
        }
    }

    // Original synthesized kick/snare/hat. Deterministic noise belongs only to
    // audio generation; percussion tails also wrap and end at zero amplitude.
    private static void Percussion(float[] left,float[] right,Random random,double beat,int instrument,float gain,float pan)
    {
        double duration=instrument==0?.24:instrument==1?.16:.065;
        int start=(int)Math.Round(beat*BeatSeconds*Rate),count=(int)(duration*Rate);
        double previousNoise=0;
        float l=MathF.Sqrt((1-pan)*.5f)*gain,r=MathF.Sqrt((1+pan)*.5f)*gain;
        for(int i=0;i<count;i++)
        {
            double t=(double)i/Rate,noise=random.NextDouble()*2-1;
            double envelope=Math.Min(1,t/.002)*Math.Pow(1-t/duration,3);
            double wave=instrument switch
            {
                0=>Math.Sin(2*Math.PI*(46*t+7*(1-Math.Exp(-t*22)))),
                1=>noise*.68+Math.Sin(2*Math.PI*175*t)*.32,
                _=>(noise-previousNoise)*.5
            };
            previousNoise=noise;
            int index=(start+i)%Frames;float sample=(float)(wave*envelope);
            left[index]+=sample*l;right[index]+=sample*r;
        }
    }
}
