// RadarAndOre.cs — 规则 revision 25：雷达站决定玩家能否看到战场地图，矿藏随时间再生。
// 学习顺序：Scripts/Simulation/SimulationEconomy.cs（EconomyTick）→ Scripts/Simulation/RuleCapabilities.cs → 当前文件。
// 使用方式：RadarOnline 只供表现层判断小地图；RegrowOre 在每步经济阶段运行，矿量随存档与世界哈希保存，无随机数。
// 阅读入口：RadarOnline、OreCapacity、RegrowOre。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;

// Two classic rules. A battlefield map is something a commander builds: without a working radar station the
// player's map stays dark, and a power shortage takes it down with everything else - the computer plays from its
// own vision and is unaffected. Ore is a renewable resource: a mined-out field slowly grows back towards what it
// held at the start, so late games are decided by holding fields rather than by the map running dry.
public sealed partial class Simulation
{
    public const int PoorRegrowth=3,StandardRegrowth=4,RichRegrowth=6;

    /// <summary>Whether this team's battlefield map works. Always true before revision 25.</summary>
    public bool RadarOnline(int team)=>!Rules.RadarStation||
        Efficiency(team)>=1&&Units.Any(u=>u.Team==team&&u.Alive&&u.Kind==Kind.Radar&&u.Ready&&u.DisabledUntil<=Time);

    public static int OreCapacity(Ore ore)=>ore.Grade switch{OreGrade.Poor=>Ore.PoorAmount,OreGrade.Rich=>Ore.RichAmount,_=>Ore.StandardAmount};

    // Once per second of simulation, every field below its starting size grows by a grade-dependent amount: a
    // rich seam recovers about 360 credits a minute, a standard one 240, a poor one 180.
    private void RegrowOre()
    {
        if(!Rules.OreRegrowth||TickIndex%30!=0)return;
        foreach(var ore in Ores)
        {
            int capacity=OreCapacity(ore);
            if(ore.Amount>=capacity)continue;
            int growth=ore.Grade switch{OreGrade.Poor=>PoorRegrowth,OreGrade.Rich=>RichRegrowth,_=>StandardRegrowth};
            ore.Amount=Math.Min(capacity,ore.Amount+growth);
        }
    }
}
