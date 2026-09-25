// NavalControlsAudit.cs — 检查海军选择、命令与界面状态。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditNavalControls。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：检查海军选择、命令与界面状态；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditNavalControls()
    {
        sim=new Simulation(2,expandedMap:false){ComputerEnabled=false};sim.Teams[0].Credits=5000;
        sim.Spawn(0,Kind.Factory,new(4,10));sim.Spawn(0,Kind.PowerPlant,new(4,13));
        selected.Clear();placing=null;paused=false;camera.Zoom=1;camera.Offset=Vector2.Zero;
        SelectCatalog(CatalogSection.Structures);UpdateEconomyUI();
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        var scroll=(ScrollContainer)buildList.GetParent();scroll.ScrollVertical=10000;
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        var button=buildButtons[Kind.Shipyard];
        if(button.Disabled||!scroll.GetGlobalRect().Encloses(button.GetGlobalRect()))throw new Exception("Shipyard build button unavailable or clipped");
        float credits=sim.Teams[0].Credits;button.EmitSignal(Button.SignalName.Pressed);
        EconomyInput(new InputEventMouseButton{Position=Project(new(1,5)),ButtonIndex=MouseButton.Left,Pressed=true});
        var yard=sim.Units.SingleOrDefault(u=>u.Kind==Kind.Shipyard);
        if(yard==null||placing!=null||sim.Teams[0].Credits!=credits-Content.Get(Kind.Shipyard).Cost)throw new Exception("Shipyard button placement failed");
        for(int i=0;i<630;i++)sim.Tick(1f/30);
        selected.Clear();selected.Add(yard.Id);UpdateEconomyUI();
        if(!details.Text.Contains("12 HP/sec")||!details.Text.Contains("water sets rally"))throw new Exception("Shipyard service panel missing naval instructions");
        var rally=new Vector2(5,2);
        EconomyInput(new InputEventMouseButton{Position=Project(rally),ButtonIndex=MouseButton.Right,Pressed=false});
        if(yard.Rally.DistanceTo(rally)>.01f)throw new Exception("Water rally input failed");
        EconomyInput(new InputEventMouseButton{Position=Project(new(5,8)),ButtonIndex=MouseButton.Right,Pressed=false});
        if(yard.Rally.DistanceTo(rally)>.01f||!lastEvent.Contains("navigable water"))throw new Exception("Invalid land rally was accepted or silently rejected");
        SelectCatalog(CatalogSection.Vehicles);UpdateEconomyUI();
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        var recruit=trainButtons[Kind.Tidebreaker];var list=(ScrollContainer)recruit.GetParent().GetParent();list.ScrollVertical=10000;
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        if(recruit.Disabled||!list.GetGlobalRect().Encloses(recruit.GetGlobalRect()))throw new Exception("Frigate recruit button unavailable or clipped");
        credits=sim.Teams[0].Credits;
        // Re-read the requirement at press time. The button's Disabled flag was refreshed before two awaited
        // frames, so a state change in between leaves a stale "enabled" button and this check failing with no
        // clue which condition moved - which is what happened on the release sweep and never in isolation.
        string ready=sim.RecruitmentRequirement(0,Kind.Tidebreaker,yard.Id);
        recruit.EmitSignal(Button.SignalName.Pressed);
        if(yard.Queue.Count!=1||yard.Queue[0].Kind!=Kind.Tidebreaker||sim.Teams[0].Credits!=credits-Content.Get(Kind.Tidebreaker).Cost)
            throw new Exception($"Frigate recruit button failed: requirementAtPress=\"{ready}\" queue={yard.Queue.Count} "
                +$"credits={sim.Teams[0].Credits} expected={credits-Content.Get(Kind.Tidebreaker).Cost} charged={credits-sim.Teams[0].Credits}");
        for(int i=0;i<750;i++)sim.Tick(1f/30);
        var ship=sim.Units.SingleOrDefault(u=>u.Kind==Kind.Tidebreaker);
        if(ship==null||ship.Goal.DistanceTo(rally)>.01f||!sim.SeaWalkable(Simulation.Cell(ship.Position)))throw new Exception("UI-produced frigate failed water launch/rally");
        GD.Print("NAVAL_CONTROLS_OK: shipyard button placement, service panel, water rally, invalid land feedback, frigate recruit and real launch");
    }
}
