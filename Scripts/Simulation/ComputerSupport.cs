// ComputerSupport.cs — 为电脑支援技能选择可见目标并计算施放预算。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：DefensiveSuppression、ComputerSupportTarget、ComputerSupportReserve。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：为电脑支援技能选择可见目标并计算施放预算；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public bool DefensiveSuppressionBudget=true;
    internal bool DefensiveSuppression(int team,Unit? target)=>DefensiveSuppressionBudget&&Teams[team].Faction==Faction.Resonance&&
        target is {Alive:true,Building:false,Armed:true}&&AreHostile(team,target.Team)&&CanSee(team,target)&&
        target.Position.DistanceSquaredTo(Base(team).Position)<MathF.Pow(7+SignalSuppressionRadius,2)&&
        Units.Count(u=>u.Team==team&&u.Ready&&!u.Building&&u.Armed&&u.Position.DistanceSquaredTo(target.Position)<=64)>=4;
    internal int SupportCastBudget(int team,Unit? target)=>DefensiveSuppression(team,target)?400:400+Math.Max(250,ComputerTechnologyReserve(team));
    internal Unit? ComputerSupportTarget(int team)
    {
        if(Finished||Time<Difficulties.Get(DifficultyFor(team)).SupportAt||Time<Teams[team].SupportReadyAt||
            Efficiency(team)<1||!Has(team,Kind.Refinery)||CountWithQueues(team,Kind.Harvester)<2||
            !Units.Any(u=>u.Team==team&&u.Ready&&u.Kind==Kind.Factory&&u.DisabledUntil<=Time))return null;
        if(Teams[team].Faction==Faction.Resonance&&Rules.SignalTechnology)
        {
            var threats=Units.Where(u=>AreHostile(u.Team,team)&&u.Ready&&!u.Building&&!u.Airborne&&u.Armed&&CanSee(team,u)).ToArray();
            // Coverage depends on the threatened unit, not on the candidate field center.
            // Cache it for this decision instead of repeating the whole army scan for every overlap.
            var coverage=new int[threats.Length];
            if(Rules.DefensiveSignalTargeting)
            {
                var tanks=Units.Where(a=>a.Ready&&a.Kind==Kind.Tank&&a.Faction==Faction.Resonance&&AreAllied(a.Team,team)).ToArray();
                for(int index=0;index<threats.Length;index++)
                {
                    var threat=threats[index];
                    foreach(var tank in tanks)
                        if(CanSee(tank.Team,threat)&&tank.Position.DistanceSquaredTo(threat.Position)<=tank.Range*tank.Range&&ClearWeaponLine(tank,threat))coverage[index]++;
                }
            }
            Unit? best=null;int bestCount=0,bestCoverage=0;
            foreach(var candidate in threats)
            {
                if(!Terrain(Cell(candidate.Position))||!Units.Any(a=>a.Ready&&a.Armed&&AreAllied(a.Team,team)&&a.Position.DistanceSquaredTo(candidate.Position)<=64))continue;
                int count=0,tankCoverage=0;
                for(int index=0;index<threats.Length;index++)
                    if(threats[index].Position.DistanceSquaredTo(candidate.Position)<=SignalSuppressionRadius*SignalSuppressionRadius)
                    {count++;tankCoverage+=coverage[index];}
                if(count<2)continue;
                if(best==null||count>bestCount||count==bestCount&&(tankCoverage>bestCoverage||tankCoverage==bestCoverage&&candidate.Id<best.Id))
                {best=candidate;bestCount=count;bestCoverage=tankCoverage;}
            }
            return best;
        }
        bool blackout=Teams[team].Faction==Faction.Veil;
        // Only current vision informs targeting; do not spend a field on already disabled buildings.
        return Units.Where(u=>AreHostile(u.Team,team)&&u.Ready&&u.Building&&u.Kind!=Kind.Wall&&CanSee(team,u)&&(!blackout||u.DisabledUntil<=Time))
            .OrderByDescending(u=>blackout?u.Kind==Kind.PowerPlant:u.Kind==Kind.Base)
            .ThenByDescending(u=>u.Kind==Kind.Factory).ThenBy(u=>u.Id).FirstOrDefault();
    }
    internal int ComputerSupportReserve(int team,Unit? target)
    {
        if(DefensiveSuppression(team,target))return 400;
        if(target==null||ComputerTechnologyReserve(team)>0||
            Units.Count(u=>u.Team==team&&u.Ready&&!u.Building&&u.Armed)<4)return 0;
        if(Units.Any(u=>AreHostile(u.Team,team)&&u.Ready&&!u.Building&&u.Armed&&CanSee(team,u)&&
            u.Position.DistanceSquaredTo(Base(team).Position)<49))return 0;
        // $400 for the cast and $250 left for operations. Lost vision or an emergency releases savings.
        return 650;
    }
}
