// MissionView.cs — 任务中的界面：左上角目标清单（进度、完成与失败），以及触发器消息的屏幕横幅。
// 学习顺序：Scripts/Simulation/Missions.cs → Scripts/Presentation/Campaign/CampaignMenu.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；SetupMissionView 在启动时建立控件，UpdateMissionView 每帧只读取 sim.Mission，不下达命令。
// 阅读入口：SetupMissionView、UpdateMissionView、ObjectiveProgress。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、docs/CAMPAIGN.md。

using Godot;
using System;
using System.Linq;
using System.Text;
namespace SignalFront;

public partial class Main
{
    private Control missionPanel=null!;
    private Label missionObjectivesLabel=null!,missionBanner=null!;
    private string missionPanelText="";

    private void SetupMissionView()
    {
        missionPanel=Panel(ui,new(14,48),new(310,90),new Color(UiPalette.Panel,.9f));missionPanel.Visible=false;
        missionPanel.MouseFilter=Control.MouseFilterEnum.Ignore;
        missionObjectivesLabel=LabelAt(missionPanel,"",new(10,6),new(290,80),12);
        missionObjectivesLabel.AutowrapMode=TextServer.AutowrapMode.WordSmart;missionObjectivesLabel.MouseFilter=Control.MouseFilterEnum.Ignore;
        missionBanner=LabelAt(ui,"",Vector2.Zero,new(640,30),17,new Color("f3d58a"));
        missionBanner.HorizontalAlignment=HorizontalAlignment.Center;missionBanner.MouseFilter=Control.MouseFilterEnum.Ignore;
        missionBanner.AddThemeConstantOverride("outline_size",6);missionBanner.AddThemeColorOverride("font_outline_color",new Color(0,0,0,.85f));
        missionBanner.Visible=false;
    }

    // What is left of an objective, in the panel: units still standing, time still to hold, sites or structures held.
    private string ObjectiveProgress(MissionObjective objective)
    {
        var mission=sim.Mission!;
        switch(objective.Type)
        {
            case "destroy-tag":
                int left=mission.Tags.TryGetValue(objective.Tag!,out var ids)?ids.Count(id=>sim.Get(id) is {Alive:true}):0;
                return left>0?Loc.F(" ({0} left)",left):"";
            case "survive":
                float remaining=Math.Max(0,objective.Seconds-(sim.Time-mission.StartedAt));
                return $" ({(int)remaining/60}:{(int)remaining%60:00})";
            case "capture-tech":
                return $" ({Math.Min(objective.Count,sim.TechSites.Count(t=>t.Owner==0))}/{objective.Count})";
            case "build":
                var kind=Enum.Parse<Kind>(objective.Kind!);
                return $" ({Math.Min(objective.Count,sim.Units.Count(u=>u.Alive&&u.Team==0&&u.Ready&&u.Kind==kind))}/{objective.Count})";
            default:return "";
        }
    }

    private void UpdateMissionView()
    {
        var mission=running?sim.Mission:null;
        missionPanel.Visible=mission!=null&&!menu.Visible;
        missionBanner.Visible=false;
        if(mission==null||!missionPanel.Visible)return;
        var text=new StringBuilder(Loc.T("MISSION OBJECTIVES"));
        foreach(var objective in mission.Definition.Objectives.Where(o=>mission.Revealed.Contains(o.Id)))
        {
            var state=mission.States[objective.Id];
            text.Append('\n').Append(state switch{ObjectiveState.Complete=>"■ ",ObjectiveState.Failed=>"× ",_=>"□ "})
                .Append(ObjectiveLine(objective)).Append(state==ObjectiveState.Active?ObjectiveProgress(objective):"");
        }
        string rendered=text.ToString();
        if(rendered!=missionPanelText)
        {
            missionPanelText=rendered;missionObjectivesLabel.Text=rendered;
            float height=missionObjectivesLabel.GetMinimumSize().Y;
            missionObjectivesLabel.Size=new(290,height);missionPanel.Size=new(310,height+12);
        }
        // The newest trigger message stands over the battlefield for six seconds and fades in the last one.
        if(mission.Messages.Count>0&&!sim.Finished)
        {
            var (message,at)=mission.Messages[^1];
            float age=sim.Time-at;
            if(age>=0&&age<6)
            {
                missionBanner.Visible=true;missionBanner.Text=Loc.T(message);
                missionBanner.Position=new(BattleRight*.5f-320,64);
                missionBanner.Modulate=new Color(1,1,1,Mathf.Clamp(6-age,0,1));
            }
        }
    }
}
