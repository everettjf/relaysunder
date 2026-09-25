// DestructionDrawing.cs — 绘制可复用的摧毁闪光、烟尘与冲击环。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Draw。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
/// <summary>绘制可复用的摧毁闪光、烟尘与冲击环。</summary>
public static class DestructionDrawing
{
    public const float Duration=Simulation.DestructionDuration;
    public static float SmokeDuration(Kind kind)=>kind is Kind.Wisp or Kind.Hornet?1.15f:kind==Kind.Kestrel?1.6f:Duration;
    public static void Draw(CanvasItem canvas,Destruction effect,Vector2 point,float age,float zoom=1,float smokeStrength=1)
    {
        if(age<0||age>=Duration)return;
        bool lightDrone=effect.Kind is Kind.Wisp or Kind.Hornet;
        float size=(effect.Building?34:lightDrone?14:effect.Kind is Kind.Infantry or Kind.Rocket?11:22)*zoom;
        float fade=1-age/Duration;
        float smokeDuration=SmokeDuration(effect.Kind);
        float smokeFade=Mathf.Max(0,1-age/smokeDuration);
        // Expanding shock ring and short flash keep silhouettes readable.
        if(age<.65f)canvas.DrawArc(point,size*(.3f+age*1.8f),0,Mathf.Tau,40,new Color(1,.63f,.25f,(1-age/.65f)*.75f),2*zoom,true);
        for(int n=0;n<5;n++)
        {
            float angle=n*Mathf.Tau/5+(effect.Id%7)*.3f;
            var drift=new Vector2(MathF.Cos(angle)*size*.5f,MathF.Sin(angle)*size*.22f);
            var smoke=point+drift*(.3f+age)-new Vector2(0,age*size*.8f);
            if(smokeFade>0&&(!lightDrone||n<3))
                canvas.DrawCircle(smoke,size*(.15f+age*.22f),new Color(.21f,.25f,.27f,smokeFade*(lightDrone?.3f:.6f)*smokeStrength));
            float spread=Math.Min(age*3,1);
            var debris=point+new Vector2(MathF.Cos(angle),MathF.Sin(angle)*.55f)*size*spread;
            debris.Y-=MathF.Sin(Math.Min(age/.7f,1)*MathF.PI)*size*.45f;
            canvas.DrawLine(debris,debris+new Vector2(4,-2)*zoom,new Color(.75f,.62f,.40f,fade),2*zoom,true);
        }
        if(age<.28f)
        {
            float flash=1-age/.28f;
            canvas.DrawCircle(point-new Vector2(0,size*.22f),size*(.22f+age),new Color(1,.55f,.17f,flash));
            canvas.DrawCircle(point-new Vector2(0,size*.22f),size*.14f,new Color(1,.93f,.68f,flash));
        }
    }
}
