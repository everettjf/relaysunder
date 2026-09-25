// JevAudit.cs — 验证外部代理的候选、提交和回执闭环。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditJev。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：验证外部代理的候选、提交和回执闭环；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditJev(bool live)
    {
        try
        {
            await WaitForWindowMode(Window.ModeEnum.Windowed);GetWindow().Size=new(1600,1000);
            pauseWhenUnfocused=false;
            var args=OS.GetCmdlineUserArgs();
            var mapArg=args.FirstOrDefault(arg=>arg.StartsWith("--jev-audit-map=",StringComparison.Ordinal));
            if(mapArg!=null&&Enum.TryParse<ParticipantMap>(mapArg["--jev-audit-map=".Length..],true,out var chosenMap)&&Enum.IsDefined(chosenMap))
                jevMapChoice.Select((int)chosenMap);
            var factionArg=args.FirstOrDefault(arg=>arg.StartsWith("--jev-audit-faction=",StringComparison.Ordinal));
            if(factionArg!=null&&Enum.TryParse<Faction>(factionArg["--jev-audit-faction=".Length..],true,out var chosenFaction)&&Factions.Playable.Contains(chosenFaction))
                jevFactionChoice.Select(Factions.ChoiceOf(chosenFaction));
            double speed=4;
            var speedArg=args.FirstOrDefault(arg=>arg.StartsWith("--jev-audit-speed=",StringComparison.Ordinal));
            if(speedArg!=null&&double.TryParse(speedArg["--jev-audit-speed=".Length..],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var chosenSpeed)&&double.IsFinite(chosenSpeed))
                speed=Math.Clamp(chosenSpeed,.25,4);
            if(!live)
            {
                ShowJev();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(jevFactionChoice.ItemCount!=Factions.Playable.Count||jevMapChoice.ItemCount!=5+WorldAtlas.Briefs.Count(b=>b.Players==2)||jevProviderChoice.ItemCount!=3||jevDialog.Size.Y<300)
                    throw new Exception("Jev setup does not expose faction and battlefield choices");
                using var setup=await TerrainShot();SaveTerrainShot(setup,"jev-setup");jevDialog.Hide();
                jevProviderChoice.Select(1);UpdateJevProviderSetup();ShowJev();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(jevKey.Visible||jevSetupStatus.Text!=Loc.T("Start the local Laya service on port 18772 first."))
                    throw new Exception("Laya setup still requests a cloud key");
                using var layaSetup=await TerrainShot();SaveTerrainShot(layaSetup,"laya-setup");jevDialog.Hide();
                jevProviderChoice.Select(0);UpdateJevProviderSetup();
            }
            var providerArg=args.FirstOrDefault(arg=>arg.StartsWith("--jev-audit-provider=",StringComparison.Ordinal));
            var provider=providerArg?.EndsWith("laya",StringComparison.OrdinalIgnoreCase)==true?AgentProvider.Laya:AgentProvider.Jev;
            StartJevMatch(live?provider:null,live&&provider==AgentProvider.Jev?LocalJevKey():"");
            if(agentSession==null)throw new Exception("Jev session did not start");
            var timer=Stopwatch.StartNew();double previous=0,gameBudget=0,nextReport=0;bool captured=false;
            var samples=new List<object>();
            while(!sim.Finished&&timer.Elapsed.TotalSeconds<(live?420:4))
            {
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                double now=timer.Elapsed.TotalSeconds;gameBudget+=Math.Min(.2,now-previous)*(live?speed:1);previous=now;
                for(int i=0;i<24&&gameBudget>=1d/30;i++){_Process(1d/30);gameBudget-=1d/30;}
                if(timer.Elapsed.TotalSeconds>=nextReport)
                {
                    samples.Add(new{game=sim.Time,wall=now,
                        ownerCredits=sim.Teams[0].Credits,ownerStructures=sim.Units.Count(u=>u.Team==0&&u.Building),ownerArmy=sim.MobileCount(0),ownerProduced=sim.Teams[0].Produced,
                        opponentCredits=sim.Teams[1].Credits,opponentStructures=sim.Units.Count(u=>u.Team==1&&u.Building),opponentArmy=sim.MobileCount(1),opponentProduced=sim.Teams[1].Produced,
                        requests=jev?.Calls??0,inputTokens=jev?.Tokens??0});
                    GD.Print("JEV_LIVE "+JsonSerializer.Serialize(new{wall=now,game=sim.Time,status=jev?.Status(),credits=sim.Teams[0].Credits,structures=sim.Units.Count(u=>u.Team==0&&u.Building),army=sim.MobileCount(0),events=agentSession.Events.TakeLast(3)}));nextReport+=15;
                }
                if(!captured&&timer.Elapsed.TotalSeconds>(live?20:1))
                {using var shot=await TerrainShot();SaveTerrainShot(shot,"jev-panel-expanded");jevHeader.EmitSignal(Button.SignalName.Pressed);using var collapsed=await TerrainShot();SaveTerrainShot(collapsed,"jev-panel-collapsed");jevHeader.EmitSignal(Button.SignalName.Pressed);captured=true;}
                if(jevPanel.Position.X<0||jevPanel.Position.Y<0||jevPanel.GetRect().End.X>ScreenSize.X+1||jevPanel.GetRect().End.Y>ScreenSize.Y+1)throw new Exception($"Jev panel exceeds viewport: {jevPanel.GetRect()} / {ScreenSize}");
            }
            jev?.Tick();
            var result=new{finished=sim.Finished,winner=sim.Winner,gameSeconds=sim.Time,wallSeconds=timer.Elapsed.TotalSeconds,
                speed=live?speed:1,faction=sim.Teams[0].Faction.ToString(),battlefield=sim.Participants?.Battlefield.ToString(),status=jev?.Status(),samples,events=agentSession.Events.ToArray()};
            Directory.CreateDirectory(".build-cache");File.WriteAllText(live?".build-cache/jev-live-result.json":".build-cache/jev-ui-result.json",JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
            if(live&&(jev!.Applied<5||!sim.Finished))throw new Exception("Jev live match did not complete with real actions");
            AutoSaveRecording("Jev audit completed");
            if(live)
            {
                var log=ReplayIO.Load(LastSavedReplayPath);var replay=new ReplaySession(log);
                while(!replay.Finished)replay.Step();
                if(!replay.Verified)throw new Exception("Jev recording diverged: "+replay.Status);GD.Print("JEV_REPLAY_OK "+LastSavedReplayPath);
            }
            GD.Print(live?"JEV_LIVE_OK":"JEV_UI_OK");QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr("JEV_AUDIT_FAILED "+e);QuitWithAudio(1);}
    }
}
