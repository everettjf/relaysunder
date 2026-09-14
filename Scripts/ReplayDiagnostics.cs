// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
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
            precedingOrders=preceding.Select(entry=>new{entry.Tick,entry.UnitId,entry.Owner,entry.ModelOrder,entry.Strategy,entry.Usage,entry.Action,entry.Target,entry.GoalX,entry.GoalY,entry.Queued}).ToArray(),
            followingOrders=following.Select(entry=>new{entry.Tick,entry.UnitId,entry.Owner,entry.ModelOrder,entry.Strategy,entry.Usage,entry.Action,entry.Target,entry.GoalX,entry.GoalY,entry.Queued}).ToArray(),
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
public sealed class ReplayDiagnosticsBundle
{
    public string GeneratedUtc{get;set;}="";
    public string Reason{get;set;}="";
    public string ReplayPath{get;set;}="";
    public string ReplaySha256{get;set;}="";
    public string Map{get;set;}="";
    public string PlayerFaction{get;set;}="";
    public string EnemyFaction{get;set;}="";
    public string Difficulty{get;set;}="";
    public bool HybridRuleLayer{get;set;}
    public bool InputDigestOk{get;set;}
    public int RecordedInputs{get;set;}
    public int RecordedHashes{get;set;}
    public int RecordedTicks{get;set;}
    public bool Verified{get;set;}
    public int AppliedEntries{get;set;}
    public int DivergentTick{get;set;}
    public string ExpectedHash{get;set;}="";
    public string ActualHash{get;set;}="";
    public string DivergenceContext{get;set;}="";
    public ReplayDiagnosticsOrder[] PrecedingOrders{get;set;}=System.Array.Empty<ReplayDiagnosticsOrder>();
    public ReplayDiagnosticsOrder[] FollowingOrders{get;set;}=System.Array.Empty<ReplayDiagnosticsOrder>();
    public ReplayDiagnosticsTeam[] Teams{get;set;}=System.Array.Empty<ReplayDiagnosticsTeam>();
    public ReplayDiagnosticsUnit[] Units{get;set;}=System.Array.Empty<ReplayDiagnosticsUnit>();
    public string Summary()
    {
        var teams=string.Join("  ",Teams.Select(team=>$"{team.Faction}: {team.Credits:F0} credits, {team.Alive} alive"));
        return $"{(Verified?"reproduced":"diverged at "+TimeText(DivergentTick))} / {Map} / {RecordedInputs} inputs / {RecordedTicks/30}s / digest {(InputDigestOk?"ok":"MISMATCH")} / {teams}";
    }
    public static string TimeText(int ticks)=>$"{(int)(ticks/30)/60:00}:{(int)(ticks/30)%60:00}";
}
public sealed class ReplayDiagnosticsOrder
{
    public int Tick{get;set;}public int UnitId{get;set;}public string Action{get;set;}="";public int Target{get;set;}
    public float GoalX{get;set;}public float GoalY{get;set;}public bool Queued{get;set;}
    public override string ToString()=>$"{ReplayDiagnosticsBundle.TimeText(Tick)}  {Action}{(Queued?" (queued)":"")}  unit {UnitId}  →  ({GoalX:F0},{GoalY:F0})";
}
public sealed class ReplayDiagnosticsTeam
{
    public int Team{get;set;}public string Faction{get;set;}="";public float Credits{get;set;}public float Earned{get;set;}
    public int Produced{get;set;}public int Alive{get;set;}
}
public sealed class ReplayDiagnosticsUnit
{
    public int Id{get;set;}public int Team{get;set;}public string Kind{get;set;}="";public float X{get;set;}public float Y{get;set;}
    public float Hp{get;set;}public string Action{get;set;}="";public float GoalX{get;set;}public float GoalY{get;set;}public int Queued{get;set;}
}
public static class ReplayDiagnosticsReader
{
    private static readonly JsonSerializerOptions Options=new(){PropertyNameCaseInsensitive=true};
    public static ReplayDiagnosticsBundle Load(string path)
        =>JsonSerializer.Deserialize<ReplayDiagnosticsBundle>(File.ReadAllText(path),Options)
          ??throw new InvalidDataException("Diagnostics bundle is empty or unreadable.");
    public static string? Newest()
    {
        if(!System.IO.Directory.Exists(ReplayDiagnostics.Directory))return null;
        return new DirectoryInfo(ReplayDiagnostics.Directory).GetFiles("*.json")
            .OrderByDescending(file=>file.LastWriteTimeUtc).FirstOrDefault()?.FullName;
    }
    // A compact, pasteable description of a bundle for a report.
    public static string Summary(ReplayDiagnosticsBundle bundle)
    {
        var counts=bundle.Units.GroupBy(unit=>unit.Kind).OrderByDescending(group=>group.Count()).Take(6)
            .Select(group=>$"{group.Key}×{group.Count()}");
        return $"{bundle.Summary()} / reason {bundle.Reason} / {bundle.DivergenceContext} / units: {string.Join(", ",counts)}";
    }
}
