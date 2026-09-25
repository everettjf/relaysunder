// ExpansionRecovery.cs — 通过正常建造与实际回收款恢复失去收入的扩张经济。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TryRecoverMiningExpansion。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：通过正常建造与实际回收款恢复失去收入的扩张经济；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    // Emergency macro recovery uses observed resources, normal construction and
    // actual salvage refunds. It does not issue or replace unit orders.
    private bool TryRecoverMiningExpansion(int team)
    {
        var miners=Units.Where(u=>u.Team==team&&u.Ready&&u.Kind==Kind.Harvester&&(u.Action=="harvest"||u.Source=="Rules"&&u.Action=="retreat")).ToArray();
        if(miners.Length==0||miners.Any(u=>u.Cargo>0))return false;
        if(Ores.Any(o=>IsExplored(team,o.Position)&&KnownOreAmount(team,o)!=0&&miners.Any(u=>InHarvestArea(u,o.Position))))return false;
        var fields=Ores.Where(o=>IsExplored(team,o.Position)&&KnownOreAmount(team,o)>0)
            .OrderBy(o=>o.Position.DistanceSquaredTo(Base(team).Position)).ToArray();
        if(fields.Length==0)return false;
        if(Units.Any(b=>b.Team==team&&b.Alive&&b.Kind==Kind.Refinery&&b.Construction>0&&fields.Any(o=>b.Position.DistanceTo(o.Position)<5)))return true;
        var surfaceThreats=Units.Where(u=>AreHostile(u.Team,team)&&u.Ready&&CanSee(team,u)&&Combat.Supports(Content.Get(u.Kind).Targets,CombatLayer.Ground)).ToArray();
        Vector2? site=null;
        foreach(var field in fields)
        {
            int minX=Math.Clamp((int)field.Position.X-4,0,Width-1),maxX=Math.Clamp((int)field.Position.X+4,0,Width-1);
            int minY=Math.Clamp((int)field.Position.Y-4,0,Height-1),maxY=Math.Clamp((int)field.Position.Y+4,0,Height-1);
            var candidates=from x in Enumerable.Range(minX,maxX-minX+1)
                           from y in Enumerable.Range(minY,maxY-minY+1)
                           let p=new Vector2(x,y)
                           where p.DistanceTo(field.Position)<5&&BuildSiteRequirement(team,Kind.Refinery,p)==""
                           orderby p.DistanceSquaredTo(field.Position),p.X,p.Y select p;
            var legalSites=candidates.ToArray();
            if(legalSites.Length==0)continue;
            // Reject disconnected fields once, rather than repeating a failed full-map
            // search for every possible building site on each director update.
            var reachableMiners=miners.Where(m=>Cell(m.Position)==Cell(field.Position)||FindPath(m.Position,field.Position).Count>0).ToArray();
            if(reachableMiners.Length==0)continue;
            foreach(var candidate in legalSites)
            {
                if(surfaceThreats.Any(e=>e.Position.DistanceTo(candidate)<=e.Range+1&&(e.Kind==Kind.Atlas||ClearShot(e.Position,candidate))))continue;
                var blocked=Cell(candidate);
                if(!reachableMiners.Any(m=>candidate.DistanceTo(field.Position)<=Math.Min(5,m.HarvestRadius)&&
                    (Cell(m.Position)==Cell(field.Position)||FindPath(m.Position,field.Position,excluded:blocked).Count>0)))continue;
                bool exit=new[]{Vector2.Right,Vector2.Down,Vector2.Left,Vector2.Up}.Select(d=>candidate+d*1.2f)
                    .Where(p=>Walkable(Cell(p))).Any(p=>Cell(p)==Cell(field.Position)||FindPath(p,field.Position,excluded:blocked).Count>0);
                if(exit){site=candidate;break;}
            }
            if(site.HasValue)break;
        }
        if(!site.HasValue)return false;
        int cost=Content.Get(Kind.Refinery).Cost;
        var salvage=Units.Where(b=>b.Team==team&&b.Ready&&b.Kind is Kind.Refinery or Kind.Turret or Kind.Factory or Kind.Barracks or Kind.DroneBay or Kind.Sentinel or Kind.PhotonArray or Kind.Aegis)
            .OrderBy(b=>b.Kind==Kind.Refinery?0:1).ThenByDescending(SalvageValue).ThenBy(b=>b.Id).ToArray();
        // Selling a base without enough recoverable capital would only destroy it.
        if(Teams[team].Credits+salvage.Sum(SalvageValue)<cost)return false;
        foreach(var building in salvage)
        {
            if(Teams[team].Credits>=cost)break;
            SellBuilding(building,out _);
        }
        return Build(team,Kind.Refinery,site.Value,out _);
    }
}
