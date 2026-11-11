// VoiceSynthesis.cs — 合成无语义的无线电“语音”应答与战场播报音型，并允许用真人配音文件覆盖。
// 学习顺序：Scripts/Presentation/Audio/AudioFeedback.cs（SoundSynthesis、PlayCue）→ 当前文件 → Scripts/Presentation/Audio/Announcer.cs。
// 使用方式：SetupAudio 时为每个兵种族群、动作和变体生成 PCM；Assets/Audio/Voice/<cue>.wav|ogg 存在时优先加载该文件。
// 阅读入口：VoiceSynthesis.Pcm、VoiceSynthesis.Family、Main.LoadVoiceOverride。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;

namespace SignalFront;

// Classic RTS units answer every click in a voice of their own. The project ships no speech: system text-to-speech
// output is licensed for personal use only, so recorded or synthesized words are not an option here. Instead each
// unit family gets unintelligible radio chatter - a glottal buzz shaped by vowel formants into two to four
// syllables, band-limited like a field radio with squelch clicks - so a tank, a rifle squad and an aircraft are
// told apart by ear exactly as they would be by their lines. Everything is deterministic presentation PCM.
public static class VoiceSynthesis
{
    public const int Rate=22050;
    public static readonly string[] Families={"infantry","rocket","armor","siege","utility","air","naval","prism"};
    public static readonly string[] Actions={"select","move","attack","order","reject"};
    public const int Variants=3;
    // Announcer events: each is a chime and a short phrase in the announcer's voice, with an on-screen caption.
    public static readonly string[] Announcements={"unit_lost","structure_lost","construction_complete","structure_ready","unit_ready","promoted","base_attack","insufficient_funds","structure_sold","nuclear_launch","nuclear_detected",
        "building_captured","building_stolen","tech_captured","bridge_destroyed","radar_offline","objective_complete","new_objective"};

    public static string Family(Kind kind)=>kind switch
    {
        Kind.Infantry or Kind.Engineer=>"infantry",
        Kind.Rocket=>"rocket",
        Kind.Artillery or Kind.Atlas=>"siege",
        Kind.Harvester or Kind.Medic=>"utility",
        Kind.Tidebreaker or Kind.Corsair=>"naval",
        Kind.PrismTank=>"prism",
        _ when Content.Get(kind).Layer==CombatLayer.Air=>"air",
        _=>"armor",
    };

    // Voice character: fundamental pitch, formant scaling (throat size), syllable length, grit and radio band.
    private static (float Pitch,float Formant,float Syllable,float Grit,float Low,float High) Character(string family)=>family switch
    {
        "infantry"=>(150,1.00f,.075f,.10f,320,3100),
        "rocket"=>(175,1.06f,.07f,.14f,340,3300),
        "armor"=>(92,.84f,.095f,.22f,260,2500),
        "siege"=>(80,.80f,.11f,.18f,240,2300),
        "utility"=>(125,.95f,.085f,.06f,300,2800),
        "air"=>(165,1.10f,.065f,.08f,420,3600),
        "naval"=>(100,.88f,.10f,.15f,250,2600),
        "prism"=>(135,1.02f,.08f,.04f,380,3400),
        "eva"=>(185,1.12f,.105f,.02f,220,4200),
        _=>(130,1f,.08f,.1f,300,3000),
    };

    // First three formants of a handful of vowels (Hz, adult average).
    private static readonly (float F1,float F2,float F3)[] Vowels=
    {
        (730,1090,2440),(270,2290,3010),(530,1840,2480),(570,840,2410),(300,870,2240),(660,1720,2410),(490,1350,1690),
    };

    // Rhythm and intonation per action: syllable count, pitch contour start/end, energy.
    private static (int Syllables,float PitchStart,float PitchEnd,float Energy) Shape(string action)=>action switch
    {
        "select"=>(2,.95f,1.12f,.8f),
        "move"=>(3,1.05f,.98f,.85f),
        "attack"=>(3,1.12f,1.0f,1f),
        "order"=>(2,1.0f,1.0f,.8f),
        "reject"=>(2,1.05f,.82f,.7f),
        "announce"=>(4,1.0f,.9f,.85f),
        _=>(2,1f,1f,.8f),
    };

    public static byte[] Pcm(string family,string action,int variant)
    {
        var voice=Character(family);var shape=Shape(action);
        // Deterministic across runs: string hash codes are randomized in .NET, so the seed comes from characters.
        int seed=17;foreach(char c in family+action)seed=unchecked(seed*31+c);seed=unchecked(seed+variant*977);
        var random=new Random(seed&0x7fffffff);
        int syllables=shape.Syllables+(variant%2==1&&action!="reject"?1:0);
        float gap=.018f;
        float syllableLength=voice.Syllable*(action=="announce"?1.15f:1f);
        float duration=.03f+syllables*(syllableLength+gap)+.05f;
        int count=(int)(Rate*duration);
        var samples=new float[count];
        var vowelPlan=new int[syllables];for(int i=0;i<syllables;i++)vowelPlan[i]=random.Next(Vowels.Length);
        // Resonator state for three formant filters.
        var y1=new float[3];var y2=new float[3];
        float phase=0;
        for(int i=0;i<count;i++)
        {
            float t=(float)i/Rate,progress=t/duration;
            float local=t-.03f;int index=(int)MathF.Floor(local/(syllableLength+gap));
            float inSyllable=local-index*(syllableLength+gap);
            bool voiced=index>=0&&index<syllables&&inSyllable<syllableLength;
            // Syllable envelope: fast attack, short sustain, soft release.
            float env=voiced?MathF.Min(1,inSyllable/.012f)*MathF.Min(1,(syllableLength-inSyllable)/.02f):0;
            // Intonation: contour across the phrase plus a small per-syllable lilt and vibrato.
            float pitch=voice.Pitch*Mathf.Lerp(shape.PitchStart,shape.PitchEnd,progress)*(1+.04f*MathF.Sin(index*1.7f+variant))*(1+.012f*MathF.Sin(Mathf.Tau*5.5f*t));
            phase+=pitch/Rate;phase-=MathF.Floor(phase);
            // Glottal source: a softened sawtooth with breath noise, then grit from a little noise modulation.
            float source=(2*phase-1)-.35f*MathF.Sin(Mathf.Tau*phase);
            source+=((float)random.NextDouble()*2-1)*(.08f+voice.Grit*.5f);
            // Vowel formants glide from the previous syllable's vowel into this one's.
            var current=Vowels[vowelPlan[Math.Clamp(index,0,syllables-1)]];
            var previous=Vowels[vowelPlan[Math.Clamp(index-1,0,syllables-1)]];
            float glide=Mathf.Clamp(inSyllable/.03f,0,1);
            float output=0;
            for(int f=0;f<3;f++)
            {
                float target=(f==0?current.F1:f==1?current.F2:current.F3),from=(f==0?previous.F1:f==1?previous.F2:previous.F3);
                float frequency=Mathf.Lerp(from,target,glide)*voice.Formant;
                float bandwidth=f==0?90:f==1?120:170;
                float r=MathF.Exp(-MathF.PI*bandwidth/Rate),theta=Mathf.Tau*frequency/Rate;
                float a1=2*r*MathF.Cos(theta),a2=-r*r,gain=(1-r)*(f==0?1f:f==1?.7f:.4f);
                float y=gain*source+a1*y1[f]+a2*y2[f];
                y2[f]=y1[f];y1[f]=y;output+=y;
            }
            samples[i]=output*env*shape.Energy;
        }
        // Field radio: band-limit, soft saturation, faint hiss and a squelch click at both ends.
        Bandpass(samples,voice.Low,voice.High);
        float peak=1e-4f;foreach(var s in samples)peak=MathF.Max(peak,MathF.Abs(s));
        var bytes=new byte[count*2];
        for(int i=0;i<count;i++)
        {
            float t=(float)i/Rate;
            float s=samples[i]/peak;
            s=MathF.Tanh(s*(1.6f+voice.Grit*2))*.8f;
            s+=((float)random.NextDouble()*2-1)*.025f;
            if(t<.008f||t>duration-.012f&&t<duration-.004f)s+=((float)random.NextDouble()*2-1)*.35f;
            short sample=(short)(Math.Clamp(s,-1,1)*9000);
            bytes[i*2]=(byte)(sample&255);bytes[i*2+1]=(byte)((sample>>8)&255);
        }
        return bytes;
    }

    // Announcer: a two-note chime, then a phrase in the announcer voice. The chime rises for good news, falls for losses.
    public static byte[] Announcement(string key)
    {
        bool bad=key is "unit_lost" or "structure_lost" or "base_attack" or "insufficient_funds" or "nuclear_detected" or "building_stolen" or "bridge_destroyed" or "radar_offline";
        var chime=new List<float>();
        // An enemy launch gets a two-tone siren, three times, before the announcement.
        float[] notes=key=="nuclear_detected"?new[]{740f,523f,740f,523f,740f,523f}:bad?new[]{660f,494f}:new[]{587f,880f};
        foreach(float note in notes)
        {
            int length=(int)(Rate*.09f);
            for(int i=0;i<length;i++)
            {
                float t=(float)i/Rate;
                float s=(MathF.Sin(Mathf.Tau*note*t)+.3f*MathF.Sin(Mathf.Tau*note*2*t))*MathF.Min(1,t/.004f)*MathF.Pow(1-(float)i/length,1.5f);
                chime.Add(s*.55f);
            }
        }
        int seed=0;foreach(char c in key)seed=unchecked(seed*31+c);
        var phrase=Pcm("eva","announce",(seed&0x7fffffff)%Variants);
        var bytes=new byte[chime.Count*2+phrase.Length];
        for(int i=0;i<chime.Count;i++){short sample=(short)(chime[i]*9000);bytes[i*2]=(byte)(sample&255);bytes[i*2+1]=(byte)((sample>>8)&255);}
        Array.Copy(phrase,0,bytes,chime.Count*2,phrase.Length);
        return bytes;
    }

    // The warhead's own sounds, built like the rest of the mix from deterministic synthesis.
    // nuke_launch: an ignition crack, then a roar that climbs as the missile leaves the silo (3 s).
    // nuke_blast: a sharp pressure crack, a sub-bass thud that sags in pitch, and a long rolling rumble (6 s).
    public static byte[] Nuclear(string cue)
    {
        bool blast=cue=="nuke_blast";
        float duration=blast?6f:3f;
        int count=(int)(Rate*duration);var samples=new float[count];var random=new Random(blast?7171:9191);
        float lowState=0,rumbleState=0,phase=0;
        for(int i=0;i<count;i++)
        {
            float t=(float)i/Rate;
            float noise=(float)random.NextDouble()*2-1;
            float s;
            if(blast)
            {
                float crack=t<.06f?noise*(1-t/.06f):0;
                float pitch=48*MathF.Exp(-t*.9f)+22;phase+=pitch/Rate;
                float thud=MathF.Sin(Mathf.Tau*phase)*MathF.Exp(-t*.85f)*1.1f;
                rumbleState+=.018f*(noise-rumbleState);
                float roll=.65f+.35f*MathF.Sin(t*5.3f)*MathF.Sin(t*2.1f+1);
                float rumble=rumbleState*9*MathF.Exp(-t*.55f)*roll*MathF.Min(1,t/.05f);
                s=crack*.9f+thud+rumble;
            }
            else
            {
                float crack=t<.04f?noise*(1-t/.04f):0;
                float cutoff=.02f+.06f*MathF.Min(1,t/2.2f);
                lowState+=cutoff*(noise-lowState);
                float roar=lowState*6*MathF.Min(1,t/.15f)*MathF.Pow(1-t/duration,1.2f);
                phase+=(55+40*t)/Rate;
                s=crack*.8f+roar+MathF.Sin(Mathf.Tau*phase)*.25f*MathF.Pow(1-t/duration,2);
            }
            samples[i]=s;
        }
        float peak=1e-4f;foreach(var v in samples)peak=MathF.Max(peak,MathF.Abs(v));
        var bytes=new byte[count*2];
        for(int i=0;i<count;i++)
        {
            short sample=(short)(MathF.Tanh(samples[i]/peak*1.4f)*.95f*30000);
            bytes[i*2]=(byte)(sample&255);bytes[i*2+1]=(byte)((sample>>8)&255);
        }
        return bytes;
    }

    // Two cascaded one-pole filters per edge: a gentle band-pass that reads as a radio handset.
    private static void Bandpass(float[] samples,float low,float high)
    {
        float hp=MathF.Exp(-Mathf.Tau*low/Rate),lp=1-MathF.Exp(-Mathf.Tau*high/Rate);
        for(int pass=0;pass<2;pass++)
        {
            float previousIn=0,previousOut=0,lowState=0;
            for(int i=0;i<samples.Length;i++)
            {
                float x=samples[i];
                float h=hp*(previousOut+x-previousIn);previousIn=x;previousOut=h;
                lowState+=lp*(h-lowState);
                samples[i]=lowState;
            }
        }
    }
}

public partial class Main
{
    private const string VoiceOverrideDirectory="res://Assets/Audio/Voice/";
    // A recorded line replaces the synthesized one when a file with the cue's name is present, so real voice
    // work can be added without code changes: ack_armor_move_0.wav, eva_unit_lost.ogg and so on.
    private const string SoundOverrideDirectory="res://Assets/Audio/Sfx/";
    /// <summary>A recorded effect for this cue, when one ships under Assets/Audio/Sfx/; null keeps the synthesized
    /// sound. Command-line audits that assert on the synthesized PCM pass --synthesized-audio to ignore the files.</summary>
    private AudioStream? LoadSoundOverride(string cue)
    {
        if(Array.IndexOf(OS.GetCmdlineUserArgs(),"--synthesized-audio")>=0)return null;
        foreach(var extension in new[]{".ogg",".wav",".mp3"})
        {
            string path=SoundOverrideDirectory+cue+extension;
            if(ResourceLoader.Exists(path))return GD.Load<AudioStream>(path);
        }
        return null;
    }
    private AudioStream? LoadVoiceOverride(string cue)
    {
        foreach(var extension in new[]{".ogg",".wav",".mp3"})
        {
            string path=VoiceOverrideDirectory+cue+extension;
            if(ResourceLoader.Exists(path))return GD.Load<AudioStream>(path);
        }
        return null;
    }
}
