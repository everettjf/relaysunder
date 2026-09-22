using Godot;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
namespace SignalFront;
public partial class Main
{
    private async Task AuditJev(bool live)
    {
        try
        {
            await WaitForWindowMode(Window.ModeEnum.Windowed);GetWindow().Size=new(1600,1000);
            pauseWhenUnfocused=false;StartJevMatch(live,live?LocalJevKey():"");
            if(agentSession==null)throw new Exception("Jev session did not start");
            var timer=Stopwatch.StartNew();double previous=0,gameBudget=0,nextReport=0;bool captured=false;
            while(!sim.Finished&&timer.Elapsed.TotalSeconds<(live?420:4))
            {
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                double now=timer.Elapsed.TotalSeconds;gameBudget+=Math.Min(.2,now-previous)*(live?4:1);previous=now;
                for(int i=0;i<24&&gameBudget>=1d/30;i++){_Process(1d/30);gameBudget-=1d/30;}
                if(timer.Elapsed.TotalSeconds>=nextReport)
                {
                    GD.Print("JEV_LIVE "+JsonSerializer.Serialize(new{wall=now,game=sim.Time,status=jev?.Status(),credits=sim.Teams[0].Credits,structures=sim.Units.Count(u=>u.Team==0&&u.Building),army=sim.MobileCount(0),events=agentSession.Events.TakeLast(3)}));nextReport+=15;
                }
                if(!captured&&timer.Elapsed.TotalSeconds>(live?20:1))
                {using var shot=await TerrainShot();SaveTerrainShot(shot,"jev-panel-expanded");jevHeader.EmitSignal(Button.SignalName.Pressed);using var collapsed=await TerrainShot();SaveTerrainShot(collapsed,"jev-panel-collapsed");jevHeader.EmitSignal(Button.SignalName.Pressed);captured=true;}
                if(jevPanel.Position.X<0||jevPanel.Position.Y<0||jevPanel.GetRect().End.X>ScreenSize.X+1||jevPanel.GetRect().End.Y>ScreenSize.Y+1)throw new Exception($"Jev panel exceeds viewport: {jevPanel.GetRect()} / {ScreenSize}");
            }
            jev?.Tick();
            var result=new{finished=sim.Finished,winner=sim.Winner,gameSeconds=sim.Time,wallSeconds=timer.Elapsed.TotalSeconds,status=jev?.Status(),events=agentSession.Events.ToArray()};
            Directory.CreateDirectory(".build-cache");File.WriteAllText(live?".build-cache/jev-live-result.json":".build-cache/jev-ui-result.json",JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
            if(live&&(jev!.Applied<5||!sim.Finished))throw new Exception("Jev live match did not complete with real actions");
            AutoSaveRecording("Jev audit completed");
            if(live)
            {
                var log=ReplayIO.Load(LastSavedReplayPath);var replay=new ReplaySession(log);
                while(!replay.Finished)replay.Step();
                if(!replay.Verified)throw new Exception("Jev recording diverged");GD.Print("JEV_REPLAY_OK "+LastSavedReplayPath);
            }
            GD.Print(live?"JEV_LIVE_OK":"JEV_UI_OK");QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr("JEV_AUDIT_FAILED "+e);QuitWithAudio(1);}
    }
}
