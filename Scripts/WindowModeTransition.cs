using Godot;
using System;
using System.Threading.Tasks;
namespace SignalFront;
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
                    int height=Math.Max(1,(int)Math.Min(usable.Size.Y*.85,usable.Size.X*.85/1.6));
                    window.Size=new Vector2I((int)(height*1.6),height);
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
