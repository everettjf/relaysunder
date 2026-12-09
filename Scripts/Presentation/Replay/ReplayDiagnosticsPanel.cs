// SPDX-License-Identifier: GNU-3.0-or-later (see LICENSE)
// ReplayDiagnosticsPanel.cs — 显示回放诊断包并复制问题摘要。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupReplayDiagnosticsPanel、ShowReplayDiagnostics、ToggleReplayDiagnostics、CopyReplayDiagnosticsSummary。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;

namespace SignalFront;

public partial class Main
{
    private Control replayDiagnosticsPanel = null!, replayDiagnosticsList = null!;
    private ScrollContainer replayDiagnosticsScroll = null!;
    private Label replayDiagnosticsTitle = null!, replayDiagnosticsSummary = null!, replayDiagnosticsKey = null!;
    private bool replayDiagnosticsVisible;
    private ReplayDiagnosticsBundle? replayDiagnosticsBundle;
    private string replayDiagnosticsPath = "";

    private void SetupReplayDiagnosticsPanel()
    {
        var box = ReplayDialog(out replayDiagnosticsPanel,"REPLAY DIAGNOSTICS",new(850,560));
        replayDiagnosticsTitle = (Label)box.GetChild(0);
        replayDiagnosticsSummary = LabelAt(box,"",new(24,54),new(802,58),15);
        replayDiagnosticsScroll = new ScrollContainer { Position = new(24,118), Size = new(802,314), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        box.AddChild(replayDiagnosticsScroll);
        replayDiagnosticsList = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        replayDiagnosticsScroll.AddChild(replayDiagnosticsList);
        replayDiagnosticsKey = LabelAt(box,"",new(24,441),new(802,50),13);
        ButtonAt(box,"Copy summary",new(24,502),new(166,34),CopyReplayDiagnosticsSummary).TooltipText = Loc.T("Puts a one-line description of this bundle on the clipboard.");
        ButtonAt(box,"Open file",new(206,502),new(166,34),() => {
            if (File.Exists(replayDiagnosticsPath)) OS.ShellShowInFileManager(replayDiagnosticsPath);
        }).TooltipText = Loc.T("Opens the bundle's folder so the file can be attached to a report.");
        ButtonAt(box,"Close  [K]",new(648,502),new(178,34),ToggleReplayDiagnostics);
    }

    public void ShowReplayDiagnostics(string? path = null)
    {
        foreach (var child in replayDiagnosticsList.GetChildren()) { replayDiagnosticsList.RemoveChild(child); child.QueueFree(); }
        replayDiagnosticsBundle = null;
        replayDiagnosticsPath = path ?? ReplayDiagnosticsReader.Newest() ?? "";
        replayDiagnosticsTitle.Text = Loc.T("REPLAY DIAGNOSTICS");
        replayDiagnosticsKey.Text = replayDiagnosticsPath;
        void Row(string text)
        {
            var label = LabelAt(replayDiagnosticsList,"",Vector2.Zero,Vector2.Zero,14);
            label.Text = text;
        }
        try
        {
            if (replayDiagnosticsPath.Length == 0)
                replayDiagnosticsSummary.Text = Loc.T("No replay diagnostics have been written yet. Press D during playback to write one.");
            else
            {
                var bundle = ReplayDiagnosticsReader.Load(replayDiagnosticsPath);
                replayDiagnosticsBundle = bundle;
                replayDiagnosticsTitle.Text = Loc.F("REPLAY DIAGNOSTICS / {0}",bundle.Map);
                replayDiagnosticsSummary.Text = bundle.Summary();
                Row(Loc.F("{0}\nreason: {1} / written {2} / file {3}",bundle.Map,bundle.Reason,bundle.GeneratedUtc,Path.GetFileName(bundle.ReplayPath)));
                replayDiagnosticsKey.Text = Loc.F("diverged at {0} — expected {1} actual {2}{3}",
                    bundle.DivergentTick < 0 ? "—" : TimeText(bundle.DivergentTick),
                    bundle.Verified ? "—" : bundle.ExpectedHash,bundle.Verified ? "—" : bundle.ActualHash," " + bundle.DivergenceContext);
                foreach (var e in bundle.PrecedingOrders) Row($"←  {e}");
                foreach (var e in bundle.FollowingOrders) Row($"→  {e}");
                Row("TEAMS AT THE SPLIT");
                foreach (var team in bundle.Teams)
                {
                    Row($"{team.Faction}  ·  {team.Credits:F0} credits  ·  {team.Earned:F0} earned  ·  {team.Produced} produced  ·  {team.Alive} alive");
                    Row(string.Join("   ",bundle.Units.Where(u => u.Team == team.Team).GroupBy(u => u.Kind).Select(g => $"{g.Key} × {g.Count()}")));
                }
            }
        }
        catch (Exception e) { replayDiagnosticsSummary.Text = e.Message; }
        replayDiagnosticsScroll.ScrollVertical = 0;
        replayDiagnosticsVisible = true;
        PresentReplayDialog(replayDiagnosticsPanel);
    }

    private void ToggleReplayDiagnostics()
    {
        if (!replayDiagnosticsVisible) { ShowReplayDiagnostics(); return; }
        replayDiagnosticsVisible = false;
        replayDiagnosticsPanel.Hide();
    }

    private void CopyReplayDiagnosticsSummary()
    {
        if (replayDiagnosticsBundle == null) { replayDiagnosticsKey.Text = Loc.T("No diagnostics bundle is open."); return; }
        DisplayServer.ClipboardSet(ReplayDiagnosticsReader.Summary(replayDiagnosticsBundle) + "\n" + replayDiagnosticsPath);
        replayDiagnosticsKey.Text = lastEvent = Loc.T("Diagnostics summary copied to the clipboard.");
    }
}
