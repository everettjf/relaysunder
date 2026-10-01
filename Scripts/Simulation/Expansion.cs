// Expansion.cs — 计算建造与采矿范围并执行电脑扩张规划。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：BuildAreas、AssignOreGrades、ExpandComputer。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：计算建造与采矿范围并执行电脑扩张规划；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public float CoreBuildRadius=>ExpandedMap?9:6.5f;
    public bool ExpandingBuildArea=true;
    // New/continued games give completed structures enough reach for spaced-out bases.
    // Recorded snapshots retain the prior radius so replay construction stays deterministic.
    public bool WideConstructionArea=true;
    public const float StructureBuildRadius=14f;
    public float CompletedStructureBuildRadius=>WideConstructionArea?StructureBuildRadius:9f;
    public System.Collections.Generic.IEnumerable<(Vector2 Center,float Radius)> BuildAreas(int team)
    {
        yield return (Base(team).Position,CoreBuildRadius);
        if(AreAllied(RelayOwner,team))yield return (RelayPosition,6);
        if(ExpandingBuildArea)
            foreach(var building in Units.Where(u=>u.Team==team&&u.Building&&u.Ready&&u.Kind is not (Kind.Base or Kind.Wall)))
                yield return (building.Position,CompletedStructureBuildRadius);
    }
    public bool InBuildArea(int team,Vector2 point)=>BuildAreas(team).Any(area=>point.DistanceSquaredTo(area.Center)<=area.Radius*area.Radius);
    // Ore grades come from the map's geometry instead of a hand-written table per map: the deposit beside a core
    // is that side's home field, anything inside the relay's forward construction radius is the contested prize,
    // and every other field is a flank or far field. Mirroring keeps this symmetric, so it cannot favour a spawn
    // slot, and a check in the rule suite verifies each side's graded total is identical.
    public const float HomeOreRadius=10f,RelayOreRadius=8f;
    private void AssignOreGrades()
    {
        var relay=RelayPosition;
        foreach(var ore in Ores)
        {
            float home=Enumerable.Range(0,Teams.Length).Min(team=>ore.Position.DistanceTo(Base(team).Position));
            float distanceToRelay=ore.Position.DistanceTo(relay);
            ore.Grade=distanceToRelay<=RelayOreRadius?OreGrade.Rich
                :home<=HomeOreRadius?OreGrade.Standard
                :distanceToRelay<home?OreGrade.Rich:OreGrade.Poor;
            ore.Amount=ore.Grade switch
            {
                OreGrade.Rich=>Ore.RichAmount,OreGrade.Poor=>Ore.PoorAmount,_=>Ore.StandardAmount
            };
        }
    }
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
