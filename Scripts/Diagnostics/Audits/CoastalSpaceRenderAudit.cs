// CoastalSpaceRenderAudit.cs — 检查海岸地图的建设空间与实景表现。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditCoastalSpace。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：检查海岸地图的建设空间与实景表现；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditCoastalSpace(Func<string,Task> capture)
    {
        sim=new Simulation(5){ComputerEnabled=false};sim.MutableUnits.RemoveAll(u=>!u.Building);
        selected.Clear();model=RulesOnlyModel;paused=false;running=true;
        var home=sim.Base(0).Position;
        foreach(var entry in new[]{(Kind.Refinery,new Vector2(3,3)),(Kind.PowerPlant,new Vector2(3,-3)),
            (Kind.Barracks,new Vector2(-2,-3)),(Kind.Factory,new Vector2(-2,3)),
            (Kind.Sentinel,new Vector2(5,0)),(Kind.PowerPlant,new Vector2(-4,0)),(Kind.DroneBay,new Vector2(0,-6))})
            sim.Spawn(0,entry.Item1,home+entry.Item2);
        sim.Teams[0].Credits=2000;sim.RefreshVision();
        var sites=Enumerable.Range(0,sim.Width).SelectMany(x=>Enumerable.Range(0,sim.Height).Select(y=>new Vector2(x,y)))
            .Where(p=>p.DistanceTo(home)>6.5f&&sim.CanBuild(0,Kind.Shipyard,p)=="").ToArray();
        if(sites.Length==0)throw new Exception("No visible outer shoreline for native port preview");
        var site=sites.OrderBy(p=>p.DistanceSquaredTo(home)).First();
        camera.Zoom=1.6f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(home+Vector2.Up*2);
        placing=Kind.Shipyard;mouse=Project(site);UpdateEconomyUI();
        for(int i=0;i<3;i++){QueueRedraw();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        await capture("coastal-outer-port-preview");
        float credits=sim.Teams[0].Credits;
        _UnhandledInput(new InputEventMouseButton{Position=mouse,ButtonIndex=MouseButton.Left,Pressed=true});
        var yard=sim.Units.SingleOrDefault(u=>u.Team==0&&u.Kind==Kind.Shipyard);
        if(yard==null||yard.Position.DistanceTo(site)>.01f||placing!=null||credits-sim.Teams[0].Credits!=Content.Get(Kind.Shipyard).Cost)
            throw new Exception("Native outer port click did not place and pay for the previewed site");
        selected.Add(yard.Id);UpdateEconomyUI();QueueRedraw();
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        await capture("coastal-outer-port-building");
        GD.Print($"COASTAL_SPACE_RENDER_OK radius={sim.CoreBuildRadius} site={site} native click paid={credits-sim.Teams[0].Credits}");
    }
}
