// CombinedArmsPlayer.cs — 为基准场景提供可重复的合成兵种玩家命令。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Tick。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;

// Diagnostic player policy. No spawned gifts, altered resources or hidden target knowledge.
// Invest in a bounded ground screen, relay expansion and air/naval/missile production.
internal static class CombinedArmsPlayer
{
    internal const string ShorelineOrder="Player benchmark flank by sea";
    internal static void Tick(Simulation sim,bool fortified=false,bool threatAware=false,bool seaRoute=false,bool landRoute=false)
    {
        const int team=0;
        int Count(Kind kind)=>sim.CountWithQueues(team,kind);
        var home=sim.Base(team).Position;
        var sites=Enumerable.Range(0,sim.Width).SelectMany(x=>Enumerable.Range(0,sim.Height).Select(y=>new Vector2(x,y))).ToArray();
        Kind? need=new[]{Kind.PowerPlant,Kind.Refinery,Kind.Barracks,Kind.Factory}
            .Where(k=>Count(k)==0).Select(k=>(Kind?)k).FirstOrDefault();
        if(need==null&&sim.Supply(team)<sim.Demand(team)+30&&
            !sim.Units.Any(u=>u.Team==team&&u.Alive&&u.Kind==Kind.PowerPlant&&!u.Ready))need=Kind.PowerPlant;
        // The two-turret screen was suspected of understating how long a defended match lasts, because
        // the standard opponent builds four. Raising it to match the opponent was measured and reverted:
        // the scripted player's median fell from 615 to 571 seconds, so the extra 400 credits bought
        // slower mobile production rather than a longer match. The instrument is not the explanation,
        // and this policy's numbers stay comparable with the recorded focus matches.
        if(need==null&&fortified&&sim.Time>=90&&Count(Kind.Turret)<2)need=Kind.Turret;
        if(need==null&&sim.Time>=90&&Count(Kind.DroneBay)==0)need=Kind.DroneBay;
        if(need==null&&!landRoute&&(seaRoute||sim.Time>=180)&&Count(Kind.Shipyard)==0&&
            sites.Any(p=>sim.BuildSiteRequirement(team,Kind.Shipyard,p)==""))need=Kind.Shipyard;
        var forwardOre=sim.Ores.Where(o=>sim.IsExplored(team,o.Position)&&sim.KnownOreAmount(team,o)>0&&
            !sim.Units.Any(u=>u.Team==team&&u.Alive&&u.Kind==Kind.Refinery&&u.Position.DistanceTo(o.Position)<5))
            .OrderBy(o=>o.Position.DistanceSquaredTo(home)).FirstOrDefault();
        bool expand=need==null&&sim.RelayOwner==team&&sim.Has(team,Kind.Factory)&&Count(Kind.Refinery)<2&&forwardOre!=null;
        var localOre=sim.Ores.Where(o=>sim.IsExplored(team,o.Position)&&sim.KnownOreAmount(team,o)>0)
            .OrderBy(o=>o.Position.DistanceSquaredTo(home)).FirstOrDefault();
        var anchor=expand?forwardOre!.Position:need==Kind.Refinery&&localOre!=null?localOre.Position:home+new Vector2(0,2);
        // Use the public map shoreline. Only the normal visible, legal construction sites
        // below may extend the economy towards it. The land comparison uses the same army.
        if(seaRoute&&!expand&&Count(Kind.Shipyard)==0&&sim.Water.Count>0)
        {
            var shore=sim.Water.OrderBy(p=>home.DistanceSquaredTo(p)).ThenBy(p=>p.X).ThenBy(p=>p.Y).First();
            if(need!=Kind.Refinery)anchor=shore;
            if(need==null&&Count(Kind.PowerPlant)<8&&!sim.Units.Any(u=>u.Team==team&&u.Building&&u.Alive&&!u.Ready))
                need=Kind.PowerPlant;
        }
        if(need==Kind.Turret)
        {
            var front=(sim.RelayPosition-home).Normalized();var flank=new Vector2(-front.Y,front.X);
            anchor=home+front*3.5f+flank*(Count(Kind.Turret)==0?-2:2);
        }
        if(expand)need=Kind.Refinery;
        // Only reserve for a legal site; unreachable shoreline/ore must not freeze recruitment.
        if(need.HasValue)
        {
            var observed=sim.Units.Where(u=>sim.AreHostile(u.Team,team)&&u.Ready&&u.Armed&&sim.CanSee(team,u)&&
                (Content.Get(u.Kind).Targets&CombatLayer.Ground)!=0).ToArray();
            var legal=sites.Where(p=>sim.BuildSiteRequirement(team,need.Value,p)=="")
                .Where(p=>!threatAware||!observed.Any(u=>u.Position.DistanceTo(p)<=u.Range+1&&(u.Kind==Kind.Atlas||sim.ClearShot(u.Position,p))))
                .Where(p=>!expand||p.DistanceTo(anchor)<5).OrderBy(p=>p.DistanceSquaredTo(anchor)).ToArray();
            if(need==Kind.Turret)
            {
                // Choose using the same explored-cell coverage the player can inspect.
                // Protect the central approach instead of placing behind a nearby ridge.
                var approach=sites.Where(p=>sim.IsExplored(team,p)&&sim.Terrain(Simulation.Cell(p))&&p.X>home.X&&
                    p.DistanceTo(home)<=6.5f&&Math.Abs(p.Y-home.Y)<=2).Select(Simulation.Cell).ToHashSet();
                legal=legal.OrderByDescending(p=>sim.DefenseCoverage(team,Kind.Turret,p).Count(c=>c.Clear&&approach.Contains(c.Cell))*20-p.DistanceSquaredTo(anchor)).ToArray();
            }
            if(legal.Length==0)need=null;
            else if(sim.Build(team,need.Value,legal[0],out _,external:true))need=null;
        }
        int reserve=need.HasValue?Content.Get(need.Value).Cost:0;
        bool missile=sim.Time>=180&&Count(Kind.Atlas)==0&&sim.Has(team,Kind.Factory)&&
            sim.Units.Any(u=>sim.AreHostile(u.Team,team)&&u.Ready&&u.Building&&sim.CanSee(team,u));
        if(missile)reserve=Math.Max(reserve,Content.Get(Kind.Atlas).Cost);
        foreach(var producer in sim.Units.Where(u=>u.Team==team&&u.Ready&&u.Building&&u.Queue.Count==0)
                    .OrderBy(u=>u.Kind==Kind.Refinery?0:u.Kind==Kind.Factory?1:u.Kind==Kind.Shipyard?2:3).ToArray())
        {
            Kind? recruit=producer.Kind switch
            {
                Kind.Refinery when producer==sim.PreferredMiningProducer(team)&&Count(Kind.Harvester)<(Count(Kind.Refinery)>1?4:2)=>Kind.Harvester,
                Kind.Barracks when Count(Kind.Infantry)<4=>Kind.Infantry,
                Kind.Barracks when Count(Kind.Rocket)<4=>Kind.Rocket,
                Kind.Factory when missile=>Kind.Atlas,
                Kind.Factory when Count(Kind.Medic)<1=>Kind.Medic,
                Kind.Factory when Count(Kind.Tank)<3=>Kind.Tank,
                Kind.Factory when Count(Kind.Artillery)<2=>Kind.Artillery,
                Kind.Shipyard when Count(Kind.Tidebreaker)<2=>Kind.Tidebreaker,
                Kind.DroneBay when Count(Kind.Wisp)<1=>Kind.Wisp,
                Kind.DroneBay when Count(Kind.Kestrel)<2&&sim.Units.Any(u=>sim.AreHostile(u.Team,team)&&u.Ready&&u.Airborne&&sim.CanSee(team,u))=>Kind.Kestrel,
                // Twelve raiders drained the proxy player's ore while its ground assault
                // stalled; a small air wing leaves room for the intended combined arms.
                Kind.DroneBay when Count(Kind.Hornet)<4=>Kind.Hornet,
                _=>null
            };
            if(recruit.HasValue&&sim.Teams[team].Credits>=Content.Get(recruit.Value).Cost+
                (recruit is Kind.Harvester or Kind.Atlas?0:reserve))sim.Enqueue(team,recruit.Value,producer.Id,out _,external:true);
        }
        // Send one rifle squad to the actual public relay objective; the normal capture
        // rules still require proximity, survival and eight uncontested seconds.
        if(sim.Time>=60&&sim.RelayOwner!=team&&!sim.Units.Any(u=>u.Team==team&&u.Ready&&u.Action=="capture"))
        {
            var scout=sim.Units.Where(u=>u.Team==team&&u.Ready&&u.Kind==Kind.Infantry)
                .OrderBy(u=>u.Position.DistanceSquaredTo(sim.RelayPosition)).FirstOrDefault();
            if(scout!=null)sim.Order(scout,"capture",20000,sim.RelayPosition,"Player benchmark relay expansion",true);
        }
        if(seaRoute)
        {
            foreach(var ship in sim.Units.Where(u=>u.Team==team&&u.Ready&&u.Seaborne&&u.Source!="Player"))
            {
                sim.MarkShipWaters(ship);
                var coast=sim.Water.Where(sim.SeaWalkable).Where(sim.ShipCanReach)
                    .OrderBy(p=>sim.Base(1).Position.DistanceSquaredTo(p)).ThenBy(p=>p.X).ThenBy(p=>p.Y).ToArray();
                if(coast.Length>0)sim.Order(ship,"advance",-1,coast[0],ShorelineOrder,true);
            }
        }
        if(SkirmishBenchmark.DefendPlayerBase(sim)||sim.Time<300)return;
        // Factory and barracks rally positions can be more than seven cells from the core on
        // large authored maps. Include that staging ring so the scripted assault actually
        // issues orders to the paid army it built, without taking over an ongoing advance.
        foreach(var unit in sim.Units.Where(u=>u.Team==team&&u.Ready&&u.Kind is Kind.Tank or Kind.Artillery or Kind.Rocket&&
            u.Hp>=u.MaxHp*.6f&&u.Position.DistanceSquaredTo(home)<256&&u.Action!="advance").ToArray())
            sim.Order(unit,"advance",-1,sim.Base(1).Position,"Player benchmark combined-arms assault",true);
    }
}
