// EmbeddedSuperCommandsView.cs — 验证超级命令界面执行与反馈。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditSuperCommand。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;

namespace SignalFront;
// 本分文件负责：验证超级命令界面执行与反馈；与同名 partial 类型共享状态。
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
