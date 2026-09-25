using System;

namespace SignalFront;

internal enum BattleMode { Menu, Live, Loaded, Replay }

// The live session owns the world and the fixed-step clock. It has no Godot node or UI dependency.
internal sealed class BattleSession
{
    public const float StepSeconds=1f/30;
    private Simulation world=new(expandedMap:false);
    private IBattleQueries? queries;
    private IBattleCommands? commands;
    private BattleOrderController? orders;
    public Simulation World { get=>world; set { world=value; queries=null; commands=null; orders=null; } }
    public BattleOrderController Orders=>orders??=new BattleOrderController(world,Commands,Queries);
    public IBattleCommands Commands=>commands??=new BattleCommands(world);
    public IBattleQueries Queries=>queries??=new BattleQueries(world);
    public void ConfigureStartingAi(bool tactical)
    {
        foreach(var unit in World.Units)unit.AiLevel=tactical?1:0;
        foreach(var team in World.Teams)team.DefaultAi=tactical?1:0;
    }
    public bool Running { get; set; }
    public bool Paused { get; set; }
    public BattleMode Mode { get; private set; }
    public void Transition(Simulation? next, BattleMode mode)
    {
        if(mode!=BattleMode.Menu&&next==null)throw new ArgumentNullException(nameof(next));
        if(next!=null)World=next;
        Mode=mode;
        Running=mode!=BattleMode.Menu;
        Paused=mode==BattleMode.Loaded;
        Accumulator=0;
    }
    public float Accumulator { get; set; }
    public void AddFrameTime(double delta)=>Accumulator+=MathF.Min((float)delta,.1f);

    public void Advance(bool hybridRules,ReplayRecorder recording,Func<bool> pauseAfterTick)
    {
        while(Accumulator>=StepSeconds)
        {
            recording.BeforeTick(World);
            if(hybridRules)World.TickHybridAi();
            World.Tick(StepSeconds);
            Accumulator-=StepSeconds;
            recording.AfterTick(World);
            if(pauseAfterTick())
            {
                Paused=true;Accumulator=0;
                break;
            }
        }
    }
}
