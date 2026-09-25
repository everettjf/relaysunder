using System;
namespace SignalFront;

public enum UnitAction { Hold, Move, Attack, Advance, Retreat, Capture, Harvest, Repair, Scout }

public static class UnitActions
{
    public static bool TryParse(string wire,out UnitAction action)
    {
        UnitAction? decoded=wire switch
        {
            "hold"=>UnitAction.Hold,"move"=>UnitAction.Move,"attack"=>UnitAction.Attack,
            "advance"=>UnitAction.Advance,"retreat"=>UnitAction.Retreat,"capture"=>UnitAction.Capture,
            "harvest"=>UnitAction.Harvest,"repair"=>UnitAction.Repair,"scout"=>UnitAction.Scout,_=>null
        };
        action=decoded??default;return decoded.HasValue;
    }

    public static string ToWire(UnitAction action)=>action switch
    {
        UnitAction.Hold=>"hold",UnitAction.Move=>"move",UnitAction.Attack=>"attack",
        UnitAction.Advance=>"advance",UnitAction.Retreat=>"retreat",UnitAction.Capture=>"capture",
        UnitAction.Harvest=>"harvest",UnitAction.Repair=>"repair",UnitAction.Scout=>"scout",
        _=>throw new ArgumentOutOfRangeException(nameof(action))
    };
}
