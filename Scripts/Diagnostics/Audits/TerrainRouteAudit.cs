// TerrainRouteAudit.cs — 检查地形中的可达路线与移动约束。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
namespace SignalFront;

// A normal scripted-player skirmish on the shipped snow map, replayed with only elevation and
// ramp data removed. No units, resources, rock, water, orders or AI policy are changed.
internal static class TerrainRouteAudit
{
    internal static void Run(SceneTree tree)
    {
        try
        {
            int mapIndex=Array.FindIndex(Maps.All,candidate=>candidate.Style==TerrainStyle.Snow&&
                candidate.Plateaus?.Any(plateau=>plateau.Level>=2)==true);
            if(mapIndex<0)throw new Exception("No shipped snow highland map exists for route audit");
            var map=Maps.All[mapIndex];
            var authoredTop=(map.Plateaus??Array.Empty<Plateau>()).Where(p=>p.Level==2)
                .SelectMany(p=>Enumerable.Range(p.X,p.Width).SelectMany(x=>Enumerable.Range(p.Y,p.Height)
                    .Select(y=>new Vector2I(x,y)))).ToHashSet();
            foreach(var faction in new[]{Faction.Bastion,Faction.Veil})
            {
                List<Vector2I>? authoredRoute=null;
                bool authoredRouteUsesRamp=false;
                int authoredRampCrossings=0,authoredShotsFromTop=0,authoredDetours=0;
                foreach(bool flat in new[]{false,true})
                {
                    var enemy=faction==Faction.Bastion?Faction.Veil:Faction.Bastion;
                    var sim=new Simulation(mapIndex,faction,enemy){Difficulty=OpponentDifficulty.Standard};
                    if(flat){Array.Clear(sim.Elevation);Array.Clear(sim.RampCell);}
                    var route=sim.FindPath(new Vector2(12,30),new Vector2(36,30)).Select(Simulation.Cell).ToList();
                    if(route.Count==0)throw new Exception("Snow route audit found no land route");
                    if(!flat){authoredRoute=route;authoredRouteUsesRamp=route.Any(sim.IsRamp);}
                    var prior=new Dictionary<int,Vector2I>();
                    var plateauFootprintUnits=new HashSet<int>();
                    var crossingNorth=new HashSet<int>();
                    var crossingCenter=new HashSet<int>();
                    var crossingSouth=new HashSet<int>();
                    var shots=new HashSet<Shot>();
                    int plateauFootprintUnitTicks=0,rampCrossings=0,shotsFromTop=0,groundUnitTicks=0;
                    float commandAt=0;
                    while(!sim.Finished&&sim.Time<360)
                    {
                        if(sim.Time>=commandAt){CombinedArmsPlayer.Tick(sim);commandAt=sim.Time+3;}
                        sim.TickHybridAi();sim.Tick(1f/30);
                        foreach(var unit in sim.Units.Where(u=>u.Alive&&!u.Building&&!u.Airborne&&!u.Seaborne))
                        {
                            groundUnitTicks++;
                            var cell=Simulation.Cell(unit.Position);
                            if(authoredTop.Contains(cell)){plateauFootprintUnits.Add(unit.Id);plateauFootprintUnitTicks++;}
                            if(prior.TryGetValue(unit.Id,out var old))
                            {
                                if(sim.ElevationAt(cell)!=sim.ElevationAt(old))rampCrossings++;
                                if(unit.Team==0&&old.X<24&&cell.X>=24)
                                {
                                    if(cell.Y<22)crossingNorth.Add(unit.Id);
                                    else if(cell.Y>33)crossingSouth.Add(unit.Id);
                                    else crossingCenter.Add(unit.Id);
                                }
                            }
                            prior[unit.Id]=cell;
                        }
                        foreach(var shot in sim.Shots)
                            if(shots.Add(shot)&&!shot.FromAir&&sim.ElevationAt(Simulation.Cell(shot.From))>=2)shotsFromTop++;
                    }
                    if(!flat)
                    {
                        authoredRampCrossings=rampCrossings;
                        authoredShotsFromTop=shotsFromTop;
                        authoredDetours=crossingNorth.Count+crossingSouth.Count;
                    }
                    else if(authoredRoute==null||route.SequenceEqual(authoredRoute)||
                        !authoredRouteUsesRamp||authoredRampCrossings==0||
                        authoredShotsFromTop==0||authoredDetours==0)
                        throw new Exception($"Authored snow height no longer changes real {faction} battle routes");
                    GD.Print("TERRAIN_ROUTE_RESULT "+JsonSerializer.Serialize(new{
                        map=map.Name,faction=faction.ToString(),flat,seconds=Math.Round(sim.Time,1),
                        pathCells=route.Count,pathThroughPlateauFootprint=route.Count(authoredTop.Contains),
                        pathViaRamp=route.Count(sim.IsRamp),
                        samePathAsAuthored=flat&&route.SequenceEqual(authoredRoute??new List<Vector2I>()),
                        groundUnitTicks,plateauFootprintUnitTicks,plateauFootprintUnits=plateauFootprintUnits.Count,
                        rampCrossings,shotsFromTop,
                        crossingNorth=crossingNorth.Count,crossingCenter=crossingCenter.Count,crossingSouth=crossingSouth.Count,
                        finished=sim.Finished,winner=sim.Finished?sim.Winner:-1
                    }));
                }
            }
            GD.Print("TERRAIN_ROUTE_AUDIT_OK two factions, authored snow height changes natural battle routes versus diagnostic flat elevation");
            tree.Quit(0);
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
}
