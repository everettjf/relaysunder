// ParticipantReplayAudit.cs — 验证多参与者录制、读档后录制与海岸控制回放。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditParticipantReplay、AuditParticipantLoadRecording、AuditCoastalReplayControls。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;
// 本分文件负责：验证多参与者录制、读档后录制与海岸控制回放；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditParticipantReplay()
    {
        string path="";
        try
        {
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            var config=new MatchParticipants(MatchParticipants.FreeForAll(6,false).Players.Select(p=>p with
                {RuleSet=(RuleSet)(p.Id%4),Model=new(){ProfileId="recorded-audit-model",Roles=p.Id==2?ModelRole.Strategy|ModelRole.Tactics:ModelRole.None}}));
            StartParticipantMatch(config);ToggleReplayRecording();
            for(int frame=0;frame<120;frame++)
            {
                if(frame==30&&!sim.ApplyStrategy(2,3,"siege",false))throw new Exception("Native strategy rejected");
                if(frame==60)
                {
                    var unit=sim.Units.First(u=>u.Team==2&&u.Kind==Kind.Infantry);
                    if(!sim.Apply(unit.Id,unit.Revision,"hold",-1,"Native model order",true))throw new Exception("Native tactical order rejected");
                }
                _Process(1.0/30);
            }
            // This change occurs after the last simulation tick and must still be replayed.
            participantModels!.Disable(2);
            ulong expected=sim.WorldHash();ToggleReplayRecording();path=LastSavedReplayPath;
            var log=ReplayIO.Load(path);
            if(log.Version!=2||!log.DigestOk||log.Entries.All(e=>!e.ModelOrder))throw new Exception("Native recording lost model events");
            StartReplayPlayback(path,log);
            for(int frame=0;frame<180&&!replayUi.Session!.Finished;frame++)_Process(1.0/30);
            if(!replayUi.Session!.Finished||!replayUi.Session.Verified||sim.WorldHash()!=expected||!sim.ModelUsage[2].Disabled)
                throw new Exception("Native playback failed to reproduce final model disable");
            SeekReplay(45,"Audit seek");
            if(sim!=replayUi.Session.Sim||sim.TickIndex!=45||!replayUi.Session.Verified)throw new Exception("Native seek did not replace the displayed world");
            _Process(0);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!participantViewStatus.IsVisibleInTree()||!participantViewStatus.Text.Contains("REPLAY"))throw new Exception("Replay status hidden with the command sidebar");
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using(var image=GetViewport().GetTexture().GetImage())
                if(image.SavePng("/private/tmp/ra7-participant-replay.png")!=Error.Ok)throw new Exception("Replay capture failed");
            SeekReplay(log.FinalTicks,"Audit end");
            if(!replayUi.Session.Finished||!replayUi.Session.Verified)throw new Exception("End seek did not verify final boundary");
            GD.Print("PARTICIPANT_REPLAY_NATIVE_OK recording, disk round trip, model origins, final boundary, playback, seek, no providers");
            StopReplayPlayback();
            AuditParticipantLoadRecording();
            var coastalArg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--participant-replay-file="));
            if(coastalArg!=null)await AuditCoastalReplayControls(coastalArg.Split('=',2)[1]);
            QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr(e);QuitWithAudio(1);}
        finally{if(path!="")System.IO.File.Delete(path);}
    }
    private void AuditParticipantLoadRecording()
    {
        string savedPath="";
        try
        {
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            StartParticipantMatch(MatchParticipants.FreeForAll(3,true));
            ToggleReplayRecording();
            if(!recording.Active||!sim.Recording)throw new Exception("Load recording fixture did not start recording");
            for(int frame=0;frame<60;frame++)_Process(1.0/30);
            var original=sim;ulong expected=original.WorldHash();int finalTick=original.TickIndex;
            string invalidSave=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"ra7-invalid-save-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                System.IO.File.WriteAllText(invalidSave,"invalid save fixture");
                LoadSavedGame(invalidSave);
                if(sim!=original||!recording.Active||!sim.Recording||sim.WorldHash()!=expected)
                    throw new Exception("Rejected save interrupted the active world or recording");
                GD.Print("PARTICIPANT_REJECTED_LOAD_OK expected corrupt-save error preserved live world and recording");
            }
            finally{System.IO.File.Delete(invalidSave);}
            var target=new Simulation(participants:new MatchParticipants(MatchParticipants.FreeForAll(6,true).Players,battlefield:ParticipantMap.TidalRing));
            ApplyLoadedGame(target.Snapshot());savedPath=LastSavedReplayPath;
            if(sim==original||sim.Participants?.Players.Count!=6||sim.Participants.Battlefield!=ParticipantMap.TidalRing||
                !paused||recording.Active||original.Recording||sim.Recording)
                throw new Exception("Loading a save did not close the previous world's recording");
            var recorded=ReplayIO.Load(savedPath);var playback=new ReplaySession(recorded);
            while(!playback.Finished)playback.Step();
            if(!playback.Verified||playback.Sim.Participants?.Players.Count!=3||playback.Sim.WorldHash()!=expected||recorded.FinalTicks!=finalTick)
                throw new Exception("Loading a save mixed the old recording with the restored world");
            StartReplayPlayback(savedPath,recorded);
            if(replayUi.Session==null)throw new Exception("Load-from-replay fixture did not enter playback");
            ApplyLoadedGame(target.Snapshot());var loadedWorld=sim;
            paused=false;_Process(1.0/30);
            if(replayUi.Session!=null||sim!=loadedWorld||sim.Participants?.Players.Count!=6||!running)
                throw new Exception("Loading during playback retained the old replay session");
            paused=true;
            GD.Print("PARTICIPANT_LOAD_RECORDING_OK old three-owner replay verifies; six-owner coast save loads paused without recording");
            GD.Print("PARTICIPANT_LOAD_FROM_REPLAY_OK restored world remains active on the next frame");
        }
        finally
        {
            StopParticipantModels();
            if(savedPath!="")System.IO.File.Delete(savedPath);
        }
    }
    private async Task AuditCoastalReplayControls(string file)
    {
        var log=ReplayIO.Load(file);StartReplayPlayback(file,log);
        if(replayUi.Session==null||sim.Participants?.Battlefield!=ParticipantMap.TidalRing||sim.Teams.Length!=6)
            throw new Exception("Coastal replay fixture requires six coastal participants");
        _UnhandledInput(new InputEventKey{Keycode=Key.Space,Pressed=true});int pausedAt=sim.TickIndex;
        _Process(.1);
        if(!replayUi.Paused||sim.TickIndex!=pausedAt)throw new Exception("Coastal replay pause advanced simulation");
        var timeline=ReplayTimelineRect;var point=new Vector2(timeline.Position.X+timeline.Size.X*.6f,timeline.Position.Y);
        int expectedTick=ReplayTickAt(point.X);
        _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=true});
        _UnhandledInput(new InputEventMouseMotion{Position=point});
        if(!replayUi.Scrubbing||!replayUi.Paused)throw new Exception("Coastal timeline drag did not pause");
        _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=false});
        if(replayUi.Scrubbing||Math.Abs(sim.TickIndex-expectedTick)>2||sim!=replayUi.Session.Sim||!replayUi.Session.Verified)
            throw new Exception("Coastal timeline release failed to seek displayed world");
        if(!sim.Units.Any(u=>u.Kind==Kind.Tidebreaker&&u.Alive))throw new Exception("Coastal midgame fixture has no surviving ships");
        foreach(int owner in Enumerable.Range(0,6))
        {
            spectatorOwner=owner;
            if(sim.Units.Any(u=>CanView(u)!=sim.CanSee(owner,u)))throw new Exception("Coastal replay observer bypassed owner vision");
        }
        spectatorOwner=-1;_Process(0);
        if(!participantViewStatus.Text.Contains(Loc.T("Tidal Ring")))throw new Exception("Coastal replay status has the wrong map name");
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        using(var pixels=GetViewport().GetTexture().GetImage())
            if(pixels.SavePng("/private/tmp/ra7-coastal-replay-controls.png")!=Error.Ok)throw new Exception("Coastal replay capture failed");
        _UnhandledInput(new InputEventKey{Keycode=Key.End,Pressed=true});
        if(!replayUi.Session.Finished||!replayUi.Session.Verified||sim.WorldHash()!=log.Hashes[^1].Hash)
            throw new Exception("Coastal end key did not verify final state");
        _UnhandledInput(new InputEventKey{Keycode=Key.Home,Pressed=true});
        if(sim.TickIndex!=0||sim.Water.Count==0||sim.Participants?.Battlefield!=ParticipantMap.TidalRing)
            throw new Exception("Coastal home key lost starting map");
        _UnhandledInput(new InputEventKey{Keycode=Key.Space,Pressed=true});_Process(.1);
        if(replayUi.Paused||sim.TickIndex==0)throw new Exception("Coastal replay resume did not run");
        _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});
        if(replayUi.Session!=null)throw new Exception("Coastal replay escape failed to exit");
        GD.Print("PARTICIPANT_COASTAL_REPLAY_NATIVE_OK pause, mouse scrub, six observer views, end verification, home, resume, escape");
    }

}
