// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayDiagnostics.cs — 把首次分歧和关联输入写成可排查的诊断包。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：Write。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
// When a replay stops reproducing its recording, a one-line log entry is not enough to work out why. This
// writes a small JSON bundle next to the recordings: the divergence (tick and both hashes), the recorded
// orders around it, and a compact snapshot of both teams at the moment of the split. It is written on
// demand in game (D during playback), automatically on the first divergence, and by `--replay-verify` when
// it fails, so a broken replay can be handed over as a file instead of a description.
public static class ReplayDiagnostics
{
    public static string Directory=>System.IO.Path.Combine(ReplayIO.Directory,"diagnostics");
    // The last bundle written this session, reported by the UI and the command line.
    public static string LastPath="";
    public static string Write(ReplaySession session,string reason,string replayPath="")
    {
        var log=session.Log;
        var sim=session.Sim;
        string directory=Directory;
        System.IO.Directory.CreateDirectory(directory);
        string stamp=DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string name=$"{stamp}-divergence-tick{session.DivergentTick}.json";
        string path=System.IO.Path.Combine(directory,name);
        for(int suffix=2;File.Exists(path);suffix++)
            path=System.IO.Path.Combine(directory,$"{stamp}-divergence-tick{session.DivergentTick}-{suffix}.json");
        var preceding=log.Entries.Where(entry=>entry.Tick<=session.DivergentTick).TakeLast(16).ToArray();
        var following=log.Entries.Where(entry=>entry.Tick>session.DivergentTick).Take(8).ToArray();
        var bundle=new
        {
            generatedUtc=DateTime.UtcNow.ToString("O"),
            reason,
            replayPath,
            replaySha256=replayPath.Length>0&&File.Exists(replayPath)?ReplayIO.FileSha256(replayPath):"",
            map=ReplayIO.MapName(log),
            playerFaction=((Faction)log.PlayerFaction).ToString(),
            enemyFaction=((Faction)log.EnemyFaction).ToString(),
            difficulty=log.Difficulty.ToString(),
            hybridRuleLayer=log.HybridRuleLayer,
            inputDigestOk=log.DigestOk,
            recordedInputs=log.Entries.Count,
            recordedHashes=log.Hashes.Count,
            recordedTicks=session.DurationTicks,
            verified=session.Verified,
            appliedEntries=session.AppliedEntries,
            divergentTick=session.DivergentTick,
            expectedHash=session.ExpectedHash.ToString("x16"),
            actualHash=session.ActualHash.ToString("x16"),
            divergenceContext=session.DivergenceContext.Trim(),
            precedingOrders=preceding.Select(entry=>new{entry.Tick,entry.UnitId,entry.Owner,entry.ModelOrder,entry.Strategy,entry.Usage,entry.Action,entry.Target,entry.GoalX,entry.GoalY,entry.FormationAnchor,entry.Queued}).ToArray(),
            followingOrders=following.Select(entry=>new{entry.Tick,entry.UnitId,entry.Owner,entry.ModelOrder,entry.Strategy,entry.Usage,entry.Action,entry.Target,entry.GoalX,entry.GoalY,entry.FormationAnchor,entry.Queued}).ToArray(),
            teams=Enumerable.Range(0,sim.Teams.Length).Select(team=>new
            {
                team,
                faction=sim.Teams[team].Faction.ToString(),
                credits=sim.Teams[team].Credits,
                earned=sim.Teams[team].Earned,
                produced=sim.Teams[team].Produced,
                alive=sim.MobileCount(team),
            }).ToArray(),
            units=sim.Units.Where(unit=>unit.Alive).Take(300).Select(unit=>new
            {
                unit.Id,team=unit.Team,kind=unit.Kind.ToString(),x=unit.Position.X,y=unit.Position.Y,hp=unit.Hp,
                action=unit.Action,goalX=unit.Goal.X,goalY=unit.Goal.Y,queued=unit.Orders.Count,
            }).ToArray(),
        };
        File.WriteAllText(path,JsonSerializer.Serialize(bundle,new JsonSerializerOptions{WriteIndented=true}));
        LastPath=path;
        return path;
    }
}

// The bundle read back for display and checks. Property names match the JSON with case-insensitive
// matching, so the writer above and this reader cannot drift apart silently in a check.
