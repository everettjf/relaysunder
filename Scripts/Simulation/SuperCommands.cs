using Godot;
using System;

namespace SignalFront;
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
