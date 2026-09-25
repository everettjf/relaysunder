// LargeMapTests.cs — 回归验证大地图的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json.Nodes;
using Godot;
namespace SignalFront;
/// <summary>回归验证大地图的正常路径与边界条件。</summary>
internal static class LargeMapTests
{
    /// <summary>回归验证大地图的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        check(Maps.All.Length>=6&&Maps.All[Maps.DefaultIndex].Width>=80,"Large map catalog offers six choices and defaults to a large battlefield");
        // Archived two-player layouts retain their historical symmetry and economy contracts.
        // The authored 2–6 player atlas is covered by WorldAtlasAudit.
        for(int index=Maps.LegacyCount;index<WorldAtlas.FirstIndex;index++)
        {
            var sim=new Simulation(index){ComputerEnabled=false};
            check(sim.Width*sim.Height>=4800&&sim.Base(0).Position.DistanceTo(sim.Base(1).Position)>=60,$"Large map {index}: at least 4800 cells and 60-tile base separation");
            check(sim.Units.All(u=>sim.Terrain(Simulation.Cell(u.Position)))&&sim.Ores.All(o=>sim.Walkable(Simulation.Cell(o.Position))),$"Large map {index}: starts and ore on usable land");
            foreach(int team in new[]{0,1})
            {
                var guard=sim.Units.First(u=>u.Team==team&&u.Kind==Kind.Infantry);
                check(sim.FindPath(guard.Position,sim.RelayPosition).Count>0&&Simulation.PathLength(guard.Position,sim.FindPath(guard.Position,sim.Approach(sim.Base(1-team).Position,guard.Position)))>=50&&sim.Ores.All(o=>sim.FindPath(guard.Position,o.Position).Count>0),$"Large map {index}/{team}: long enemy approach, relay and resource routes exist");
                check(!sim.CanSee(team,sim.Base(1-team))&&sim.KnownOreAmount(team,sim.Ores[team])==8000,$"Large map {index}/{team}: own ore known, enemy start concealed");
                sim.RelayOwner=team;sim.RefreshVision();
                check(sim.Ores.Skip(2).Count(o=>sim.InBuildArea(team,o.Position))>=2,$"Large map {index}/{team}: the relay unlocks at least two central deposits for forward construction");
            }
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
            check(restored.Width==sim.Width&&restored.Height==sim.Height&&restored.Water.SetEquals(sim.Water)&&restored.RelayPosition==sim.RelayPosition,$"Large map {index}: geometry survives save/load");
            if(sim.Water.Count>0)
            {
                // Generic naval fairness: both cores need a usable shore, and both fleets must be able
                // to reach each other by sea. The old fixed-coordinate check only worked on maps whose
                // ocean happened to cross y = 10.
                Vector2 NearestSea(Vector2 home)
                {
                    var best=home;float bestDistance=float.MaxValue;
                    foreach(var cell in sim.Water)
                    {
                        if(!sim.SeaWalkable(cell))continue;
                        float distance=((Vector2)cell).DistanceSquaredTo(home);
                        if(distance<bestDistance){bestDistance=distance;best=cell;}
                    }
                    return best;
                }
                Vector2 NearestYard(Vector2 home)
                {
                    var best=home;float bestDistance=float.MaxValue;
                    for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)
                    {
                        var cell=new Vector2I(x,y);if(!sim.Shoreline(cell))continue;
                        float distance=((Vector2)cell).DistanceSquaredTo(home);
                        if(distance<bestDistance){bestDistance=distance;best=cell;}
                    }
                    return best;
                }
                foreach(int team in new[]{0,1})
                    check(((Vector2)Simulation.Cell(NearestYard(sim.Base(team).Position))).DistanceTo(sim.Base(team).Position)<=26,
                        $"Large coast {index}/{team}: a shipyard shore is available near the home core");
                var fleetFrom=NearestSea(sim.Base(0).Position);var fleetTo=NearestSea(sim.Base(1).Position);
                check(Simulation.PathLength(fleetFrom,sim.FindPath(fleetFrom,fleetTo,true))>20f,
                    $"Large coast {index}: both fleets can reach each other by sea");
            }
            // Cover and water must give both sides the same ground. Shipped maps use a left-right
            // mirror or a half-turn rotation, so either is accepted, with a one-tile tolerance for
            // hand-placed ridgelines.
            var rockSet=new HashSet<Vector2I>(sim.Rocks);
            bool rockMirror=rockSet.All(r=>rockSet.Contains(new Vector2I(sim.Width-1-r.X,r.Y)));
            bool rockRotated=rockSet.All(r=>rockSet.Any(q=>Math.Abs(q.X-(sim.Width-1-r.X))<=1&&Math.Abs(q.Y-(sim.Height-1-r.Y))<=1));
            check(rockMirror||rockRotated,$"Large map {index}: cover is symmetric for both sides");
            var waterSet=new HashSet<Vector2I>(sim.Water);
            bool waterMirror=waterSet.All(w=>waterSet.Contains(new Vector2I(sim.Width-1-w.X,w.Y)));
            bool waterRotated=waterSet.All(w=>waterSet.Any(q=>Math.Abs(q.X-(sim.Width-1-w.X))<=1&&Math.Abs(q.Y-(sim.Height-1-w.Y))<=1));
            check(waterMirror||waterRotated,$"Large map {index}: water is symmetric for both sides");
            // Deposits are compared by count and by distance from each side's own core, which is the
            // fairness property that matters; a few shipped maps place them at different but
            // equidistant coordinates rather than exact mirror images.
            foreach(int team in new[]{0,1})
            {
                var home=sim.Base(team).Position;
                var mine=sim.Ores.Where(o=>team==0?o.Position.X<sim.Width*.5f:o.Position.X>sim.Width*.5f)
                    .Select(o=>Math.Round(o.Position.DistanceTo(home),1)).OrderBy(d=>d).ToArray();
                var theirs=sim.Ores.Where(o=>team==0?o.Position.X>sim.Width*.5f:o.Position.X<sim.Width*.5f)
                    .Select(o=>Math.Round(o.Position.DistanceTo(sim.Base(1-team).Position),1)).OrderBy(d=>d).ToArray();
                check(mine.SequenceEqual(theirs),$"Large map {index}/{team}: the two home economies are equidistant from their own core");
            }
            check(sim.Ores.Count>=4,$"Large map {index}: at least four deposits");
            foreach(int team in new[]{0,1})
            {
                var home=sim.Base(team).Position;int free=0;
                for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)
                    if(sim.Walkable(new Vector2I(x,y))&&((Vector2)new Vector2I(x,y)).DistanceTo(home)<=7)free++;
                check(free>=60,$"Large map {index}/{team}: the home sector has room to build");
            }
            var invalid=JsonNode.Parse(SaveGame.Encode(sim.Snapshot()))!;invalid["Version"]=2;
            bool rejected=false;try{SaveGame.Decode(invalid.ToJsonString());}catch(InvalidDataException){rejected=true;}
            check(rejected,$"Large map {index}: invalid legacy geometry rejected explicitly");
            var before=sim.Units.Where(u=>u.Kind==Kind.Harvester).ToDictionary(u=>u.Id,u=>u.Cargo);
            for(int tick=0;tick<900;tick++)sim.Tick(1f/30);
            check(sim.Units.Where(u=>u.Kind==Kind.Harvester).All(u=>u.Cargo>before[u.Id]),$"Large map {index}: both starting harvesters actually reach and collect ore");
        }
    }
}
