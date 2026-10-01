// DestructionDrawing.cs — 绘制可复用的摧毁闪光、烟尘与冲击环，并叠加 Blender 渲染的爆炸逐帧（ExplosionFlipbook）。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Draw。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
/// <summary>Blender-rendered fireball-to-smoke flipbook (tools/render_effects.py); frames run left to right, top to bottom.</summary>
public sealed record ExplosionFlipbook(Texture2D Texture,int Frames,int Columns,int FramePixels,float Duration,Vector2 GroundPivot)
{
    public static ExplosionFlipbook? Load(string directory,string name="explosion-v1")
    {
        if(!FileAccess.FileExists(directory+name+".json")||!ResourceLoader.Exists(directory+name+".png"))return null;
        using var document=System.Text.Json.JsonDocument.Parse(FileAccess.GetFileAsString(directory+name+".json"));
        var root=document.RootElement;var pivot=root.GetProperty("groundPivot");
        var texture=GD.Load<Texture2D>(directory+name+".png");
        int frames=root.GetProperty("frames").GetInt32(),columns=root.GetProperty("columns").GetInt32(),pixels=root.GetProperty("framePixels").GetInt32();
        if(texture==null||frames<1||columns<1||texture.GetSize()!=new Vector2(columns*pixels,(frames+columns-1)/columns*pixels))
            throw new InvalidOperationException("Invalid explosion flipbook");
        return new(texture,frames,columns,pixels,root.GetProperty("duration").GetSingle(),new(pivot[0].GetSingle(),pivot[1].GetSingle()));
    }
}
/// <summary>绘制可复用的摧毁闪光、烟尘与冲击环。</summary>
public static class DestructionDrawing
{
    public const float Duration=Simulation.DestructionDuration;
    // Shared scratch is confined to the Godot game thread, including the encyclopedia preview.
    private static readonly Vector2[] shockOutline=new Vector2[25];
    public static float SmokeDuration(Kind kind)=>kind is Kind.Wisp or Kind.Hornet?1.15f:kind==Kind.Kestrel?1.6f:Duration;
    public static void Draw(CanvasItem canvas,Destruction effect,Vector2 point,float age,float zoom=1,float smokeStrength=1,int particles=5,Texture2D? smokeTexture=null,ExplosionFlipbook? flipbook=null)
    {
        if(age<0||age>=Duration)return;
        bool lightDrone=effect.Kind is Kind.Wisp or Kind.Hornet;
        float size=(effect.Kind==Kind.Wall?16:effect.Building?34:lightDrone?14:Content.IsInfantry(effect.Kind)?11:22)*zoom;
        float fade=1-age/Duration;
        float smokeDuration=SmokeDuration(effect.Kind);
        float smokeFade=Mathf.Max(0,1-age/smokeDuration);
        // Brief, low-contrast pressure front. Ground explosions follow the ground plane;
        // long bright circles read as targeting markers when several units die together.
        if(age<.28f)
        {
            float radius=size*(.3f+age*2.2f);
            float aspect=Content.Get(effect.Kind).Layer==CombatLayer.Air?1:.48f;
            for(int i=0;i<shockOutline.Length;i++)
            {
                float angle=i*Mathf.Tau/(shockOutline.Length-1);
                shockOutline[i]=point+new Vector2(MathF.Cos(angle)*radius,MathF.Sin(angle)*radius*aspect);
            }
            canvas.DrawPolyline(shockOutline,new Color(1,.70f,.38f,(1-age/.28f)*.28f),zoom,true);
        }
        for(int n=0;n<Math.Clamp(particles,0,5);n++)
        {
            float angle=n*Mathf.Tau/5+(effect.Id%7)*.3f;
            var drift=new Vector2(MathF.Cos(angle)*size*.5f,MathF.Sin(angle)*size*.22f);
            var smoke=point+drift*(.3f+age)-new Vector2(0,age*size*.8f);
            if(smokeFade>0&&(!lightDrone||n<3))
            {
                float radius=size*(.15f+age*.22f);
                var color=new Color(.21f,.25f,.27f,smokeFade*(lightDrone?.3f:.6f)*smokeStrength);
                if(smokeTexture!=null)
                    canvas.DrawTextureRect(smokeTexture,new Rect2(smoke-Vector2.One*radius,Vector2.One*radius*2),false,color);
                else canvas.DrawCircle(smoke,radius,color);
            }
            float spread=Math.Min(age*3,1);
            var debris=point+new Vector2(MathF.Cos(angle),MathF.Sin(angle)*.55f)*size*spread;
            debris.Y-=MathF.Sin(Math.Min(age/.7f,1)*MathF.PI)*size*.45f;
            canvas.DrawLine(debris,debris+new Vector2(4,-2)*zoom,new Color(.75f,.62f,.40f,fade),2*zoom,true);
        }
        // The rendered fireball carries the body of the blast; the procedural flash stays as its bright core.
        if(flipbook!=null&&age<flipbook.Duration)
        {
            int frame=Math.Clamp((int)(age/flipbook.Duration*flipbook.Frames),0,flipbook.Frames-1);
            float side=size*(lightDrone?3.2f:4.6f);
            var origin=point-flipbook.GroundPivot*side;
            canvas.DrawTextureRectRegion(flipbook.Texture,new Rect2(origin,Vector2.One*side),
                new Rect2(new Vector2(frame%flipbook.Columns,frame/flipbook.Columns)*flipbook.FramePixels,Vector2.One*flipbook.FramePixels),
                new Color(1,1,1,Math.Min(1,smokeStrength*1.4f)));
        }
        if(age<.28f)
        {
            float flash=1-age/.28f;
            canvas.DrawCircle(point-new Vector2(0,size*.22f),size*(.22f+age),new Color(1,.55f,.17f,flash));
            canvas.DrawCircle(point-new Vector2(0,size*.22f),size*.14f,new Color(1,.93f,.68f,flash));
        }
    }
}
