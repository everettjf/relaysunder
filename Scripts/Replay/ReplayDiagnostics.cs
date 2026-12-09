// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayDiagnostics.cs — 把首次分歧和关联输入写成可排查的诊断包。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：Write。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SignalFront;

public static class ReplayDiagnostics
{
    public static string Directory => Path.Combine(ReplayIO.Directory, "diagnostics");
    public static string LastPath = "";

    /// <summary>Capture the playback world on the game thread. The order window is anchored to the first split,
    /// while team and unit values describe the world at the instant the bundle was requested.</summary>
    public static string Write(ReplaySession session, string reason, string replayPath = "")
    {
        var log = session.Log;
        var sim = session.Sim;
        int tick = session.Verified ? sim.TickIndex : session.DivergentTick;
        var units = sim.Units.Where(u => u.Alive).Select(u => new ReplayDiagnosticsUnit {
            Id = u.Id, Team = u.Team, Kind = u.Kind.ToString(), X = u.Position.X, Y = u.Position.Y,
            Hp = u.Hp, Action = UnitActions.ToWire(u.CurrentAction), GoalX = u.Goal.X, GoalY = u.Goal.Y, Queued = u.Orders.Count
        }).ToArray();

        var bundle = new ReplayDiagnosticsBundle {
            GeneratedUtc = DateTime.UtcNow.ToString("O"), Reason = reason, ReplayPath = replayPath,
            ReplaySha256 = File.Exists(replayPath) ? ReplayIO.FileSha256(replayPath) : "",
            Map = sim.Map.Name, PlayerFaction = sim.Teams[0].Faction.ToString(), EnemyFaction = sim.Teams[1].Faction.ToString(),
            Difficulty = log.Difficulty.ToString(), HybridRuleLayer = log.HybridRuleLayer,
            InputDigestOk = log.DigestOk, RecordedInputs = log.Entries.Count, RecordedHashes = log.Hashes.Count,
            RecordedTicks = session.DurationTicks, Verified = session.Verified, AppliedEntries = session.AppliedEntries,
            DivergentTick = session.DivergentTick, ExpectedHash = session.ExpectedHash.ToString("x16"),
            ActualHash = session.ActualHash.ToString("x16"), DivergenceContext = session.DescribePrecedingOrder(tick).Trim(),
            PrecedingOrders = log.Entries.Where(e => e.Tick <= tick).TakeLast(8).Select(Order).ToArray(),
            FollowingOrders = log.Entries.Where(e => e.Tick > tick).Take(8).Select(Order).ToArray(),
            Teams = sim.Teams.Select((t,i) => new ReplayDiagnosticsTeam {
                Team = i, Faction = t.Faction.ToString(), Credits = t.Credits, Earned = t.Earned,
                Produced = t.Produced, Alive = sim.MobileCount(i)
            }).ToArray(), Units = units
        };

        System.IO.Directory.CreateDirectory(Directory);
        string kind = session.Verified ? "snapshot" : "divergence";
        string path = Path.Combine(Directory, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}-{kind}-tick{tick}.json");
        using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            JsonSerializer.Serialize(stream, bundle, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        LastPath = path;
        return path;
    }

    private static ReplayDiagnosticsOrder Order(ReplayEntry order) => new() {
        Action = order.Action, Target = order.Target, Tick = order.Tick, UnitId = order.UnitId,
        GoalX = order.GoalX, GoalY = order.GoalY, Queued = order.Queued
    };
}
