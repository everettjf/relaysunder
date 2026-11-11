// Difficulty.cs — 定义难度压力参数并保持旧存档中的枚举数值。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：Get。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
namespace SignalFront;
// Keep the archived numeric values stable for saved matches and replays.
public enum OpponentDifficulty { Standard, Relaxed, Veteran, Brutal }
/// <summary>难度对应的电脑压力参数。</summary>
public sealed record PressureProfile(string Name,float DirectorInterval,float RecruitAt,int ArmyTarget,int QueueDepth,float SupportAt,string Description);
/// <summary>按难度标识提供参数、名称和说明。</summary>
public static class Difficulties
{
    // Names and descriptions are translated at the accessor, so every screen (menu, debrief, save list,
    // tooltip) shows the same wording without each call site remembering to ask.
    public static PressureProfile Get(OpponentDifficulty difficulty)
    {
        PressureProfile profile=difficulty switch
        {
            // Standard and Veteran both reach the player's own army cap on purpose: the opponent must not
            // be capped below the player, so the two profiles differ in tempo rather than in army size.
            //
            // Slowing Standard's tempo was tried against a 720-1080 second target and reverted: it raised
            // the computer-versus-computer median from 434 to 503 seconds while LOWERING the scripted
            // player's median from 615 to 536, because a slower opponent is simply a weaker one. The two
            // metrics move in opposite directions under this lever, so pacing must be tuned against the
            // player-facing measurement in PlaytestSuite group F, never against the computer median.
            OpponentDifficulty.Relaxed=>new("Relaxed",6,60,12,1,240,"Slower buildup; 12-unit army target; support after 4 minutes."),
            OpponentDifficulty.Veteran=>new("Veteran",1.5f,20,Simulation.UnitCap,2,150,$"Faster buildup; up to {Simulation.UnitCap} units; deeper queues; support after 2:30."),
            OpponentDifficulty.Brutal=>new("Brutal",1,12,Simulation.UnitCap,3,110,$"Fastest buildup; up to {Simulation.UnitCap} units; three-deep queues; support after 1:50."),
            _=>new("Standard",3,35,Simulation.UnitCap,1,180,$"Normal buildup; up to {Simulation.UnitCap} units; support after 3 minutes.")
        };
        return profile with{Name=GameText.T(profile.Name),Description=GameText.T(profile.Description)};
    }
}
// 本分文件负责：定义难度压力参数并保持旧存档中的枚举数值；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public OpponentDifficulty Difficulty=OpponentDifficulty.Standard;
    /// <summary>The per-side limit on mobile units in this world, queued units included. 64 in every world before
    /// revision 35; from revision 35 it depends only on the number of sides, so it is the same for every participant
    /// and reproducible in a replay.</summary>
    public int ArmyCap => !Rules.LargerArmies ? UnitCap : Teams.Length switch { <= 2 => 96, 3 => 80, 4 => 72, _ => UnitCap };
    /// <summary>The difficulty's pressure parameters for this world: a profile that fields the full limit follows ArmyCap.</summary>
    public PressureProfile PressureFor(OpponentDifficulty difficulty)
    {
        var profile=Difficulties.Get(difficulty);
        return profile.ArmyTarget==UnitCap&&ArmyCap!=UnitCap?profile with{ArmyTarget=ArmyCap}:profile;
    }
    public int ReservedMobileCount(int team)=>MobileCount(team)+Units.Where(u=>u.Team==team&&u.Alive).Sum(u=>u.Queue.Count);
}
