using System.Linq;

namespace SignalFront;

public sealed record LayaOpeningPlan(string Production,string Evidence);

// Conservative, versioned self-play prior. These two counters changed a loss
// into a win in the matched 5,000-credit, Standard/Balanced control matrix.
// Other settings stay on the full ordinary rules AI until measured.
public static class LayaOpeningBook
{
    public static LayaOpeningPlan? For(Simulation world,int owner,bool enabled)
    {
        var config=world.Participants;
        if(!enabled||config==null||config.Players.Count!=2||!config.Players[owner].RuleBaseline||!world.AdaptiveParticipantLayout||
            world.ParticipantRulesRevision!=20||config.Players[owner].SpawnSlot!=0||
            config.Players.Any(p=>p.Difficulty!=OpponentDifficulty.Standard||p.RuleSet!=RuleSet.Balanced))return null;
        int enemy=owner==0?1:0;
        if(config.Players[enemy].SpawnSlot!=1)return null;
        var own=config.Players[owner].Faction;var foe=config.Players[enemy].Faction;
        return (config.Battlefield,own,foe) switch
        {
            (ParticipantMap.Convergence,Faction.Veil,Faction.Bastion)=>
                new("armor","Matched controls: balanced lost at 333s; anti-vehicle won at 670s"),
            (ParticipantMap.MesaShelf,Faction.Bastion,Faction.Veil)=>
                new("armor","Matched controls: balanced lost at 612s; anti-vehicle won at 506s"),
            _=>null
        };
    }
}
