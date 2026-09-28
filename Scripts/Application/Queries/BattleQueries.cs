// BattleQueries.cs — 把实时世界投影成界面可用的单位、建筑和经济值查询。
// 学习顺序：Scripts/Application/Battle/BattleSession.cs → Commands/BattleCommand.cs → 当前文件。
// 使用方式：通过会话连接命令、查询或训练流程；保持编排与 Godot 控件、具体传输实现分离。
// 阅读入口：Building。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
/// <summary>本方经济与战况的值快照，不包含可变世界引用。</summary>
public readonly record struct BattleEconomyStatus(float Credits, int Demand, int Supply, int MobileUnits, int UnitLimit, float Time, float CoreHealth, OpponentDifficulty Difficulty, Faction Faction);
/// <summary>选中单位的只读状态投影，用于界面和命令编排。</summary>
public readonly record struct UnitStatus(int Id, int Owner, Kind Kind, Vector2 Position, float Hp, float MaxHp, bool Building, bool Ready, int Revision, int AiLevel, RetreatPolicy RetreatPolicy, float LockUntil, string Action, string Reason, bool Guarding=false);
/// <summary>建筑施工、断电、维修与资金条件的值投影。</summary>
public readonly record struct BuildingCondition(float Construction, float BlackoutRemaining, bool LowPower, bool RepairEnabled, bool FullyRepaired, bool CreditsAvailable);
/// <summary>从实时世界读取值快照的接口，不提供单位写入能力。</summary>
public interface IBattleQueries
{
    BattleEconomyStatus Economy(int owner);
    /// <summary>筛选仍存活且属于请求方的单位并复制为值对象；返回值不授权修改实时单位。</summary>
    UnitStatus[] SelectedUnits(int owner, IReadOnlySet<int> ids, bool mobileOnly = false);
    /// <summary>返回建筑状态的值快照；不存在的 ID 抛出参数异常，调用者应先确认当前选择仍有效。</summary>
    BuildingCondition Building(int id);
    /// <summary>按观察席位返回当前或最后看见的办公楼；未探索返回 null。-1 仅供已授权全图观察者。</summary>
    OfficeView? Office(int viewer,int id);
    /// <summary>游戏线程读取本方存活单位的当前任务文本键；无效或非本方 ID 返回 null，不返回目标情报。</summary>
    string? UnitTask(int owner,int id);
}

// Query results contain values, never mutable simulation objects.
internal sealed class BattleQueries(Simulation world) : IBattleQueries
{
    public OfficeView? Office(int viewer,int id)=>world.ObserveOffice(viewer,id);
    public string? UnitTask(int owner,int id)
    {
        var unit=world.Get(id);
        return unit is {Alive:true}&&unit.Team==owner?world.OfficeOrderTask(id)??(unit.Source=="Alert"?"Local alert":unit.Guarding||unit.Reason=="Guarding position"?"Guarding position":unit.Action):null;
    }
    /// <summary>返回建筑状态的值快照；不存在的 ID 抛出参数异常，调用者应先确认当前选择仍有效。</summary>
    public BuildingCondition Building(int id)
    {
        var unit = world.Get(id) ?? throw new System.ArgumentException("Building unavailable", nameof(id));
        return new(unit.Construction, System.MathF.Max(0, unit.DisabledUntil - world.Time), Content.Troops.Any(kind => Content.Get(kind).Producer == unit.Kind) && world.BuildingEfficiency(unit) < 1, unit.RepairEnabled, unit.Hp >= unit.MaxHp, world.Teams[unit.Team].Credits > 0);
    }

    /// <summary>筛选仍存活且属于请求方的单位并复制为值对象；返回值不授权修改实时单位。</summary>
    public UnitStatus[] SelectedUnits(int owner, IReadOnlySet<int> ids, bool mobileOnly = false) => world.Units.Where(u => u.Alive && u.Team == owner && ids.Contains(u.Id) && (!mobileOnly || !u.Building)).Select(u => new UnitStatus(u.Id, u.Team, u.Kind, u.Position, u.Hp, u.MaxHp, u.Building, u.Ready, u.Revision, u.AiLevel, u.RetreatPolicy, u.LockUntil, u.Action, u.Reason, u.Guarding)).ToArray();
    public BattleEconomyStatus Economy(int owner) => new(world.Teams[owner].Credits, world.Demand(owner), world.Supply(owner), world.MobileCount(owner), Simulation.UnitCap, world.Time, world.Base(owner).Hp, world.Difficulty, world.Teams[owner].Faction);
}
