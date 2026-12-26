// EmbeddedCoreAlert.cs — 验证核心警报控件的可见状态。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditCoreAlertUi。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;
// 本分文件负责：验证核心警报控件的可见状态；与同名 partial 类型共享状态。
public partial class Main
{
    // Native UI/audio integration across actual participant configurations;
    // visibility is authored explicitly so another seat's intel cannot pass.
    private void AuditParticipantCoreAlerts()
    {
        var previous=sim;var oldOffset=camera.Offset;float oldZoom=camera.Zoom;
        bool oldRunning=running,oldPaused=paused,oldMute=mutedAudio;float oldVolume=effectsVolume;
        try
        {
            running=true;paused=false;mutedAudio=false;effectsVolume=.001f;
            bool Warning()=>voices.Any(v=>v.Playing&&v.Stream==cues["warning"]);
            for(int owner=0;owner<6;owner++)
            {
                var config=new MatchParticipants(MatchParticipants.FreeForAll(6,false).Players.Select(p=>p with
                    {AllianceId=p.Id/2,Controller=p.Id==owner?ParticipantController.LocalHuman:ParticipantController.Computer}));
                sim=new Simulation(participants:config){ComputerEnabled=false,Time=10};
                var home=sim.Base(owner);
                var threat=sim.Spawn((owner+2)%6,Kind.Hornet,home.Position+new Vector2(3,0));
                Array.Clear(sim.Visible);ResetBattleAudio();UpdateCoreAlert();
                if(coreAlertButton.Visible||Warning())throw new Exception("Hidden core threat revealed for seat "+owner);
                sim.Time=11;var cell=Simulation.Cell(threat.Position);sim.Visible[owner,cell.X,cell.Y]=true;
                UpdateCoreAlert();
                if(!coreAlertButton.Visible||homeThreat!=HomeThreat.Aircraft||!Warning())
                    throw new Exception("Visible local core threat missing for seat "+owner);
                camera.Zoom=1.7f;camera.Offset=new Vector2(150,-90);coreAlertButton.EmitSignal(Button.SignalName.Pressed);
                if(Project(home.Position).DistanceTo(battleCenter)>.01f)
                    throw new Exception("Core alert located wrong seat "+owner);
                ResetBattleAudio();UpdateCoreAlert();
                if(Warning())throw new Exception("Same core threat repeated sound without change");
                threat.Hp=0;sim.Spawn(owner^1,Kind.Hornet,home.Position+new Vector2(3,0));
                sim.Time=12;UpdateCoreAlert();
                if(coreAlertButton.Visible||Warning())throw new Exception("Allied aircraft caused hostile warning");
                sim.Time=25;home.Hp-=10;UpdateCoreAlert();
                if(!coreAlertButton.Visible||!Warning())throw new Exception("Own core damage missing for seat "+owner);
                ResetBattleAudio();sim.Time=26;home.Hp-=10;UpdateCoreAlert();
                if(Warning())throw new Exception("Repeated core damage bypassed cooldown");
                if(!battle.Commands.Execute(new SurrenderCommand(owner),out _))throw new Exception("Elimination fixture rejected surrender");
                ResetBattleAudio();UpdateCoreAlert();
                if(coreAlertButton.Visible||Warning())throw new Exception("Eliminated player retained personal core warning");
                var offset=camera.Offset;coreAlertButton.EmitSignal(Button.SignalName.Pressed);
                if(camera.Offset!=offset)throw new Exception("Observer core button moved camera");
            }
            sim=new Simulation(participants:MatchParticipants.FreeForAll(6,false)){ComputerEnabled=false,Time=10};
            sim.Spawn(1,Kind.Hornet,sim.Base(0).Position+new Vector2(3,0));sim.RefreshVision();
            ResetBattleAudio();UpdateCoreAlert();
            if(coreAlertButton.Visible||Warning())throw new Exception("Full observer received seat-zero personal warning");
            GD.Print("PARTICIPANT_CORE_ALERT_OK six local seats, fog, allies, locate, damage/threat cooldown, eliminated player and full observer");
        }
        finally
        {
            ResetBattleAudio();sim=previous;running=oldRunning;paused=oldPaused;mutedAudio=oldMute;effectsVolume=oldVolume;
            camera.Offset=oldOffset;camera.Zoom=oldZoom;UpdateCoreAlert();
        }
    }
    private void AuditCoreAlertUi()
    {
        var previous=sim;var offset=camera.Offset;float zoom=camera.Zoom;
        try
        {
            sim=new Simulation{ComputerEnabled=false};UpdateCoreAlert();
            sim.Time=2;sim.Base(0).Hp-=20;UpdateCoreAlert();
            if(!coreAlertButton.Visible||!TopHudContains(coreAlertButton.GetGlobalRect().GetCenter()))throw new System.Exception("Core alert missing or not isolated from world labels");
            camera.Zoom=1.7f;camera.Offset=new(150,-90);coreAlertButton.EmitSignal(Button.SignalName.Pressed);
            if(Project(sim.Base(0).Position).DistanceTo(battleCenter)>.01f)throw new System.Exception("Core alert did not center camera at current zoom");
            sim.Finished=true;UpdateCoreAlert();if(coreAlertButton.Visible)throw new System.Exception("Core alert obscures result");
            sim=Simulation.ForSkirmish(46,Faction.Bastion,Faction.Veil,OpponentDifficulty.Standard,5000,true,RuleSet.Fortress);
            sim.Time=sim.AssaultTime-119;UpdateCoreAlert();
            if(!coreAlertButton.Visible||!coreAlertButton.Text.Contains("ASSAULT IN 119s")||homeThreat!=HomeThreat.None)
                throw new System.Exception("Quick skirmish omitted its pre-assault defense prompt");
            coreAlertButton.EmitSignal(Button.SignalName.Pressed);
            if(!lastEvent.Contains("Prepare a reserve"))throw new System.Exception("Pre-assault prompt has no actionable guidance");
            sim.Time=sim.AssaultTime+1;UpdateCoreAlert();
            if(coreAlertButton.Visible)throw new System.Exception("Expired assault preparation prompt remained visible");
            sim=new Simulation(3){ComputerEnabled=false};
            sim.Spawn(1,Kind.Hornet,sim.Base(0).Position+new Vector2(5,0));sim.RefreshVision();UpdateCoreAlert();
            if(!coreAlertButton.Visible||homeThreat!=HomeThreat.Aircraft||sim.Base(0).Hp!=sim.Base(0).MaxHp)
                throw new System.Exception("Visible air threat did not warn before core damage");
            coreAlertButton.EmitSignal(Button.SignalName.Pressed);
            if(lastEvent!=DefenseGuidance.Counter(HomeThreat.Aircraft))throw new System.Exception("Warning click omitted actionable counterplay");
            GD.Print("CORE_ALERT_UI_OK: damage warning, world-label exclusion, camera locate at zoom and result suppression");
        }
        finally{sim=previous;camera.Offset=offset;camera.Zoom=zoom;UpdateCoreAlert();}
    }
}
