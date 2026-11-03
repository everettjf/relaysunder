// VehicleMotion.cs — 独立拥堵恢复选项和规则 revision 31 的车辆运动学：地面车辆按种类转向速率转动车体，急转先原地调头，再沿短加速斜坡提速。
// 学习顺序：Scripts/Simulation.cs（TickUnitMovement）→ Scripts/Simulation/RuleCapabilities.cs → 当前文件。
// 使用方式：TickUnitMovement 在每个移动步调用 TurnHull；Throttle 保存在 Unit 并随 VehicleTurning 参与哈希。步兵、飞机与舰船不经过这里。
// 阅读入口：TurnsLikeVehicle、TurnRate、TurnHull。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;

namespace SignalFront;

// Before revision 31 a vehicle's heading was whatever its next waypoint happened to be: a tank ordered backwards
// was facing backwards on the same tick and moving at full speed, so columns slid about like counters. The
// classic games give every vehicle a rate of turn; a sharp change of heading is made on the spot and only then
// does the vehicle drive off. The ramp is short: it reads as mass, not as sluggishness.
public sealed partial class Simulation
{
    /// <summary>新对局的地面拥堵恢复版本；旧存档缺省 false，恢复时不能自动启用。游戏线程持有，随快照和哈希保存。</summary>
    public bool SurfaceMovementRecovery { get; set; }
    /// <summary>新对局的软体间距：步兵、矿车和医疗车与其他地面单位只允许适度重叠。旧存档缺省 false；游戏线程持有，随快照和哈希保存。</summary>
    public bool SoftBodySpacing { get; set; }
    // Sharper than this, a vehicle pivots in place before driving; gentler turns are steered through.
    internal const float TurnInPlaceAngle=MathF.PI/4;
    // Seconds from standstill to full speed.
    internal const float ThrottleRampSeconds=.4f;
    /// <summary>Hull rate of turn in radians per second. Heavy launchers and siege crawlers swing slowly; the light
    /// support rover quickest.</summary>
    internal static float TurnRate(Kind kind)=>(kind switch
    {
        Kind.Atlas=>100,Kind.Artillery=>120,Kind.Harvester=>150,Kind.PrismTank=>170,Kind.Tank=>180,Kind.Medic=>220,_=>360
    })*MathF.PI/180;
    private bool TurnsLikeVehicle(Unit unit)=>Rules.VehicleTurning&&Content.IsGroundVehicle(unit.Kind)&&!unit.Airborne&&!unit.Seaborne;
    /// <summary>Swings the hull toward <paramref name="direction"/> by at most one tick of turn. Returns true when
    /// the heading is still too far off to drive this tick, in which case the throttle drops to zero and the
    /// caller leaves the vehicle where it stands.</summary>
    private bool TurnHull(Unit unit,Vector2 direction,float dt)
    {
        if(direction.LengthSquared()<1e-6f)return false;
        var facing=unit.Facing.LengthSquared()<1e-6f?Vector2.Right:unit.Facing.Normalized();
        float current=facing.Angle(),wanted=direction.Angle();
        float difference=Mathf.Wrap(wanted-current,-MathF.PI,MathF.PI);
        float limit=TurnRate(unit.Kind)*dt;
        float remaining;
        if(MathF.Abs(difference)<=limit){unit.Facing=direction.Normalized();remaining=0;}
        else{unit.Facing=Vector2.FromAngle(current+MathF.Sign(difference)*limit);remaining=MathF.Abs(difference)-limit;}
        if(remaining>TurnInPlaceAngle){unit.Throttle=0;return true;}
        return false;
    }
}
