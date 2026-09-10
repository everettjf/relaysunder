using Godot;
namespace SignalFront;
public partial class Main
{
    private string BuildingStatus(Unit unit)
    {
        if(unit.Construction>0)return $"Building: {Mathf.CeilToInt(unit.Construction)}s";
        if(unit.DisabledUntil>sim.Time)return $"Blackout: {Mathf.CeilToInt(unit.DisabledUntil-sim.Time)}s";
        string operation=IsProductionBuilding(unit)&&sim.BuildingEfficiency(unit)<1?"Low power: 35% speed":"Operational";
        if(!unit.RepairEnabled)return operation;
        string repair=unit.Hp>=unit.MaxHp?"Repair standby":sim.Teams[unit.Team].Credits<=0?"Repairs waiting for credits":"Repairs enabled";
        return operation+" / "+repair;
    }
}
