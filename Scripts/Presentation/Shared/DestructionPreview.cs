// DestructionPreview.cs — 提供摧毁效果的交互预览场景。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：_UnhandledInput、_Draw。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
/// <summary>提供摧毁效果的交互预览场景。</summary>
public sealed partial class DestructionPreview : Node2D
{
    private float clock;private bool paused;
    public override void _Ready()=>DisplayServer.WindowSetTitle("RelaySunder / Destruction preview");
    public override void _Process(double delta){if(!paused)clock+=(float)delta;QueueRedraw();}
    public override void _UnhandledInput(InputEvent input)
    {
        if(input is not InputEventKey key||!key.Pressed||key.Echo)return;
        if(key.Keycode==Key.Space)paused=!paused;
        if(key.Keycode>=Key.Key1&&key.Keycode<=Key.Key3)
        {clock=new[]{.12f,.65f,1.8f}[(int)key.Keycode-(int)Key.Key1];paused=true;}
    }
    public override void _Draw()
    {
        DrawRect(new Rect2(0,0,1280,800),new Color("0b141c"));
        var font=Loc.File;
        DrawString(font,new(90,110),"COMBAT FEEDBACK / VISUAL PREVIEW",HorizontalAlignment.Left,-1,28,new Color("61e5cc"));
        DrawString(font,new(90,150),"Space: play/pause. 1: flash / 2: smoke / 3: fade. Visual-only samples; no AI.",HorizontalAlignment.Left,-1,18,new Color("8ea7b5"));
        Kind[] kinds={Kind.Infantry,Kind.Tank,Kind.Factory};string[] names={"INFANTRY","VEHICLE","STRUCTURE"};
        float age=clock%3;
        for(int i=0;i<3;i++)
        {
            var point=new Vector2(260+i*380,430);
            DrawCircle(point,85,new Color("192b30"));
            DrawString(font,point+new Vector2(-75,160),names[i],HorizontalAlignment.Left,-1,21,new Color("dbe6e4"));
            DestructionDrawing.Draw(this,new(i,Vector2.Zero,kinds[i],i==2,0,1),point,age,2);
        }
        DrawString(font,new(90,710),$"{(paused?"PAUSED":"PLAYING")} / effect age {age:F2}s",HorizontalAlignment.Left,-1,18,new Color("8ea7b5"));
    }
}
