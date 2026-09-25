// PreviewTerrainTests.cs — 回归验证预览地形一致性的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;

// The tactical preview is a map of gameplay cells, not a second terrain ruleset. Check every cell
// and the visible objective markers against a fresh match on all shipped maps, including maps without
// elevation, so a later map or renderer change cannot quietly mislabel blocked or raised ground.
public static class PreviewTerrainTests
{
    /// <summary>回归验证预览地形一致性的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var preview=new BattlefieldPreview{Size=new Vector2(800,456)};
        try
        {
            for(int index=0;index<Maps.All.Length;index++)
            {
                var map=Maps.All[index];
                var wetlandSet=new System.Collections.Generic.HashSet<Vector2I>(map.Wetlands??Array.Empty<Vector2I>());
                var sim=new Simulation(index){ComputerEnabled=false};
                preview.Map=map;
                const float legend=26f,pad=10f;
                float cell=Mathf.Min((preview.Size.X-pad*2)/map.Width,(preview.Size.Y-legend-pad*2)/map.Height);
                var dimensions=new Vector2(map.Width,map.Height)*cell;
                var origin=new Vector2((preview.Size.X-dimensions.X)*.5f,pad+(preview.Size.Y-legend-pad*2-dimensions.Y)*.5f);
                Vector2 Marker(Vector2 world)=>origin+(world+Vector2.One*.5f)*cell;
                int wetlandCells=0,raisedCells=0,rampCells=0,checkedCells=0;
                for(int y=0;y<map.Height;y++)
                for(int x=0;x<map.Width;x++)
                {
                    var tile=new Vector2I(x,y);
                    var fact=preview.TerrainAt(tile);
                    if(fact is not { } shown || shown.GroundPassable!=sim.Terrain(tile)
                        || shown.Height!=sim.ElevationAt(tile)||shown.Ramp!=sim.IsRamp(tile)
                        || shown.Rock!=sim.Rocks.Contains(tile)||shown.DeepWater!=sim.Water.Contains(tile)
                        || shown.Wetland!=wetlandSet.Contains(tile)
                        || preview.CellAt(origin+(new Vector2(x,y)+Vector2.One*.5f)*cell)!=tile)
                        throw new Exception($"Preview/rules terrain mismatch on {map.Name} at {tile}");
                    if(shown.Wetland)wetlandCells++;
                    if(shown.Height>0)raisedCells++;
                    if(shown.Ramp)rampCells++;
                    checkedCells++;
                }
                check(preview.TerrainAt(new Vector2I(-1,0))==null&&preview.CellAt(origin-new Vector2(.5f,.5f))==null,
                    $"preview terrain {map.Name}: outside pixels and cells are not labelled as play space");
                var objectives=map.Ore.Concat(new[]{sim.Base(0).Position,sim.Base(1).Position,sim.RelayPosition});
                check(objectives.All(point=>preview.CellAt(Marker(point))==Simulation.Cell(point)),
                    $"preview terrain {map.Name}: ore, bases and relay markers point to their match cells");
                check(checkedCells==sim.Width*sim.Height,
                    $"preview terrain {map.Name}: every passability, height, ramp and wetland cell matches play ({raisedCells} raised, {rampCells} ramps, {wetlandCells} wet)");
            }
        }
        finally{preview.Free();}
    }
}
