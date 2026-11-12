// UnitPoseCache.cs — 插值单位位置和朝向，并累计实际位移驱动履带；缓存不进入模拟或存档。
// 学习顺序：Scripts/Presentation/Runtime/MainRuntime.cs → Scripts/Presentation/Rendering/BattleRenderer.cs → 当前文件。
// 使用方式：每个模拟步之前调用 CaptureBeforeTick，每帧推进后调用 BeginFrame；绘制与命中测试经 Main.RenderPosition/RenderHeading 读取。
// 阅读入口：CaptureBeforeTick、BeginFrame、Position、Heading。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;

namespace SignalFront;

/// <summary>
/// Presentation-only motion state. The simulation advances at 30 Hz and the display refreshes at 60-144 Hz,
/// so drawing <c>Unit.Position</c> directly makes every unit hold still for one or more frames and then jump.
/// This cache keeps the position each unit had before the latest step and draws it between that and the
/// current position, one step behind the rules. Headings turn at a bounded rate instead of snapping, which
/// removes the 90-degree flips at every path node. Nothing here is read by the simulation, saved, replayed
/// or hashed; it is owned by the game thread and rebuilt from scratch whenever the world object changes.
/// </summary>
internal sealed class UnitPoseCache
{
    // A step longer than this is a teleport (chrono, transport unload, replay seek): snap instead of sliding.
    private const float TeleportDistance=1.5f;
    private readonly Dictionary<int,Vector2> previous=new();
    private readonly Dictionary<int,float> travelDistance=new();
    private readonly List<int> staleDistance=new();
    private int distanceTick=-1;
    private readonly Dictionary<(int Id,int Channel),(Vector2 Heading,ulong Frame)> headings=new();
    private readonly List<(int Id,int Channel)> stale=new();
    private Simulation? world;
    private int capturedTick=-1;
    private float alpha=1,frameDelta;
    private ulong frame;

    public bool Enabled { get; set; }=true;

    /// <summary>Records every unit's position immediately before a simulation step. Game thread only.</summary>
    public void CaptureBeforeTick(Simulation current)
    {
        if(!ReferenceEquals(world,current)){Reset(current);}
        AccumulateTravel(current);
        previous.Clear();
        foreach(var unit in current.Units)
            if(!unit.Building)previous[unit.Id]=unit.Position;
        capturedTick=current.TickIndex;
    }

    /// <summary>Starts a display frame: interpolation fraction is the unconsumed part of the fixed step.</summary>
    public void BeginFrame(Simulation current,float stepFraction,float delta)
    {
        if(!ReferenceEquals(world,current))Reset(current);
        AccumulateTravel(current);
        alpha=Math.Clamp(stepFraction,0,1);
        frameDelta=Math.Clamp(delta,0,.1f);
        frame++;
        // Drop headings of units that were not drawn for a second, so removed units do not accumulate.
        if(frame%60==0)
        {
            staleDistance.Clear();
            foreach(var id in travelDistance.Keys)if(current.Get(id)==null)staleDistance.Add(id);
            foreach(var id in staleDistance)travelDistance.Remove(id);
            stale.Clear();
            foreach(var (key,value) in headings)if(frame-value.Frame>60)stale.Add(key);
            foreach(var key in stale)headings.Remove(key);
        }
    }

    private void Reset(Simulation current)
    {
        world=current;previous.Clear();headings.Clear();travelDistance.Clear();distanceTick=-1;capturedTick=-1;alpha=1;
    }

    // Consume each fixed step once, including frames that run several simulation
    // steps. Distance belongs only to this presentation cache; teleports add zero.
    private void AccumulateTravel(Simulation current)
    {
        if(distanceTick==current.TickIndex||current.TickIndex!=capturedTick+1)return;
        foreach(var unit in current.Units)
        {
            if(!previous.TryGetValue(unit.Id,out var before))continue;
            float distance=before.DistanceTo(unit.Position);
            if(distance<=TeleportDistance)travelDistance[unit.Id]=travelDistance.GetValueOrDefault(unit.Id)+distance;
        }
        distanceTick=current.TickIndex;
    }
    public float TravelDistance(Unit unit)
    {
        float distance=travelDistance.GetValueOrDefault(unit.Id);
        if(IsDisplacing(unit))distance-=(1-alpha)*previous[unit.Id].DistanceTo(unit.Position);
        return Math.Max(0,distance);
    }

    /// <summary>Interpolated world position; falls back to the rule position when no valid sample exists.</summary>
    public Vector2 Position(Unit unit)
    {
        if(!Enabled||unit.Building||world==null||capturedTick<0||world.TickIndex!=capturedTick+1||!previous.TryGetValue(unit.Id,out var before))
            return unit.Position;
        if(before.DistanceSquaredTo(unit.Position)>TeleportDistance*TeleportDistance)return unit.Position;
        return before.Lerp(unit.Position,alpha);
    }

    /// <summary>是否有连续的真实步位移；堵车、原地等待、传送或失效快照不冒充行驶。不写模拟状态。</summary>
    public bool IsDisplacing(Unit unit)
    {
        if(world==null||capturedTick<0||world.TickIndex!=capturedTick+1||!previous.TryGetValue(unit.Id,out var before))return false;
        float distance=before.DistanceSquaredTo(unit.Position);
        return distance>0.000001f&&distance<=TeleportDistance*TeleportDistance;
    }

    /// <summary>
    /// Turns the drawn heading toward <paramref name="target"/> at <paramref name="degreesPerSecond"/>. A
    /// channel separates hull and turret. Repeated calls in one frame (hit tests, shadows) return the same
    /// value, so the rate is independent of how often a unit is queried.
    /// </summary>
    public Vector2 Heading(Unit unit,int channel,Vector2 target,float degreesPerSecond)
    {
        if(target.LengthSquared()<1e-6f)target=unit.Facing.LengthSquared()>1e-6f?unit.Facing:Vector2.Right;
        target=target.Normalized();
        if(!Enabled)return target;
        var key=(unit.Id,channel);
        if(!headings.TryGetValue(key,out var state)||frame-state.Frame>30)
        {headings[key]=(target,frame);return target;}
        if(state.Frame==frame)return state.Heading;
        float current=state.Heading.Angle();
        float difference=Mathf.Wrap(target.Angle()-current,-Mathf.Pi,Mathf.Pi);
        float limit=Mathf.DegToRad(degreesPerSecond)*frameDelta*(frame-state.Frame);
        var heading=Math.Abs(difference)<=limit?target:Vector2.FromAngle(current+Math.Sign(difference)*limit);
        headings[key]=(heading,frame);
        return heading;
    }
}

public partial class Main
{
    // Hull and turret are separate so a tank can drive one way and keep its gun on a target.
    internal const int HullHeading=0,TurretHeading=1;
    private readonly UnitPoseCache unitPoses=new();

    /// <summary>Where a unit is drawn this frame; rules keep using Unit.Position.</summary>
    // A shaped footprint is not centred on its anchor cell; its art, picking and labels centre on the footprint.
    private Vector2 RenderPosition(Unit unit)=>unit.Building&&sim.Rules.ShapedFootprints?unit.Position+Content.ShapedFootprintCentre(unit.Kind):unitPoses.Position(unit);

    /// <summary>The unit's rule facing as it is drawn this frame: turned at a bounded rate rather than snapped.</summary>
    private Vector2 VisualFacing(Unit unit)=>RenderHeading(unit,unit.Facing,unit.Building?TurretHeading:HullHeading);

    /// <summary>Visual heading turned toward the given rule heading at a per-kind rate.</summary>
    private Vector2 RenderHeading(Unit unit,Vector2 target,int channel=HullHeading)=>
        unitPoses.Heading(unit,channel,target,VisualTurnRate(unit,channel));

    // Degrees per second. Fast enough that a shot never visibly leaves sideways for long, slow enough that a
    // reversal reads as a turn. Aircraft already bank in the rules and infantry pivot almost at once.
    private static float VisualTurnRate(Unit unit,int channel)=>unit.Kind switch
    {
        Kind.Infantry or Kind.Rocket or Kind.Engineer=>900,
        _ when unit.Airborne=>540,
        _ when unit.Building=>360,
        _ when channel==TurretHeading=>480,
        Kind.Tidebreaker or Kind.Atlas=>240,
        Kind.Corsair=>420,
        _=>360,
    };
}
