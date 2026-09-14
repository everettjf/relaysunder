using Godot;
using System;

namespace SignalFront;
public sealed partial class Simulation
{
    public const int MoneyCommandAmount=10000;
    public bool ExecuteSuperCommand(string command,int owner)
    {
        if(!string.Equals(command.Trim(),"/money",StringComparison.OrdinalIgnoreCase)||Finished||owner<0||owner>=Teams.Length||
            (Participants!=null&&!Lifecycle!.CanIssueLocal(owner)))return false;
        Teams[owner].Credits+=MoneyCommandAmount;
        if(Recording)Replay.Add(new(TickIndex,owner,"cheat-money",MoneyCommandAmount,0,0,"Money command",false){Owner=owner});
        return true;
    }
}
public partial class Main
{
    private AcceptDialog? superCommandDialog;
    private LineEdit? superCommandInput;
    private Simulation? superCommandWorld;
    private void OpenSuperCommand()
    {
        if(!running||sim.Finished||replaySession!=null||IsParticipantSpectator)return;
        if(superCommandDialog==null)
        {
            superCommandDialog=new AcceptDialog{Title=Loc.T("Super command"),Size=new(460,140),Exclusive=true,Theme=CreateInterfaceTheme()};
            superCommandInput=new LineEdit{PlaceholderText=Loc.T("Enter /money to add 10,000 credits"),Position=new(16,40),Size=new(428,36)};
            superCommandDialog.AddChild(superCommandInput);AddChild(superCommandDialog);
            superCommandDialog.Confirmed+=SubmitSuperCommand;
            superCommandInput.TextSubmitted+=_=>SubmitSuperCommand();
        }
        superCommandWorld=sim;superCommandInput!.Text="/";
        superCommandDialog.PopupCentered();superCommandInput.GrabFocus();superCommandInput.CaretColumn=1;
    }
    private void SubmitSuperCommand()
    {
        if(superCommandWorld!=sim||!running||replaySession!=null||IsParticipantSpectator){superCommandDialog!.Hide();return;}
        if(sim.ExecuteSuperCommand(superCommandInput!.Text,0))
        {lastEvent=Loc.T("Cheat: added 10,000 credits.");superCommandDialog!.Hide();}
        else
        {superCommandInput.Text="";superCommandInput.PlaceholderText=Loc.T("Unknown command. Use /money.");superCommandInput.GrabFocus();}
    }
    private void AuditSuperCommand()
    {
        models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
        StartParticipantMatch(MatchParticipants.FreeForAll(3,true));
        float credits=sim.Teams[0].Credits;
        _UnhandledInput(new InputEventKey{Keycode=Key.Slash,Pressed=true});
        if(superCommandDialog?.Visible!=true||superCommandInput?.Text!="/")throw new Exception("Slash did not open command entry");
        superCommandInput.Text="/money";superCommandInput.EmitSignal(LineEdit.SignalName.TextSubmitted,"/money");
        if(sim.Teams[0].Credits!=credits+10000||superCommandDialog.Visible)throw new Exception("Money command input failed");
        GD.Print("SUPER_COMMAND_UI_OK slash entry, submit, credits and close");
    }
}
