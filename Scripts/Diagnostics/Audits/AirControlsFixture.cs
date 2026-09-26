// AirControlsFixture.cs — 构造可重复的空军与办公楼系统输入操作场景。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：StartAirControlsFixture、StartOfficeControlsFixture。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;

// 本分文件负责：构造可重复的空军与驻军系统输入操作场景；与同名 partial 类型共享状态。
public partial class Main
{
    private bool traceOfficeControls;
    private int officeInputMotionCount;
    private string officeInputTracePath="";
    private void WriteOfficeInputTrace(string line)
    {
        // Exported macOS apps can suppress GD.Print. A process-specific temporary
        // file keeps native-event evidence available without changing user saves.
        System.IO.File.AppendAllText(officeInputTracePath,line+System.Environment.NewLine);
    }
    // Bounded native-event evidence for this manual fixture only. No events are
    // synthesized and no selection state is changed by tracing.
    private void TraceOfficeControlsInput(InputEvent input)
    {
        if(!traceOfficeControls||!airControlsFixture)return;
        if(input is InputEventMouseButton button)
        {
            officeInputMotionCount=0;
            WriteOfficeInputTrace($"OFFICE_INPUT_BUTTON button={button.ButtonIndex} pressed={button.Pressed} position={button.Position} mask={button.ButtonMask} dragging={dragging}");
        }
        else if(input is InputEventMouseMotion motion&&officeInputMotionCount++<8)
            WriteOfficeInputTrace($"OFFICE_INPUT_MOTION position={motion.Position} relative={motion.Relative} mask={motion.ButtonMask} dragging={dragging}");
    }
    // Leaves the normal input loop running: no synthetic Godot input events or
    // direct office commands are sent. The operator must click the real window.
    private async System.Threading.Tasks.Task StartOfficeControlsFixture()
    {
        TransitionBattle(new Simulation(21,officeGarrisons:true){ComputerEnabled=false},BattleMode.Live,"Office input fixture");
        airControlsFixture=true;traceOfficeControls=true;model=RulesOnlyModel;pauseWhenUnfocused=false;
        officeInputTracePath=System.IO.Path.Combine(System.IO.Path.GetTempPath(),$"ra7-office-input-{OS.GetProcessId()}.log");
        System.IO.File.WriteAllText(officeInputTracePath,"OFFICE_INPUT_TRACE_START\n");
        sim.MutableUnits.RemoveAll(u=>!u.Building);
        var office=sim.Offices.Where(o=>o.Plot.Capacity==2).OrderBy(o=>o.Plot.Position.DistanceSquaredTo(sim.RelayPosition)).First();
        var occupied=new System.Collections.Generic.List<Vector2>();
        foreach(var kind in new[]{Kind.Infantry,Kind.Infantry,Kind.Rocket,Kind.Tank})
        {
            var point=(from x in Enumerable.Range(-6,13) from y in Enumerable.Range(-6,13)
                let p=office.Plot.Entrance+new Vector2(x,y)
                let d=p.DistanceTo(office.Plot.Entrance)
                where d>=2&&d<=6&&sim.Walkable(Simulation.Cell(p))&&occupied.All(q=>q.DistanceTo(p)>=2.2f)
                orderby d,y,x select p).First();
            var unit=sim.Spawn(0,kind,point);occupied.Add(point);
            sim.Order(unit,"hold",-1,point,"System-input fixture",true);
            GD.Print($"OFFICE_INPUT_UNIT id={unit.Id} kind={kind} position={point}");
        }
        sim.RefreshVision();selected.Clear();running=true;paused=false;
        menu.Hide();sidebar.Show();status="Office input fixture";
        lastEvent="Select infantry, right-click the office, then select the office to evacuate. Tank can attack the empty office.";
        await ToSignal(GetTree().CreateTimer(1),SceneTreeTimer.SignalName.Timeout);
        GetWindow().Mode=Window.ModeEnum.Windowed;GetWindow().Size=new(1280,800);
        for(int i=0;i<3;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        camera.Zoom=1.5f;camera.Offset=Vector2.Zero;
        camera.Offset=battleCenter-SurfacePoint(office.Plot.Position)+new Vector2(0,60);
        RefreshTerrainStyle();GetWindow().GrabFocus();
        GD.Print($"OFFICE_INPUT_READY office={office.Plot.Id} capacity={office.Plot.Capacity} entrance={office.Plot.Entrance}");
    }
    private void StartAirControlsFixture()
    {
        airControlsFixture=true;sim=new Simulation(expandedMap:false){ComputerEnabled=false};
        sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Teams[0].Credits=3000;
        sim.Spawn(0,Kind.PowerPlant,new(3,12));sim.Spawn(0,Kind.Barracks,new(5,12));
        var bay=sim.Spawn(0,Kind.DroneBay,new(8,8));
        bool hornet=OS.GetCmdlineUserArgs().Contains("--hornet-controls-fixture");
        var scout=sim.Spawn(0,hornet?Kind.Hornet:Kind.Wisp,new(8,8));
        var guard=sim.Spawn(0,Kind.Infantry,new(7,9));
        sim.Rocks.Add(new(10,8));sim.RefreshVision();
        if(hornet)
        {
            sim.Rocks.Clear();
            var victim=sim.Spawn(1,Kind.Harvester,new(11,6));
            var sentinel=sim.Spawn(1,Kind.Sentinel,new(17,8));
            sim.RefreshVision();GD.Print($"HORNET_CONTROLS_FIXTURE target={victim.Id} defense={sentinel.Id}");
        }
        foreach(var unit in new[]{scout,guard})sim.Order(unit,"hold",-1,unit.Position,"Developer input fixture / manual",true);
        selected.Clear();selected.Add(scout.Id);running=true;paused=false;
        menu.Visible=false;sidebar.Visible=true;
        status="Developer fixture / model disabled";
        lastEvent="DEV INPUT FIXTURE: rock at (10,8). Test flight, rally and mixed selection. Saving disabled.";
        GD.Print($"AIR_CONTROLS_FIXTURE bay={bay.Id} scout={scout.Id} guard={guard.Id} rock=10,8");
    }
}
