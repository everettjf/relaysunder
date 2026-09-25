// ParticipantMonitor.cs — 显示各参与者控制器与模型运行状态。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupParticipantMonitor、UpdateParticipantMonitor。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;

namespace SignalFront;
// 本分文件负责：显示各参与者控制器与模型运行状态；与同名 partial 类型共享状态。
public partial class Main
{
    private Button aiClose=null!;
    private HBoxContainer participantAiActions=null!;
    private HBoxContainer participantReconnectActions=null!;
    private LineEdit participantReconnectKey=null!;
    private OptionButton participantDisableChoice=null!;
    private void SetupParticipantMonitor()
    {
        participantAiActions=new HBoxContainer{Position=new(22,302),Size=new(516,34),Visible=false};aiPanel.AddChild(participantAiActions);
        participantDisableChoice=LobbyChoice(new[]{"Seat 1","Seat 2","Seat 3","Seat 4","Seat 5","Seat 6"},220);participantAiActions.AddChild(participantDisableChoice);
        var stop=new Button{Text="Disable selected model",CustomMinimumSize=new(270,34)};participantAiActions.AddChild(stop);
        stop.Pressed+=()=>{if(participantExternalDrivers.TryGetValue(participantDisableChoice.Selected,out var driver))driver.Paused=true;
            else participantModels?.Disable(participantDisableChoice.Selected);};BindParticipantForm(participantAiActions);
        participantReconnectActions=new HBoxContainer{Position=new(22,343),Size=new(516,34),Visible=false};aiPanel.AddChild(participantReconnectActions);
        participantReconnectKey=new LineEdit{Secret=true,PlaceholderText=Loc.T("Jev API key / leave empty to reuse session key"),CustomMinimumSize=new(315,34)};
        participantReconnectActions.AddChild(participantReconnectKey);
        var reconnect=new Button{Text=LayaAvailable?"Reconnect Jev / Laya":"Reconnect Jev",CustomMinimumSize=new(190,34)};participantReconnectActions.AddChild(reconnect);
        reconnect.Pressed+=()=>
        {
            if(sim.Participants==null)return;
            if(participantReconnectKey.Text.Trim().Length>0)participantSessionJevKey=participantReconnectKey.Text.Trim();
            participantReconnectKey.Text="";
            StartParticipantExternalDrivers(sim.Participants,participantSessionJevKey);
            lastEvent=Loc.T("Model connections refreshed for this match.");
        };
        BindParticipantForm(participantReconnectActions);
    }
    private void UpdateParticipantMonitor()
    {
        aiStatusButton.Text=Loc.T("AI monitor [F8]");
        aiPanel.Size=new(560,445);aiClose.Position=new(22,400);participantAiActions.Visible=true;
        participantReconnectActions.Visible=sim.Participants!.Players.Any(p=>p.ExternalProvider!=null);
        participantReconnectKey.PlaceholderText=Loc.T("Jev API key / leave empty to reuse session key");
        for(int i=0;i<6;i++)participantDisableChoice.SetItemDisabled(i,i>=sim.Teams.Length);
        if(!aiPanel.Visible)return;
        aiReport.Text=string.Join("\n\n",sim.Participants!.Players.Select(p=>
        {
            var state=participantModels?.States[p.Id];
            if(p.ExternalProvider is { } external&&(external==AgentProvider.Jev||LayaAvailable))
            {
                string name=external==AgentProvider.Jev?"Jev":"Laya";
                string externalStatus=participantExternalDrivers.TryGetValue(p.Id,out var driver)?Loc.Maybe(driver.State):
                    Loc.T(external==AgentProvider.Jev?"Jev key required; model disconnected":"Laya service unavailable; model disconnected");
                return Loc.F("Seat {0} / {1} / {2}",p.Id+1,Loc.T(p.RuleSet.ToString()),name)+"\n"+externalStatus+
                    (driver==null?"":"\n"+Loc.F("Calls {0}   Applied {1}   Errors {2}",driver.Calls,driver.Applied,driver.Errors));
            }
            if(!LegacyModelDiagnostics)
                return Loc.F("Seat {0} / {1} / {2}",p.Id+1,Loc.T(p.RuleSet.ToString()),Loc.T("Rules only"));
            string role=Loc.T(p.Model.Roles switch{ModelRole.Strategy=>"Strategy",ModelRole.Tactics=>"Tactics",ModelRole.Strategy|ModelRole.Tactics=>"Strategy + tactics",_=>"Rules only"});
            string status=state==null||p.Model.Roles==ModelRole.None?Loc.T("Rules only"):state.Disabled?Loc.T("Model disabled"):
                !sim.Lifecycle!.IsActive(p.Id)?Loc.T("Eliminated"):state.LastError!=""?Loc.T("Model unavailable / rules active"):
                state.Requests>=p.Model.RequestsPerMatch||state.Tokens>=p.Model.TokensPerMatch?Loc.T("Budget reached / rules active"):
                state.Status.StartsWith("Missing")?Loc.T("Missing connection / rules active"):state.Status.StartsWith("Waiting")?Loc.T("Waiting / rules active"):Loc.T("Hybrid");
            return Loc.F("Seat {0} / {1} / {2}\n{3}\nRequests {4}/{5} / tokens {6} / applied {7} / rejected {8}\nLast response {9:F1}s / failures {10}",
                p.Id+1,Loc.T(p.RuleSet.ToString()),role,p.Model.ProfileId==""?status:p.Model.ProfileId+" — "+status,state?.Requests??0,p.Model.RequestsPerMatch,
                state is {UsageKnown:false}?Loc.T("Unknown"):state?.Tokens.ToString()??"0",state?.Applied??0,state?.Rejected??0,state?.LastLatency??0,state?.Failures??0)+
                (state?.LastRejection is {Length:>0} rejection?"\n"+Loc.F("Last rejected decision: {0}",Loc.Maybe(rejection)):"");
        }));
    }
}
