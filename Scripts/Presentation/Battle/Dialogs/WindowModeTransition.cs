// WindowModeTransition.cs — 等待窗口模式稳定后完成显示模式切换。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：WaitForWindowMode、ChangeDisplayMode。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：等待窗口模式稳定后完成显示模式切换；与同名 partial 类型共享状态。
public partial class Main
{
    private Task displayModeTransition=Task.CompletedTask;

    // macOS reports the requested mode before its native space transition has finished.
    // Require a stable interval rather than accepting the first matching frame.
    private async Task WaitForWindowMode(Window.ModeEnum target)
    {
        var window=GetWindow();
        window.Mode=target;
        double stable=0;
        ulong started=Time.GetTicksMsec(),lastRequest=started,previous=started;
        while(Time.GetTicksMsec()-started<6000)
        {
            await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            ulong now=Time.GetTicksMsec();
            if(window.Mode==target)stable+=(now-previous)/1000.0;
            else
            {
                stable=0;
                if(now-lastRequest>=600){window.Mode=target;lastRequest=now;}
            }
            previous=now;
            if(stable>=1.0)return;
        }
        throw new InvalidOperationException($"Window mode did not settle to {target}; actual={window.Mode}");
    }

    private async Task ChangeDisplayMode(Window.ModeEnum target)
    {
        if(displayModeButton!=null)displayModeButton.Disabled=true;
        try
        {
            await WaitForWindowMode(target);
            var window=GetWindow();
            if(target==Window.ModeEnum.Windowed)
            {
                var usable=DisplayServer.ScreenGetUsableRect(window.CurrentScreen);
                if(usable.Size.X>0&&usable.Size.Y>0)
                {
                    // Use the current monitor's usable area (excluding system bars). The responsive
                    // canvas supports its aspect ratio; a fixed 16:10 fit wastes wide-screen space.
                    window.Size=new Vector2I(Math.Max(1,(int)(usable.Size.X*.95)),
                        Math.Max(1,(int)(usable.Size.Y*.95)));
                    window.Position=usable.Position+(usable.Size-window.Size)/2;
                }
            }
        }
        catch(Exception error){GD.PrintErr($"DISPLAY_MODE_FAILED: {error.Message}");}
        finally
        {
            if(displayModeButton!=null)displayModeButton.Disabled=false;
            UpdateDisplayModeLabel();
        }
    }
}
