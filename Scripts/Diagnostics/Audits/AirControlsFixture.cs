// AirControlsFixture.cs — 构造可重复的空军控制操作场景。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：StartAirControlsFixture。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;

// 本分文件负责：构造可重复的空军控制操作场景；与同名 partial 类型共享状态。
public partial class Main
{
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
