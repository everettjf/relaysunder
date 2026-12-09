// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// PlateauTests.cs — 回归验证高地移动与视线的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
// Terrain height as a rule: high ground is walkable, a single-level step needs a ramp cell, a two-level
// step is a cliff whatever is next to it, and standing above the plain sees one tile further. This
// focused rule fixture builds its own ground through SetElevation; authored maps are checked separately.
public static class PlateauTests
{
    /// <summary>回归验证高地移动与视线的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(0,expandedMap:false){ComputerEnabled=false};
        sim.MutableUnits.Clear();sim.Rocks.Clear();sim.Water.Clear();
        // Both cores are required by the save format, so the fixture keeps one per team.
        sim.Spawn(0,Kind.Base,new(2,2));sim.Spawn(1,Kind.Base,new(21,17));
        var walker=sim.Spawn(0,Kind.Tank,new(6,10));
        sim.RefreshVision();
        // A two-level plateau reached by a two-cell ramp staircase on its western side.
        for(int x=9;x<=12;x++)for(int y=8;y<=12;y++)sim.SetElevation(new Vector2I(x,y),2);
        sim.SetElevation(new Vector2I(7,10),1,ramp:true);
        sim.SetElevation(new Vector2I(8,10),2,ramp:true);
        var edge=sim.Spawn(0,Kind.Tank,new(9,7));
        check(sim.ElevationAt(new Vector2I(10,10))==2&&sim.ElevationAt(new Vector2I(6,10))==0&&sim.IsRamp(new Vector2I(7,10)),
            "plateau: authored height and ramp cells are visible to the rules");
        check(!sim.HeightStep(new Vector2I(9,7),new Vector2I(9,8)),
            "plateau: a plain cell cannot step straight up a two-level cliff");
        check(sim.HeightStep(new Vector2I(6,10),new Vector2I(7,10))&&sim.HeightStep(new Vector2I(7,10),new Vector2I(8,10))
            &&sim.HeightStep(new Vector2I(8,10),new Vector2I(9,10)),
            "plateau: the ramp staircase joins the plain to the high ground one level at a time");
        check(!sim.CanMoveTo(edge,new Vector2(9,8)),"plateau: movement refuses a cliff step from the plain");
        check(sim.CanMoveTo(walker,new Vector2(7,10))&&sim.CanMoveTo(walker,new Vector2(6,9)),
            "plateau: ordinary plain movement and the first ramp step remain available");
        // Paths have to go round to the ramp when the cliff blocks the direct route.
        var up=sim.FindPath(walker.Position,new Vector2(10,10));
        check(up.Count>0,"plateau: a route to the top exists through the ramp");
        var previous=Simulation.Cell(walker.Position);int climbs=0;
        bool legal=true;
        foreach(var waypoint in up)
        {
            var cell=Simulation.Cell(waypoint);
            if(!sim.HeightStep(previous,cell))legal=false;
            if(sim.ElevationAt(cell)>sim.ElevationAt(previous))climbs++;
            previous=cell;
        }
        check(legal,"plateau: every step of the route is legal terrain height");
        check(climbs>0,"plateau: the route actually climbs onto the high ground");
        check(up[^1].DistanceTo(new Vector2(10,10))<1.5f,"plateau: the route ends on the plateau top");
        // A two-level step is refused even when both cells are walkable and adjacent, and a ramp next to a
        // cliff still joins the levels it touches.
        sim.SetElevation(new Vector2I(14,14),0);
        sim.SetElevation(new Vector2I(15,14),2);
        sim.SetElevation(new Vector2I(16,14),1,ramp:true);
        check(!sim.HeightStep(new Vector2I(14,14),new Vector2I(15,14)),"plateau: a two-level step is a cliff");
        check(sim.HeightStep(new Vector2I(15,14),new Vector2I(16,14)),"plateau: a ramp beside a cliff still joins one level");
        // High ground sees one tile further than the plain.
        var plain=new Simulation(0,expandedMap:false){ComputerEnabled=false};
        plain.MutableUnits.Clear();plain.Rocks.Clear();plain.Water.Clear();
        var lookout=plain.Spawn(0,Kind.Infantry,new(10,10));plain.RefreshVision();
        int before=Enumerable.Range(0,plain.Width*plain.Height).Count(i=>plain.Visible[0,i%plain.Width,i/plain.Width]);
        plain.SetElevation(new Vector2I(10,10),2);plain.RefreshVision();
        int after=Enumerable.Range(0,plain.Width*plain.Height).Count(i=>plain.Visible[0,i%plain.Width,i/plain.Width]);
        check(after>before,"plateau: high ground sees further than the plain ("+before+" -> "+after+")");
        // The H3 bonus reaches seven cardinal cells from a nonbuilding unit; a fixed six-cell scan
        // silently clipped this outer ring even though the radius formula promised it.
        plain.SetElevation(new Vector2I(10,10),3);plain.RefreshVision();
        check(plain.Visible[0,17,10],"plateau: H3 lookout reveals the seventh cardinal cell");
        // Elevation is map data rather than simulation state: a restored world takes its heights from the
        // map definition, so a fixture that injects them does not carry them through a save, while an
        // authored map does. Both halves are asserted here.
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(restored.ElevationAt(new Vector2I(10,10))==0,
            "plateau: injected elevation is fixture state, so a restored world uses the map's own heights");
        var authored=new Simulation(0,expandedMap:false){ComputerEnabled=false};
        var definition=Maps.All[0] with {Plateaus=new[]{new Plateau(4,4,3,3,2)},Ramps=new[]{new Vector2I(3,5)}};
        authored.ApplyMapElevation(definition);
        check(authored.ElevationAt(new Vector2I(5,5))==2&&authored.ElevationAt(new Vector2I(4,4))==2&&authored.IsRamp(new Vector2I(3,5)),
            "plateau: a map definition's plateaus and ramps reach the rules");
        check(!authored.HeightStep(new Vector2I(2,5),new Vector2I(4,5))&&authored.HeightStep(new Vector2I(2,5),new Vector2I(3,5)),
            "plateau: authored cliffs block and authored ramps join");
    }
}
