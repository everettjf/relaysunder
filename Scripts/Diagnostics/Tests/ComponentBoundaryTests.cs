// ComponentBoundaryTests.cs — 回归验证组件依赖边界的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;

namespace SignalFront;

/// <summary>回归验证组件依赖边界的正常路径与边界条件。</summary>
public static class ComponentBoundaryTests
{
    /// <summary>回归验证组件依赖边界的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var camera=new BattleCameraTransform { Zoom=1.4f,Offset=new Vector2(80,20) };
        var origin=new Vector2(420,150);
        var world=new Vector2(14,23);
        var screen=camera.Transform(BattleCameraTransform.Project(world,origin));
        check(camera.Unproject(screen,origin).DistanceTo(world)<.0001f,"camera projection round trips with zoom and pan");
        var anchor=camera.Inverse(screen);
        camera.ZoomAt(screen,1.3f);
        check(camera.Inverse(screen).DistanceTo(anchor)<.0001f,"camera zoom retains pointer anchor");
        float zoom=camera.Zoom;
        camera.ZoomAt(screen,float.NaN);
        check(camera.Zoom==zoom,"camera ignores non-finite zoom input");
        camera.Offset=new Vector2(100000,100000);
        var center=new Vector2(600,350);
        camera.Clamp(true,96,72,center,origin);
        var clamped=camera.Unproject(center,origin);
        check(clamped.X>=0&&clamped.Y>=0&&clamped.X<96&&clamped.Y<72,"camera clamps center inside map bounds");

        var catalog=new TranslationCatalog { Language=GameLanguage.SimplifiedChinese };
        catalog.Add(new Dictionary<string,string> { ["Ready"]="就绪" });
        check(catalog.Translate("Ready")=="就绪"&&catalog.Translate("Missing")=="Missing"&&catalog.Missing.Count==1,
            "translation lookup and fallback work without a scene or resource loader");
        catalog.Language=GameLanguage.English;
        check(catalog.Translate("Ready")=="Ready","translation catalog switches languages without UI state");
        var timing=new RenderFrameSamples(3);
        new double[]{30,10,20}.CopyTo(timing.Intervals,0);
        new double[]{7,1,4}.CopyTo(timing.Draw,0);
        var report=new List<string>();
        RenderFrameReport.Write(timing,new FrameMetrics(),false,false,0,0,3,report.Add);
        check(report.Exists(line=>line.Contains("RENDER_SLOW_FRAME frame=0")&&line.Contains("drawMs=7.00")),
            "render report keeps frame identity when computing timing distributions");
    }
}
