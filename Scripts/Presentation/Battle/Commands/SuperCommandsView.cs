// SuperCommandsView.cs — 提供开发超级命令的输入界面。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：OpenSuperCommand、SubmitSuperCommand。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;

namespace SignalFront;
// 本分文件负责：提供开发超级命令的输入界面；与同名 partial 类型共享状态。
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
