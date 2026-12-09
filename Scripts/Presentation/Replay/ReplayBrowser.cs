// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayBrowser.cs — 列出录制并提供选择、播放和管理入口。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupReplayBrowser、ShowReplayBrowser、UpdateReplaySelection、SelectReplayRow。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SignalFront;

public partial class Main
{
    private Control replayBrowser = null!, replayBrowserBox = null!;
    private readonly List<Button> replayRows = [];
    private readonly List<string> replayPaths = [];
    private readonly List<(string Path, ReplayLog Log, DateTime Modified)> replayEntries = [];
    private int replaySelected = -1;
    private Label replaySummary = null!;
    private OptionButton replayKeepOption = null!, replayLimitOption = null!;
    private string replayBrowserDirectory = "";
    private static readonly int[] KeepChoices = [20,50,100,200,500], LimitChoices = [0,250,1000,4000];
    private const int ReplayRowsShown = 10;

    // All replay overlays have the same parent/child relationship used by ResponsiveLayout.
    private Control ReplayDialog(out Control overlay, string title, Vector2 dimensions)
    {
        overlay = Panel(ui,Vector2.Zero,ScreenSize,new Color(0,0,0,.64f));
        overlay.Visible = false;
        var box = Panel(overlay,(ScreenSize - dimensions) / 2,dimensions,UiPalette.Panel);
        LabelAt(box,title,new(24,12),new(dimensions.X - 48,38),23,UiPalette.Accent);
        return box;
    }

    private Label ReplayReportBody(Control parent, Vector2 position, Vector2 size)
    {
        var scroll = new ScrollContainer { Position = position, Size = size, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        parent.AddChild(scroll);
        var body = LabelAt(scroll,"",Vector2.Zero,size,15);
        body.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        body.VerticalAlignment = VerticalAlignment.Top;
        return body;
    }

    private void PresentReplayDialog(Control overlay)
    {
        overlay.Visible = true;
        overlay.MoveToFront();
        ApplyResponsiveLayout();
    }

    private void SetupReplayBrowser()
    {
        replayBrowserBox = ReplayDialog(out replayBrowser,"REPLAYS",new(890,640));
        LabelAt(replayBrowserBox,"Recorded matches are re-simulated from their starting snapshot and checked hash by hash.",new(24,53),new(842,30),15);
        for (int i = 0; i < ReplayRowsShown; i++)
        {
            int index = i;
            var row = ButtonAt(replayBrowserBox,"",new(24,90+i*29),new(842,27),() => SelectReplayRow(index));
            row.Alignment = HorizontalAlignment.Left;
            row.GuiInput += e => { if (e is InputEventMouseButton { DoubleClick:true, Pressed:true, ButtonIndex:MouseButton.Left }) PlayReplayAt(index); };
            replayRows.Add(row);
        }
        replaySummary = LabelAt(replayBrowserBox,"",new(24,382),new(842,80),13);
        Button Action(string name,int x,int y,int width,Action action) => ButtonAt(replayBrowserBox,name,new(x,y),new(width,32),action);
        Action("Open",24,468,116,() => PlayReplayAt(replaySelected));
        Action("Export selected",148,468,158,() => ExportSelectedReplay()).TooltipText = DistributionPolicy.MacAppStore ? Loc.T("Choose where to export the recording.") : Loc.T("Copies the recording to your Desktop and opens the folder, so it can be shared.");
        Action("Copy details",314,468,136,CopySelectedReplayDetails).TooltipText = Loc.T("Puts a summary line with the file checksum on the clipboard.");
        Action("Delete  [Del]",458,468,150,DeleteSelectedReplay).TooltipText = Loc.T("Removes the highlighted recording from disk after a confirmation.");
        Action("Diagnostics",24,510,178,() => ShowReplayDiagnostics()).TooltipText = Loc.T("Shows the newest replay diagnostics bundle, written when a replay stops reproducing.");
        var compare = Action("Compare newest two",212,510,202,CompareNewestReplays);
        compare.TooltipText = Loc.T("Compares the two newest recordings: orders per minute, action mix, gaps and outcome.");
        compare.AccessibilityDescription = Loc.T("Compares the two newest recordings and writes a report.");
        Action("Diff newest two",424,510,184,ShowReplayDiff).TooltipText = Loc.T("Diffs the two newest recordings sample by sample and names the first tick that differs.");
        var clean = Action("Clean up old files",24,562,178,PruneReplayFolders);
        var defaultPolicy = ReplayStorage.LoadPolicy();
        clean.TooltipText = defaultPolicy is { KeepReplays:50, KeepSidecars:20, MaxBytes:0 } &&
            new[] { "diagnostics_keep","diffs_keep","comparisons_keep" }.All(key => ReplayStorage.Override(key,20) == 20) ? Loc.T("Keeps the newest 50 recordings and 20 diagnostics, diffs and comparisons; nothing else is touched.") : ReplayStorage.Describe(defaultPolicy);
        replayKeepOption = Selector(212,KeepChoices.Select(x => Loc.F("keep {0}",x)));
        replayLimitOption = Selector(424,LimitChoices.Select(x => x == 0 ? Loc.T("no size limit") : Loc.F("limit {0} MB",x)));
        replayKeepOption.ItemSelected += index => SaveBrowserPolicy(ReplayStorage.LoadPolicy() with { KeepReplays = KeepChoices[index] });
        replayLimitOption.ItemSelected += index => SaveBrowserPolicy(ReplayStorage.LoadPolicy() with { MaxBytes = LimitChoices[index] * 1048576L });
        Action("Close  [Esc]",668,562,198,() => replayBrowser.Hide());

        OptionButton Selector(int x,IEnumerable<string> labels)
        {
            var menu = new OptionButton { Position = new(x,562), Size = new(184,32) };
            replayBrowserBox.AddChild(menu);
            foreach (string label in labels) menu.AddItem(label);
            return menu;
        }
    }

    private void SaveBrowserPolicy(ReplayStorage.Policy policy)
    {
        ReplayStorage.SavePolicy(policy);
        UpdateReplaySelection();
    }

    private static string[] NewestReplayPaths(string directory) => Directory.Exists(directory)
        ? new DirectoryInfo(directory).GetFiles("*.json").OrderByDescending(f => f.LastWriteTimeUtc)
            .ThenByDescending(f => f.Name,StringComparer.Ordinal).Select(f => f.FullName).ToArray()
        : [];

    private void ShowReplayBrowser(string? directoryPath = null)
    {
        replayBrowserDirectory = directoryPath ?? ReplayIO.Directory;
        replayEntries.Clear();
        replayPaths.Clear();
        foreach (string path in NewestReplayPaths(replayBrowserDirectory))
        {
            try
            {
                var log = ReplayIO.Load(path);
                replayEntries.Add((path,log,File.GetLastWriteTime(path)));
                replayPaths.Add(path);
            }
            catch (Exception e) when (e is IOException or System.Text.Json.JsonException or InvalidDataException or ArgumentException)
            { GD.PushWarning($"Unreadable replay {Path.GetFileName(path)}: {e.Message}"); }
            if (replayEntries.Count >= ReplayRowsShown) break;
        }
        replaySelected = replayEntries.Count == 0 ? -1 : 0;
        var policy = ReplayStorage.LoadPolicy();
        replayKeepOption.Select(Array.IndexOf(KeepChoices,policy.KeepReplays));
        replayLimitOption.Select(Array.IndexOf(LimitChoices,(int)(policy.MaxBytes / 1048576L)));
        UpdateReplaySelection();
        PresentReplayDialog(replayBrowser);
    }

    private void UpdateReplaySelection()
    {
        for (int i = 0; i < replayRows.Count; i++)
        {
            var row = replayRows[i];
            row.Visible = i < replayEntries.Count;
            if (!row.Visible) continue;
            var (path,log,modified) = replayEntries[i];
            row.Text = $"{(i == replaySelected ? "▶" : "  ")}  {modified:g}   ·   {Loc.Maybe(ReplayIO.MapName(log))}   ·   {TimeText(ReplayComparison.Duration(log))}   ·   {log.Entries.Count}   {(!log.DigestOk ? "DAMAGED" : "")}";
            row.TooltipText = Path.GetFileName(path);
        }
        string count = replayEntries.Count == 0 ? Loc.T("No recordings yet. Press F6 during a match to record one.") : Loc.F("{0} recording(s) shown. ",replayEntries.Count);
        replaySummary.Text = Loc.T("Recordings are written next to your settings. ") + count + "\n" + Loc.T("Replay storage: ") + ReplayStorage.UsageLine();
    }

    private void SelectReplayRow(int index)
    {
        if (replayEntries.Count == 0) return;
        replaySelected = Math.Clamp(index,0,replayEntries.Count - 1);
        UpdateReplaySelection();
    }

    private void PlayReplayAt(int index)
    {
        if ((uint)index >= (uint)replayEntries.Count) return;
        var entry = replayEntries[index];
        StartReplayPlayback(entry.Path,entry.Log);
        if (replayUi.Session != null) replayBrowser.Hide();
        else replaySummary.Text = Loc.T("Could not start the recording.");
    }

    private string? ExportSelectedReplay()
    {
        if ((uint)replaySelected >= (uint)replayEntries.Count) { replaySummary.Text = Loc.T("Select a recording first."); return null; }
        string source = replayPaths[replaySelected];
        string? Copy(string destination,bool overwrite,bool desktop = false)
        {
            try
            {
                File.Copy(source,destination,overwrite);
                string checksum = ReplayIO.FileSha256(destination)[..12];
                lastEvent = desktop ? Loc.F("Replay exported to Desktop/Orbiraze replays ({0}, sha256 {1}...).",Path.GetFileName(destination),checksum) :
                    Loc.F("Replay exported to {0} ({1}, sha256 {2}...).",Path.GetDirectoryName(destination)!,Path.GetFileName(destination),checksum);
                replaySummary.Text = Loc.F("Exported to {0}",destination);
                GD.Print($"REPLAY_EXPORTED path={destination} sha256={ReplayIO.FileSha256(destination)}");
                return destination;
            }
            catch (Exception error) { replaySummary.Text = error.Message; return null; }
        }

        if (DistributionPolicy.MacAppStore)
        {
            var picker = new FileDialog { Title = Loc.T("Choose where to export the recording."), UseNativeDialog = true,
                FileMode = FileDialog.FileModeEnum.SaveFile, Access = FileDialog.AccessEnum.Filesystem, Filters = ["*.json"], CurrentFile = Path.GetFileName(source) };
            AddChild(picker);
            picker.FileSelected += path => { Copy(path,true); picker.QueueFree(); };
            picker.Canceled += picker.QueueFree;
            picker.PopupCentered();
            return null;
        }
        bool desktop = OS.GetCmdlineUserArgs().Length == 0;
        string directory = desktop ? Path.Combine(OS.GetSystemDir(OS.SystemDir.Desktop),"Orbiraze replays") : ProjectSettings.GlobalizePath("user://replay-export");
        try
        {
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory,Path.GetFileName(source));
            for (int suffix = 2; File.Exists(path); suffix++)
                path = Path.Combine(directory,$"{Path.GetFileNameWithoutExtension(source)}-{suffix}.json");
            var exported = Copy(path,false,desktop);
            if (exported != null && OS.GetCmdlineUserArgs().Length == 0) OS.ShellOpen(directory);
            return exported;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { replaySummary.Text = error.Message; return null; }
    }

    private void CopySelectedReplayDetails()
    {
        if ((uint)replaySelected >= (uint)replayEntries.Count) { replaySummary.Text = Loc.T("Select a recording first."); return; }
        var (path,log,_) = replayEntries[replaySelected];
        try
        {
            DisplayServer.ClipboardSet($"Orbiraze replay / {Path.GetFileName(path)} / {Loc.Maybe(ReplayIO.MapName(log))} / " +
                $"{TimeText(ReplayComparison.Duration(log))} / {log.Entries.Count} inputs / {log.Hashes.Count} hash samples / " +
                $"digest {(log.DigestOk ? "ok" : "MISMATCH")} {log.InputDigest} / file sha256 {ReplayIO.FileSha256(path)}");
            replaySummary.Text = Loc.T("Details copied to the clipboard.");
            lastEvent = Loc.T("Replay details copied to the clipboard.");
        }
        catch (IOException error) { replaySummary.Text = error.Message; }
    }

    private void PruneReplayFolders()
    {
        var result = ReplayStorage.PruneUserFolders();
        ShowReplayBrowser(replayBrowserDirectory);
        replaySummary.Text = ReplayStorage.Describe(result) + "\n" + replaySummary.Text;
    }

    private void DeleteSelectedReplay()
    {
        if ((uint)replaySelected >= (uint)replayEntries.Count) return;
        string path = replayPaths[replaySelected];
        void Remove()
        {
            try
            {
                File.Delete(path);
                ShowReplayBrowser(replayBrowserDirectory);
                lastEvent = Loc.F("Deleted {0}",Path.GetFileName(path));
                replaySummary.Text = lastEvent + "\n" + replaySummary.Text;
                GD.Print($"REPLAY_DELETED path={path}");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { replaySummary.Text = Loc.F("Could not delete: {0}",error.Message); }
        }

        var dialog = new ConfirmationDialog { Title = Loc.T("Delete  [Del]"), DialogText = Path.GetFileName(path), Theme = CreateDialogTheme(), Exclusive = true };
        AddChild(dialog);
        dialog.Canceled += dialog.QueueFree;
        dialog.Confirmed += () => { Remove(); dialog.QueueFree(); };
        dialog.PopupCentered();
    }
}
