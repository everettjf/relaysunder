// Crush.cs — 碾压：行驶中的重型履带车辆压过敌方步兵时将其消灭（规则 revision 35）。
// 学习顺序：Scripts/Simulation.cs（Tick 的阶段顺序）→ Scripts/Simulation/Crowding.cs（CrowdBucket、ResolveCrowding）→ 当前文件。
// 使用方式：Simulation 的分文件共享同一世界状态；ResolveCrush 在拥挤分离之后、每个模拟步调用一次，仅当 Rules.InfantryCrush 成立。
// 阅读入口：CanCrush、ResolveCrush。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
namespace SignalFront;

// Infantry was never an obstacle to a vehicle (Crowding.SolidVehicle excludes it), so a tank could drive straight
// through a rifle squad with nothing happening to either. Under revision 35 a heavy tracked vehicle that is driving
// kills hostile infantry under its hull. The pass runs after separation, on the positions the tick ends with, visits
// vehicles in id order and their victims in id order, and uses no randomness, so replays reproduce it. A vehicle
// that is parked, waiting for a route or blocked does not crush: only a hull that is travelling towards the soldier.
public sealed partial class Simulation
{
    // Centre distance in cells. The hull is about 1.7 cells wide; this is its inner half, so a soldier brushing a
    // track corner survives and one squarely in front does not.
    private const float CrushReach=.62f;
    private readonly List<Unit> crushVictims=new();

    /// <summary>Whether this kind crushes infantry under revision 35: battle tanks, prism tanks and harvesters.</summary>
    public static bool CanCrush(Kind kind)=>kind is Kind.Tank or Kind.PrismTank or Kind.Harvester;

    private void ResolveCrush()
    {
        // The buckets were last rebuilt for solid vehicles only by the separation passes; infantry is needed here.
        RebuildCrowdBuckets();
        crushVictims.Clear();
        foreach(var vehicle in Units)
        {
            if(!vehicle.Alive||!vehicle.Ready||vehicle.Building||vehicle.Airborne||vehicle.Seaborne||!CanCrush(vehicle.Kind)||vehicle.Path.Count==0)continue;
            var heading=vehicle.Path[0]-vehicle.Position;
            if(heading.LengthSquared()<.0001f)continue;
            heading=heading.Normalized();
            FindTrafficNeighbors(vehicle);
            foreach(var soldier in nearbyTraffic)
            {
                if(!soldier.Alive||!Content.IsInfantry(soldier.Kind)||!AreHostile(vehicle.Team,soldier.Team))continue;
                var offset=soldier.Position-vehicle.Position;
                if(offset.LengthSquared()>CrushReach*CrushReach)continue;
                // Under or ahead of the hull, never a soldier the vehicle has already passed.
                if(offset.LengthSquared()>.04f&&offset.Normalized().Dot(heading)<.2f)continue;
                if(ElevationAt(Cell(soldier.Position))!=ElevationAt(Cell(vehicle.Position)))continue;
                crushVictims.Add(soldier);
                crushAttackers[soldier.Id]=vehicle.Team;
            }
        }
        if(crushVictims.Count==0)return;
        crushVictims.Sort(static (left,right)=>left.Id.CompareTo(right.Id));
        foreach(var soldier in crushVictims)
            if(soldier.Alive)ApplyDamage(soldier,soldier.MaxHp*8,crushAttackers[soldier.Id]);
        crushAttackers.Clear();
    }
    private readonly Dictionary<int,int> crushAttackers=new();
}
