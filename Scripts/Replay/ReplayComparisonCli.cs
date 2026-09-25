// ReplayComparisonCli.cs — 为回放比较提供命令行入口和退出状态。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
/// <summary>为回放比较提供命令行入口和退出状态。</summary>
public static class ReplayComparisonCli
{
    public static int Run(Action<string> report,Action<string> fail)
    {
        try
        {
            var directory=new DirectoryInfo(ReplayIO.Directory);
            if(!directory.Exists){fail("REPLAY_COMPARE_FAILED no recordings");return 1;}
            var files=directory.GetFiles("*.json").OrderByDescending(file=>file.LastWriteTimeUtc).Take(2).ToArray();
            if(files.Length<2){fail("REPLAY_COMPARE_FAILED fewer than two recordings");return 1;}
            var newer=ReplayIO.Load(files[0].FullName);var older=ReplayIO.Load(files[1].FullName);
            var comparison=ReplayComparison.Build(older,newer,files[1].FullName,files[0].FullName);
            string path=ReplayComparisonIO.Write(comparison);
            foreach(var line in comparison.Summary().Split('\n'))report("REPLAY_COMPARE "+line);
            report($"REPLAY_COMPARE_REPORT path={path}");
            return 0;
        }
        catch(Exception error){fail("REPLAY_COMPARE_FAILED "+error.Message);return 1;}
    }
}
