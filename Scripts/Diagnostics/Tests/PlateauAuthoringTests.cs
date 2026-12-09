// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// PlateauAuthoringTests.cs — 回归验证高地地图设计的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// Authored elevation is map data, so it can be wrong in ways a unit test of the rule cannot see: a plateau
// over rock, a ramp that joins nothing, or a deposit walled off behind a cliff. These checks run over every
// shipped map that carries elevation and assert the geometry *and* that the map is still playable through the
// height rules: every deposit, the relay and the enemy base reachable, and every plateau top actually
// reachable, which is what makes "the ramps are the only way up" a statement about the rules rather than
// about the picture.
public static class PlateauAuthoringTests
{
    /// <summary>回归验证高地地图设计的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var authored=Maps.All.Select((map,index)=>(map,index)).Where(entry=>entry.map.Plateaus is {Length:>0}).ToArray();
        check(authored.Length>0,"plateau authoring: at least one shipped map carries authored elevation");
        foreach(var (map,index) in authored)
        {
            var sim=new Simulation(index,expandedMap:true){ComputerEnabled=false};
            int raised=Enumerable.Range(0,sim.Width*sim.Height).Count(cell=>sim.Elevation[cell]>=1);
            check(raised>0,$"plateau authoring {map.Name}: the map has raised ground the rules can see ({raised} cells at level 1+)");
            // 1. Elevation only ever raises walkable land, and never a cell the simulation treats as blocked.
            bool solid=Enumerable.Range(0,sim.Width).All(x=>Enumerable.Range(0,sim.Height).All(y=>
            {
                var cell=new Vector2I(x,y);
                return sim.ElevationAt(cell)==0||sim.Terrain(cell);
            }));
            check(solid,$"plateau authoring {map.Name}: elevation covers walkable land only, never rock or water");
            // 2. Every ramp joins two levels, so it is a way up rather than decoration.
            // A staircase's top step touches the plateau at the same level, so the property that matters is
            // that every ramp cell sits on a height boundary rather than the stricter "up and down": a ramp
            // surrounded by its own level is decoration, and the flood below proves the staircase connects.
            bool rampsOnBoundary=Enumerable.Range(0,sim.Width).All(x=>Enumerable.Range(0,sim.Height).All(y=>
            {
                var cell=new Vector2I(x,y);
                if(!sim.IsRamp(cell))return true;
                int here=sim.ElevationAt(cell);
                return new[]{Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right}
                    .Any(direction=>sim.ElevationAt(cell+direction)!=here);
            }));
            check(rampsOnBoundary,$"plateau authoring {map.Name}: every ramp cell sits on a height boundary rather than in flat ground");
            bool rampsRaised=Enumerable.Range(0,sim.Width).All(x=>Enumerable.Range(0,sim.Height).All(y=>
            {
                var cell=new Vector2I(x,y);
                return !sim.IsRamp(cell)||sim.ElevationAt(cell)>=1;
            }));
            check(rampsRaised,$"plateau authoring {map.Name}: every ramp cell is raised, so a flagged flat cell cannot pass as a ramp");
            check(rampsOnBoundary,$"plateau authoring {map.Name}: every ramp cell sits on a height boundary rather than in flat ground");
            // 3. The maps stay playable through the height rules: relay, enemy base and every deposit.
            for(int team=0;team<2;team++)
            {
                var baseUnit=sim.Units.First(u=>u.Team==team&&u.Kind==Kind.Base);
                check(sim.FindPath(baseUnit.Position,sim.RelayPosition).Count>0,
                    $"plateau authoring {map.Name}/team {team}: the relay is reachable through the ramps");
                check(sim.FindPath(baseUnit.Position,sim.Approach(sim.Base(1-team).Position,baseUnit.Position)).Count>0,
                    $"plateau authoring {map.Name}/team {team}: the enemy base is reachable through the ramps");
                var unreachable=sim.Ores.Where(ore=>sim.FindPath(baseUnit.Position,sim.Approach(ore.Position,baseUnit.Position)).Count==0).ToArray();
                check(unreachable.Length==0,
                    $"plateau authoring {map.Name}/team {team}: every deposit is reachable, including ore on the mesa"+(unreachable.Length>0?$" ({unreachable.Length} unreachable)":""));
            }
            // 4. Every high cell that is not itself a ramp can be reached from the plain, so a mesa is never
            //    a sealed ornament: flood the reachable set from the base and confirm each plateau cell is in it.
            var baseCell=Simulation.Cell(sim.Units.First(u=>u.Team==0&&u.Kind==Kind.Base).Position);
            var reached=new HashSet<Vector2I>{baseCell};
            var frontier=new Queue<Vector2I>();frontier.Enqueue(baseCell);
            while(frontier.Count>0)
            {
                var cell=frontier.Dequeue();
                foreach(var direction in new[]{Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right})
                {
                    var next=cell+direction;
                    if(!sim.Terrain(next)||reached.Contains(next))continue;
                    if(!sim.HeightStep(cell,next))continue;
                    reached.Add(next);frontier.Enqueue(next);
                }
            }
            var mesa=Enumerable.Range(0,sim.Width).SelectMany(x=>Enumerable.Range(0,sim.Height).Select(y=>new Vector2I(x,y)))
                .Where(cell=>sim.ElevationAt(cell)>=1).ToArray();
            check(mesa.All(reached.Contains),$"plateau authoring {map.Name}: every raised cell is reachable on foot through the ramps");
            // 5. A map may not quietly define more deposits than the simulation uses: the ore list is a fixed
            //    four slots filled from the map, so an extra entry would silently never appear in play.
            check(map.Ore.Length==sim.Ores.Count,
                $"plateau authoring {map.Name}: the map defines exactly the {sim.Ores.Count} deposits the simulation uses (found {map.Ore.Length})");
            // 6. Elevation is map data, so a restored world derives the same heights.
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
            check(Enumerable.Range(0,sim.Width).All(x=>Enumerable.Range(0,sim.Height).All(y=>
                    restored.ElevationAt(new Vector2I(x,y))==sim.ElevationAt(new Vector2I(x,y)))),
                $"plateau authoring {map.Name}: a restored world derives the same elevation from the map");
        }
        var marsh=Maps.All.Take(WorldAtlas.FirstIndex).Select((map,index)=>(map,index)).Single(entry=>entry.map.Style==TerrainStyle.Marsh);
        var marshSim=new Simulation(marsh.index,expandedMap:true){ComputerEnabled=false};
        var wet=(marsh.map.Wetlands??Array.Empty<Vector2I>()).ToHashSet();
        check(wet.Count>100&&wet.All(cell=>marshSim.Terrain(cell)&&!marshSim.Water.Contains(cell)),
            "wetland authoring: shallow pools are visible land, never navigable deep water or blocked rock");
        check(wet.All(cell=>wet.Contains(new Vector2I(marshSim.Width-1-cell.X,cell.Y))),
            "wetland authoring: pool masks mirror exactly for both teams");
    }
}
