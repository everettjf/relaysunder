// BuildingStatus.cs — 将建筑值查询转成生产、供电与维修状态文字。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：BuildingStatus。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// 本分文件负责：将建筑值查询转成生产、供电与维修状态文字；与同名 partial 类型共享状态。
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
