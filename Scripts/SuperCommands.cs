using Godot;
using System;

namespace SignalFront;
public sealed partial class Simulation
{
    public const int MoneyCommandAmount=10000;
    public bool FastProduction;
    public bool ExecuteSuperCommand(string command,int owner)
    {
        if(Finished||owner!=0||owner>=Teams.Length||
            (Participants!=null&&!Lifecycle!.CanIssueLocal(owner)))return false;
        if(string.Equals(command.Trim(),"/fast",StringComparison.OrdinalIgnoreCase))
        {
            FastProduction=!FastProduction;
            if(Recording)Replay.Add(new(TickIndex,owner,"cheat-fast",FastProduction?1:0,0,0,"Fast command",false){Owner=owner});
            return true;
        }
        if(!string.Equals(command.Trim(),"/money",StringComparison.OrdinalIgnoreCase))return false;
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
            superCommandDialog=new AcceptDialog{Title=Loc.T("Super command"),Size=new(460,140),Exclusive=true,Theme=CreateDialogTheme()};
            superCommandInput=new LineEdit{PlaceholderText="/money",CustomMinimumSize=new(0,38)};
            var form=new VBoxContainer();
            var hint=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(400,0)};
            Loc.Bind(hint,"Commands: /money, /fast (toggle fast construction and production)");form.AddChild(hint);
            form.AddChild(superCommandInput);superCommandDialog.AddChild(form);AddChild(superCommandDialog);
            AlignDialogActions(superCommandDialog);
            superCommandDialog.Confirmed+=SubmitSuperCommand;
            superCommandInput.TextSubmitted+=_=>SubmitSuperCommand();
        }
        superCommandDialog.Title=Loc.T("Super command");Loc.Refresh(superCommandDialog);
        superCommandWorld=sim;superCommandInput!.Text="/";
        superCommandDialog.PopupCentered();superCommandInput.GrabFocus();superCommandInput.CaretColumn=1;
    }
    private void SubmitSuperCommand()
    {
        if(superCommandWorld!=sim||!running||replaySession!=null||IsParticipantSpectator){superCommandDialog!.Hide();return;}
        if(sim.ExecuteSuperCommand(superCommandInput!.Text,0))
        {lastEvent=Loc.T(superCommandInput.Text.Trim().Equals("/fast",StringComparison.OrdinalIgnoreCase)?(sim.FastProduction?"Fast construction and production: ON (player only).":"Fast construction and production: OFF."):"Cheat: added 10,000 credits.");superCommandDialog!.Hide();}
        else
        {superCommandInput.Text="";superCommandInput.PlaceholderText=Loc.T("Unknown command. Use /money or /fast.");superCommandInput.GrabFocus();}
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
        for(int toggle=0;toggle<2;toggle++)
        {
            _UnhandledInput(new InputEventKey{Keycode=Key.Slash,Pressed=true});
            if(superCommandDialog.Visible!=true)throw new Exception("Slash did not reopen command entry");
            superCommandInput.Text="/fast";superCommandInput.EmitSignal(LineEdit.SignalName.TextSubmitted,"/fast");
            if(sim.FastProduction!=(toggle==0)||superCommandDialog.Visible)throw new Exception("Fast command input toggle failed");
        }
        GD.Print("SUPER_COMMAND_UI_OK slash entry, money, fast on/off and close");
    }
}
