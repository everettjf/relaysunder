// ReplayLog.cs — 定义回放文件的起始配置、输入流、哈希与结束信息。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：ReplayLog。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
namespace SignalFront;
// Replay of a deterministic match: the log holds every input that came from outside the simulation plus
// a world hash every thirty ticks. Replaying means building the same starting world, feeding each
// recorded order back at the tick it arrived on, running the same rule layer, and comparing the hash
// stream. The first differing tick is reported, which turns "these two runs disagree" into a location.
public sealed class ReplayLog
{
    public int Version=1;
    public int RulesVersion=RuleSets.Version;
    public string CreatedUtc="";
    public int MapIndex;
    public int PlayerFaction=(int)Faction.Bastion;
    public int EnemyFaction=(int)Faction.Veil;
    public OpponentDifficulty Difficulty=OpponentDifficulty.Standard;
    public string Model="";
    public bool Tactical=true;
    public float Gap=1;
    // The exact world the recording started from. A match begun from a loaded game cannot be rebuilt
    // from its map index alone, so the starting snapshot travels with the log.
    public string? InitialSnapshot;
    public int HashInterval=30;
    // Tutorials, drills and the developer fixtures skip the hybrid rule layer, so a recording has to say
    // whether the replay should run it; otherwise playback would diverge from an honest recording.
    public bool HybridRuleLayer=true;
    // SHA-256 over the starting snapshot, the inputs and the hash samples. A file without it (recorded by
    // an earlier build) is simply not digest-checked; a file whose digest does not match is marked damaged
    // rather than refused, so the browser can still show what it contains.
    public string InputDigest="";
    public bool DigestOk=true;
    // How the recorded match ended. A recording stopped early keeps the current state and MatchFinished is
    // false, which is what lets a comparison say "unfinished" instead of inventing a result.
    public bool MatchFinished;
    public int Winner=-1;
    public string EndReason="";
    public int FinalTicks;
    public List<ReplayEntry> Entries=new();
    public List<(int Tick,ulong Hash)> Hashes=new();
}
// One implementation of "how a replay is played", used by the headless verifier, the file verifier and
// the in-game player, so a recorded match cannot verify one way and play back another.
