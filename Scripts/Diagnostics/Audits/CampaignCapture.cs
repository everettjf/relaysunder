// CampaignCapture.cs — 原生窗口中走一遍战役：主菜单点“战役”、选第一个任务开始、看目标面板与消息横幅、完成目标后看任务结算与“下一个任务”，并截图。
// 学习顺序：Scripts/Presentation/Campaign/CampaignMenu.cs → Scripts/Presentation/Campaign/MissionView.cs → 当前诊断。
// 使用方式：--campaign-capture [--capture-dir=.build-cache/campaign]；需要原生渲染窗口；进度写入临时文件并在结束时删除，不改动玩家进度。
// 阅读入口：AuditCampaignCapture。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、docs/CAMPAIGN.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：战役流程的原生截图；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditCampaignCapture()
    {
        int exit=0;
        string progress=MissionCatalog.ProgressFile;
        MissionCatalog.ProgressFile="user://campaign-diagnostic.cfg";DirAccess.RemoveAbsolute(MissionCatalog.ProgressFile);
        try
        {
            pauseWhenUnfocused=false;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);DisplayServer.WindowSetSize(new(1440,900));
            async Task Frames(int count=1){for(int i=0;i<count;i++){QueueRedraw();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}}
            await Frames(4);
            var entry=Descendants(menu).OfType<Button>().FirstOrDefault(b=>b.Text==Loc.T("Campaign"))??throw new Exception("The main menu has no Campaign button");
            entry.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(4);
            if(!campaignMenu.Visible||campaignMissions.Count!=3)throw new Exception($"The campaign page did not open with three missions ({campaignMissions.Count})");
            var rows=campaignRows.GetChildren().OfType<Button>().ToArray();
            if(rows.Length<3||rows[0].Disabled||!rows[1].Disabled)throw new Exception("Only the first mission should start unlocked");
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"campaign-menu");
            campaignStart.EmitSignal(BaseButton.SignalName.Pressed);
            float started=0;while(sim.Mission==null||sim.Time-started<1.5f){if(sim.Mission!=null&&started==0)started=sim.Time;await Frames();}
            if(!missionPanel.Visible||!missionObjectivesLabel.Text.Contains(Loc.T("Destroy the enemy outpost at the relay")))throw new Exception("The objectives panel is missing: "+missionObjectivesLabel.Text);
            if(!missionBanner.Visible)throw new Exception("The opening message banner did not show");
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"campaign-mission");
            foreach(var id in sim.Mission!.Tags["outpost"])if(sim.Get(id) is {} unit)unit.Hp=0;
            float ending=sim.Time;while(!result.Visible&&sim.Time-ending<5)await Frames();
            await Frames(4);
            if(!result.Visible||sim.Winner!=0||!outcome.Text.Contains(Loc.T("MISSION ACCOMPLISHED")))throw new Exception("The mission debrief did not report the victory: "+outcome.Text);
            if(!debriefSkirmish.Visible||debriefNextMission?.Id!="hold-the-line")throw new Exception("The debrief does not offer the next mission");
            if(!MissionCatalog.Completed().Contains("beachhead"))throw new Exception("Winning did not record the mission as complete");
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"campaign-debrief");
            debriefSkirmish.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(6);
            if(sim.Mission?.Definition.Id!="hold-the-line")throw new Exception("Next mission did not start the second mission");
            GD.Print("CAMPAIGN_CAPTURE_OK: menu with locked progression, mission objectives and banner, accomplished debrief, next mission started");
        }
        catch(Exception error){GD.PrintErr("CAMPAIGN_CAPTURE_FAILED "+error);exit=1;}
        DirAccess.RemoveAbsolute(MissionCatalog.ProgressFile);MissionCatalog.ProgressFile=progress;
        GetTree().Quit(exit);
    }
}
