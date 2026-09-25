using Godot;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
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
        selected.Clear();selected.Add(producer.Id);
    }
}
