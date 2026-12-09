// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayAudit.cs — 验证录制快捷键、文件、浏览器与实际播放闭环。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditReplayPlayback。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;

namespace SignalFront;

public partial class Main
{
    /// <summary>Exercise the same recording keys, commands and browser controls a player uses.
    /// Compare only the files from this run, even if the user already has other recordings.</summary>
    private void AuditReplayPlayback()
    {
        void KeyInput(Key key)
        {
            using var input = new InputEventKey { Keycode = key, Pressed = true };
            _UnhandledInput(input);
        }
        static void Require(bool condition,string operation)
        {
            if (!condition) throw new InvalidOperationException("Replay playback audit: " + operation);
        }
        var workspace = Directory.CreateTempSubdirectory("orbiraze-replay-audit-");
        string savedPath = "", bundlePath = "", exportedPath = "", autoPath = "";
        int previousMap = mapChoice.Selected;
        try
        {
            mapChoice.Select(0);
            StartMatch();
            var soldier = sim.Units.First(u => u.Team == 0 && u.Kind == Kind.Infantry);
            KeyInput(Key.F6);
            Require(recording.Active,"F6 starts recording");
            for (int i = 0; i < 300; i++)
            {
                if (i is 0 or 60 or 120)
                {
                    var action = i == 60 ? UnitAction.Hold : UnitAction.Move;
                    var goal = action == UnitAction.Hold ? soldier.Position : sim.Base(0).Position + new Vector2(3 + i / 60,3);
                    Require(battle.Commands.Execute(new PlayerUnitOrder(0,soldier.Id,action,-1,goal,"audit"),out _),"submit player order");
                }
                accumulator = BattleSession.StepSeconds;
                AdvanceSimulation();
            }
            KeyInput(Key.F6);
            savedPath = LastSavedReplayPath;
            var log = ReplayIO.Load(savedPath);
            Require(log.DigestOk && log.Entries.Count >= 3 && log.Hashes.Count == 10,"record inputs and hashes at 30 Hz");
            string older = Path.Combine(workspace.FullName,"original.json");
            string newer = Path.Combine(workspace.FullName,"changed.json");
            File.Copy(savedPath,older);
            ShowMenu();
            KeyInput(Key.F7);
            Require(replayBrowser.Visible,"F7 opens the replay browser");
            ShowReplayBrowser(workspace.FullName);
            Require(replayEntries.Count == 1,"list recording in isolation");
            CopySelectedReplayDetails();
            Require(lastEvent == Loc.T("Replay details copied to the clipboard."),"copy recording details");
            if (!DistributionPolicy.MacAppStore)
            {
                exportedPath = ExportSelectedReplay() ?? "";
                Require(File.Exists(exportedPath) && ReplayIO.FileSha256(exportedPath) == ReplayIO.FileSha256(older),"export the selected recording intact");
            }
            KeyInput(Key.Enter);
            Require(replayUi.Session != null && !replayBrowser.Visible,"browser starts a replay");
            KeyInput(Key.Space);
            KeyInput(Key.Key4);
            Require(replayUi.Paused && replayUi.Speed == 8,"pause and speed controls");
            KeyInput(Key.End);
            Require(replayUi.Session!.Verified && sim.TickIndex == 300,"end seek verifies every sample");
            KeyInput(Key.Home);
            KeyInput(Key.Period);
            Require(sim.TickIndex == 60,"next order seeks to the next distinct tick");
            KeyInput(Key.Equal);
            Require(ReplaySpan < ReplayDuration,"timeline zoom");
            var track = ReplayTimelineRect;
            var point = new Vector2(track.Position.X + track.Size.X / 2,track.Position.Y + 1);
            int at = ReplayTickAt(point.X);
            using (var press = new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left, Position = point }) _UnhandledInput(press);
            Require(replayUi.Scrubbing && replayUi.ScrubTick == at,"preview a drag on the timeline");
            using (var release = new InputEventMouseButton { Pressed = false, ButtonIndex = MouseButton.Left, Position = point }) _UnhandledInput(release);
            Require(!replayUi.Scrubbing && sim.TickIndex == at,"release seeks to preview");
            KeyInput(Key.L);
            Require(replayOrdersVisible && replayOrderEntries.Count == log.Entries.Count,"open recorded orders");
            KeyInput(Key.F);
            Require(replayOrderEntries.Count > 0 && replayOrderEntries.All(e => e.Action == "move"),"filter moves");
            KeyInput(Key.U);
            Require(replayOrderEntries.All(e => e.UnitId == soldier.Id),"filter unit");
            KeyInput(Key.Down);
            KeyInput(Key.Enter);
            Require(sim.TickIndex == replayOrderEntries[replayOrdersSelected].Tick,"keyboard order selection and seek");
            KeyInput(Key.L);
            KeyInput(Key.D);
            bundlePath = ReplayDiagnostics.LastPath;
            ShowReplayDiagnostics(bundlePath);
            Require(replayDiagnosticsBundle is { Verified:true } b && b.Units.Length > 0 && b.Teams.Length == 2,"diagnostics snapshot and viewer");
            KeyInput(Key.K);
            KeyInput(Key.Escape);
            Require(replayUi.Session == null,"leave the replay");

            var sample = log.Hashes[2];
            log.Hashes[2] = (sample.Tick,sample.Hash ^ 1UL);
            ReplayIO.Save(log,newer);
            File.SetLastWriteTimeUtc(older,DateTime.UtcNow.AddMinutes(-2));
            ShowReplayBrowser(workspace.FullName);
            CompareNewestReplays();
            Require(replayComparison?.DiffSummary.Contains(TimeText(sample.Tick)) == true,"comparison names the split");
            ToggleReplayComparison();
            ShowReplayDiff();
            Require(replayDiff?.FirstDifferentTick == sample.Tick && replayDiff.OrdersA.Count > 0,"diff identifies first mismatching sample");
            JumpToReplayDivergence();
            Require(replayUi.Paused && sim.TickIndex == sample.Tick && replayUi.Session?.Verified == false,"jump to divergent sample");
            KeyInput(Key.Escape);
            var plan = ReplayStorage.Preview(workspace.FullName,1);
            Require(plan.Deleted == 1 && File.Exists(older),"retention preview leaves the recording readable");
            Require(ReplayStorage.Prune(workspace.FullName,1) == plan && !File.Exists(older) && File.Exists(newer),"cleanup matches preview");
            ShowReplayBrowser(workspace.FullName);
            KeyInput(Key.Delete);
            var confirm = GetChildren().OfType<ConfirmationDialog>().Last();
            Require(confirm.Visible && File.Exists(newer),"deletion asks before removing the file");
            confirm.EmitSignal(ConfirmationDialog.SignalName.Canceled);
            confirm.Hide();
            Require(File.Exists(newer) && replayEntries.Count == 1,"cancel keeps the recording and selection");
            KeyInput(Key.Delete);
            confirm = GetChildren().OfType<ConfirmationDialog>().Last();
            confirm.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
            confirm.Hide();
            Require(!File.Exists(newer) && replayEntries.Count == 0,"confirm deletion refreshes the list");
            replayBrowser.Hide();
            mapChoice.Select(previousMap);
            StartMatch();
            KeyInput(Key.F6);
            for (int i = 0; i < 60; i++) { accumulator = BattleSession.StepSeconds; AdvanceSimulation(); }
            StartMatch();
            autoPath = LastSavedReplayPath;
            Require(autoPath != savedPath && ReplayIO.Load(autoPath).Hashes.Count == 2,"transition saves active recording");
            GD.Print($"REPLAY_PLAYBACK_OK inputs={log.Entries.Count} hashes={log.Hashes.Count} ticks={log.FinalTicks} recorded-map={ReplayIO.MapName(log)}");
        }
        finally
        {
            mapChoice.Select(previousMap);
            if (replayUi.Session != null) StopReplayPlayback();
            replayBrowser.Hide();
            workspace.Delete(true);
            if (File.Exists(savedPath)) File.Delete(savedPath);
            if (File.Exists(bundlePath)) File.Delete(bundlePath);
            if (File.Exists(exportedPath)) File.Delete(exportedPath);
            if (File.Exists(autoPath)) File.Delete(autoPath);
        }
    }
}
