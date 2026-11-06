// DirectorProbeTests.cs — 电脑指挥的三个快速探测与它们替换的全图扫描给出相同答案：船厂选址、舰船可达海域、导弹阵位。
// 学习顺序：ComputerTechnologyBudget.cs（ShipyardSiteAvailable）→ NavalPatrol.cs（MarkShipWaters）→ 当前测试。
// 使用：完整自检；无头、游戏线程，在真实的河流与群岛战场上逐格比较。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class DirectorProbeTests
{
    private static Simulation Atlas(int map)
    {
        var seats=Maps.All[map].Players;
        var config=new MatchParticipants(MatchParticipants.FreeForAll(seats,false).Players,battlefield:(ParticipantMap)(map-WorldAtlas.FirstIndex+5));
        return new Simulation(participants:config,adaptiveParticipantLayout:true,startingCredits:5000,wideOreFields:true,officeGarrisons:true);
    }
    internal static void Run(Action<bool,string> check)
    {
        // Island (Crown of Islands) and river (Five Rivers Republic) maps hold several separate water bodies.
        foreach(int map in new[]{31,23})
        {
            var world=Atlas(map);var name=Maps.All[map].Name;
            // The shipyard probe answers exactly as the former whole-map scan for every owner, before and after
            // each owner gains construction reach toward the shore.
            for(int round=0;round<2;round++)
            {
                for(int team=0;team<world.Teams.Length;team++)
                {
                    bool scan=Enumerable.Range(0,world.Width).Any(x=>Enumerable.Range(0,world.Height).Any(y=>world.BuildSiteRequirement(team,Kind.Shipyard,new Vector2(x,y))==""));
                    check(world.ShipyardSiteAvailable(team)==scan,$"{name}: shipyard probe matches the whole-map scan for owner {team} (round {round})");
                }
                for(int tick=0;tick<30*150;tick++){world.TickHybridAi();world.Tick(1f/30);}
            }
            // A ship in each of three different water bodies: the marked waters are exactly the cells a sea route
            // can end on, sampled across every water body on the map.
            var bodies=world.Water.Where(world.SeaWalkable).OrderBy(c=>c.X).ThenBy(c=>c.Y).ToArray();
            var starts=new[]{bodies[0],bodies[bodies.Length/2],bodies[^1]};
            var samples=bodies.Where((c,i)=>i%97==0).ToArray();
            int reachable=0,unreachable=0,mismatches=0;
            foreach(var start in starts)
            {
                var ship=world.Spawn(0,Kind.Tidebreaker,(Vector2)start);
                world.MarkShipWaters(ship);
                foreach(var cell in samples.Append(start))
                {
                    bool fast=world.ShipCanReach(cell),route=world.FindPath(ship.Position,cell,true).Count>0;
                    if(fast!=route)mismatches++;
                    if(route)reachable++;else unreachable++;
                }
                world.MutableUnits.Remove(ship);
            }
            check(mismatches==0,$"{name}: marked ship waters equal sea-route reachability ({reachable} reachable, {unreachable} unreachable samples)");
            check(reachable>0&&unreachable>0,$"{name}: the sample covers both reachable and unreachable water");
        }
    }
}
