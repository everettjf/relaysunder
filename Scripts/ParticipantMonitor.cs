using Godot;
using System.Linq;

namespace SignalFront;
public partial class Main
{
    private Button aiClose=null!;
    private HBoxContainer participantAiActions=null!;
    private OptionButton participantDisableChoice=null!;
    private void SetupParticipantMonitor()
    {
        participantAiActions=new HBoxContainer{Position=new(22,302),Size=new(516,34),Visible=false};aiPanel.AddChild(participantAiActions);
        participantDisableChoice=LobbyChoice(new[]{"Seat 1","Seat 2","Seat 3","Seat 4","Seat 5","Seat 6"},220);participantAiActions.AddChild(participantDisableChoice);
        var stop=new Button{Text="Disable selected model",CustomMinimumSize=new(270,34)};participantAiActions.AddChild(stop);
        stop.Pressed+=()=>participantModels?.Disable(participantDisableChoice.Selected);BindParticipantForm(participantAiActions);
    }
    private void UpdateParticipantMonitor()
    {
        aiStatusButton.Text=Loc.T("AI monitor [F8]");
        aiPanel.Size=new(560,390);aiClose.Position=new(22,344);participantAiActions.Visible=true;
        for(int i=0;i<6;i++)participantDisableChoice.SetItemDisabled(i,i>=sim.Teams.Length);
        if(!aiPanel.Visible)return;
        aiReport.Text=string.Join("\n\n",sim.Participants!.Players.Select(p=>
        {
            var state=participantModels?.States[p.Id];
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
