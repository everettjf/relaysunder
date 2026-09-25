using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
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
