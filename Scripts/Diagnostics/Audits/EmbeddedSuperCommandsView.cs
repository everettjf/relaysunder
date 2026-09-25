using Godot;
using System;

namespace SignalFront;
public partial class Main
{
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
