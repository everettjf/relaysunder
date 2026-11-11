// ParticipantLanguage.cs — 刷新参与者表单的双语文案并保持固定标识。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：BindParticipantForm、RefreshParticipantLanguage。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;

namespace SignalFront;
// 本分文件负责：刷新参与者表单的双语文案并保持固定标识；与同名 partial 类型共享状态。
public partial class Main
{
    private static bool ParticipantInvariant(string text)=>text.Length>0&&(text.All(c=>char.IsDigit(c)||c=='%')||text is "OpenAI" or "Ollama");
    private static string ParticipantChoiceText(string text)=>ParticipantInvariant(text)?text:Loc.T(text);
    private static void BindParticipantForm(Node root)
    {
        if(root is Label label&&!Loc.IsBound(label)&&!ParticipantInvariant(label.Text))Loc.Bind(label,label.Text);
        if(root is Button button&&button is not OptionButton&&!Loc.IsBound(button))Loc.Bind(button,button.Text);
        foreach(var child in root.GetChildren())BindParticipantForm(child);
    }
    private void RefreshParticipantLanguage()
    {
        if(participantLobby==null)return;
        participantLobby.Title=Loc.T("Custom battle / 2–6 participants");
        participantLobby.GetOkButton().Text=Loc.T("Start custom battle");
        participantJevKey.PlaceholderText=Loc.T("Jev API key (required only for Jev seats)");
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
                for(int i=0;i<choices.Length&&i<option.ItemCount;i++)option.SetItemText(i,ParticipantChoiceText(choices[i]));
            }
            foreach(var child in root.GetChildren())Choices(child);
        }
        if(participantProfileDialog!=null){Loc.Refresh(participantProfileDialog);Choices(participantProfileDialog);}
        Choices(participantLobby);if(participantViewChoice!=null)Choices(participantViewChoice);if(participantAiActions!=null){Choices(participantAiActions);Loc.Refresh(participantAiActions);}
    }
}
