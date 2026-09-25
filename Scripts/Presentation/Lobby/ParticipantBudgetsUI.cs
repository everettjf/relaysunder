// ParticipantBudgetsUI.cs — 编辑各席位的模型请求与用量预算。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupParticipantBudgets、ShowParticipantBudgets、ApplyParticipantBudgets。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;

namespace SignalFront;
// 本分文件负责：编辑各席位的模型请求与用量预算；与同名 partial 类型共享状态。
public partial class Main
{
    private AcceptDialog participantBudgetDialog=null!;
    private readonly ParticipantModelConfig[] participantBudgetSettings=Enumerable.Range(0,6).Select(_=>new ParticipantModelConfig()).ToArray();
    private readonly SpinBox[,] participantBudgetFields=new SpinBox[6,5];
    private readonly HBoxContainer[] participantBudgetRows=new HBoxContainer[6];
    private void SetupParticipantBudgets()
    {
        participantBudgetDialog=new AcceptDialog{Title=Loc.T("Model budgets and timing"),Size=new(1050,440),Exclusive=true,Theme=CreateDialogTheme()};
        participantLobby.AddChild(participantBudgetDialog);AlignDialogActions(participantBudgetDialog);
        var form=new VBoxContainer();participantBudgetDialog.AddChild(form);
        var headers=new HBoxContainer();form.AddChild(headers);
        foreach(string name in new[]{"Seat","Requests / minute","Requests / match","Tokens / match","Strategy / seconds","Tactics / seconds"})
            headers.AddChild(new Label{Text=name,CustomMinimumSize=new(name=="Seat"?45:185,32),SizeFlagsHorizontal=name=="Seat"?Control.SizeFlags.Fill:Control.SizeFlags.ExpandFill});
        int[] minimum={1,1,1000,10,2},maximum={60,10000,10000000,120,60};
        for(int owner=0;owner<6;owner++)
        {
            var row=new HBoxContainer();participantBudgetRows[owner]=row;form.AddChild(row);
            row.AddChild(new Label{Text=(owner+1).ToString(),CustomMinimumSize=new(45,34),Modulate=new Color(ParticipantColors[owner])});
            var seatLabel=(Label)row.GetChild(0);
            seatLabel.AddThemeColorOverride("font_color",Colors.White);
            seatLabel.AddThemeColorOverride("font_outline_color",UiPalette.Panel);
            seatLabel.AddThemeConstantOverride("outline_size",3);
            for(int column=0;column<5;column++)
            {
                var field=new SpinBox{MinValue=minimum[column],MaxValue=maximum[column],Step=1,CustomMinimumSize=new(185,34),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
                participantBudgetFields[owner,column]=field;row.AddChild(field);
            }
        }
        form.AddChild(new Label{Text="Intervals use game time; rate limits use real time. Shared connections also have a service limit.",AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(950,42)});
        form.AddChild(new Label{Text="Token totals depend on provider usage. One response can exceed the remaining token budget; request limits still apply.",AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(950,48)});
        participantBudgetDialog.Confirmed+=ApplyParticipantBudgets;
        BindParticipantForm(participantBudgetDialog);
    }
    private void ShowParticipantBudgets()
    {
        participantBudgetDialog.Title=Loc.T("Model budgets and timing");participantBudgetDialog.GetOkButton().Text=Loc.T("Apply budgets");
        for(int owner=0;owner<6;owner++)
        {
            participantBudgetRows[owner].Visible=owner<participantCount.Selected+2;
            ((Label)participantBudgetRows[owner].GetChild(0)).Modulate=new Color(ParticipantColors[participantColors[owner]]);
            var config=participantBudgetSettings[owner];
            int[] values={config.RequestsPerMinute,config.RequestsPerMatch,config.TokensPerMatch,config.StrategyInterval,config.TacticsInterval};
            for(int column=0;column<5;column++)participantBudgetFields[owner,column].Value=values[column];
        }
        participantBudgetDialog.PopupCentered();
    }
    private void ApplyParticipantBudgets()
    {
        for(int owner=0;owner<6;owner++)
            participantBudgetSettings[owner]=participantBudgetSettings[owner] with
            {
                RequestsPerMinute=(int)participantBudgetFields[owner,0].Value,
                RequestsPerMatch=(int)participantBudgetFields[owner,1].Value,
                TokensPerMatch=(int)participantBudgetFields[owner,2].Value,
                StrategyInterval=(int)participantBudgetFields[owner,3].Value,
                TacticsInterval=(int)participantBudgetFields[owner,4].Value
            };
    }
}
