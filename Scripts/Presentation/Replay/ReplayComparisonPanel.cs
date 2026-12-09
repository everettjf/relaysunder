// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayComparisonPanel.cs — 显示两份录制的汇总比较。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupReplayComparisonPanel、CompareNewestReplays、CopyReplayComparison、ToggleReplayComparison。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;

namespace SignalFront;

public partial class Main
{
    private Control replayComparisonPanel = null!;
    private Label replayComparisonText = null!, replayComparisonPath = null!;
    private ReplayComparison? replayComparison;
    private bool replayComparisonVisible;

    private void SetupReplayComparisonPanel()
    {
        var box = ReplayDialog(out replayComparisonPanel,"REPLAY COMPARISON",new(850,540));
        replayComparisonText = ReplayReportBody(box,new(24,62),new(802,352));
        replayComparisonPath = LabelAt(box,"",new(24,423),new(802,40),13);
        ButtonAt(box,"Copy report",new(24,478),new(180,34),CopyReplayComparison);
        ButtonAt(box,"Close  [J]",new(648,478),new(178,34),ToggleReplayComparison);
    }

    public void CompareNewestReplays()
    {
        replayComparison = null;
        replayComparisonPath.Text = "";
        try
        {
            var files = NewestReplayPaths(replayBrowser.Visible ? replayBrowserDirectory : ReplayIO.Directory);
            if (files.Length < 2) replayComparisonText.Text = Loc.T("Two recordings are needed for a comparison.");
            else
            {
                var report = ReplayComparison.Build(ReplayIO.Load(files[1]),ReplayIO.Load(files[0]),files[1],files[0]);
                string path = ReplayComparisonIO.Write(report);
                replayComparison = report;
                string mix(System.Collections.Generic.Dictionary<string,int> counts) => string.Join("  ",counts.Select(p => $"{p.Key} × {p.Value}"));
                replayComparisonText.Text = report.Summary() + $"\n\nA   {mix(report.ActionMixA)}\nB   {mix(report.ActionMixB)}\n" +
                    $"First order   {report.FirstOrderSecondsA:F1}s / {report.FirstOrderSecondsB:F1}s\nLongest gap   {report.LongestGapSecondsA:F1}s / {report.LongestGapSecondsB:F1}s";
                replayComparisonPath.Text = Loc.F("report: {0}",path);
            }
        }
        catch (Exception e) { replayComparisonText.Text = Loc.F("Comparison failed: {0}",e.Message); }
        replayComparisonVisible = true;
        PresentReplayDialog(replayComparisonPanel);
    }

    private void CopyReplayComparison()
    {
        if (replayComparison == null) { replayComparisonPath.Text = Loc.T("No comparison is open."); return; }
        DisplayServer.ClipboardSet(replayComparisonText.Text);
        replayComparisonPath.Text = lastEvent = Loc.T("Comparison copied to the clipboard.");
    }

    private void ToggleReplayComparison()
    {
        if (!replayComparisonVisible) { CompareNewestReplays(); return; }
        replayComparisonVisible = false;
        replayComparisonPanel.Hide();
    }
}
