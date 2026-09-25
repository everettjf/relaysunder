// ReplayComparisonIO.cs — 读写回放比较报告并查找最新报告。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：Write、Load、Newest。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
/// <summary>读写回放比较报告并查找最新报告。</summary>
public static class ReplayComparisonIO
{
    public static string Directory=>System.IO.Path.Combine(ReplayIO.Directory,"comparisons");
    // IncludeFields matters: the comparison type exposes its numbers as fields, and without it the report
    // would serialise to an empty object and read back as zeros.
    private static readonly JsonSerializerOptions Options=new(){WriteIndented=true,PropertyNameCaseInsensitive=true,IncludeFields=true};
    public static string Write(ReplayComparison comparison)
    {
        System.IO.Directory.CreateDirectory(Directory);
        string name=$"{DateTime.Now:yyyyMMdd-HHmmss}-comparison.json";
        string path=System.IO.Path.Combine(Directory,name);
        for(int suffix=2;File.Exists(path);suffix++)path=System.IO.Path.Combine(Directory,$"{DateTime.Now:yyyyMMdd-HHmmss}-comparison-{suffix}.json");
        File.WriteAllText(path,JsonSerializer.Serialize(comparison,Options));
        return path;
    }
    public static ReplayComparison Load(string path)
        =>JsonSerializer.Deserialize<ReplayComparison>(File.ReadAllText(path),Options)
          ??throw new InvalidDataException("Comparison file is empty or unreadable.");
    public static string? Newest()
    {
        if(!System.IO.Directory.Exists(Directory))return null;
        return new DirectoryInfo(Directory).GetFiles("*.json").OrderByDescending(file=>file.LastWriteTimeUtc).FirstOrDefault()?.FullName;
    }
}

// Command-line comparison of the two newest recordings, for tuning runs: run a match or two, then compare.
