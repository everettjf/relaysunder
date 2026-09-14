using Godot;
using System;
using System.Linq;

namespace SignalFront;

// Radial, open ground with equal starting resource distances. Separate from the
// archived two-player map catalogue so old saves retain their authored terrain.
public static class ParticipantBattlefield
{
    public static Vector2 Start(int count,int slot)=>new Vector2(32,32)+Vector2.FromAngle(Mathf.Tau*slot/count+Mathf.Pi)*23;
    public static MapDefinition Create(int count,ParticipantMap battlefield=ParticipantMap.Convergence)
    {
        if(count<2||count>6||!Enum.IsDefined(battlefield))throw new ArgumentOutOfRangeException();
        var starts=Enumerable.Range(0,count).Select(i=>Start(count,i)).ToArray();
        var ores=starts.Select(p=>p+(p-new Vector2(32,32)).Normalized()*5)
            .Concat(starts.Select(p=>new Vector2(32,32)+(p-new Vector2(32,32))*.5f)).ToArray();
        if(battlefield==ParticipantMap.TidalRing)
        {
            var water=Enumerable.Range(0,64).SelectMany(x=>Enumerable.Range(0,64)
                .Where(y=>new Vector2(x,y).DistanceSquaredTo(new(32,32))>=29*29)
                .Select(y=>new Vector2I(x,y))).ToArray();
            return new("Tidal Ring","A shared inland battlefield surrounded by a continuous naval route.",Array.Empty<Vector2I>(),ores,
                "746d50","81795b",Water:water,Width:64,Height:64,PlayerStart:starts[0],EnemyStart:starts[1],Relay:new(32,32),Style:TerrainStyle.Coast);
        }
        return new("Convergence","Equal starting sectors around a central relay.",Array.Empty<Vector2I>(),ores,
            "594b43","615249",Width:64,Height:64,PlayerStart:starts[0],EnemyStart:starts[1],Relay:new(32,32));
    }
}

public sealed partial class Simulation
{
    // Revision 0 reconstructs archived participant matches. New matches use revision 1.
    internal int ParticipantRulesRevision { get; set; }=1;
    internal bool RadialBuildSites {get=>Participants!=null&&ParticipantRulesRevision>=1;set=>ParticipantRulesRevision=value?1:0;}
    public MatchParticipants? Participants { get; }
    public ParticipantLifecycle? Lifecycle { get; }
    private readonly MapDefinition? participantMap;
    private readonly float[] directorTimes;
    public bool AreAllied(int first,int second)=>Participants?.AreAllied(first,second)??(first==second&&first>=0&&first<Teams.Length);
    public bool AreHostile(int first,int second)=>Participants?.AreHostile(first,second)??(first!=second&&first>=0&&second>=0&&first<Teams.Length&&second<Teams.Length);
    public bool IsComputer(int owner)=>ComputerEnabled&&(Lifecycle?.CanRunComputer(owner)??(owner==1&&!Finished));
    public OpponentDifficulty DifficultyFor(int owner)=>Participants?.Players[owner].Difficulty??Difficulty;
    // Public spawn locations, never hidden enemy resources or army strength.
    // Stable tie-breaks keep equal-distance choices reproducible.
    public Unit EnemyBase(int owner)=>Units.Where(u=>u.Kind==Kind.Base&&u.Alive&&AreHostile(owner,u.Team))
        .OrderBy(u=>StrategyFor(owner)?.Enemy==u.Team?0:1).ThenBy(u=>u.Position.DistanceSquaredTo(Base(owner).Position)).ThenBy(u=>u.Team).FirstOrDefault()??Base(owner);
    private bool SurrenderParticipant(int owner)
    {
        if(Lifecycle==null||Finished||!Lifecycle.IsActive(owner))return false;
        Base(owner).Hp=0;
        ResolveParticipantEliminations();
        return true;
    }
    private void ResolveParticipantEliminations()
    {
        if(Lifecycle==null)return;
        var losses=Participants!.Players.Where(p=>Lifecycle.IsActive(p.Id)&&!Base(p.Id).Alive).Select(p=>p.Id).ToArray();
        if(losses.Length==0)return;
        Lifecycle.EliminateBatch(losses);
        foreach(var owner in ModelStrategies.Where(p=>losses.Contains(p.Key)||losses.Contains(p.Value.Enemy)).Select(p=>p.Key).ToArray())ModelStrategies.Remove(owner);
        foreach(var unit in Units.Where(u=>losses.Contains(u.Team)))
        {
            unit.Hp=0;unit.Revision++;unit.Queue.Clear();unit.Orders.Clear();unit.Path.Clear();unit.Passengers.Clear();
        }
        if(RadialBuildSites&&Lifecycle.Outcome==MatchOutcome.Ongoing)
        {
            // Revision 1: persistent rule missions must not remain
            // aimed at a core that has just left a multi-owner match. Preserve locks
            // and explicit player/model tasks, and leave local combat targets alone.
            var lostCores=losses.Select(owner=>Base(owner).Position).ToArray();
            foreach(var unit in Units.Where(u=>u.Ready&&IsComputer(u.Team)&&u.Source=="Rules"&&u.Action=="advance"&&
                Time>=u.LockUntil&&lostCores.Any(p=>u.Goal.DistanceSquaredTo(p)<2.25f)))
                RuleOrder(unit,"advance",EnemyBase(unit.Team).Position,"Standing mission: retarget surviving enemy core");
        }
        // Shells already in flight retain their payload and original ownership.
        // Caster-bound powers are cancelled by their ordinary missing-caster check.
        if(RelayOwner>=0&&!Participants.Players.Any(p=>Lifecycle.IsActive(p.Id)&&AreAllied(p.Id,RelayOwner)))
        {RelayOwner=-1;RelayCapturing=-1;RelayProgress=0;}
        if(Lifecycle.Outcome==MatchOutcome.Ongoing)return;
        Finished=true;
        // Multi-participant winner is a representative owner; alliance is authoritative.
        // Draw uses count, outside all valid owner indices (classic two-player uses 2).
        Winner=Lifecycle.WinningAlliance is { } alliance?
            Participants.Players.First(p=>p.AllianceId==alliance&&Lifecycle.IsActive(p.Id)).Id:Teams.Length;
        EndReason=Loc.T("Command core destroyed");
    }
}
