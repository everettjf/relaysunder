using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

// Recording owns its start state and hash schedule; presentation decides where to save the result.
internal sealed class ReplayRecorder(Func<SavedGame,string> encodeSnapshot)
{
    public bool Active { get; private set; }
    public int HashCount=>hashes.Count;
    private string? initialSnapshot;
    private string startedUtc="";
    private bool hybridRules;
    private readonly List<(int Tick,ulong Hash)> hashes=new();

    public void Start(Simulation world,string model,bool tactical,float gap,bool rules)
    {
        if(world.Participants!=null)world.ResetPathPlanning();
        world.Replay.Clear();world.Recording=true;
        Active=true;startedUtc=DateTime.UtcNow.ToString("O");hybridRules=rules;
        initialSnapshot=encodeSnapshot(world.Snapshot(model,tactical,gap));
        hashes.Clear();
    }
    public void BeforeTick(Simulation world)
    {
        if(Active&&world.Participants!=null)Sample(world);
    }
    public void AfterTick(Simulation world)
    {
        if(Active&&world.Participants==null)Sample(world);
    }
    private void Sample(Simulation world)
    {
        if(world.TickIndex%30==0&&(hashes.Count==0||hashes[^1].Tick!=world.TickIndex))
            hashes.Add((world.TickIndex,world.WorldHash()));
    }
    public ReplayLog Finish(Simulation world,string model,bool tactical,float gap)
    {
        if(!Active)throw new InvalidOperationException("No recording is active.");
        world.Recording=false;Active=false;
        if(world.Participants!=null)
        {
            if(hashes.Count>0&&hashes[^1].Tick==world.TickIndex)hashes.RemoveAt(hashes.Count-1);
            hashes.Add((world.TickIndex,world.WorldHash()));
        }
        var log=new ReplayLog
        {
            Version=world.Participants==null?1:2,CreatedUtc=startedUtc,MapIndex=world.MapIndex,
            PlayerFaction=(int)world.Teams[0].Faction,EnemyFaction=(int)world.Teams[1].Faction,
            Difficulty=world.Difficulty,Model=model,Tactical=tactical,Gap=gap,
            InitialSnapshot=initialSnapshot,HybridRuleLayer=hybridRules,
            Entries=world.Replay.ToList(),Hashes=hashes.ToList(),MatchFinished=world.Finished,
            Winner=world.Winner,EndReason=world.EndReason,FinalTicks=world.TickIndex,
        };
        Reset(world);
        return log;
    }
    public void Reset(Simulation world)
    {
        Active=false;world.Recording=false;hashes.Clear();initialSnapshot=null;
    }
}
