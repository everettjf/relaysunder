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
// Drives the player-facing replay path through the real hotkeys: record a short match, stop and save it,
// play it back through the live renderer, confirm the hash comparison passes and that Escape returns to
// the menu. The headless rule checks cover the format and the session; this covers the wiring.
public partial class Main
{
    private void AuditReplayPlayback()
    {
        var previousSim=sim;bool previousRunning=running,previousPaused=paused;
        // Fixtures from an earlier crashed run would otherwise be the newest recordings and get played.
        try
        {
            var replayDirectory=new DirectoryInfo(ReplayIO.Directory);
            foreach(var stale in replayDirectory.GetFiles("*.divergent.json").Concat(replayDirectory.GetFiles("*.identical.json")).Concat(replayDirectory.GetFiles("*.fixture.json")))
                stale.Delete();
        }
        catch(Exception){}
        try
        {
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            mapChoice.Select(0);StartMatch();SetProcess(false);
            if(!running||sim.Finished)throw new Exception("Replay audit could not start a match");
            _UnhandledInput(new InputEventKey{Keycode=Key.F6,Pressed=true});
            if(!recording.Active)throw new Exception("F6 did not start recording");
            // Player orders after recording starts are the external inputs the log has to carry; rule-AI
            // orders are deliberately re-derived instead of recorded. The orders are spaced out in time so
            // the list, highlight and order-stepping assertions below have distinct ticks to work with.
            var commanded=sim.Units.Where(u=>u.Team==0&&u.Ready&&!u.Building).OrderBy(u=>u.Id).Take(3).ToArray();
            for(int index=0;index<commanded.Length;index++)
            {
                sim.Order(commanded[index],"move",-1,commanded[index].Position+new Vector2(2+index,1),"Replay audit order",true);
                for(int frame=0;frame<60;frame++)_Process(1f/30);
            }
            for(int i=0;i<140;i++)_Process(1f/30);
            if(recording.HashCount==0)throw new Exception("Recording captured no world hashes");
            if(sim.Replay.Count==0)throw new Exception("Recording captured no external input");
            _UnhandledInput(new InputEventKey{Keycode=Key.F6,Pressed=true});
            if(recording.Active)throw new Exception("F6 did not stop recording");
            var savedPath=LastSavedReplayPath;
            if(savedPath.Length==0||!File.Exists(savedPath))throw new Exception("Stopping the recording wrote no replay file");
            // Keep the fixture under an explicit name: the game names recordings by timestamp, so an
            // automatic save in the same second can overwrite the file the audit is working with.
            // Godot returns forward slashes even on Windows; DirectoryInfo.FullName uses
            // native separators. Compare the same canonical path when selecting the fixture.
            string path=Path.GetFullPath(savedPath+".fixture.json");
            File.Copy(savedPath,path,true);
            var log=ReplayIO.Load(path);
            // The browser's delete step below removes whatever is newest, which is not necessarily this file,
            // so the fixture stays in memory rather than being re-read from disk later.
            var fixtureLog=log;
            if(log.Entries.Count!=sim.Replay.Count&&log.Entries.Count==0)throw new Exception("Saved replay lost its inputs");
            // F7 opens the browser; the first row is the recording that was just written.
            _UnhandledInput(new InputEventKey{Keycode=Key.F7,Pressed=true});
            if(!replayBrowser.Visible)throw new Exception("F7 did not open the replay browser");
            if(replayEntries.Count==0||replaySelected!=0)throw new Exception("Replay browser listed no recording");
            _UnhandledInput(new InputEventKey{Keycode=Key.Down,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.Up,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.Enter,Pressed=true});
            if(replayBrowser.Visible)throw new Exception("Choosing a recording left the browser open");
            if(replayUi.Session==null)throw new Exception("Choosing a recording did not start playback");
            for(int i=0;i<400&&!replayUi.Session.Finished;i++)_Process(1f/30);
            if(!replayUi.Session.Verified)throw new Exception("Replay playback diverged from the recording: "+replayUi.Session.Status);
            if(!replayUi.Session.Finished)throw new Exception("Replay playback did not reach the end of the recording");
            // Seeking: back to the start, forward again, to the next recorded order, and to the end, with
            // the hash comparison still guarding each jump.
            _UnhandledInput(new InputEventKey{Keycode=Key.Home,Pressed=true});
            if(replayUi.Session.Sim.TickIndex!=0)throw new Exception($"Home did not rewind to the start (tick {replayUi.Session.Sim.TickIndex})");
            int duration=replayUi.Session.DurationTicks;
            _UnhandledInput(new InputEventKey{Keycode=Key.End,Pressed=true});
            if(replayUi.Session.Sim.TickIndex<duration||!replayUi.Session.Verified)
                throw new Exception($"End did not reach the recorded end (tick {replayUi.Session.Sim.TickIndex} of {duration}, verified={replayUi.Session.Verified})");
            _UnhandledInput(new InputEventKey{Keycode=Key.Left,Pressed=true});
            int rewound=replayUi.Session.Sim.TickIndex;
            if(rewound>=duration||rewound>duration-5*30+2)throw new Exception($"Left did not rewind five seconds ({rewound} of {duration})");
            _UnhandledInput(new InputEventKey{Keycode=Key.Right,Pressed=true});
            if(replayUi.Session.Sim.TickIndex-rewound!=5*30&&replayUi.Session.Sim.TickIndex!=duration)
                throw new Exception($"Right did not advance five seconds ({rewound} -> {replayUi.Session.Sim.TickIndex})");
            _UnhandledInput(new InputEventKey{Keycode=Key.Home,Pressed=true});
            int nextOrder=replayUi.Session.NextEntryTick();
            _UnhandledInput(new InputEventKey{Keycode=Key.Period,Pressed=true});
            if(replayUi.Session.Sim.TickIndex!=nextOrder)throw new Exception($"Period did not jump to the next recorded order ({replayUi.Session.Sim.TickIndex} instead of {nextOrder})");
            if(!replayUi.Session.Verified)throw new Exception("Seeking reported a hash mismatch: "+replayUi.Session.Status);
            // Mouse interaction: hover previews the nearest recorded order, a click seeks, and a drag
            // previews while held and seeks on release.
            var timeline=ReplayTimelineRect;
            _UnhandledInput(new InputEventMouseMotion{Position=new Vector2(timeline.Position.X+timeline.Size.X*.5f,timeline.Position.Y)});
            if(replayUi.HoverTick<0)throw new Exception("Hovering the timeline did not produce a tick");
            if(!lastEvent.Contains("nearest order"))throw new Exception("Hovering the timeline did not describe the nearest order");
            int hoverHalf=replayUi.HoverTick;
            float quarterX=timeline.Position.X+timeline.Size.X*.25f;
            _UnhandledInput(new InputEventMouseButton{Position=new Vector2(quarterX,timeline.Position.Y),ButtonIndex=MouseButton.Left,Pressed=true});
            _UnhandledInput(new InputEventMouseMotion{Position=new Vector2(quarterX,timeline.Position.Y)});
            if(!replayUi.Scrubbing||!replayUi.Paused)throw new Exception("Timeline drag did not start scrubbing in a paused state");
            if(replayUi.ScrubTick>=hoverHalf)throw new Exception($"Scrub preview did not follow the pointer ({replayUi.ScrubTick} vs hovered {hoverHalf})");
            _UnhandledInput(new InputEventMouseButton{Position=new Vector2(quarterX,timeline.Position.Y),ButtonIndex=MouseButton.Left,Pressed=false});
            if(replayUi.Scrubbing)throw new Exception("Releasing the timeline drag did not finish scrubbing");
            int expected=(int)MathF.Round(replayUi.Session.DurationTicks*.25f);
            if(Math.Abs(replayUi.Session.Sim.TickIndex-expected)>2)
                throw new Exception($"Click-scrub landed on tick {replayUi.Session.Sim.TickIndex}, expected about {expected}");
            if(!replayUi.Session.Verified)throw new Exception("Scrubbing reported a hash mismatch: "+replayUi.Session.Status);
            // Zooming: the wheel and the +/- keys narrow the visible window around the playhead, a click
            // inside the narrowed window still seeks to the tick under the pointer, and zooming back out
            // restores the whole recording.
            _UnhandledInput(new InputEventMouseButton{Position=new Vector2(timeline.Position.X+timeline.Size.X*.5f,timeline.Position.Y),ButtonIndex=MouseButton.WheelUp,Pressed=true});
            int zoomedSpan=ReplaySpan;
            if(zoomedSpan>=ReplayDuration)throw new Exception($"Wheel zoom did not narrow the timeline ({zoomedSpan} of {ReplayDuration})");
            if(replayUi.Session.Sim.TickIndex<ReplayViewStart||replayUi.Session.Sim.TickIndex>ReplayViewStart+zoomedSpan)
                throw new Exception("Zoomed window does not contain the playhead");
            _UnhandledInput(new InputEventKey{Keycode=Key.Minus,Pressed=true});
            int widerSpan=ReplaySpan;
            if(widerSpan<=zoomedSpan)throw new Exception($"Zoom-out key did not widen the timeline ({zoomedSpan} -> {widerSpan})");
            for(int step=0;step<6;step++)_UnhandledInput(new InputEventKey{Keycode=Key.Minus,Pressed=true});
            if(ReplaySpan!=ReplayDuration)throw new Exception($"Zooming all the way out did not restore the whole recording ({ReplaySpan} of {ReplayDuration})");
            for(int step=0;step<4;step++)_UnhandledInput(new InputEventKey{Keycode=Key.Equal,Pressed=true});
            if(ReplaySpan>=ReplayDuration)throw new Exception("Zoom-in key did not narrow the timeline");
            int windowStart=ReplayViewStart,windowSpan=ReplaySpan;
            float centreX=timeline.Position.X+timeline.Size.X*.5f;
            _UnhandledInput(new InputEventMouseButton{Position=new Vector2(centreX,timeline.Position.Y),ButtonIndex=MouseButton.Left,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=new Vector2(centreX,timeline.Position.Y),ButtonIndex=MouseButton.Left,Pressed=false});
            int expectedCentre=windowStart+windowSpan/2;
            if(Math.Abs(replayUi.Session.Sim.TickIndex-expectedCentre)>4)
                throw new Exception($"A click in the zoomed window landed on {replayUi.Session.Sim.TickIndex}, expected about {expectedCentre}");
            if(!replayUi.Session.Verified)throw new Exception("Zoomed seeking reported a hash mismatch: "+replayUi.Session.Status);
            for(int step=0;step<6;step++)_UnhandledInput(new InputEventKey{Keycode=Key.Minus,Pressed=true});
            // The recorded-order list: L opens it, one row per recorded order, clicking a row seeks to
            // that order, the row nearest the playhead is highlighted, and L closes it again.
            _UnhandledInput(new InputEventKey{Keycode=Key.Home,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.L,Pressed=true});
            if(!replayOrdersVisible||!replayOrdersPanel.Visible)throw new Exception("L did not open the recorded-order list");
            if(replayOrderRows.Count!=replayUi.Session.Log.Entries.Count||replayOrderRows.Count==0)
                throw new Exception($"Order list has {replayOrderRows.Count} rows for {replayUi.Session.Log.Entries.Count} recorded orders");
            if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(replayOrdersPanel.GetChildren().OfType<Control>().First().GetGlobalRect()))
                throw new Exception("The recorded-order list leaves the window");
            int targetRow=replayOrderRows.Count-1;
            replayOrderRows[targetRow].EmitSignal(Button.SignalName.Pressed);
            int expectedOrderTick=replayUi.Session.Log.Entries[targetRow].Tick;
            if(Math.Abs(replayUi.Session.Sim.TickIndex-expectedOrderTick)>1)
                throw new Exception($"Clicking row {targetRow} landed on tick {replayUi.Session.Sim.TickIndex}, expected {expectedOrderTick}");
            if(!replayUi.Session.Verified)throw new Exception("Seeking from the order list reported a hash mismatch: "+replayUi.Session.Status);
            UpdateReplayOrdersHighlight();
            if(replayOrdersHighlight!=targetRow)
                throw new Exception($"The highlighted order row is {replayOrdersHighlight}, expected {targetRow}");
            _UnhandledInput(new InputEventKey{Keycode=Key.Home,Pressed=true});
            UpdateReplayOrdersHighlight();
            if(replayOrdersHighlight!=0)throw new Exception($"The order list did not track the playhead back to the first order (highlight {replayOrdersHighlight})");
            // Filtering: F cycles the kind and U the unit, and the row count has to follow.
            var allOrders=replayUi.Session.Log.Entries;
            for(int step=1;step<ReplayOrderFilters.Length;step++)
            {
                _UnhandledInput(new InputEventKey{Keycode=Key.F,Pressed=true});
                var (filterName,match)=ReplayOrderFilters[replayOrdersFilterIndex];
                int expectedRows=allOrders.Count(match);
                if(replayOrderRows.Count!=expectedRows||replayOrderEntries.Count!=expectedRows)
                    throw new Exception($"Filter '{filterName}' listed {replayOrderRows.Count} rows, expected {expectedRows}");
                if(!replayOrdersFilter.Text.Contains(filterName))
                    throw new Exception($"The order list does not name its filter: {replayOrdersFilter.Text}");
            }
            _UnhandledInput(new InputEventKey{Keycode=Key.F,Pressed=true});
            if(replayOrdersFilterIndex!=0||replayOrderRows.Count!=allOrders.Count)
                throw new Exception("Cycling the filter did not return to every order");
            int unitCount=allOrders.Select(entry=>entry.UnitId).Distinct().Count();
            if(unitCount>1)
            {
                _UnhandledInput(new InputEventKey{Keycode=Key.U,Pressed=true});
                int firstUnit=allOrders.Select(entry=>entry.UnitId).Distinct().OrderBy(id=>id).First();
                int expectedUnitRows=allOrders.Count(entry=>entry.UnitId==firstUnit);
                if(replayOrderRows.Count!=expectedUnitRows)
                    throw new Exception($"Unit filter listed {replayOrderRows.Count} rows for unit {firstUnit}, expected {expectedUnitRows}");
                for(int step=0;step<unitCount;step++)_UnhandledInput(new InputEventKey{Keycode=Key.U,Pressed=true});
                if(replayOrdersUnitIndex!=0||replayOrderRows.Count!=allOrders.Count)
                    throw new Exception("Cycling the unit filter did not return to every order");
            }
            // Keyboard navigation: Down selects the next row and Enter jumps to it, without the arrows
            // seeking the view instead.
            _UnhandledInput(new InputEventKey{Keycode=Key.Down,Pressed=true});
            if(replayOrdersSelected!=1)throw new Exception($"Down did not select the second order row (selected {replayOrdersSelected})");
            int selectedTick=replayOrderEntries[replayOrdersSelected].Tick;
            _UnhandledInput(new InputEventKey{Keycode=Key.Enter,Pressed=true});
            if(Math.Abs(replayUi.Session.Sim.TickIndex-selectedTick)>1)
                throw new Exception($"Enter did not seek to the selected order ({replayUi.Session.Sim.TickIndex} instead of {selectedTick})");
            _UnhandledInput(new InputEventKey{Keycode=Key.Up,Pressed=true});
            if(replayOrdersSelected!=0)throw new Exception($"Up did not move the selection back (selected {replayOrdersSelected})");
            if(!replayUi.Session.Verified)throw new Exception("Seeking from the order list reported a hash mismatch: "+replayUi.Session.Status);
            _UnhandledInput(new InputEventKey{Keycode=Key.L,Pressed=true});
            if(replayOrdersVisible||replayOrdersPanel.Visible)throw new Exception("L did not close the recorded-order list");
            // D writes a diagnostics bundle on demand, for a handover without needing a divergence first.
            string beforeDiagnostics=ReplayDiagnostics.LastPath;
            _UnhandledInput(new InputEventKey{Keycode=Key.D,Pressed=true});
            if(ReplayDiagnostics.LastPath==beforeDiagnostics||!File.Exists(ReplayDiagnostics.LastPath))
                throw new Exception("D did not write a diagnostics bundle");
            using(var document=System.Text.Json.JsonDocument.Parse(File.ReadAllText(ReplayDiagnostics.LastPath)))
            {
                var root=document.RootElement;
                if(root.GetProperty("reason").GetString()!="manual snapshot"||root.GetProperty("recordedInputs").GetInt32()!=log.Entries.Count)
                    throw new Exception("The diagnostics bundle does not describe this recording");
                if(root.GetProperty("teams").GetArrayLength()!=2||root.GetProperty("units").GetArrayLength()==0)
                    throw new Exception("The diagnostics bundle has no world snapshot");
            }
            if(!lastEvent.Contains("diagnostics"))throw new Exception($"Writing diagnostics was not reported: {lastEvent}");
            // The bundle reads back inside the game: K opens the viewer on the newest file and shows the
            // split, the orders around it and the unit mix.
            _UnhandledInput(new InputEventKey{Keycode=Key.K,Pressed=true});
            if(!replayDiagnosticsVisible||!replayDiagnosticsPanel.Visible)throw new Exception("K did not open the diagnostics viewer");
            if(replayDiagnosticsBundle==null||replayDiagnosticsBundle.RecordedInputs!=log.Entries.Count)
                throw new Exception("The diagnostics viewer did not load this recording's bundle");
            if(!replayDiagnosticsTitle.Text.Contains("REPLAY DIAGNOSTICS")||!replayDiagnosticsKey.Text.Contains("diverged at"))
                throw new Exception("The diagnostics viewer did not show the split");
            if(!replayDiagnosticsList.GetChildren().OfType<Label>().Any(label=>label.Text.Contains("TEAMS AT THE SPLIT")))
                throw new Exception("The diagnostics viewer did not show the teams");
            if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(replayDiagnosticsPanel.GetChildren().OfType<Control>().First().GetGlobalRect()))
                throw new Exception("The diagnostics viewer leaves the window");
            CopyReplayDiagnosticsSummary();
            if(!lastEvent.Contains("Diagnostics summary copied"))throw new Exception($"Copying the diagnostics summary failed: {lastEvent}");
            _UnhandledInput(new InputEventKey{Keycode=Key.K,Pressed=true});
            if(replayDiagnosticsVisible)throw new Exception("K did not close the diagnostics viewer");
            try{File.Delete(ReplayDiagnostics.LastPath);}catch(Exception){}
            // Comparing the two newest recordings writes a report and shows it.
            int recordingsBefore=System.IO.Directory.GetFiles(ReplayIO.Directory,"*.json").Length;
            if(recordingsBefore>=2)
            {
                CompareNewestReplays();
                if(!replayComparisonVisible||!replayComparisonPanel.Visible)throw new Exception("Comparing recordings did not open the panel");
                if(replayComparison==null||!replayComparisonText.Text.Contains("orders per minute"))
                    throw new Exception("The comparison panel does not show the per-minute counts");
                string? report=ReplayComparisonIO.Newest();
                if(report==null||!File.Exists(report))throw new Exception("Comparing recordings wrote no report");
                var reloaded=ReplayComparisonIO.Load(report);
                if(reloaded.InputsB!=replayComparison.InputsB)throw new Exception("The comparison report does not match what is on screen");
                if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(replayComparisonPanel.GetChildren().OfType<Control>().First().GetGlobalRect()))
                    throw new Exception("The comparison panel leaves the window");
                CopyReplayComparison();
                if(!lastEvent.Contains("Comparison copied"))throw new Exception($"Copying the comparison failed: {lastEvent}");
                try{File.Delete(report);}catch(Exception){}
            }
            _UnhandledInput(new InputEventKey{Keycode=Key.J,Pressed=true});
            if(replayComparisonVisible)throw new Exception("J did not close the comparison panel");
            // Y opens the tick-level diff of the two newest recordings. A divergent pair is prepared by
            // saving a copy whose later hash samples differ (a stand-in for two different builds), so the
            // panel's split section and the jump to it are both exercised.
            var newestLog=fixtureLog;
            var divergent=new ReplayLog
            {
                CreatedUtc=newestLog.CreatedUtc,MapIndex=newestLog.MapIndex,PlayerFaction=newestLog.PlayerFaction,
                EnemyFaction=newestLog.EnemyFaction,Difficulty=newestLog.Difficulty,HybridRuleLayer=newestLog.HybridRuleLayer,
                InitialSnapshot=newestLog.InitialSnapshot,Entries=newestLog.Entries.ToList(),
                Hashes=newestLog.Hashes.Select((sample,index)=>index<3?sample:(sample.Tick,sample.Hash^0x5a5a5a5a5a5a5a5aUL)).ToList(),
                MatchFinished=newestLog.MatchFinished,Winner=newestLog.Winner,EndReason=newestLog.EndReason,FinalTicks=newestLog.FinalTicks,
            };
            // Explicit fixture names: Save() derives a timestamped name, and two saves in the same second
            // would collide and silently overwrite one another.
            string divergentPath=path+".divergent.json";
            ReplayIO.Save(divergent,divergentPath);
            // Both fixtures must be the two newest by modification time, and file timestamps only have
            // second resolution, so they are pinned explicitly instead of relying on write order.
            if(File.Exists(path))File.SetLastWriteTimeUtc(path,DateTime.UtcNow.AddSeconds(20));
            File.SetLastWriteTimeUtc(divergentPath,DateTime.UtcNow.AddSeconds(21));
            ShowReplayDiff(path,divergentPath);
            if(!replayDiffVisible||!replayDiffPanel.Visible)throw new Exception("The diff panel did not open for the prepared pair");
            if(replayDiff==null)throw new Exception("The diff panel did not load the prepared pair");
            string diffText=replayDiffText.Text;
            if(!diffText.Contains(replayDiff.MapA)||!diffText.Contains(replayDiff.MapB))
                throw new Exception("The replay diff panel does not name both recordings");
            if(replayDiff.FirstDifferentTick<0)
                throw new Exception("The prepared divergent pair was reported as identical");
            if(!diffText.Contains("ORDERS AROUND THE SPLIT"))
                throw new Exception("A divergent diff does not show the orders around the split");
            if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(replayDiffPanel.GetChildren().OfType<Control>().First().GetGlobalRect()))
                throw new Exception("The replay diff panel leaves the window");
            int divergenceTick=replayDiff.FirstDifferentTick;
            JumpToReplayDivergence();
            if(replayUi.Session==null)throw new Exception("Jumping to the divergence did not start playback");
            if(Math.Abs(replayUi.Session.Sim.TickIndex-divergenceTick)>2)
                throw new Exception($"Jumping to the divergence landed on tick {replayUi.Session.Sim.TickIndex}, expected {divergenceTick}");
            if(replayDiffVisible)throw new Exception("Jumping to the divergence left the diff panel open");
            StopReplayPlayback();
            try{File.Delete(divergentPath);}catch(Exception){}
            // An identical pair says so, and its copy button works. Saving the same log again makes the two
            // newest recordings true duplicates, which is what an unchanged build produces.
            string identicalPath=path+".identical.json";
            ReplayIO.Save(newestLog,identicalPath);
            if(File.Exists(path))File.SetLastWriteTimeUtc(path,DateTime.UtcNow.AddSeconds(30));
            File.SetLastWriteTimeUtc(identicalPath,DateTime.UtcNow.AddSeconds(31));
            ShowReplayDiff(path,identicalPath);
            if(replayDiff==null||replayDiff.FirstDifferentTick>=0)throw new Exception("The identical pair was not reported as identical");
            if(!replayDiffText.Text.Contains("identical"))throw new Exception("An identical diff does not say so");
            CopyReplayDiffSummary();
            if(!lastEvent.Contains("Diff summary copied"))throw new Exception($"Copying the diff summary failed: {lastEvent}");
            _UnhandledInput(new InputEventKey{Keycode=Key.Y,Pressed=true});
            if(replayDiffVisible)throw new Exception("Y did not close the replay diff");
            try{File.Delete(identicalPath);}catch(Exception){}
            // Jumping left playback, and the steps below expect an active session again.
            if(replayUi.Session==null)
            {
                string resumed=ReplayIO.Save(fixtureLog);
                StartReplayPlayback(resumed,fixtureLog);
                try{File.Delete(resumed);}catch(Exception){}
            }
            // A click away from the timeline must not seek.
            var activeReplay=replayUi.Session ?? throw new Exception("Replay session did not resume");
            int beforeStray=activeReplay.Sim.TickIndex;
            _UnhandledInput(new InputEventMouseButton{Position=new Vector2(BattleRight*.5f,(80+BattleBottom)*.5f),ButtonIndex=MouseButton.Left,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=new Vector2(BattleRight*.5f,(80+BattleBottom)*.5f),ButtonIndex=MouseButton.Left,Pressed=false});
            if(activeReplay.Sim.TickIndex!=beforeStray)throw new Exception("A click outside the timeline seeked the replay");
            _UnhandledInput(new InputEventKey{Keycode=Key.Space,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.Key4,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});
            if(replayUi.Session!=null||!menu.Visible)throw new Exception("Escape did not leave replay playback");
            // Retention is editable from the browser: changing the keep count writes the policy file and the
            // storage line refreshes, including what the next cleanup would remove.
            var policyBefore=ReplayStorage.LoadPolicy();
            _UnhandledInput(new InputEventKey{Keycode=Key.F7,Pressed=true});
            if(!replayBrowser.Visible)throw new Exception("F7 did not open the replay browser for the policy check");
            replayKeepOption.Selected=0;
            replayKeepOption.EmitSignal(OptionButton.SignalName.ItemSelected,0);
            var policyAfter=ReplayStorage.LoadPolicy();
            if(policyAfter.KeepReplays!=20||policyAfter.KeepReplays==policyBefore.KeepReplays&&policyBefore.KeepReplays!=20)
                throw new Exception($"Changing the keep count did not reach the policy file ({ReplayStorage.Describe(policyAfter)})");
            if(!replaySummary.Text.Contains("keep 20 recordings"))
                throw new Exception($"The storage line did not refresh with the new policy: {replaySummary.Text}");
            ReplayStorage.SavePolicy(policyBefore);
            ShowReplayBrowser();
            // The browser can delete a recording, and the list refreshes afterwards.
            _UnhandledInput(new InputEventKey{Keycode=Key.F7,Pressed=true});
            if(!replayBrowser.Visible)throw new Exception("F7 did not reopen the replay browser");
            // Export and clipboard: a selected recording can be copied to the Desktop with its checksum
            // reported, and its details can be put on the clipboard.
            // Select this fixture explicitly: "the newest recording" can be a different fixture when two
            // files share a modification second, which has made this check flaky before.
            SelectReplayRow(replayEntries.FindIndex(entry=>entry.Path==path));
            if(replaySelected<0||replayEntries[replaySelected].Path!=path)
                throw new Exception("The replay browser does not list the fixture that was just recorded");
            var exported=ExportSelectedReplay();
            if(exported==null||!File.Exists(exported))throw new Exception($"Exporting a replay produced no file ({exported})");
            if(ReplayIO.Load(exported).InputDigest!=log.InputDigest)throw new Exception("The exported copy does not carry the same input digest");
            if(!lastEvent.Contains("exported"))throw new Exception($"Exporting a replay did not report it: {lastEvent}");
            CopySelectedReplayDetails();
            // A headless display server has no clipboard to read back (the packaged archive verification
            // runs this way), so the copy is exercised there without asserting that it can be retrieved.
            if(DisplayServer.GetName()!="headless"&&!DisplayServer.ClipboardGet().Contains("Orbiraze replay"))
                throw new Exception("Copying replay details did not reach the clipboard");
            try{File.Delete(exported);}catch(Exception){}
            _UnhandledInput(new InputEventKey{Keycode=Key.Delete,Pressed=true});
            if(File.Exists(path))throw new Exception("Delete in the replay browser left the file on disk");
            if(replayEntries.Any(entry=>entry.Path==path))throw new Exception("Deleted recording stayed in the list");
            _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});
            if(replayBrowser.Visible)throw new Exception("Escape did not close the replay browser");
            // Leaving a match while recording must save it rather than dropping it.
            mapChoice.Select(0);StartMatch();SetProcess(false);
            var beforeLeave=ReplayIO.Newest();
            _UnhandledInput(new InputEventKey{Keycode=Key.F6,Pressed=true});
            if(!recording.Active)throw new Exception("F6 did not start the leave-recording fixture");
            sim.Order(sim.Units.First(u=>u.Team==0&&u.Ready&&!u.Building),"move",-1,new Vector2(12,12),"Leave fixture",true);
            for(int frame=0;frame<120;frame++)_Process(1f/30);
            int entriesBefore=sim.Replay.Count;
            ShowMenu();
            if(recording.Active)throw new Exception("Leaving the match kept the recording open");
            var afterLeave=ReplayIO.Newest();
            if(afterLeave==null||afterLeave==beforeLeave)throw new Exception("Leaving the match did not save the recording");
            var left=ReplayIO.Load(afterLeave);
            if(left.Entries.Count!=entriesBefore||left.InitialSnapshot==null)throw new Exception("The auto-saved recording is incomplete");
            try{File.Delete(afterLeave);}catch(Exception){}
            GD.Print($"REPLAY_PLAYBACK_OK inputs={log.Entries.Count} hashes={log.Hashes.Count} ticks={log.Hashes[^1].Tick} recorded-map={Maps.All[log.MapIndex].Name} browser=list/select/play/export/delete/autosave/seek/scrub/zoom/orders/filter/diagnostics+viewer/comparison/diff/storage");
        }
        finally
        {
            replayUi.Session=null;recording.Reset(sim);replayUi.Paused=false;replayUi.Speed=1;sim.Recording=false;
            sim=previousSim;running=previousRunning;paused=previousPaused;
        }
    }
}
