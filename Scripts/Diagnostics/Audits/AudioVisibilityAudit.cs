// AudioVisibilityAudit.cs — 检查炮击预警音是否遵守观看者可见性。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditShellWarningVisibility、AuditViewerAudio。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：检查炮击预警音是否遵守观看者可见性；与同名 partial 类型共享状态。
public partial class Main
{
    // Uses near-silent real playback channels to verify dispatch, not just that
    // events entered a deduplication set. Listening/mix quality is a separate gate.
    private void AuditViewerAudio()
    {
        var oldWorld=sim;int oldViewer=spectatorOwner;
        bool oldRunning=running,oldPaused=paused,oldMuted=mutedAudio;
        float oldVolume=effectsVolume;
        try
        {
            sim=new Simulation(participants:MatchParticipants.FreeForAll(6,false)){ComputerEnabled=false,Time=10};
            running=true;paused=false;mutedAudio=false;effectsVolume=.001f;
            var from=new Vector2(10,10);var to=new Vector2(12,10);
            void Start(int owner)
            {
                spectatorOwner=owner;sim.Shots.Clear();sim.Shells.Clear();sim.Destructions.Clear();ResetBattleAudio();
                for(int seat=0;seat<6;seat++)
                {sim.Visible[seat,10,10]=true;sim.Visible[seat,12,10]=true;}
                UpdateAudio();
            }
            bool Playing(string cue)=>voices.Any(voice=>voice.Playing&&MatchesCue(voice.Stream,cue));
            for(int owner=0;owner<6;owner++)
            {
                Start(owner);
                sim.Destructions.Add(new(1000+owner,from,Kind.Tank,false,sim.Time,1<<owner));UpdateAudio();
                if(!Playing("explosion"))throw new Exception("Witnessed destruction silent for seat "+owner);
                foreach(var voice in voices)voice.Stop();UpdateAudio();
                if(voices.Any(voice=>voice.Playing))throw new Exception("Destruction audio repeated");
                Start(owner);
                sim.Destructions.Add(new(2000+owner,from,Kind.Tank,false,sim.Time,1<<((owner+1)%6)));UpdateAudio();
                if(Playing("explosion"))throw new Exception("Other seat's destruction witness leaked");
                Start(owner);sim.Visible[owner,10,10]=false;
                sim.Destructions.Add(new(3000+owner,from,Kind.Tank,false,sim.Time,1<<owner));UpdateAudio();
                if(Playing("explosion"))throw new Exception("Destruction audio leaked through current fog");
                sim.Shots.Add(new(from,to,false,sim.Time,SourceKind:Kind.Tank));UpdateAudio();
                if(Playing("cannon"))throw new Exception("Hidden firing origin produced a direct-fire cue");
                Start(owner);sim.Shots.Add(new(from,to,false,sim.Time,SourceKind:Kind.Tank));UpdateAudio();
                if(!Playing("cannon"))throw new Exception("Visible direct fire was silent");
                spectatorOwner=(owner+1)%6;UpdateAudio();
                if(voices.Any(voice=>voice.Playing))throw new Exception("View change replayed or retained old audio");
            }
            Start(-1);sim.Destructions.Add(new(4000,from,Kind.Tank,false,sim.Time,0));UpdateAudio();
            if(!Playing("explosion"))throw new Exception("Full observer incorrectly required a seat witness");
            ShowMenu();
            if(voices.Any(voice=>voice.Playing)||audioWorld!=null||heardDestructions.Count!=0||cueNextAt.Count!=0)
                throw new Exception("Menu retained battle audio state");
            GD.Print("AUDIO_VIEWER_OK six seats, witness/current fog, direct-fire endpoints, observer switch, deduplication and menu reset");
        }
        finally
        {
            ResetBattleAudio();sim=oldWorld;spectatorOwner=oldViewer;running=oldRunning;paused=oldPaused;
            mutedAudio=oldMuted;effectsVolume=oldVolume;
        }
    }

    private void AuditShellWarningVisibility()
    {
        var previous=sim;var previousWorld=audioWorld;
        bool oldPaused=paused,oldMuted=mutedAudio,oldResult=heardResult;
        string oldNotice=heardNotice;
        var shots=heardShots.ToArray();var shells=heardShells.ToArray();var destructions=heardDestructions.ToArray();
        try
        {
            sim=new Simulation{ComputerEnabled=false};paused=false;mutedAudio=true;
            var shell=new Shell(1,new(20,10),new(12,10),0,3,true);sim.Shells.Add(shell);
            sim.Visible[0,12,10]=false;UpdateAudio();
            if(heardShells.Contains(shell))throw new Exception("Hidden missile consumed its warning before discovery");
            sim.Visible[0,12,10]=true;UpdateAudio();
            if(!heardShells.Contains(shell))throw new Exception("Newly visible missile did not trigger warning bookkeeping");
            UpdateAudio();if(heardShells.Count!=1)throw new Exception("Visible missile warning was not deduplicated");
            sim.Shells.Clear();UpdateAudio();
            if(heardShells.Count!=0)throw new Exception("Resolved missile retained warning bookkeeping");
            GD.Print("AUDIO_VISIBILITY_OK: hidden shell waits, discovery records one warning, resolved shell clears");
        }
        finally
        {
            sim=previous;audioWorld=previousWorld;paused=oldPaused;mutedAudio=oldMuted;heardResult=oldResult;heardNotice=oldNotice;
            heardShots.Clear();heardShots.UnionWith(shots);heardShells.Clear();heardShells.UnionWith(shells);
            heardDestructions.Clear();heardDestructions.UnionWith(destructions);
        }
    }
}
