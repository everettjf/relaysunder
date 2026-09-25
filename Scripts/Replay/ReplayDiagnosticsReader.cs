// ReplayDiagnosticsReader.cs — 加载诊断包并生成报告所需的简短说明。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：Load、Newest、Summary。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
/// <summary>加载诊断包并生成报告所需的简短说明。</summary>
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
