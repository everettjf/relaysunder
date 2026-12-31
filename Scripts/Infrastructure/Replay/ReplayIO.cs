// ReplayIO.cs — 为回放命名、保存、校验摘要和加载文件。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：MapName、NewPath、Save、ComputeDigest。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
namespace SignalFront;
/// <summary>为回放命名、保存、校验摘要和加载文件。</summary>
public static class ReplayIO
{
    public static string MapName(ReplayLog log)
    {
        if(log.Version!=2)return Maps.All[Math.Clamp(log.MapIndex,0,Maps.All.Length-1)].Name;
        if(string.IsNullOrEmpty(log.InitialSnapshot))return "Convergence";
        using var snapshot=JsonDocument.Parse(log.InitialSnapshot);
        if(snapshot.RootElement.TryGetProperty("CustomMap",out var custom)&&custom.ValueKind==JsonValueKind.Object)
            return custom.GetProperty("Definition").GetProperty("Name").GetString()??"Custom map";
        return snapshot.RootElement.TryGetProperty("Battlefield",out var map)&&Enum.IsDefined(typeof(ParticipantMap),map.GetInt32())?
            ParticipantBattlefield.Name((ParticipantMap)map.GetInt32()):"Convergence";
    }
    public static string Directory=>ProjectSettings.GlobalizePath("user://replays");
    public static string NewPath(ReplayLog log)
    {
        System.IO.Directory.CreateDirectory(Directory);
        string stamp=DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string map=new string(MapName(log).Select(c=>char.IsLetterOrDigit(c)||c=='-'?c:'-').Take(80).ToArray());
        // Two saves inside the same second (a manual stop plus the automatic one, say) must not overwrite
        // each other, so an existing name gets a numeric suffix instead.
        string path=System.IO.Path.Combine(Directory,$"{stamp}-{map}.json");
        for(int suffix=2;File.Exists(path);suffix++)path=System.IO.Path.Combine(Directory,$"{stamp}-{map}-{suffix}.json");
        return path;
    }
    public static string Save(ReplayLog log,string? path=null)
    {
        path??=NewPath(log);
        log.InputDigest=ComputeDigest(log);
        log.DigestOk=true;
        System.IO.File.WriteAllText(path,JsonSerializer.Serialize(log,SaveGame.Options));
        return path;
    }
    // The digest covers everything needed to reproduce the match: the starting world, the inputs and the
    // hash samples whose comparison defines a successful replay.
    public static string ComputeDigest(ReplayLog log)
    {
        var payload=new System.Text.StringBuilder();
        if(log.Version==2)
        {
            payload.Append(log.Version).Append('|').Append(log.RulesVersion).Append('|');
            payload.Append(JsonSerializer.Serialize(log.Entries,SaveGame.Options)).Append('|');
            payload.Append(log.FinalTicks).Append('|').Append(log.Winner).Append('|').Append(log.MatchFinished).Append('|');
        }
        payload.Append(log.InitialSnapshot).Append('|').Append(log.MapIndex).Append('|').Append(log.HybridRuleLayer).Append('|');
        foreach(var entry in log.Entries)
        {
            payload.Append(entry.Tick).Append(',').Append(entry.UnitId).Append(',').Append(entry.Action).Append(',')
                   .Append(entry.Target).Append(',').Append(entry.GoalX.ToString("R")).Append(',').Append(entry.GoalY.ToString("R")).Append(';');
            if(entry.FormationAnchor is {} anchor)payload.Append("area:").Append(anchor.X.ToString("R")).Append(',').Append(anchor.Y.ToString("R")).Append(';');
        }
        payload.Append('|');
        foreach(var sample in log.Hashes)payload.Append(sample.Tick).Append(':').Append(sample.Hash.ToString("x16")).Append(';');
        using var sha=System.Security.Cryptography.SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload.ToString()))).ToLowerInvariant();
    }
    public static string FileSha256(string path)
    {
        using var sha=System.Security.Cryptography.SHA256.Create();
        using var stream=System.IO.File.OpenRead(path);
        return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
    }
    public static ReplayLog Load(string path)
    {
        var log=JsonSerializer.Deserialize<ReplayLog>(System.IO.File.ReadAllText(path),SaveGame.Options)
            ??throw new InvalidDataException("Replay file is empty or unreadable.");
        if(log.Version is not (1 or 2)||log.HashInterval<=0||log.Hashes.Count==0||log.MapIndex<0||log.MapIndex>=Maps.All.Length)
            throw new InvalidDataException("Replay file is not a RelaySunder replay.");
        ReplayRunner.ValidateVersion(log);
        log.DigestOk=log.InputDigest.Length==0||log.InputDigest==ComputeDigest(log);
        return log;
    }
    public static string? Newest()
    {
        if(!System.IO.Directory.Exists(Directory))return null;
        return new System.IO.DirectoryInfo(Directory).GetFiles("*.json")
            .OrderByDescending(file=>file.LastWriteTimeUtc).FirstOrDefault()?.FullName;
    }
}

// Headless verification of a replay file: rebuild the recorded world, play it through the shared session
// and report whether every hash sample matched. Used by `--replay-verify=<file>`.
