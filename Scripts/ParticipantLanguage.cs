using Godot;

namespace SignalFront;
public partial class Main
{
    private static void BindParticipantForm(Node root)
    {
        if(root is Label label&&!Loc.IsBound(label))Loc.Bind(label,label.Text);
        if(root is Button button&&button is not OptionButton&&!Loc.IsBound(button))Loc.Bind(button,button.Text);
        foreach(var child in root.GetChildren())BindParticipantForm(child);
    }
    private void RefreshParticipantLanguage()
    {
        if(participantLobby==null)return;
        participantLobby.Title=Loc.T("Custom battle / 2–6 participants");
        participantLobby.GetOkButton().Text=Loc.T("Start custom battle");
        if(participantProfileDialog!=null)
        {
            participantProfileDialog.Title=Loc.T("Model connections");
            participantProfileDialog.GetOkButton().Text=Loc.T("Save connection");
        }
        Loc.Refresh(participantLobby);
        void Choices(Node root)
        {
            if(root is OptionButton option&&option.HasMeta("participant_choices"))
            {
                var choices=option.GetMeta("participant_choices").AsStringArray();
                for(int i=0;i<choices.Length&&i<option.ItemCount;i++)option.SetItemText(i,Loc.T(choices[i]));
            }
            foreach(var child in root.GetChildren())Choices(child);
        }
        Choices(participantLobby);if(participantViewChoice!=null)Choices(participantViewChoice);if(participantAiActions!=null){Choices(participantAiActions);Loc.Refresh(participantAiActions);}
    }
}
