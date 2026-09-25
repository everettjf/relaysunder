// DialogLayoutAudit.cs — 检查弹窗按钮与内容是否重叠或越界。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditDialogLayout。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：检查弹窗按钮与内容是否重叠或越界；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditDialogLayout()
    {
        try
        {
            var output=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--capture-dir="))?[14..]??"/private/tmp/ra7-dialogs";
            Directory.CreateDirectory(output);
            GetWindow().Mode=Window.ModeEnum.Windowed;
            await ToSignal(GetTree().CreateTimer(1),SceneTreeTimer.SignalName.Timeout);
            GetWindow().Size=new(1280,800);
            await ToSignal(GetTree().CreateTimer(.5),SceneTreeTimer.SignalName.Timeout);
            async Task Capture(AcceptDialog dialog,string name)
            {
                _Process(0);QueueRedraw();
                name=$"{GetWindow().Size.X}x{GetWindow().Size.Y}-"+name;
                for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var frame=GetViewport().GetTexture().GetImage();
                if(frame.SavePng(Path.Combine(output,name+".png"))!=Error.Ok)throw new Exception("Dialog capture failed");
                if(!OS.GetCmdlineUserArgs().Contains("--dialog-before"))
                {
                    var viewportSize=GetViewport().GetVisibleRect().Size;
                    if(dialog.Position.X<0||dialog.Position.Y<36||dialog.Position.X+dialog.Size.X>viewportSize.X+1||dialog.Position.Y+dialog.Size.Y>viewportSize.Y+1)
                        throw new Exception($"{name}: dialog leaves viewport {viewportSize}");
                    var footer=(HBoxContainer)dialog.GetOkButton().GetParent();
                    var buttons=footer.GetChildren().OfType<Button>().Where(b=>b.Visible).ToArray();
                    float right=buttons.Max(b=>b.Position.X+b.Size.X);
                    if(Math.Abs(right-footer.Size.X)>1)throw new Exception($"{name}: action row is not right aligned");
                    foreach(var button in buttons)
                        if(button.Size.Y<38||button.Size.X<button.GetMinimumSize().X)throw new Exception($"{name}: clipped/small button");
                    void Check(Node node)
                    {
                        foreach(var child in node.GetChildren())
                        {
                            if(child is Window)continue;
                            if(child is Control control&&control.IsVisibleInTree())
                            {
                                var rect=control.GetGlobalRect();
                                if(rect.Position.X<0||rect.Position.Y<0||rect.End.X>dialog.Size.X+1||rect.End.Y>footer.Position.Y+1)
                                    throw new Exception($"{name}: content overlaps footer or leaves panel: {control.Name} {rect}");
                            }
                            Check(child);
                        }
                    }
                    Check(dialog);
                    if(name.Contains("-lobby-"))
                    foreach(var row in participantRows)
                    for(int column=0;column<participantColumnHeadings.GetChildCount();column++)
                        if(Math.Abs(participantColumnHeadings.GetChild<Control>(column).GetGlobalRect().Position.X-row.Box.GetChild<Control>(column).GetGlobalRect().Position.X)>1)
                            throw new Exception($"{name}: heading/row column {column} misaligned");
                    if(dialog==quitDialog&&quitDialog.CancelButtonText!=Loc.T("Keep playing"))throw new Exception("Stale cancel translation");
                }
                GD.Print($"DIALOG_FRAME {name} size={dialog.Size}");
            }
            foreach(var size in new[]{new Vector2I(1280,800),new Vector2I(1920,1080)})
            {
            GetWindow().Size=size;
            await ToSignal(GetTree().CreateTimer(.3),SceneTreeTimer.SignalName.Timeout);
            foreach(var language in new[]{GameLanguage.English,GameLanguage.SimplifiedChinese})
            {
                Loc.SetLanguage(language,ui);RefreshMenuLanguage();
                RequestQuit();await Capture(quitDialog,"quit-"+language);
                quitDialog.Hide();quitDialog.EmitSignal(ConfirmationDialog.SignalName.Canceled);
                if(OS.GetCmdlineUserArgs().Contains("--dialog-before"))continue;
                models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);StartMatch();_Process(0);QueueRedraw();
                RequestMainMenu();await Capture(quitDialog,"leave-"+language);
                quitDialog.Hide();quitDialog.EmitSignal(ConfirmationDialog.SignalName.Canceled);
                if(paused)throw new Exception("Cancel must restore live match");
                OpenSuperCommand();await Capture(superCommandDialog!,"command-"+language);superCommandDialog!.Hide();ShowMenu();
                ShowModelProvider();providerKey.Text="";
                await Capture(providerDialog,"provider-"+language);providerDialog.Hide();
                participantCount.Select(4);RefreshParticipantRows();ShowParticipantLobby();await Capture(participantLobby,"lobby-"+language);
                ShowParticipantBudgets();await Capture(participantBudgetDialog,"budgets-"+language);participantBudgetDialog.Hide();
                ShowParticipantPlacement();await Capture(participantPlacementDialog,"placement-"+language);participantPlacementDialog.Hide();
                ShowParticipantProfiles();profileSecret.Text="";await Capture(participantProfileDialog,"profiles-"+language);participantProfileDialog.Hide();participantLobby.Hide();
            }
            }
            GD.Print("DIALOG_LAYOUT_OK bilingual native dialog sweep and cancel flow");QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
    }
}
