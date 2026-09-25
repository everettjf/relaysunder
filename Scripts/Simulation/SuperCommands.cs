// SuperCommands.cs — 解析开发超级命令并在世界中执行。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ExecuteSuperCommand。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;

namespace SignalFront;
// 本分文件负责：解析开发超级命令并在世界中执行；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public const int MoneyCommandAmount=10000;
    public bool FastProduction;
    public bool ExecuteSuperCommand(string command,int owner)
    {
        if(Finished||owner!=LocalHumanOwner||owner>=Teams.Length||
            (Participants!=null&&!Lifecycle!.CanIssueLocal(owner)))return false;
        if(string.Equals(command.Trim(),"/fast",StringComparison.OrdinalIgnoreCase))
        {
            FastProduction=!FastProduction;
            if(Recording)Replay.Add(new(TickIndex,owner,"cheat-fast",FastProduction?1:0,0,0,"Fast command",false){Owner=owner});
            return true;
        }
        if(!string.Equals(command.Trim(),"/money",StringComparison.OrdinalIgnoreCase))return false;
        Teams[owner].Credits+=MoneyCommandAmount;
        if(Recording)Replay.Add(new(TickIndex,owner,"cheat-money",MoneyCommandAmount,0,0,"Money command",false){Owner=owner});
        return true;
    }
}
