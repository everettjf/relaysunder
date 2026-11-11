// BattleSidebar.cs — 构建战斗侧栏、目录分类与手动命令区。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SectionFor、SelectCatalog、BeginGroundTarget、SetupBattleSidebar。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：构建战斗侧栏、目录分类与手动命令区；与同名 partial 类型共享状态。
public partial class Main
{
    /// <summary>侧栏目录的分类标识。</summary>
    private enum CatalogSection { Structures,Defenses,Infantry,Vehicles }
    private CatalogSection catalogSection;
    private Button defenseModeButton=null!,infantryModeButton=null!;
    private Button moveControlButton=null!,attackControlButton=null!,stopControlButton=null!,guardControlButton=null!,deployControlButton=null!,scatterControlButton=null!,strategyButton=null!;
    private Control strategyPanel=null!,radarLayer=null!;
    private Label controlState=null!;
    /// <summary>当前需要世界坐标选点的操作种类。</summary>
    private enum GroundTarget { None,Move,Attack,Patrol }
    private GroundTarget groundTarget;
    private bool attackMove {get=>groundTarget==GroundTarget.Attack;set=>groundTarget=value?GroundTarget.Attack:GroundTarget.None;}
    private bool moveTarget=>groundTarget==GroundTarget.Move;
    private static CatalogSection SectionFor(Kind kind)
    {
        if(Content.Buildings.Contains(kind))return kind is Kind.Turret or Kind.Sentinel or Kind.PhotonArray or Kind.Aegis or Kind.Wall?CatalogSection.Defenses:CatalogSection.Structures;
        return Content.IsInfantry(kind)?CatalogSection.Infantry:CatalogSection.Vehicles;
    }
    private void SelectCatalog(CatalogSection section)
    {
        catalogSection=section;placing=null;
        buildTab.Visible=section is CatalogSection.Structures or CatalogSection.Defenses;
        trainTab.Visible=!buildTab.Visible;
        RefreshBuildCatalog();
        foreach(var tab in new[]{buildTab,trainTab})tab.GetChildren().OfType<ScrollContainer>().First().ScrollVertical=0;
    }
    private bool patrolTarget=>groundTarget==GroundTarget.Patrol;
    // P: the next click sets a patrol point; the troops cycle between it and where they stand (Shift adds points).
    private void BeginPatrolTarget()
    {
        BeginGroundTarget(true);
        if(groundTarget!=GroundTarget.Attack)return;
        if(!sim.Rules.QueuedAdvance){groundTarget=GroundTarget.None;lastEvent=Loc.T("Patrol is not part of these rules");return;}
        groundTarget=GroundTarget.Patrol;
        lastEvent=Loc.T("PATROL / Click a patrol point. Esc cancels.");
    }
    private void BeginGroundTarget(bool attack)
    {
        if(!running||sim.Finished||BattleSuspended||IsParticipantSpectator||!SelectedTroops().Any())return;
        placing=null;targetingSupport=targetingStorm=targetingWarhead=targetingChrono=targetingField=false;
        groundTarget=attack?GroundTarget.Attack:GroundTarget.Move;dragging=false;
        lastEvent=Loc.T(attack?"ATTACK MOVE / Click a destination. Esc cancels.":"MOVE / Click a destination. Esc cancels.");
    }
    private void SetupBattleSidebar()
    {
        Loc.Bind(buildModeButton,"Buildings");Loc.Bind(trainModeButton,"Vehicles");
        defenseModeButton=ButtonAt(sidebar,"Defenses",Vector2.Zero,new(64,28),()=>SelectCatalog(CatalogSection.Defenses));
        infantryModeButton=ButtonAt(sidebar,"Infantry",Vector2.Zero,new(64,28),()=>SelectCatalog(CatalogSection.Infantry));
        moveControlButton=ButtonAt(sidebar,"Move [M]",Vector2.Zero,new(85,26),()=>BeginGroundTarget(false));BindCommandKeyLabel(moveControlButton,"Move","move");
        attackControlButton=ButtonAt(sidebar,"Attack [A]",Vector2.Zero,new(85,26),()=>BeginGroundTarget(true));BindCommandKeyLabel(attackControlButton,"Attack","attack_move");
        stopControlButton=ButtonAt(sidebar,"Stop [S]",Vector2.Zero,new(85,26),StopOrder);BindCommandKeyLabel(stopControlButton,"Stop","stop");
        guardControlButton=ButtonAt(sidebar,"Guard [G]",Vector2.Zero,new(85,26),GuardOrder);BindCommandKeyLabel(guardControlButton,"Guard","guard");
        deployControlButton=ButtonAt(sidebar,"Deploy [D]",Vector2.Zero,new(85,26),DeployOrder);BindCommandKeyLabel(deployControlButton,"Deploy","deploy");
        scatterControlButton=ButtonAt(sidebar,"Scatter [X]",Vector2.Zero,new(85,26),ScatterOrder);BindCommandKeyLabel(scatterControlButton,"Scatter","scatter");
        strategyButton=ButtonAt(sidebar,"AI strategy",Vector2.Zero,new(131,26),()=>strategyPanel.Visible=!strategyPanel.Visible);
        controlState=LabelAt(sidebar,"",Vector2.Zero,new(268,20),10,muted);
        evacuateOfficeButton=ButtonAt(sidebar,"Evacuate garrison",Vector2.Zero,new(268,26),EvacuateSelectedOffice);
        evacuateOfficeButton.Visible=false;
        strategyPanel=Panel(ui,Vector2.Zero,new(268,122),new Color(UiPalette.Surface));strategyPanel.Visible=false;
        LabelAt(strategyPanel,"AI strategy",new(8,6),new(252,22),12);
        foreach(var button in new[]{unitAiLevelButton,retreatPolicyButton,holdControlButton})button.Reparent(strategyPanel);
        unitAiLevelButton.Position=new(8,34);unitAiLevelButton.Size=new(252,24);
        retreatPolicyButton.Position=new(8,62);retreatPolicyButton.Size=new(252,24);
        holdControlButton.Position=new(8,90);holdControlButton.Size=new(252,24);
        // Draw through the overlay's own canvas so the radar stays above the sidebar background.
        radarLayer=new Control{MouseFilter=Control.MouseFilterEnum.Ignore};ui.AddChild(radarLayer);
        radarLayer.Draw+=()=>{long start=System.Diagnostics.Stopwatch.GetTimestamp();DrawMinimap(radarLayer);RecordDrawPhase("minimap",start);};
        SelectCatalog(CatalogSection.Structures);
    }
    private void UpdateManualControls(bool hasTroops,bool unavailable)
    {
        moveControlButton.TooltipText=Loc.T("Move: travel to the destination; do not stop to chase enemies.");
        attackControlButton.TooltipText=Loc.T("Attack-move: stop and fight visible enemies along the route, then continue.");
        guardControlButton.TooltipText=Loc.T("Guard: defend within 3 tiles of this position and return after contact ends.");
        stopControlButton.TooltipText=Loc.T("Stop: clear queued orders and hold here; fire only within weapon range.");
        armyControlButton.TooltipText=Loc.T(SelectionShortcuts);
        foreach(var button in new[]{moveControlButton,attackControlButton,stopControlButton,guardControlButton,deployControlButton,scatterControlButton,strategyButton})
        {button.Visible=hasTroops;button.Disabled=unavailable||!hasTroops;}
        deployControlButton.Disabled=unavailable||!SelectedTroops().Any(u=>u.Kind is Kind.Artillery or Kind.Atlas);
        if(!hasTroops||unavailable)strategyPanel.Visible=false;
        guardControlButton.TooltipText=Loc.T(sim.ParticipantRulesRevision>=23?
            "Guard: defend within 3 tiles of this position and return after contact ends.":"Guard: hold here and allow local defensive reactions.");
        controlState.Visible=hasTroops;
        var troops=SelectedTroops();
        int manual=troops.Count(u=>u.LockUntil>sim.Time),guard=troops.Count(u=>u.Guarding||u.LockUntil<=sim.Time&&u.Action=="hold"&&u.Reason=="Guarding position");
        controlState.Text=Loc.F("Manual {0} / Guard {1} / Auto {2}",manual,guard,troops.Length-manual-guard);
        foreach(var (button,section) in new[]{(buildModeButton,CatalogSection.Structures),(defenseModeButton,CatalogSection.Defenses),(infantryModeButton,CatalogSection.Infantry),(trainModeButton,CatalogSection.Vehicles)})
        {button.ToggleMode=true;button.SetPressedNoSignal(catalogSection==section);}
    }
}
