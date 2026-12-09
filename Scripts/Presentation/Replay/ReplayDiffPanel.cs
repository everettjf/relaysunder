// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayDiffPanel.cs — 显示回放差异并跳转到首次分歧。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupReplayDiffPanel、ShowReplayDiff、JumpToReplayDivergence、CopyReplayDiffSummary。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;

namespace SignalFront;

public partial class Main
{
    private Control replayDiffPanel = null!;
    private Label replayDiffText = null!, replayDiffPath = null!, replayDiffJump = null!;
    private ReplayDiff? replayDiff;
    private string replayDiffNewer = "";
    private bool replayDiffVisible;
    private Button divergenceButton = null!;

    private void SetupReplayDiffPanel()
    {
        var box = ReplayDialog(out replayDiffPanel,"REPLAY DIFF",new(850,540));
        replayDiffText = ReplayReportBody(box,new(24,62),new(802,306));
        replayDiffJump = LabelAt(box,"",new(24,379),new(802,38),15);
        replayDiffPath = LabelAt(box,"",new(24,423),new(802,42),13);
        divergenceButton = ButtonAt(box,"Jump to divergence",new(24,478),new(214,34),JumpToReplayDivergence);
        divergenceButton.TooltipText = Loc.T("Starts the newer recording and seeks to the first tick that differs.");
        ButtonAt(box,"Copy summary",new(250,478),new(176,34),CopyReplayDiffSummary);
        ButtonAt(box,"Close  [Y]",new(648,478),new(178,34),ToggleReplayDiff);
    }

    public void ShowReplayDiff()
    {
        var files = NewestReplayPaths(replayBrowser.Visible ? replayBrowserDirectory : ReplayIO.Directory);
        ShowReplayDiff(files.ElementAtOrDefault(1),files.ElementAtOrDefault(0));
    }

    public void ShowReplayDiff(string? olderPath, string? newerPath)
    {
        replayDiff = null;
        replayDiffNewer = newerPath ?? "";
        replayDiffPath.Text = replayDiffJump.Text = "";
        try
        {
            if (olderPath == null || newerPath == null) replayDiffText.Text = Loc.T("Two recordings are needed for a diff.");
            else if (!File.Exists(olderPath) || !File.Exists(newerPath)) replayDiffText.Text = Loc.T("Those recordings are no longer on disk.");
            else
            {
                var diff = ReplayDiff.Build(ReplayIO.Load(olderPath),ReplayIO.Load(newerPath),olderPath,newerPath);
                replayDiffPath.Text = Loc.F("report: {0}",ReplayDiffIO.Write(diff));
                replayDiff = diff;
                replayDiffText.Text = $"A: {diff.MapA} / {Path.GetFileName(olderPath)}\nB: {diff.MapB} / {Path.GetFileName(newerPath)}\n\n{diff.Summary()}\n\n" +
                    (diff.FirstDifferentTick >= 0 ? "ORDERS AROUND THE SPLIT\n" : "") +
                    string.Join("\n",diff.OrdersA.Select(o => "A   " + o).Concat(diff.OrdersB.Select(o => "B   " + o)));
                replayDiffJump.Text = diff.Identical ? Loc.T("The two newest recordings are identical.") : Loc.T("Recordings differ: ") + diff.Summary();
            }
        }
        catch (Exception e) { replayDiffText.Text = Loc.F("Diff failed: {0}",e.Message); }
        divergenceButton.Disabled = replayDiff == null || replayDiff.FirstDifferentTick < 0;
        replayDiffVisible = true;
        PresentReplayDialog(replayDiffPanel);
    }

    private void JumpToReplayDivergence()
    {
        if (replayDiff is not { FirstDifferentTick: >= 0 } diff) { replayDiffJump.Text = Loc.T("These recordings agree on every sample, so there is nothing to jump to."); return; }
        try
        {
            StartReplayPlayback(replayDiffNewer,ReplayIO.Load(replayDiffNewer));
            if (replayUi.Session == null) return;
            replayBrowser.Hide();
            ToggleReplayDiff();
            replayUi.Paused = true;
            SeekReplay(diff.FirstDifferentTick,Loc.T("Jump to divergence"));
        }
        catch (Exception e) { replayDiffJump.Text = Loc.F("Diff failed: {0}",e.Message); }
    }

    private void CopyReplayDiffSummary()
    {
        if (replayDiff == null) { replayDiffPath.Text = Loc.T("No diff is open."); return; }
        DisplayServer.ClipboardSet(replayDiffText.Text);
        replayDiffPath.Text = lastEvent = Loc.T("Diff summary copied to the clipboard.");
    }

    private void ToggleReplayDiff()
    {
        if (!replayDiffVisible) { ShowReplayDiff(); return; }
        replayDiffVisible = false;
        replayDiffPanel.Hide();
    }
}
