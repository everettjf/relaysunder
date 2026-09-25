using System.Linq;
namespace SignalFront;
public partial class Main
{
    private static bool IsProductionBuilding(Unit unit)=>unit.Building&&Content.Troops.Any(kind=>Content.Get(kind).Producer==unit.Kind);
    private static string BuildingOrderHint(Unit unit)
    {
        if(!unit.Ready)return Loc.T("Construction in progress. Use Cancel build in the selection panel.");
        if(unit.Kind==Kind.Refinery)return Loc.T("Right-click nearby ore for new harvesters; right-click the refinery for automatic mining.");
        if(IsProductionBuilding(unit))
            return Loc.T("Right-click ground to set rally. Select RECRUIT to manage production.");
        return Loc.T(unit.Kind switch
        {
            Kind.PowerPlant=>"Supplies base power. Repair and salvage are in the selection panel.",
            _=>"Repair and salvage are in the selection panel."
        });
    }
}
