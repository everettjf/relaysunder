// AiRequestValidity.cs — 判断请求记录的单位版本是否全部过期，供调度器决定取消。
// 学习顺序：Scripts/Application/AI/TacticsRequestOptions.cs → TacticsRequestBuilder.cs → ParticipantModelRuntime.cs。
// 使用方式：在游戏线程捕获和应用状态；只把请求数据交给异步传输，结果须再次校验版本与所属方。
// 阅读入口：AiRequestValidity。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace SignalFront;

/// <summary>判断请求记录的单位版本是否全部过期，供调度器决定取消。</summary>
public static class AiRequestValidity
{
    public static bool AllObsolete(Simulation sim,IReadOnlyDictionary<int,int> revisions)=>
        revisions.Count>0&&revisions.All(pair=>sim.Get(pair.Key) is not { } unit||unit.Revision!=pair.Value||sim.Time<unit.LockUntil);
}
