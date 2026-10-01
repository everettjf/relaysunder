// ReplayRecorder.cs — 捕获录制起点、外部输入与定期哈希，按协议版本安排采样边界。
// 学习顺序：Scripts/Application/Battle/BattleSession.cs → Commands/BattleCommand.cs → 当前文件。
// 使用方式：通过会话连接命令、查询或训练流程；保持编排与 Godot 控件、具体传输实现分离。
// 阅读入口：Start、BeforeTick、AfterTick、Sample。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
// Recording owns its start state and hash schedule; presentation decides where to save the result.
internal sealed class ReplayRecorder(Func<SavedGame, string> encodeSnapshot)
{
    public bool Active { get; private set; }
    public int HashCount => hashes.Count;

    private string? initialSnapshot;
    private string startedUtc = "";
    private bool hybridRules;
    private readonly List<(int Tick, ulong Hash)> hashes = new();
    /// <summary>清除旧输入并捕获起始快照；先重置寻路规划，确保录制和重放起点一致。</summary>
    public void Start(Simulation world, string model, bool tactical, float gap, bool rules)
    {
        // Playback rebuilds every recording from its snapshot with fresh path planning (ReplayRunner.CreateWorld), so
        // every recording starts from fresh planning too. Only participant worlds did before, and a quick skirmish
        // whose first order exceeded the leftover search budget replayed differently.
        world.ResetPathPlanning();
        world.Replay.Clear();
        world.Recording = true;
        Active = true;
        startedUtc = DateTime.UtcNow.ToString("O");
        hybridRules = rules;
        initialSnapshot = encodeSnapshot(world.Snapshot(model, tactical, gap));
        hashes.Clear();
    }

    /// <summary>多参与者协议在 tick 前采样；必须与 ReplaySession 的边界处理保持一致。</summary>
    public void BeforeTick(Simulation world)
    {
        if (Active && world.Participants != null)
            Sample(world);
    }

    /// <summary>旧双人协议在 tick 后采样，不能与新版采样点合并。</summary>
    public void AfterTick(Simulation world)
    {
        if (Active && world.Participants == null)
            Sample(world);
    }

    private void Sample(Simulation world)
    {
        if (world.TickIndex % 30 == 0 && (hashes.Count == 0 || hashes[^1].Tick != world.TickIndex))
            hashes.Add((world.TickIndex, world.WorldHash()));
    }

    /// <summary>固定最终哈希并复制输入列表后结束录制；只能对当前仍在录制的世界调用。</summary>
    public ReplayLog Finish(Simulation world, string model, bool tactical, float gap)
    {
        if (!Active)
            throw new InvalidOperationException("No recording is active.");
        world.Recording = false;
        Active = false;
        if (world.Participants != null)
        {
            if (hashes.Count > 0 && hashes[^1].Tick == world.TickIndex)
                hashes.RemoveAt(hashes.Count - 1);
            hashes.Add((world.TickIndex, world.WorldHash()));
        }

        var log = new ReplayLog
        {
            Version = world.Participants == null ? 1 : 2,
            CreatedUtc = startedUtc,
            MapIndex = world.MapIndex,
            PlayerFaction = (int)world.Teams[0].Faction,
            EnemyFaction = (int)world.Teams[1].Faction,
            Difficulty = world.Difficulty,
            Model = model,
            Tactical = tactical,
            Gap = gap,
            InitialSnapshot = initialSnapshot,
            HybridRuleLayer = hybridRules,
            Entries = world.Replay.ToList(),
            Hashes = hashes.ToList(),
            MatchFinished = world.Finished,
            Winner = world.Winner,
            EndReason = world.EndReason,
            FinalTicks = world.TickIndex,
        };
        Reset(world);
        return log;
    }

    public void Reset(Simulation world)
    {
        Active = false;
        world.Recording = false;
        hashes.Clear();
        initialSnapshot = null;
    }
}
