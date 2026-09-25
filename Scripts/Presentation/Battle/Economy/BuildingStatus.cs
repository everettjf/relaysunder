using Godot;
namespace SignalFront;
public partial class Main
{
    private string BuildingStatus(Unit unit)
    {
        var condition=battle.Queries.Building(unit.Id);
        if(condition.Construction>0)return Loc.F("Building: {0}s",Mathf.CeilToInt(condition.Construction));
        if(condition.BlackoutRemaining>0)return Loc.F("Blackout: {0}s",Mathf.CeilToInt(condition.BlackoutRemaining));
        string operation=Loc.T(condition.LowPower?"Low power: 35% speed":"Operational");
        if(!condition.RepairEnabled)return operation;
        string repair=Loc.T(condition.FullyRepaired?"Repair standby":!condition.CreditsAvailable?"Repairs waiting for credits":"Repairs enabled");
        return operation+" / "+repair;
    }
}
