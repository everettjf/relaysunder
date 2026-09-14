using Godot;
using System;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    public float CoreBuildRadius=>ExpandedMap?9:6.5f;
    public bool InBuildArea(int team,Vector2 point)=>point.DistanceTo(Base(team).Position)<=CoreBuildRadius || AreAllied(RelayOwner,team)&&point.DistanceTo(RelayPosition)<=6;
    public bool InHarvestArea(Unit miner,Vector2 point)=>point.DistanceTo(Base(miner.Team).Position)<=miner.HarvestRadius || Units.Any(b=>b.Team==miner.Team&&b.Kind==Kind.Refinery&&b.Ready&&point.DistanceTo(b.Position)<=Math.Min(5,miner.HarvestRadius));
    private void ExpandComputer(int team)
    {
        if(!AreAllied(RelayOwner,team)||Teams[team].Credits<650||!Has(team,Kind.Factory))return;
        var ore=Ores.Where(o=>IsExplored(team,o.Position)&&KnownOreAmount(team,o)>0&&!Units.Any(b=>b.Alive&&b.Team==team&&b.Kind==Kind.Refinery&&b.Position.DistanceTo(o.Position)<5)).OrderBy(o=>o.Position.DistanceTo(Base(team).Position)).FirstOrDefault();
        if(ore==null)return;
        var sites=Enumerable.Range(0,Width).SelectMany(x=>Enumerable.Range(0,Height).Select(y=>new Vector2(x,y))).Where(p=>p.DistanceTo(ore.Position)<5&&p.DistanceTo(ore.Position)>=2).OrderBy(p=>p.DistanceTo(ore.Position));
        foreach(var site in sites)if(Build(team,Kind.Refinery,site,out _))break;
    }
}
