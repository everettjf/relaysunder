// LocalizationUI.cs — 维护控件与翻译来源的绑定，语言切换时刷新动态文本。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Bind、BindRender、SetText、GetText。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;
/// <summary>本地化适配器的分区，与文本表、字体和控件绑定共享语言状态。</summary>
public static partial class Loc
{
    private const string BoundKey="loc_source";
    public static void Bind(Control control,string english)
    {
        // A label created empty is filled by game code, so it must stay unmanaged: a refresh would blank it.
        if(string.IsNullOrEmpty(english)){control.RemoveMeta(BoundKey);Renderers.Remove(control.GetInstanceId());return;}
        control.SetMeta(BoundKey,english);
        Renderers.Remove(control.GetInstanceId());
        SetText(control,T(english));
    }
    // Text that mixes translated parts with live numbers is bound as a renderer, so switching language
    // re-runs the sentence instead of replacing it with a stale string.
    public static void BindRender(Control control,Func<string> render)
    {
        control.SetMeta(BoundKey,"");
        Renderers[control.GetInstanceId()]=render;
        SetText(control,render());
    }
    // Control itself carries no Text, so the bound kinds are handled explicitly.
    private static void SetText(Control control,string text)
    {
        switch(control)
        {
            case Label label:label.Text=text;break;
            case Button button:button.Text=text;break;
            case RichTextLabel rich:rich.Text=text;break;
        }
    }
    private static string GetText(Control control)=>control switch
    {
        Label label=>label.Text,
        Button button=>button.Text,
        RichTextLabel rich=>rich.Text,
        _=>"",
    };
    // Used by the locale audit: counts bound controls and how many disagree with what the table says they
    // should read, which is how a live language switch is proven rather than assumed.
    public static string MismatchSample{get;private set;}= "";
    public static void Verify(Node root,ref int bound,ref int mismatch)
    {
        if(root is Control control&&control.HasMeta(BoundKey))
        {
            bound++;
            string expected=Renderers.TryGetValue(control.GetInstanceId(),out var render)?render():T(control.GetMeta(BoundKey).AsString());
            if(GetText(control)!=expected)
            {
                mismatch++;
                if(MismatchSample.Length==0)MismatchSample=$"{control.GetPath()} expected={expected} actual={GetText(control)}";
            }
        }
        foreach(var child in root.GetChildren())Verify(child,ref bound,ref mismatch);
    }
    public static bool IsBound(Control control)=>control.HasMeta(BoundKey);
    public static string Source(Control control)=>control.GetMeta(BoundKey).AsString();
    public static bool HasRenderer(Control control)=>Renderers.ContainsKey(control.GetInstanceId());
    public static int BoundControls(Node root)
    {
        int count=root is Control control&&control.HasMeta(BoundKey)?1:0;
        foreach(var child in root.GetChildren())count+=BoundControls(child);
        return count;
    }
    public static void Refresh(Node root)
    {
        PruneRenderers();
        if(root is Control control&&control.HasMeta(BoundKey))
            SetText(control,Renderers.TryGetValue(control.GetInstanceId(),out var render)?render():T(control.GetMeta(BoundKey).AsString()));
        foreach(var child in root.GetChildren())Refresh(child);
    }
    private static readonly Dictionary<ulong,Func<string>> Renderers=new();
    private static int pruneCountdown;
    // Freed controls would otherwise keep a delegate alive for the session; a stale entry is harmless but
    // the sweep keeps the table proportional to the live interface.
    private static void PruneRenderers()
    {
        if(Renderers.Count==0||pruneCountdown-->0)return;
        pruneCountdown=64;
        foreach(ulong id in new List<ulong>(Renderers.Keys))
            if(GodotObject.InstanceFromId(id) is not Control)Renderers.Remove(id);
    }
}
