using System;
using System.Linq;
namespace SignalFront;
public enum OpponentDifficulty { Standard, Relaxed, Veteran }
public sealed record PressureProfile(string Name,float DirectorInterval,float RecruitAt,int ArmyTarget,int QueueDepth,float SupportAt,string Description);
public static class Difficulties
{
    public static PressureProfile Get(OpponentDifficulty difficulty)=>difficulty switch
    {
        OpponentDifficulty.Relaxed=>new("Relaxed",6,60,12,1,240,"Slower buildup; 12-unit army target; support after 4 minutes."),
        OpponentDifficulty.Veteran=>new("Veteran",1.5f,20,Simulation.UnitCap,2,150,$"Faster buildup; up to {Simulation.UnitCap} units; deeper queues; support after 2:30."),
        _=>new("Standard",3,35,Simulation.UnitCap,1,180,$"Normal buildup; up to {Simulation.UnitCap} units; support after 3 minutes.")
    };
}
public sealed partial class Simulation
{
    public OpponentDifficulty Difficulty=OpponentDifficulty.Standard;
    public int ReservedMobileCount(int team)=>MobileCount(team)+Units.Where(u=>u.Team==team&&u.Alive).Sum(u=>u.Queue.Count);
}
