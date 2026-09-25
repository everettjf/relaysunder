// BuildingGuidance.cs — 为生产建筑生成当前可执行操作的提示。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：BuildingOrderHint。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Linq;
namespace SignalFront;
// 本分文件负责：为生产建筑生成当前可执行操作的提示；与同名 partial 类型共享状态。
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
