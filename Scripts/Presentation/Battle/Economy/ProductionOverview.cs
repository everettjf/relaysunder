// ProductionOverview.cs — 汇总生产线并支持定位生产建筑。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：RefreshProductionOverview、LocateProduction。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// 本分文件负责：汇总生产线并支持定位生产建筑；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly Dictionary<Kind,int> progressProducers=new();
    private readonly Dictionary<Kind,int> queuedByKind=new();
    private readonly Dictionary<Kind,Unit> activeByKind=new();
    private readonly Dictionary<Button,Label> queueBadges=new();
    private Simulation? productionOverviewWorld;
    private Button locateProductionButton=null!;
    private void RefreshProductionOverview()
    {
        if(productionOverviewWorld!=sim){productionOverviewWorld=sim;progressProducers.Clear();}
        queuedByKind.Clear();activeByKind.Clear();
        foreach(var producer in sim.Units.Where(u=>u.Team==LocalOwner&&u.Alive&&u.Building))
        {
            foreach(var job in producer.Queue)queuedByKind[job.Kind]=queuedByKind.GetValueOrDefault(job.Kind)+1;
            if(producer.Queue.Count==0)continue;
            var kind=producer.Queue[0].Kind;
            if(!activeByKind.TryGetValue(kind,out var current)||progressProducers.GetValueOrDefault(kind,-1)==producer.Id||
                (progressProducers.GetValueOrDefault(kind,-1)!=current.Id&&producer.Id<current.Id))activeByKind[kind]=producer;
        }
        foreach(var pair in activeByKind)progressProducers[pair.Key]=pair.Value.Id;
    }
    private Unit? QueueProducer=>SelectedBuilding()??
        (lastRecruitWorld==sim&&lastRecruitProducer?.Alive==true?lastRecruitProducer:null);
    private void LocateProduction()
    {
        var producer=QueueProducer;
        if(producer==null||!running||sim.Finished||IsParticipantSpectator)return;
        camera.Offset+=battleCenter-Project(producer.Position);ClampBattleCamera();
        selection.ClearTargets();selected.Add(producer.Id);
    }
}
