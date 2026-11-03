// ScoutStandingOrders.cs — 使用公共位置与已探索地图分配互不重复的侦察目的地。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickScoutStandingOrder。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：使用公共位置与已探索地图分配互不重复的侦察目的地；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private void TickScoutStandingOrder(Unit scout,bool critical)
    {
        if(scout.Kind!=Kind.Wisp||critical)return;
        bool localMission=scout.Source=="Rules"&&scout.Action=="scout";
        bool idle=scout.Action=="hold"&&scout.Source is "Pending" or "Rules";
        bool rallied=scout.Source=="Rally"&&scout.Action=="move"&&scout.Path.Count==0;
        if(!idle&&!rallied&&!localMission)return;
        AssignScoutSector(scout,localMission,rallied);
    }
    // Split from the per-tick checks above so they allocate nothing: Reachable and the queries capture the
    // scout, and C# allocates that capture on entry to the method that declares it.
    private void AssignScoutSector(Unit scout,bool localMission,bool rallied)
    {
        if(localMission&&scout.Path.Count>0)
        {
            if(scout.AiLevel>=1&&Time>=scout.RepathAt)
            {
                scout.RepathAt=Time+1.2f;
                var route=ScoutRoute(scout,scout.Goal);
                if(route.Count==0)RuleOrder(scout,"hold",scout.Position,"Reconnaissance: no safe route through observed air defenses");
                else scout.Path=route;
            }
            return;
        }
        if(scout.AiLevel>=1&&Time<scout.RepathAt)return;
        if(scout.AiLevel>=1)scout.RepathAt=Time+1.2f;
        var routes=new System.Collections.Generic.Dictionary<int,System.Collections.Generic.List<Vector2>>();
        bool Reachable(ScoutSite s)
        {
            if(scout.AiLevel<1)return true;
            var route=ScoutRoute(scout,new(s.x,s.y));routes[s.id]=route;return route.Count>0;
        }
        // Use public locations and our explored map only, never hidden enemy data.
        // Reserve destinations already assigned to another friendly scout.
        var reserved=Units.Where(u=>u.Ready&&u.Team==scout.Team&&u.Id!=scout.Id&&u.Kind==Kind.Wisp&&u.Action=="scout"&&u.Path.Count>0)
            .Select(u=>u.Target).ToHashSet();
        var site=ScoutSites().Where(s=>!IsExplored(scout.Team,new(s.x,s.y))&&!reserved.Contains(s.id))
            .OrderBy(s=>scout.Position.DistanceSquaredTo(new Vector2(s.x,s.y))).ThenBy(s=>s.id).FirstOrDefault(Reachable);
        bool patrol=false;
        if(site==null&&scout.AiLevel>=1)
        {
            var sectors=ScoutSites();
            // Rotate through public sectors; current vision, not enemy positions, drives revisits.
            int previous=System.Array.FindIndex(sectors,s=>s.id==scout.Target);
            site=Enumerable.Range(1,sectors.Length).Select(i=>sectors[(previous+i+sectors.Length)%sectors.Length])
                .FirstOrDefault(s=>!reserved.Contains(s.id)&&!IsVisible(scout.Team,new(s.x,s.y))&&Reachable(s));
            patrol=site!=null;
        }
        if(site!=null)
        {
            Order(scout,"scout",site.id,new(site.x,site.y),patrol?"Reconnaissance patrol: refresh sector visibility":"Local reconnaissance: explore uncharted sector");scout.Source="Rules";
            if(scout.AiLevel>=1)scout.Path=routes[site.id];
        }
        else if(localMission||rallied)RuleOrder(scout,"hold",scout.Position,"Reconnaissance sectors explored or assigned");
    }
}
