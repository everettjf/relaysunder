// BattleSession.cs — 持有当前世界、命令查询入口及固定步长时钟，统一会话模式切换。
// 学习顺序：Scripts/Application/Battle/BattleSession.cs → Commands/BattleCommand.cs → 当前文件。
// 使用方式：通过会话连接命令、查询或训练流程；保持编排与 Godot 控件、具体传输实现分离。
// 阅读入口：ConfigureStartingAi、Transition、Advance。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;

namespace SignalFront;
/// <summary>会话模式；读档、实时运行、回放和菜单具有不同的运行与暂停语义。</summary>
internal enum BattleMode
{
    Menu,
    Live,
    Loaded,
    Replay
}

// The live session owns the world and the fixed-step clock. It has no Godot node or UI dependency.
internal sealed class BattleSession
{
#if DIAGNOSTICS
    // Optional game-thread timing sink. Excluded from production; it observes phase
    // boundaries without changing the fixed step or replay sampling order.
    internal Action<string,double>? StepMeasured;
    private void MeasureStepPhase(string phase,ref long started)
    {
        if(StepMeasured==null)return;
        long now=System.Diagnostics.Stopwatch.GetTimestamp();
        StepMeasured(phase,System.Diagnostics.Stopwatch.GetElapsedTime(started,now).TotalMilliseconds);
        started=System.Diagnostics.Stopwatch.GetTimestamp();
    }
#endif
    public const float StepSeconds = 1f / 30;
    private Simulation world = new(expandedMap: false);
    private IBattleQueries? queries;
    private IBattleCommands? commands;
    private BattleOrderController? orders;
    public Simulation World
    {
        get => world;
        set
        {
            world = value;
            queries = null;
            commands = null;
            orders = null;
        }
    }

    public BattleOrderController Orders => orders ??= new BattleOrderController(world, Commands, Queries);
    public IBattleCommands Commands => commands ??= new BattleCommands(world);
    public IBattleQueries Queries => queries ??= new BattleQueries(world);

    /// <summary>统一初始化已有单位和队伍的默认 AI 层级；仅用于开局配置。</summary>
    public void ConfigureStartingAi(bool tactical)
    {
        foreach (var unit in World.Units)
            unit.AiLevel = tactical ? 1 : 0;
        foreach (var team in World.Teams)
            team.DefaultAi = tactical ? 1 : 0;
    }

    public bool Running { get; set; }
    public bool Paused { get; set; }
    public BattleMode Mode { get; private set; }

    /// <summary>切换运行模式并清空积累时间；读档模式先暂停，避免新世界立即消耗旧帧时间。</summary>
    public void Transition(Simulation? next, BattleMode mode)
    {
        if (mode != BattleMode.Menu && next == null)
            throw new ArgumentNullException(nameof(next));
        if (next != null)
            World = next;
        Mode = mode;
        Running = mode != BattleMode.Menu;
        Paused = mode == BattleMode.Loaded;
        Accumulator = 0;
    }

    public float Accumulator { get; set; }

    /// <summary>Optional game-thread observer called before every fixed step. Presentation uses it to keep the
    /// pre-step pose for display interpolation; it must not mutate the world.</summary>
    public Action<Simulation>? BeforeStep { get; set; }

    /// <summary>将单帧贡献限制为 0.1 秒，避免卡顿后一次补跑过多模拟步。</summary>
    public void AddFrameTime(double delta) => Accumulator += MathF.Min((float)delta, .1f);
    /// <summary>以 30 Hz 消耗积累时间，围绕每步执行录制采样；暂停回调命中后丢弃剩余积累。</summary>
    public void Advance(bool hybridRules, ReplayRecorder recording, Func<bool> pauseAfterTick)
    {
        while (Accumulator >= StepSeconds)
        {
#if DIAGNOSTICS
            long phaseStarted=StepMeasured==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            recording.BeforeTick(World);
            BeforeStep?.Invoke(World);
#if DIAGNOSTICS
            MeasureStepPhase("replayBefore",ref phaseStarted);
#endif
            if (hybridRules)
                World.TickHybridAi();
#if DIAGNOSTICS
            MeasureStepPhase("hybridRules",ref phaseStarted);
#endif
            World.Tick(StepSeconds);
#if DIAGNOSTICS
            MeasureStepPhase("simulation",ref phaseStarted);
#endif
            Accumulator -= StepSeconds;
            recording.AfterTick(World);
#if DIAGNOSTICS
            MeasureStepPhase("replayAfter",ref phaseStarted);
#endif
            if (pauseAfterTick())
            {
                Paused = true;
                Accumulator = 0;
                break;
            }
        }
    }
}
