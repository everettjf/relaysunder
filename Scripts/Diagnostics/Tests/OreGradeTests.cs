// OreGradeTests.cs — 回归验证矿石品位的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
namespace SignalFront;
// Every deposit used to be worth exactly 8,000, so a map held 32,000-64,000 in total and nothing distinguished a
// rich field from a poor one. Deposits now carry a grade - 4,000, 8,000 or 14,000 - assigned from the map's
// geometry. These checks keep the assignment honest on all three axes that matter: the home field must stay the
// value the rest of the balance was measured against, the middle must be worth taking, and no spawn slot may end
// up with more ore than another.
internal static class OreGradeTests
{
    /// <summary>回归验证矿石品位的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        check(Ore.PoorAmount<Ore.StandardAmount&&Ore.StandardAmount<Ore.RichAmount,"Ore grades are ordered poor < standard < rich");
        var gradesSeen=new System.Collections.Generic.HashSet<OreGrade>();
        foreach(var map in Maps.All.Take(WorldAtlas.FirstIndex))
        {
            int index=Array.IndexOf(Maps.All,map);
            var sim=new Simulation(index){ComputerEnabled=false};
            if(sim.Ores.Count!=map.Ore.Length){check(false,$"Ore {map.Name}: every map deposit is instantiated");continue;}
            var home=sim.Ores.Take(sim.Teams.Length).ToArray();
            check(home.All(ore=>ore.Grade==OreGrade.Standard&&ore.Amount==Ore.StandardAmount),
                $"Ore {map.Name}: each side's home field stays standard at {Ore.StandardAmount}");
            check(sim.Ores.Any(ore=>ore.Grade==OreGrade.Rich),
                $"Ore {map.Name}: the contested middle is worth taking");
            check(sim.Ores.Sum(ore=>ore.Amount)>=sim.Ores.Count*Ore.StandardAmount,
                $"Ore {map.Name}: grading raises the map total, never lowers it");
            foreach(var ore in sim.Ores)
            {
                gradesSeen.Add(ore.Grade);
                int expected=ore.Grade switch
                {
                    OreGrade.Rich=>Ore.RichAmount,OreGrade.Poor=>Ore.PoorAmount,_=>Ore.StandardAmount
                };
                check(ore.Amount==expected,$"Ore {map.Name}: amount matches the grade");
            }
            // Fairness: with the deposits mirrored, each side must be able to reach the same graded total. The
            // comparison is by distance to the two cores, which is what decides who can mine what.
            var first=sim.Base(0).Position;var second=sim.Base(1).Position;
            int nearFirst=sim.Ores.Where(ore=>ore.Position.DistanceTo(first)<=ore.Position.DistanceTo(second)).Sum(ore=>ore.Amount);
            int nearSecond=sim.Ores.Where(ore=>ore.Position.DistanceTo(second)<ore.Position.DistanceTo(first)).Sum(ore=>ore.Amount);
            check(nearFirst==nearSecond,$"Ore {map.Name}: both halves hold the same graded total ({nearFirst} vs {nearSecond})");
        }
        check(gradesSeen.Count==3,"Every ore grade appears on at least one map");
    }
}
