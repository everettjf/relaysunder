using Godot;
namespace SignalFront;
public partial class Main
{
    private string BuildingStatus(Unit unit)
    {
        if(unit.Construction>0)return Loc.F("Building: {0}s",Mathf.CeilToInt(unit.Construction));
        if(unit.DisabledUntil>sim.Time)return Loc.F("Blackout: {0}s",Mathf.CeilToInt(unit.DisabledUntil-sim.Time));
        string operation=Loc.T(IsProductionBuilding(unit)&&sim.BuildingEfficiency(unit)<1?"Low power: 35% speed":"Operational");
        if(!unit.RepairEnabled)return operation;
        string repair=Loc.T(unit.Hp>=unit.MaxHp?"Repair standby":sim.Teams[unit.Team].Credits<=0?"Repairs waiting for credits":"Repairs enabled");
        return operation+" / "+repair;
    }
}
