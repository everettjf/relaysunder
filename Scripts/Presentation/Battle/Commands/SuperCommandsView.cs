using Godot;
using System;

namespace SignalFront;
public partial class Main
{
    private AcceptDialog? superCommandDialog;
    private LineEdit? superCommandInput;
    private Simulation? superCommandWorld;
    private void OpenSuperCommand()
    {
        if(!running||sim.Finished||replayUi.Session!=null||IsParticipantSpectator)return;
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
        if(superCommandWorld!=sim||!running||replayUi.Session!=null||IsParticipantSpectator){superCommandDialog!.Hide();return;}
        if(battle.Commands.Execute(new SuperCommand(0,superCommandInput!.Text),out _))
        {lastEvent=Loc.T(superCommandInput.Text.Trim().Equals("/fast",StringComparison.OrdinalIgnoreCase)?(sim.FastProduction?"Fast construction and production: ON (player only).":"Fast construction and production: OFF."):"Cheat: added 10,000 credits.");superCommandDialog!.Hide();}
        else
        {superCommandInput.Text="";superCommandInput.PlaceholderText=Loc.T("Unknown command. Use /money or /fast.");superCommandInput.GrabFocus();}
    }
}
