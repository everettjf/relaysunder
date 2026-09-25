// NavalTraining.cs — 连接海军训练场景、进度和教学界面。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：StartNavalTraining、UpdateNavalTraining、UpdateNavalTrainingUI。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：连接海军训练场景、进度和教学界面；与同名 partial 类型共享状态。
public partial class Main
{
    private bool navalTraining;
    private NavalTrainingScenario? navalScenario;
    private int navalStage=>navalScenario?.Stage??0;
    private int trainingShip=>navalScenario?.ShipId??-1;
    private static readonly string[] NavalSteps={"Build a coastal shipyard","Launch a frigate","Move along the coast","Defeat the hostile frigate","Return for repairs"};
    private static readonly string[] NavalInstructions={
        "Support buildings and $2600 are provided. BUILD > Coastal shipyard. Place it on land beside the northern water, near your core. Scroll the build list if needed.",
        "RECRUIT > Tidebreaker frigate at the bottom of the list. Wait for launch. The shipyard rally point must be on water.",
        "Select your frigate and right-click water at least 2 tiles along the coast. Ships cannot cross land. Wheel or + zooms; middle-drag pans.",
        "A damaged hostile frigate is approaching from the east and may be outside your vision. Hold position for automatic fire when it enters range, or sail east and right-click it once visible. Frigates cannot shoot aircraft.",
        "Move your damaged frigate back to water beside the shipyard. Within 1.5 tiles, the yard repairs 12 HP/sec at full power for $1 per HP. Wait for full health."
    };
    private void StartNavalTraining()
    {
        if(models.ItemCount==0){AddModelChoice(RulesOnlyModel);models.Select(0);}
        int previousMap=mapChoice.Selected;mapChoice.Select(2);StartMatch();mapChoice.Select(previousMap);
        navalScenario=new NavalTrainingScenario(sim.Teams[0].Faction,sim.Teams[1].Faction);
        sim=navalScenario.World;
        RefreshTerrainStyle();ResetBattleCamera();
        navalTraining=true;
        model=RulesOnlyModel;nextDecision=float.PositiveInfinity;
        lastEvent=Loc.T("Naval training / no economy attacks / saving disabled.");
    }
    private void UpdateNavalTraining()
    {
        if(navalTraining)navalScenario?.Advance();
    }
    private void UpdateNavalTrainingUI()
    {
        if(!navalTraining||!running||sim.Finished)return;
        hud.Text=Loc.F("NAVAL TRAINING {0}/5 / {1}\nCREDITS ${2} / POWER {3}/{4}",navalStage+1,Loc.T(NavalSteps[navalStage]),(int)sim.Teams[0].Credits,sim.Demand(0),sim.Supply(0));
        economyHint.Text=NavalSteps[navalStage];feed.Text=NavalInstructions[navalStage];
    }
}
