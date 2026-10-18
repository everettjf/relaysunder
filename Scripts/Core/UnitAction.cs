// UnitAction.cs — 集中维护运行态动作枚举与历史字符串协议之间的映射。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：TryParse、ToWire。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
namespace SignalFront;

/// <summary>集中维护运行态动作枚举与历史字符串协议之间的映射。</summary>
// AttackGround (revision 30) is appended last: the enum order is part of the persisted contract.
public enum UnitAction { Hold, Move, Attack, Advance, Retreat, Capture, Harvest, Repair, Scout, AttackGround }

/// <summary>运行态动作与历史 wire 字符串之间的唯一转换入口。</summary>
public static class UnitActions
{
    public static bool TryParse(string wire,out UnitAction action)
    {
        UnitAction? decoded=wire switch
        {
            "hold"=>UnitAction.Hold,"move"=>UnitAction.Move,"attack"=>UnitAction.Attack,
            "advance"=>UnitAction.Advance,"retreat"=>UnitAction.Retreat,"capture"=>UnitAction.Capture,
            "harvest"=>UnitAction.Harvest,"repair"=>UnitAction.Repair,"scout"=>UnitAction.Scout,
            "attack-ground"=>UnitAction.AttackGround,_=>null
        };
        action=decoded??default;return decoded.HasValue;
    }

    public static string ToWire(UnitAction action)=>action switch
    {
        UnitAction.Hold=>"hold",UnitAction.Move=>"move",UnitAction.Attack=>"attack",
        UnitAction.Advance=>"advance",UnitAction.Retreat=>"retreat",UnitAction.Capture=>"capture",
        UnitAction.Harvest=>"harvest",UnitAction.Repair=>"repair",UnitAction.Scout=>"scout",
        UnitAction.AttackGround=>"attack-ground",
        _=>throw new ArgumentOutOfRangeException(nameof(action))
    };
}
