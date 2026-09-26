// OfficePlot.cs — 从版本化城市地块定义可驻军办公楼、容量和道路侧入口。
// 学习顺序：WorldAtlas.cs → 当前定义 → Simulation/OfficeGarrison.cs。
// 使用方式：纯地图投影；不读取所属方、迷雾或实时单位，不修改碰撞与模拟随机数。
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
namespace SignalFront;

/// <summary>办公楼稳定标识使用景观序号，独立于单位 ID；入口是世界地面坐标。</summary>
public sealed record OfficePlot(int Id,Vector2 Position,Vector2I Footprint,Vector2 Entrance,int Capacity,float MaximumHealth)
{
    /// <summary>静态楼型容量；0 表示非驻军楼。规则与美术共用，避免外观规模与容量脱节。</summary>
    public static int CapacityFor(LandscapeObject item)
    {
        if(item.Kind is not (LandscapeObjectKind.Apartment or LandscapeObjectKind.Tower)||item.Variant is not (0 or 1 or 3))return 0;
        int area=item.Footprint.X*item.Footprint.Y;
        return area<=4?2:area<=6?4:6;
    }

    /// <summary>旧布局没有驻军目标；只有指定的窗带办公楼变体参与，不把所有有窗建筑变成据点。</summary>
    public static OfficePlot[] FromMap(MapDefinition map)
    {
        if(map.LayoutRevision<2||map.Landscape==null)return Array.Empty<OfficePlot>();
        var result=new List<OfficePlot>();
        for(int index=0;index<map.Landscape.Length;index++)
        {
            var item=map.Landscape[index];
            int capacity=CapacityFor(item);
            if(capacity==0)continue;
            var entrance=WorldAtlas.BuildingPerimeter(Simulation.Cell(item.Position),item.Footprint)
                .OrderBy(c=>RoadDistance(c,map.Roads)).ThenBy(c=>c.Y).ThenBy(c=>c.X).First();
            result.Add(new(index+1,item.Position,item.Footprint,entrance,capacity,capacity switch{2=>600,4=>1000,_=>1400}));
        }
        return result.ToArray();
    }
    private static float RoadDistance(Vector2 p,Vector2[][]? roads)
    {
        float nearest=float.MaxValue;
        foreach(var road in roads??Array.Empty<Vector2[]>())for(int i=1;i<road.Length;i++)
        {
            var delta=road[i]-road[i-1];
            var point=road[i-1]+delta*Math.Clamp((p-road[i-1]).Dot(delta)/MathF.Max(.001f,delta.LengthSquared()),0,1);
            nearest=MathF.Min(nearest,p.DistanceSquaredTo(point));
        }
        return nearest;
    }
}

/// <summary>某席位最后看见的楼状态；敌方乘员数为 -1，禁止从记忆推断当前状态。</summary>
public sealed record OfficeObservation(int Viewer,int Owner,float Health,int Occupants,
    [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] float? DisabledUntil=null);
/// <summary>界面用不可变投影；未知动态信息为 null，Visible 为 false 时只能显示旧情报。</summary>
public sealed record OfficeView(OfficePlot Plot,int? Owner,float? Health,int? Occupants,bool Visible,float? DisabledUntil=null);
