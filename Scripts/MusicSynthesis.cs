using System;
namespace SignalFront;

// Original looping score: four slow chords with a separate rhythmic combat layer.
// Everything is rendered once to PCM; combat never synthesizes audio on a frame.
internal static class MusicSynthesis
{
    internal const int Rate=22050;
    internal const double Beat=2.0/3;
    internal const int Frames=940800; // 64 beats / 90 BPM, exact at 22.05 kHz.
    internal static byte[] Render(bool combat)
    {
        var left=new float[Frames];var right=new float[Frames];
        void Note(double at,double duration,double frequency,float gain,float pan,bool pluck=false)
        {
            int count=(int)(duration*Rate),start=(int)(at*Rate);
            double phase=0;
            for(int i=0;i<count;i++)
            {
                double t=(double)i/Rate,p=(double)i/count;
                double envelope=pluck?Math.Min(1,t/.012)*Math.Exp(-p*6)*Math.Min(1,(1-p)*30):Math.Pow(Math.Sin(Math.PI*p),2);
                phase+=2*Math.PI*frequency/Rate;
                float value=(float)((Math.Sin(phase)+.18*Math.Sin(phase*2)+.06*Math.Sin(phase*3))*envelope)*gain;
                int frame=(start+i)%Frames;
                left[frame]+=value*MathF.Sqrt((1-pan)*.5f);right[frame]+=value*MathF.Sqrt((1+pan)*.5f);
            }
        }
        double Hz(int midi)=>440*Math.Pow(2,(midi-69)/12.0);
        int[] roots={38,34,41,36};
        for(int section=0;section<4;section++)
        {
            int root=roots[section];double start=section*16*Beat;
            if(!combat)
            {
                int third=section==0?3:4;
                foreach(int interval in new[]{0,12,12+third,19})
                    Note(start,18*Beat,Hz(root+interval),interval==0?.13f:.065f,interval==0?0:(interval%3-1)*.55f);
                for(int n=0;n<4;n++)
                    Note(start+(n*4+1)*Beat,3.5*Beat,Hz(root+new[]{24,31,24+third,26}[n]),.024f,n%2==0?-.65f:.65f,true);
            }
            else
            {
                for(int n=0;n<16;n++)
                {
                    Note(start+n*Beat,.8*Beat,Hz(root),.14f,0,true);
                    if(n%2==0)Note(start+(n+.5)*Beat,.65*Beat,Hz(root+new[]{24,31,36,31}[n/2%4]),.04f,n%4==0?-.45f:.45f,true);
                }
            }
        }
        if(combat)
        {
            var noise=new Random(7041);
            for(int beat=0;beat<64;beat++)
            {
                int start=(int)(beat*Beat*Rate);
                for(int i=0;i<(int)(.22*Rate);i++)
                {
                    double t=(double)i/Rate;
                    float kick=(float)(Math.Sin(2*Math.PI*(48*t+5*(1-Math.Exp(-t*24))))*Math.Exp(-t*24))*.15f;
                    if(beat%4 is 1 or 3)kick+=(float)((noise.NextDouble()*2-1)*Math.Exp(-t*38))*.07f;
                    left[(start+i)%Frames]+=kick;right[(start+i)%Frames]+=kick;
                }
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
