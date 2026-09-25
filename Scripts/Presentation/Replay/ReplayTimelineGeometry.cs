// ReplayTimelineGeometry.cs — 在 tick、缩放区间与屏幕位置之间换算。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ZoomSpans、Span、ViewStart、XForTick。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;

namespace SignalFront;

/// <summary>在 tick、缩放区间与屏幕位置之间换算。</summary>
internal static class ReplayTimelineGeometry
{
    public static int[] ZoomSpans(int duration)
    {
        if(duration<=0)return new[]{1};
        var spans=new List<int>();
        for(int divisor=2;divisor<=16;divisor*=2)
        {
            int half=duration/divisor;
            if(half>=45&&!spans.Contains(half))spans.Add(half);
        }
        foreach(int seconds in new[]{600,300,120,60,30})
        {
            int span=seconds*30;
            if(span<duration&&!spans.Contains(span))spans.Add(span);
        }
        spans.Sort((a,b)=>b.CompareTo(a));
        return spans.Count==0?new[]{Math.Max(1,duration)}:spans.ToArray();
    }

    public static int Span(int duration,int zoomLevel)
    {
        if(duration<=0)return 1;
        if(zoomLevel<=0)return duration;
        var spans=ZoomSpans(duration);
        return spans[Math.Clamp(zoomLevel-1,0,spans.Length-1)];
    }

    public static int ViewStart(int duration,int span,int playhead)
    {
        if(span>=duration)return 0;
        return Math.Clamp(playhead-span/2,0,duration-span);
    }

    public static float XForTick(int tick,Rect2 rect,int span,int viewStart)
    {
        if(span<=0)return rect.Position.X;
        float progress=Mathf.Clamp((float)(tick-viewStart)/span,0,1);
        return rect.Position.X+rect.Size.X*progress;
    }

    public static int TickAt(float x,Rect2 rect,int duration,int span,int viewStart)
    {
        float progress=Mathf.Clamp((x-rect.Position.X)/Mathf.Max(1,rect.Size.X),0,1);
        return Math.Clamp(viewStart+(int)MathF.Round(progress*span),0,Math.Max(0,duration));
    }
}
