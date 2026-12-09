// Tutorial.cs — 连接入门教学进度与场景界面。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：StartTutorial、UpdateTutorialUI。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：连接入门教学进度与场景界面；与同名 partial 类型共享状态。
public partial class Main
{
    private TutorialProgress? tutorial;
    private bool tutorialReleased;
    private void StartTutorial()
    {
        if(models.ItemCount==0){AddModelChoice(RulesOnlyModel);models.Select(0);}
        StartMatch(true);tutorial=new();tutorialReleased=false;tutorial.Initialize(sim);
        lastEvent=Loc.T("Guided training / no enemy attacks. Main menu exits training. Hover BUILD and RECRUIT buttons for roles, counters and service details.");
    }
    private void UpdateTutorial()=>tutorial?.Update(sim,selected,tutorialReleased,model==RulesOnlyModel);
    private void UpdateTutorialUI()
    {
        if(!running||tutorial==null||tutorial.Complete)return;
        var target = tutorial.Stage switch
        {
            2 => Kind.PowerPlant, 3 => Kind.Refinery, 5 => Kind.Barracks, 6 => Kind.Infantry,
            7 => Kind.Factory, 8 => Kind.Tank, _ => (Kind?)null
        };
        string instruction = Loc.T(TutorialProgress.Instructions[tutorial.Stage]);
        if(leftClickOrders && tutorial.Stage==1)instruction=Loc.T("Left-click clear ground a few tiles away to move your guards.");
        if(leftClickOrders && tutorial.Stage==9)instruction=Loc.T("Select rifle squads and left-click the central relay. Hold it for 8 seconds.");
        Button? tab = null, card = null;
        if (target is { } kind)
        {
            bool structure = Content.Buildings.Contains(kind);
            tab = structure ? buildModeButton : kind == Kind.Tank ? trainModeButton : infantryModeButton;
            card = structure ? buildButtons[kind] : trainButtons[kind];
            var name = structure ? Content.DisplayName(kind) : Factions.UnitName(kind,sim.Teams[LocalOwner].Faction);
            instruction = Loc.F("{0} → {1}: click the card.",tab.Text,name);
            if (structure && placing == kind)
                instruction = Loc.F("Place {0} on clear ground near your core.",name);
            else if (structure && SidebarConstruction && sim.Teams[LocalOwner].LaneKind[Simulation.StructureLane(kind)] == (int)kind)
                instruction = ConstructionLaneHint(kind);
            else if (structure && sim.Units.Any(u => u.Team == LocalOwner && u.Alive && u.Kind == kind && !u.Ready))
                instruction = Loc.F("{0} is under construction. Wait for it to finish.",name);
            else if (!structure && sim.Units.Any(u => u.Team == LocalOwner && u.Ready && u.Queue.Any(job => job.Kind == kind)))
                instruction = Loc.F("{0} queued. Watch the producer for deployment.",name);
        }
        if(tutorial.Stage==10&&model==RulesOnlyModel)instruction=Loc.T("Select an armed unit and press Q to release manual control. Local rules handle emergencies; issue movement and attack orders yourself in rules-only mode.");
        var title=Loc.T(TutorialProgress.Titles[tutorial.Stage]);
        feed.Text=Loc.F("Training {0}/11 · {1}",tutorial.Stage+1,title)+"\n"+instruction;
        feed.TooltipText=instruction;
        MarkTutorialControl(ref tutorialTabMark,tab);
        MarkTutorialControl(ref tutorialCardMark,card);
    }

    // A mark follows the real control, including scroll and visibility, without taking its clicks.
    private ReferenceRect? tutorialTabMark, tutorialCardMark;
    private static void MarkTutorialControl(ref ReferenceRect? mark, Button? target)
    {
        if (target == null) { mark?.Hide(); return; }
        if (mark == null)
        {
            mark = new ReferenceRect { EditorOnly=false, BorderColor=new Color(UiPalette.Orange),
                BorderWidth=2, MouseFilter=Control.MouseFilterEnum.Ignore };
            target.AddChild(mark);
        }
        else if (mark.GetParent() != target) mark.Reparent(target,false);
        else if (mark.Visible) return;
        mark.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        mark.Show();
    }
}
